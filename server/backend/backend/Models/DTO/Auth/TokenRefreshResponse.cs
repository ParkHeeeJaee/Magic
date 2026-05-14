namespace backend.Models.DTO.Auth
{
    public class TokenRefreshResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public TokenData? Data { get; set; }
    }

    public class TokenData
    {
        public string AccessToken { get; set; } = string.Empty;
        public string TokenType { get; set; } = string.Empty;
        public int ExpiresIn { get; set; }
    }
}
