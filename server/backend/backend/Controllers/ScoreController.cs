using backend.Models.DTO.Score;
using backend.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers
{

    [ApiController]
    [Route("api/[controller]")]
    public class ScoreController : ControllerBase
    {
        private readonly IScoreService _scoreService;

        public ScoreController(IScoreService scoreService)
        {
            _scoreService = scoreService;
        }

        public class VoiceIn
        {
            public string? text { get; set; }
        }

        [HttpPost("score")]
        public IActionResult Score([FromBody] VoiceIn input)
        {
            if (input?.text == null) return BadRequest(new { error = "text_required" });

            var tokens = _scoreService.Tokenize(input.text);
            var res = _scoreService.ComputeScore(tokens);

            // 파이썬과 동일한 래핑: {"score": res}
            return Ok(new { score = res });
        }

        // 후보 사전
        [HttpGet("pending")]
        public ActionResult<PagedResult<CandidateToken>> GetPending(
        [FromQuery] bool? updatedOnly, [FromQuery] string? query,
        [FromQuery] int skip = 0, [FromQuery] int take = 100)
        {
            var res = _scoreService.GetPendingCandidates(updatedOnly, query, skip, take);
            return Ok(res);
        }

        [HttpPatch("pending")]
        public ActionResult UpdatePending([FromBody] LexiconUpdateRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.lemma) || string.IsNullOrWhiteSpace(req.pos))
                return BadRequest("lemma/pos required");

            var ok = _scoreService.UpdateCandidate(req.lemma, req.pos, req.base_score, req.style_tags, req.style_weights);
            return ok ? Ok() : NotFound();
        }

        [HttpPost("pending/promote")]
        public ActionResult<int> PromotePending()
        {
            var n = _scoreService.PromoteAllCandidate();
            return Ok(n);
        }

        // 본 사전
        [HttpGet("lexicon")]
        public ActionResult<PagedResult<LexEntry>> GetLexicon([FromQuery] string? query, [FromQuery] int skip = 0, [FromQuery] int take = 100)
        => _scoreService.GetLexiconEntries(query, skip, take);

        [HttpPatch("lexicon")]
        public IActionResult PatchLexicon([FromBody] LexiconUpdateRequest req)
        => _scoreService.UpdateLexiconEntry(req) ? Ok() : NotFound();

        // 보호 구문
        [HttpGet("protected")]
        public ActionResult<PagedResult<LexEntry>> Get([FromQuery] string? query, [FromQuery] int skip = 0, [FromQuery] int take = 100)
        => _scoreService.GetProtectedTerms(query, skip, take);

        [HttpPost("protected")]
        public IActionResult Upsert([FromBody] LexiconUpdateRequest dto)
        => _scoreService.UpsertProtectedTerm(dto) ? Ok() : BadRequest();

        [HttpDelete("protected")]
        public IActionResult Delete([FromQuery] string term)
        => _scoreService.DeleteProtectedTerm(term) ? Ok() : NotFound();

        [HttpPost("compact")]
        public ActionResult<object> CompactAll()
        {
            var res = _scoreService.CompactAll();
            return Ok(res);
        }
    }
}