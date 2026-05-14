namespace backend.Models.DTO.User
{
    public class UserRegisterResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public UserData? Data { get; set; }
    }
}
