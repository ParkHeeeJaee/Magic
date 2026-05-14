namespace backend.Models.DTO.User
{
    public class UserUpdateResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public UserData? Data { get; set; }
    }
}
