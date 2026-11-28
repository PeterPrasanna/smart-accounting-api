
namespace Accounting.Application.DTOs.Auth;

public record AuthResponse(
    string AccessToken,
    string TokenType,
    DateTime ExpiresAt,
    UserDto User);
