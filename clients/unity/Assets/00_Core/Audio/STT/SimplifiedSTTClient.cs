using System;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace Starter.ThirdPersonCharacter
{
    /// <summary>
    /// Simplified STT client that opens a WebSocket once and streams microphone audio.
    /// </summary>
    public class SimplifiedSTTClient : MonoBehaviour
    {
        private const int RECEIVE_BUFFER_SIZE = 8192;
        private const int AUDIO_CLIP_LENGTH_SEC = 10;
        private const int PCM_BYTES_PER_SAMPLE = 2;

        [Header("STT Server Settings")]
        [SerializeField] private string serverUrl = "wss://j13e204.p.ssafy.io/ws";
        [SerializeField] private bool enableSTT = true;
        [SerializeField] private bool enableLogging = true;

        [Header("Microphone Settings")]
        [SerializeField] private string micDevice = "";
        [SerializeField] private bool autoPickFirstDevice = true;
        [SerializeField] private int preferredSampleRate = 16000;
        [SerializeField] private int chunkMs = 20;

        public event Action<STTSimpleResponse> OnSTTResponseReceived;
        public event Action<bool> OnConnectionStateChanged;

        private ClientWebSocket _webSocket;
        private CancellationTokenSource _cts;
        private bool _isConnected;
        private bool _isRecording;
        private bool _configSent;
        private bool _isConnecting;

        private AudioClip _micClip;
        private int _actualSampleRate;
        private int _lastReadPosition;
        private float[] _tempBuffer;

        private string SelectedMicDevice => string.IsNullOrEmpty(micDevice) ? null : micDevice;

        private void Start()
        {
            if (!enableSTT)
            {
                return;
            }

            Log("SimplifiedSTTClient start");

            if (UnityMainThreadDispatcher.Instance == null)
            {
                LogWarning("UnityMainThreadDispatcher is missing");
            }

            _ = ConnectToServer();
        }

        private void OnDestroy()
        {
            StopPTT();
            DisconnectFromServer();
        }

        public async void StartPTT()
        {
            if (!enableSTT || _isRecording)
            {
                return;
            }

            if (!IsConnected)
            {
                await ConnectToServer();

                if (!IsConnected)
                {
                    LogError("WebSocket connection failed - cancel PTT");
                    return;
                }
            }

            Log("PTT start");
            StartMicrophone();
        }

        public void StopPTT()
        {
            if (!enableSTT || !_isRecording)
            {
                return;
            }

            Log("PTT stop");
            StopMicrophone();
        }

        public bool IsConnected => _isConnected && _webSocket?.State == WebSocketState.Open;
        public bool IsRecording => _isRecording;

        public void SendJsonMessage(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return;
            }

            _ = SendTextMessage(json);
        }

        private async Task ConnectToServer()
        {
            if (!enableSTT)
            {
                return;
            }

            if (_isConnecting)
            {
                return;
            }

            if (_webSocket?.State == WebSocketState.Open)
            {
                _isConnected = true;
                return;
            }

            _isConnecting = true;

            try
            {
                DisconnectSocketOnly();

                _cts = new CancellationTokenSource();
                _webSocket = new ClientWebSocket();

                Log($"Attempting to connect: {serverUrl}");
                await _webSocket.ConnectAsync(new Uri(serverUrl), _cts.Token);

                _isConnected = true;
                _configSent = false;

                Log("WebSocket connected");
                OnConnectionStateChanged?.Invoke(true);

                _ = ReceiveLoop();
            }
            catch (Exception ex)
            {
                LogError($"WebSocket connect failed: {ex.Message}");

                _isConnected = false;
                OnConnectionStateChanged?.Invoke(false);

                DisconnectSocketOnly();
            }
            finally
            {
                _isConnecting = false;
            }
        }

        private void DisconnectFromServer()
        {
            if (_isRecording)
            {
                StopMicrophone();
            }

            DisconnectSocketOnly();
        }

        private void DisconnectSocketOnly()
        {
            var wasConnected = _isConnected;

            try
            {
                _isConnected = false;
                _configSent = false;

                if (_cts != null)
                {
                    if (!_cts.IsCancellationRequested)
                    {
                        _cts.Cancel();
                    }

                    _cts.Dispose();
                    _cts = null;
                }

                if (_webSocket != null)
                {
                    if (_webSocket.State == WebSocketState.Open || _webSocket.State == WebSocketState.CloseReceived)
                    {
                        try
                        {
                            _webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Client disconnecting", CancellationToken.None)
                                .GetAwaiter()
                                .GetResult();
                        }
                        catch (Exception closeEx)
                        {
                            LogWarning($"WebSocket close error: {closeEx.Message}");
                        }
                    }

                    _webSocket.Dispose();
                    _webSocket = null;
                }
            }
            catch (Exception ex)
            {
                LogError($"Disconnect failed: {ex.Message}");
            }
            finally
            {
                if (wasConnected)
                {
                    OnConnectionStateChanged?.Invoke(false);
                    Log("Disconnected from server");
                }
            }
        }

        private async Task ReceiveLoop()
        {
            var buffer = new byte[RECEIVE_BUFFER_SIZE];

            try
            {
                while (_webSocket?.State == WebSocketState.Open && _cts != null && !_cts.IsCancellationRequested)
                {
                    WebSocketReceiveResult result;
                    using var stream = new MemoryStream();

                    do
                    {
                        result = await _webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), _cts.Token);

                        if (result.MessageType == WebSocketMessageType.Close)
                        {
                            Log("Server requested close");
                            return;
                        }

                        stream.Write(buffer, 0, result.Count);
                    }
                    while (!result.EndOfMessage);

                    if (result.MessageType == WebSocketMessageType.Text)
                    {
                        var json = Encoding.UTF8.GetString(stream.ToArray());
                        Log($"Received: {json}");

                        if (UnityMainThreadDispatcher.Instance != null)
                        {
                            UnityMainThreadDispatcher.Instance.Enqueue(() => ProcessSTTResponse(json));
                        }
                        else
                        {
                            ProcessSTTResponse(json);
                        }
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // expected when disconnecting
            }
            catch (Exception ex)
            {
                LogError($"Receive loop error: {ex.Message}");
            }
            finally
            {
                if (_isConnected)
                {
                    _isConnected = false;
                    OnConnectionStateChanged?.Invoke(false);
                    Log("Receive loop ended");
                }
            }
        }

        private void ProcessSTTResponse(string json)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(json))
                {
                    return;
                }

                if (json.Contains("\"type\":\"pong\"") || json.Contains("\"type\":\"ping\""))
                {
                    return;
                }

                var response = STTSimpleResponse.FromJson(json);
                if (response == null)
                {
                    LogWarning($"Failed to parse STT response: {json}");
                    return;
                }

                if (!response.IsValid())
                {
                    LogWarning($"Invalid STT response: {response}");
                    return;
                }

                OnSTTResponseReceived?.Invoke(response);
            }
            catch (Exception ex)
            {
                LogError($"Process STT response error: {ex.Message}");
            }
        }

        private void StartMicrophone()
        {
            try
            {
                if (string.IsNullOrEmpty(micDevice) && autoPickFirstDevice)
                {
                    var devices = Microphone.devices;
                    if (devices.Length > 0)
                    {
                        micDevice = devices[0];
                        Log($"Auto selected mic: {micDevice}");
                    }
                    else
                    {
                        LogError("No microphone devices available");
                        return;
                    }
                }

                _micClip = Microphone.Start(SelectedMicDevice, true, AUDIO_CLIP_LENGTH_SEC, preferredSampleRate);
                if (_micClip == null)
                {
                    LogError("Failed to start microphone");
                    return;
                }

                _actualSampleRate = _micClip.frequency;
                _lastReadPosition = 0;
                _tempBuffer = new float[Mathf.Max(1, _actualSampleRate * chunkMs / 1000)];
                _isRecording = true;

                Log($"Microphone started: {micDevice}, {_actualSampleRate}Hz");

                if (IsConnected)
                {
                    if (!_configSent)
                    {
                        _ = SendConfigToServer();
                        _configSent = true;
                    }

                    _ = SendPTTStatus(true);
                    _ = SendAudioLoop();
                }
                else
                {
                    LogWarning("Socket not connected - skip PTT start message");
                }
            }
            catch (Exception ex)
            {
                LogError($"StartMicrophone error: {ex.Message}");
            }
        }

        private void StopMicrophone()
        {
            try
            {
                if (!_isRecording)
                {
                    return;
                }

                if (Microphone.IsRecording(SelectedMicDevice))
                {
                    Microphone.End(SelectedMicDevice);
                }

                _isRecording = false;
                Log("Microphone stopped");

                if (IsConnected)
                {
                    _ = SendPTTStatus(false);
                }
                else
                {
                    LogWarning("Socket not connected - skip PTT stop message");
                }
            }
            catch (Exception ex)
            {
                LogError($"StopMicrophone error: {ex.Message}");
            }
        }

        private async Task SendConfigToServer()
        {
            var config = $"{{\"type\":\"config\",\"sampleRate\":{_actualSampleRate}}}";
            Log($"Send config: {config}");
            await SendTextMessage(config);
        }

        private async Task SendPTTStatus(bool isOn)
        {
            var message = $"{{\"type\":\"ptt\",\"on\":{(isOn ? "true" : "false")}}}";
            Log($"Send PTT status: {message}");
            await SendTextMessage(message);
        }

        private async Task SendTextMessage(string message)
        {
            try
            {
                if (_webSocket?.State == WebSocketState.Open)
                {
                    var bytes = Encoding.UTF8.GetBytes(message);
                    var token = _cts?.Token ?? CancellationToken.None;
                    await _webSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, token);
                    Log($"Sent text message ({bytes.Length} bytes)");
                }
                else
                {
                    LogWarning($"Cannot send text message - socket state: {_webSocket?.State}");
                }
            }
            catch (Exception ex)
            {
                LogError($"SendTextMessage error: {ex.Message}");
            }
        }

        private async Task SendAudioLoop()
        {
            try
            {
                while (_isRecording && _webSocket?.State == WebSocketState.Open)
                {
                    int currentPosition = Microphone.GetPosition(SelectedMicDevice);
                    if (currentPosition < 0 || currentPosition == _lastReadPosition)
                    {
                        await Task.Delay(chunkMs);
                        continue;
                    }

                    int samplesToRead = CalculateSamplesToRead(currentPosition);
                    if (samplesToRead > 0)
                    {
                        ReadAndSendAudioChunk(samplesToRead);
                    }

                    await Task.Delay(chunkMs);
                }
            }
            catch (Exception ex)
            {
                LogError($"SendAudioLoop error: {ex.Message}");
            }
        }

        private int CalculateSamplesToRead(int currentPosition)
        {
            int samplesToRead;
            if (currentPosition > _lastReadPosition)
            {
                samplesToRead = currentPosition - _lastReadPosition;
            }
            else
            {
                samplesToRead = (_micClip.samples - _lastReadPosition) + currentPosition;
            }

            return Mathf.Min(samplesToRead, _tempBuffer.Length);
        }

        private void ReadAndSendAudioChunk(int samplesToRead)
        {
            try
            {
                if (_micClip == null)
                {
                    return;
                }

                if (!_micClip.GetData(_tempBuffer, _lastReadPosition))
                {
                    LogWarning("Failed to read microphone data");
                    return;
                }

                var pcmData = new byte[samplesToRead * PCM_BYTES_PER_SAMPLE];
                for (int i = 0; i < samplesToRead; i++)
                {
                    short sample = (short)(Mathf.Clamp(_tempBuffer[i], -1f, 1f) * short.MaxValue);
                    pcmData[i * PCM_BYTES_PER_SAMPLE] = (byte)(sample & 0xFF);
                    pcmData[i * PCM_BYTES_PER_SAMPLE + 1] = (byte)((sample >> 8) & 0xFF);
                }

                _ = SendBinaryMessage(pcmData);
                Log($"Sent audio chunk ({pcmData.Length} bytes)");

                _lastReadPosition = (_lastReadPosition + samplesToRead) % _micClip.samples;
            }
            catch (Exception ex)
            {
                LogError($"ReadAndSendAudioChunk error: {ex.Message}");
            }
        }

        private async Task SendBinaryMessage(byte[] data)
        {
            try
            {
                if (_webSocket?.State == WebSocketState.Open)
                {
                    var token = _cts?.Token ?? CancellationToken.None;
                    await _webSocket.SendAsync(new ArraySegment<byte>(data), WebSocketMessageType.Binary, true, token);
                }
                else
                {
                    LogWarning($"Cannot send audio chunk - socket state: {_webSocket?.State}");
                }
            }
            catch (Exception ex)
            {
                LogError($"SendBinaryMessage error: {ex.Message}");
            }
        }

        private void Log(string message)
        {
            if (enableLogging)
            {
                STTLogger.Info(STTLogger.LogCategory.Network, $"[SimplifiedSTT] {message}");
            }
        }

        private void LogWarning(string message)
        {
            if (enableLogging)
            {
                STTLogger.Warning(STTLogger.LogCategory.Network, $"[SimplifiedSTT] {message}");
            }
        }

        private void LogError(string message)
        {
            STTLogger.Error(STTLogger.LogCategory.Network, $"[SimplifiedSTT] {message}");
        }
    }
}
