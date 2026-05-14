using System.ComponentModel.DataAnnotations;

namespace backend.Models.DTO.User
{
    public class UserRegisterRequest
    {
        [Required(ErrorMessage = "이메일은 필수입니다.")]
        [EmailAddress(ErrorMessage = "올바른 이메일 형식이 아닙니다.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "닉네임은 필수입니다.")]
        [MinLength(2, ErrorMessage = "닉네임은 최소 2자 이상이어야 합니다.")]
        [MaxLength(20, ErrorMessage = "닉네임은 최대 20자까지 가능합니다.")]
        public string Nickname { get; set; } = string.Empty;

        [Required(ErrorMessage = "비밀번호는 필수입니다.")]
        [MinLength(6, ErrorMessage = "비밀번호는 최소 6자 이상이어야 합니다.")]
        public string Password { get; set; } = string.Empty;
    }
}
