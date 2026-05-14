using System.ComponentModel.DataAnnotations;

namespace backend.Models.DTO.Auth
{
    public class TokenRefreshRequest
    {
        [Required(ErrorMessage = "리프레시 토큰은 필수입니다.")]
        public string RefreshToken { get; set; } = string.Empty;
    }
}
