using Sakany.Models;

namespace Sakany.Services
{
    public enum UserCreateResult
    {
        Created,
        EmailExists
    }

    public enum UserUpdateResult
    {
        Updated,
        NotFound,
        PasswordTooShort
    }

    public enum UserDeleteResult
    {
        Deleted,
        NotFound,
        HasRelatedData
    }

    public interface IUserService
    {
        Task<List<User>> GetAllAsync();
        Task<User?> GetByIdAsync(string id);
        Task<UserCreateResult> CreateAsync(User user, bool currentUserIsAdmin);
        Task<UserUpdateResult> UpdateAsync(string id, User user, string? newPassword, bool currentUserIsAdmin);
        Task<UserDeleteResult> DeleteAsync(string id);
        bool Exists(string id);
    }
}
