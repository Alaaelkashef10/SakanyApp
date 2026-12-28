using Sakany.Models;

namespace Sakany.Services
{
    public enum RegisterResult
    {
        Registered,
        EmailExists
    }

    public enum EditProfileResult
    {
        Updated,
        NotFound,
        PasswordTooShort
    }

    public interface IAccountService
    {
        Task<User?> LoginAsync(string email, string password);
        Task<(RegisterResult Result, User? User)> RegisterAsync(
            string name, string email, string password, string? phone, UserRole role);
        Task<User?> GetProfileAsync(string userId);
        Task<User?> GetByIdAsync(string userId);
        Task<(EditProfileResult Result, User? User)> EditProfileAsync(
            string userId, string name, string? phone, string? newPassword);
    }
}
