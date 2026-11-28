
using Accounting.Application.DTOs.Auth;

namespace Accounting.Application.Interfaces;

public interface IAuthService
{
    Task<AuthResponse?> LoginAsync(LoginRequest request);

    Task<UserDto> RegisterAsync(RegisterRequest request);

    Task<UserDto> GetByIdAsync(Guid id);
}
