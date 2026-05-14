﻿using backend.Models.DTO.Voice;
using backend.Services.Interfaces;
using Google.Cloud.Speech.V1;
using Google.Protobuf;
using System.Net.WebSockets;
using static Google.Cloud.Speech.V1.SpeechClient;
using System.Text;
using System.Text.Json;

namespace backend.Services
{
    public class VoiceService : IVoiceService
    {
        private readonly SpeechClient _client;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IScoreService _scoreService;
        private readonly string _predictPath;
        private readonly string[] _setIds;
        private readonly string _projectId;
        private readonly string _locationId;
        private readonly List<string> _phraseSetRefs;
        private readonly RecognitionConfig _recogConfig;

        public VoiceService(SpeechClient speech, IHttpClientFactory httpFactory, IScoreService scoreService)
        {
            _client = speech;
            _httpClientFactory = httpFactory;
            _scoreService = scoreService;
            _predictPath = Environment.GetEnvironmentVariable("VOICEPROC_BASE_URL") + "/predict";
            _setIds = new[]
            {
                "ps-n",
                "ps-va",
                "ps-vv-combat",
                "ps-vv-interact",
                "ps-vv-mobility",
                "ps-vv-speech"
            };
            _projectId = "booming-domain-470800-u2";
            _locationId = "global";

            _phraseSetRefs = _setIds
            .Select(id => PhraseSetName.FromProjectLocationPhraseSet(_projectId, _locationId, id).ToString())
            .ToList();

            _recogConfig = new RecognitionConfig
            {
                Encoding = RecognitionConfig.Types.AudioEncoding.Linear16,
                SampleRateHertz = 16000,
                LanguageCode = LanguageCodes.Korean.SouthKorea,
                EnableAutomaticPunctuation = true,
                Adaptation = new SpeechAdaptation
                {
                    PhraseSetReferences = { _phraseSetRefs }
                }
            };
        }

        public async Task HandleAsync(HttpContext ctx, WebSocket ws, string phraseSet)
        {
            const int TARGET_RATE = 16000;
            int clientRate = TARGET_RATE;
            bool armed = false;
            bool sttOpen = false;
            StreamingRecognizeStream? call = null;
            Task? recvTask = null;

            DateTime lastWrite = DateTime.UtcNow;

            // 10ms 무음(16kHz, 16-bit mono = 160 samples * 2 bytes)
            byte[] tenMsSilence = new byte[(TARGET_RATE / 100) * 2];

            // keep-alive 간격
            TimeSpan keepAliveGap = TimeSpan.FromMilliseconds(250);

            // STT 세션용 취소토큰과 keep-alive 태스크
            CancellationTokenSource? sttCts = null;
            Task? keepAliveTask = null;

            var stableText = new StringBuilder(); // 최종 문장 누적
            string? lastStable = null;            // 가장 최근의 최종 문장
            string? lastPartial = null;           // 마지막 부분 문장(미최종)

            //long audioBytesSent = 0;
            //int audioFramesSent = 0;

            async Task StartAsync()
            {
                if (sttOpen) return;

                Console.WriteLine("[STT] StartAsync: opening streaming session");

                call = _client.StreamingRecognize();
                await call.WriteAsync(new StreamingRecognizeRequest
                {
                    StreamingConfig = new StreamingRecognitionConfig
                    {
                        Config = _recogConfig,
                        InterimResults = true
                    }
                });

                sttOpen = true;
                lastWrite = DateTime.UtcNow;

                // 프라임 무음 2회 (각 10ms)
                for (int i = 0; i < 2; i++)
                {
                    await call!.WriteAsync(new StreamingRecognizeRequest
                    {
                        AudioContent = ByteString.CopyFrom(tenMsSilence)
                    });
                    await Task.Delay(10);
                }

                sttCts = new CancellationTokenSource();
                var kaToken = sttCts.Token;
                keepAliveTask = Task.Run(async () =>
                {
                    while (!kaToken.IsCancellationRequested)
                    {
                        try
                        {
                            // PTT ON 상태 && 스트림 열림 && 최근 write 이후 250ms 초과 시 10ms 무음 전송
                            if (armed && sttOpen && (DateTime.UtcNow - lastWrite) > keepAliveGap)
                            {
                                await call!.WriteAsync(new StreamingRecognizeRequest
                                {
                                    AudioContent = ByteString.CopyFrom(tenMsSilence)
                                });
                                lastWrite = DateTime.UtcNow;
                            }
                            await Task.Delay(50, kaToken); // 가벼운 폴링
                        }
                        catch (OperationCanceledException) { }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"[STT][keepalive] {ex.Message}");
                        }
                    }
                }, kaToken);

                // 연결 성공 알림
                await SendAsync(ws, new PttAckDto(true));

                recvTask = Task.Run(async () =>
                {
                    // 최종 마무리 함수 (보관 텍스트로 점수/예측 수행)
                    async Task FinalizeFromAccumAsync()
                    {
                        // 최종 문장 우선, 없으면 마지막 부분 문장 사용
                        var finalText = !string.IsNullOrWhiteSpace(lastStable)
                            ? lastStable!
                            : (lastPartial ?? string.Empty);

                        if (string.IsNullOrWhiteSpace(finalText))
                        {
                            Console.WriteLine("[STT] finalize: no text captured; skip");
                            return;
                        }

                        try
                        {
                            // 1) 점수 산정
                            var tokens = _scoreService.Tokenize(finalText);
                            var scoreResult = _scoreService.ComputeScore(tokens);

                            // 2) predict (요청 취소와 분리된 3초 타임아웃)
                            PredictResponse? predict = null;
                            try
                            {
                                using var pCts = new CancellationTokenSource(TimeSpan.FromSeconds(3));
                                var http = _httpClientFactory.CreateClient();
                                using var req = new HttpRequestMessage(HttpMethod.Post, _predictPath)
                                {
                                    Content = new StringContent(
                                        JsonSerializer.Serialize(new { text = finalText }),
                                        Encoding.UTF8, "application/json")
                                };
                                using var resp = await http.SendAsync(req, pCts.Token);
                                resp.EnsureSuccessStatusCode();
                                var body = await resp.Content.ReadAsStringAsync(pCts.Token);
                                predict = JsonSerializer.Deserialize<PredictResponse>(body);
                            }
                            catch (Exception exPredict)
                            {
                                Console.WriteLine($"[/predict][finalize] {exPredict.Message}");
                            }

                            // 3) 결과 전송 (WS 열려있을 때만)
                            await SendAsync(ws, new FinalDto(
                                transcript: finalText,
                                score: scoreResult.Score,
                                action: predict?.action ?? "meaningless",
                                valid: predict?.valid == 1,
                                attr: predict?.attr,
                                error: null));

                            Console.WriteLine($"[STT] finalize sent: {finalText}");
                        }
                        catch (Exception ex)
                        {
                            await SendAsync(ws, new FinalDto(
                                transcript: finalText,
                                score: null,
                                action: null,
                                valid: false,
                                attr: null,
                                error: "finalize_error: " + ex.Message));
                            Console.WriteLine($"[STT] finalize error: {ex}");
                        }
                    }
                    try
                    {
                        await foreach (var resp in call.GetResponseStream().WithCancellation(sttCts!.Token))
                        {
                            //Console.WriteLine($"[STT] resp: results={resp.Results.Count}");
                            foreach (var r in resp.Results)
                            {
                                //if (r.Alternatives.Count == 0) continue;
                                var altCount = r.Alternatives.Count;
                                var text = (r.Alternatives[0].Transcript ?? "").Trim();
                                //Console.WriteLine($"  -> isFinal={r.IsFinal}, alt={altCount}, len={text.Length}");
                                if (string.IsNullOrWhiteSpace(text)) continue;

                                if (text.Length > 0)
                                    lastPartial = text;

                                if (r.IsFinal)
                                {
                                    // 누적(최종)
                                    if (stableText.Length > 0) stableText.Append(' ');
                                    stableText.Append(text);
                                    lastStable = stableText.ToString();
                                    lastPartial = null;

                                    // stt 후 점수 결과 보내기
                                    var tokens = _scoreService.Tokenize(text);
                                    var scoreResult = _scoreService.ComputeScore(tokens);

                                    try
                                    {
                                        // 외부 /predict 호출
                                        PredictResponse? predict = null;
                                        try
                                        {
                                            var http = _httpClientFactory.CreateClient();
                                            using var req = new HttpRequestMessage(HttpMethod.Post, _predictPath)
                                            {
                                                Content = new StringContent(
                                                    JsonSerializer.Serialize(new { text }), // { "text": "<문장>" }
                                                    Encoding.UTF8,
                                                    "application/json")
                                            };
                                            using var pCts = new CancellationTokenSource(TimeSpan.FromSeconds(3));
                                            using var predictResp = await http.SendAsync(req, ctx.RequestAborted);
                                            predictResp.EnsureSuccessStatusCode();

                                            var body = await predictResp.Content.ReadAsStringAsync(ctx.RequestAborted);
                                            predict = JsonSerializer.Deserialize<PredictResponse>(body);
                                        }
                                        catch (Exception exPredict)
                                        {
                                            // 예측 서버 실패 시 로그만 남기고, null로 처리(유효하지 않음으로 보냄)
                                            Console.WriteLine($"[/predict] error: {exPredict.Message}");
                                        }

                                        await SendAsync(ws, new FinalDto(
                                            transcript: text,
                                            score: scoreResult.Score,
                                            action: predict?.action ?? "meaningless",
                                            valid: predict?.valid == 1,
                                            attr: predict?.attr,
                                            error: null));

                                        Console.WriteLine($"[STT] send success: {text} \n{JsonSerializer.Serialize(scoreResult, JsonOpts)} \n{predict}");
                                    }
                                    catch (Exception ex)
                                    {
                                        await SendAsync(ws, new FinalDto(
                                            transcript: text,
                                            score: null,
                                            action: null,
                                            valid: false,
                                            attr: null,
                                        error: "score_error: " + ex.Message));

                                        Console.WriteLine($"[STT] post processing error: {text} \n{ex}");
                                    }
                                }
                            }
                        }
                    }
                    catch (Grpc.Core.RpcException ex)
                    {
                        Console.WriteLine($"[STT] gRPC error: {ex.Status.StatusCode} | finalize with best-effort");
                        await FinalizeFromAccumAsync();
                        return;
                    }
                    catch (WebSocketException wsex)     // 클라이언트 스트림 닫힘
                    {
                        Console.WriteLine($"[WS][recvTask] client closed (STT stream): {wsex.Message}");
                        await FinalizeFromAccumAsync();
                        return;
                    }
                    catch (OperationCanceledException)  // 취소 토큰으로 종료된 경우
                    {
                        Console.WriteLine("[WS][recvTask] cancelled");
                        await FinalizeFromAccumAsync();
                        return;
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[WS][recvTask] unhandled: {ex}");
                        return;
                    }
                }, sttCts.Token);
            }

            async Task StopAsync()
            {
                if (!sttOpen || call == null) return;
                try { await call.WriteCompleteAsync(); } catch { }
                if (recvTask != null) await recvTask;
                call = null;
                recvTask = null;
                sttOpen = false;
                if (ws.State is WebSocketState.Open or WebSocketState.CloseReceived)
                {
                    // 연결 닫힘 보내기
                    try { await SendAsync(ws, new PttAckDto(false)); } catch { }
                }
            }

            var buf = new byte[8192];
            while (ws.State == WebSocketState.Open)
            {
                using var ms = new MemoryStream();
                WebSocketReceiveResult res;

                try
                {
                    do
                    {
                        res = await ws.ReceiveAsync(buf, ctx.RequestAborted);
                        if (res.MessageType == WebSocketMessageType.Close)
                        {
                            await StopAsync();
                            return;
                        }
                        ms.Write(buf, 0, res.Count);
                    } while (!res.EndOfMessage);
                }
                catch (WebSocketException wsex)
                {
                    Console.WriteLine($"[WS][loop] client closed: {wsex.Message}");
                    break; // 루프 탈출 후 finally에서 StopAsync()
                }
                catch (OperationCanceledException)
                {
                    Console.WriteLine("[WS][loop] cancelled");
                    break;
                }

                if (res.MessageType == WebSocketMessageType.Text)
                {
                    var text = Encoding.UTF8.GetString(ms.ToArray());
                    using var doc = JsonDocument.Parse(text);
                    if (!doc.RootElement.TryGetProperty("type", out var t)) continue;
                    switch (t.GetString())
                    {
                        // 샘플레이트 동기화
                        case WsMessageTypes.Config:
                            if (doc.RootElement.TryGetProperty("sampleRate", out var sr)
                            && sr.TryGetInt32(out var v) && v > 0)
                            {
                                clientRate = v;
                                // 연결 성공 보내기
                                await SendAsync(ws, new ConfigAckDto(v));
                            }
                            break;
                        // ptt 상태 전송
                        case WsMessageTypes.Ptt:
                            var on = doc.RootElement.TryGetProperty("on", out var onEl) && onEl.GetBoolean();
                            if (on)
                            {
                                armed = true;
                            }
                            else
                            {
                                armed = false;
                                await StopAsync();
                            }
                            break;
                    }
                    continue;
                }

                if (res.MessageType == WebSocketMessageType.Binary)
                {
                    var pcm = ms.ToArray();
                    if (!sttOpen && armed)
                    {
                        await StartAsync();
                    }
                    if (sttOpen && pcm.Length > 0)
                    {
                        var toSend = (clientRate == TARGET_RATE) ? pcm : ResamplePcm16Mono(pcm, clientRate, TARGET_RATE);
                        await call!.WriteAsync(new StreamingRecognizeRequest
                        {
                            AudioContent = ByteString.CopyFrom(toSend)
                        });
                        lastWrite = DateTime.UtcNow;
                        //audioBytesSent += toSend.Length;
                        //audioFramesSent++;
                        //if (audioFramesSent % 50 == 0) // 50프레임마다 간단 로그
                        //{
                        //    var secs = (audioBytesSent / 2.0) / TARGET_RATE; // 16-bit mono → 2 bytes/sample
                        //    Console.WriteLine($"[STT][send] frames={audioFramesSent}, bytes={audioBytesSent}, ~{secs:F2}s");
                        //}
                    }
                }
            }
            await StopAsync();
        }

        private static readonly JsonSerializerOptions JsonOpts = new()
        {
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        private static Task SendAsync(WebSocket ws, object dto, CancellationToken ct = default)
        {
            if (ws.State is not (WebSocketState.Open or WebSocketState.CloseReceived))
            {
                return Task.CompletedTask;
            }
            var json = JsonSerializer.Serialize(dto, JsonOpts);

            if (string.IsNullOrWhiteSpace(json) || json.Trim() == "{}")
                return Task.CompletedTask;

            var bytes = Encoding.UTF8.GetBytes(json);
            try
            {
                return ws.SendAsync(bytes, WebSocketMessageType.Text, true, ct);
            }
            catch (WebSocketException)
            {
                // 로그만 남기고 무시
                Console.WriteLine("[WS][send] socket closed while sending");
                return Task.CompletedTask;
            }
            catch (ObjectDisposedException)
            {
                return Task.CompletedTask;
            }
        }

        private static byte[] ResamplePcm16Mono(byte[] srcPcm16Le, int srcRate, int dstRate)
        {
            if (srcRate <= 0 || dstRate <= 0) return Array.Empty<byte>();
            if (srcRate == dstRate) return srcPcm16Le;

            int srcSamples = srcPcm16Le.Length / 2; // 16-bit
            if (srcSamples == 0) return Array.Empty<byte>();

            // short[]로 변환
            var src = new short[srcSamples];
            Buffer.BlockCopy(srcPcm16Le, 0, src, 0, srcPcm16Le.Length);

            // 출력 샘플 수
            int dstSamples = (int)Math.Round((double)srcSamples * dstRate / srcRate);
            if (dstSamples <= 0) return Array.Empty<byte>();

            var dst = new short[dstSamples];

            // 선형 보간
            double ratio = (double)(srcSamples - 1) / Math.Max(1, dstSamples - 1);
            for (int i = 0; i < dstSamples; i++)
            {
                double srcPos = i * ratio;
                int i0 = (int)srcPos;
                int i1 = Math.Min(i0 + 1, srcSamples - 1);
                double t = srcPos - i0;

                int s0 = src[i0];
                int s1 = src[i1];
                int val = (int)Math.Round((1.0 - t) * s0 + t * s1);
                dst[i] = (short)Math.Clamp(val, short.MinValue, short.MaxValue);
            }

            var outBytes = new byte[dstSamples * 2];
            Buffer.BlockCopy(dst, 0, outBytes, 0, outBytes.Length);
            return outBytes;
        }
    }
}