using System.Text.Json;

namespace backend.Models.DTO.Voice
{
    public abstract class WsMessage
    {
        public string type;
        public WsMessage(string t)
        {
            type = t;
        }
    }

    public sealed class ConfigAckDto : WsMessage
    {
        public int sampleRate;
        public ConfigAckDto(int sampleRate) : base(WsMessageTypes.ConfigAck)
        {
            this.sampleRate = sampleRate;
        }
    }

    public sealed class PttAckDto : WsMessage
    {
        public bool on;
        public PttAckDto(bool on) : base(WsMessageTypes.PttAck)
        {
            this.on = on;
        }
    }

    public sealed class PartialDto : WsMessage
    {
        public string transcript { get; }
        public PartialDto(string transcript) : base(WsMessageTypes.Partial)
        {
            this.transcript = transcript ?? "";
        }
    }

    public sealed class FinalDto : WsMessage
    {
        public string transcript { get; }
        public double? score { get; }     // 점수 서버에서 못 받으면 null
        public string action { get; }
        public bool valid { get; }
        public string? attr { get; }
        public string? error { get; }      // "http_500" / "parse_error:..." / "score_exception:..."

        public FinalDto(string transcript, double? score, string action, bool valid, string? attr, string? error = null)
            : base(WsMessageTypes.Final)
        {
            this.transcript = transcript ?? "";
            this.score = score;
            this.action = action;
            this.valid = valid;
            this.attr = attr;
            this.error = error;
        }
    }

    public sealed class SttErrorDto : WsMessage
    {
        public int code { get; }
        public string message { get; }
        public SttErrorDto(int code, string message) : base(WsMessageTypes.SttError)
        {
            this.code = code;
            this.message = message ?? "";
        }
    }

    public sealed class ErrorDto : WsMessage
    {
        public string message;
        public ErrorDto(string message) : base(WsMessageTypes.Error)
        {
            this.message = message ?? "";
        }
    }
}
