using backend.Models.DTO.Voice;
using System.Net.WebSockets;

namespace backend.Services.Interfaces
{
    public interface IVoiceService
    {
        public async Task HandleAsync(HttpContext ctx, WebSocket ws) { }
    }
}
