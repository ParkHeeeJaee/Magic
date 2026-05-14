using System.Text.Json.Serialization;

namespace backend.Models.DTO.Photon
{
    public class PhotonAuthResponse
    {
        [JsonPropertyName("ResultCode")]
        public int ResultCode { get; set; }
        
        [JsonPropertyName("UserId")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? UserId { get; set; }
        
        [JsonPropertyName("Message")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Message { get; set; }

        public static PhotonAuthResponse Success(string userId)
        {
            return new PhotonAuthResponse
            {
                ResultCode = 1,
                UserId = userId
            };
        }

        public static PhotonAuthResponse AuthenticationFailed()
        {
            return new PhotonAuthResponse
            {
                ResultCode = 2,
                Message = "Authentication failed. Wrong credentials."
            };
        }

        public static PhotonAuthResponse InvalidParameters()
        {
            return new PhotonAuthResponse
            {
                ResultCode = 3,
                Message = "Invalid parameters."
            };
        }
    }
}
