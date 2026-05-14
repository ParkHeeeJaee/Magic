using backend.Models.DTO.Score;
using Microsoft.AspNetCore.Mvc;

namespace backend.Services.Interfaces
{
    public interface IScoreService
    {
        List<Token> Tokenize(string text);

        ScoreResult ComputeScore(List<Token> tokens);

        PagedResult<CandidateToken> GetPendingCandidates(
            bool? updatedOnly,
            string? query,
            int skip,
            int take = 100);

        bool UpdateCandidate(
            string lemma, string pos,
            int? baseScore = null,
            IEnumerable<string>? styleTags = null,
            Dictionary<string, double>? styleWeights = null);

        int PromoteAllCandidate();

        PagedResult<LexEntry> GetLexiconEntries(string? query = null, int skip = 0, int take = 100);

        bool UpdateLexiconEntry(LexiconUpdateRequest req);

        PagedResult<LexEntry> GetProtectedTerms(string? query = null, int skip = 0, int take = 100);

        bool UpsertProtectedTerm(LexiconUpdateRequest dto);

        bool DeleteProtectedTerm(string term);

        (int protectedKept, int lexiconKept) CompactAll();
    }
}