using System.ComponentModel.DataAnnotations;

namespace backend.Models.DTO.User
{
    public class CharacterUpdateRequest
    {
        [Required(ErrorMessage = "캐릭터 ID는 필수입니다.")]
        [Range(1, int.MaxValue, ErrorMessage = "캐릭터 ID는 1 이상의 정수여야 합니다.")]
        public int Character { get; set; }
    }
}
