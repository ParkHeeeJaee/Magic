using System.ComponentModel.DataAnnotations;

namespace backend.Models.DTO.Photon
{
    public class PhotonAuthRequest
    {
        [Required(ErrorMessage = "Token is required")]
        public string Token { get; set; } = string.Empty;

        [Required(ErrorMessage = "UserId is required")]
        public string UserId { get; set; } = string.Empty;
    }
}
