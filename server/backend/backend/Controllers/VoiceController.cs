using Microsoft.AspNetCore.Mvc;
using backend.Services.Interfaces;

namespace backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class VoiceController : ControllerBase
    {
        private readonly IVoiceService _voiceService;

        public VoiceController(IVoiceService voiceService)
        {
            _voiceService = voiceService;
        }

        [HttpGet("/ws")]
        public async Task GetScore()
        {
            if (!HttpContext.WebSockets.IsWebSocketRequest)
            {
                Response.StatusCode = 400;
                return;
            }
            using var ws = await HttpContext.WebSockets.AcceptWebSocketAsync();
            await _voiceService.HandleAsync(HttpContext, ws);
        }
    }
}