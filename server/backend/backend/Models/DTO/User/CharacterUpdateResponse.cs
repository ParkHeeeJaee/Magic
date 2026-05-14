namespace backend.Models.DTO.User
{
    public class CharacterUpdateResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public CharacterUpdateData? Data { get; set; }
    }

    public class CharacterUpdateData
    {
        public int Character { get; set; }
    }
}
