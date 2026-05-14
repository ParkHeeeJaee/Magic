using System.ComponentModel.DataAnnotations;

namespace backend.Models.DTO.User
{
    public class UserUpdateRequest
    {
        [EmailAddress(ErrorMessage = "올바른 이메일 형식이 아닙니다.")]
        public string? Email { get; set; }

        [MinLength(2, ErrorMessage = "닉네임은 최소 2자 이상이어야 합니다.")]
        [MaxLength(20, ErrorMessage = "닉네임은 최대 20자까지 가능합니다.")]
        public string? Nickname { get; set; }

        [Required(ErrorMessage = "현재 비밀번호는 필수입니다.")]
        public string CurrentPassword { get; set; } = string.Empty;

        [MinLength(6, ErrorMessage = "새 비밀번호는 최소 6자 이상이어야 합니다.")]
        public string? Password { get; set; }
    }
}
