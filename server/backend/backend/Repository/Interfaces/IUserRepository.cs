using backend.Infrastructure.Persistence;
using backend.Models.DTO.User;

namespace backend.Repository.Interfaces
{
    public interface IUserRepository
    {
        Task<User?> GetByIdAsync(long id);
        Task<User?> GetByEmailAsync(string email);
        Task<User?> GetByNicknameAsync(string nickname);
        Task<User?> GetByUuidAsync(string uuid);
        Task<List<User>> GetAllAsync();
        Task<User> CreateAsync(User user);
        Task<bool> ExistsByEmailAsync(string email);
        Task<bool> ExistsByNicknameAsync(string nickname);
        Task<bool> DeleteByIdAsync(long id);
        Task<User?> UpdateAsync(long id, User user);
        Task<User?> UpdateAsync(User user);
        Task SaveChangesAsync();
        
        // 랭킹 정보를 포함한 사용자 조회
        Task<UserData?> GetUserWithRankingsAsync(long id);
    }
}