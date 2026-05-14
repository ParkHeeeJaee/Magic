namespace backend.Models.DTO.Voice
{
    public class WsMessageTypes
    {
        public const string Config = "config";
        public const string ConfigAck = "config_ack";

        public const string Ptt = "ptt";
        public const string PttAck = "ptt_ack";

        public const string Partial = "partial";
        public const string Final = "final";

        public const string Error = "error";
        public const string SttError = "stt_error";

        public const string Ping = "ping";
        public const string Pong = "pong";
    }
}
