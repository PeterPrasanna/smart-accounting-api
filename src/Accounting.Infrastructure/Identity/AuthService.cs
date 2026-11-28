
using Accounting.Application.DTOs.Auth;
using Accounting.Application.Exceptions;
using Accounting.Application.Interfaces;
using Accounting.Application.Security;
using Accounting.Domain.Exceptions;
using Microsoft.AspNetCore.Identity;

namespace Accounting.Infrastructure.Identity;

public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly JwtTokenService _tokenService;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        JwtTokenService tokenService)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _tokenService = tokenService;
    }

    public async Task<AuthResponse?> LoginAsync(
        LoginRequest request)
    {
        var user = await _userManager.FindByEmailAsync(
            request.Email.Trim());

        if (user is null)
        {
            return null;
        }

        var result =
            await _signInManager.CheckPasswordSignInAsync(
                user,
                request.Password,
                lockoutOnFailure: true);

        if (!result.Succeeded)
        {
            return null;
        }

        var roles = await _userManager.GetRolesAsync(user);

        var (token, expiresAt) =
            _tokenService.GenerateToken(user, roles);

        return new AuthResponse(
            token,
            "Bearer",
            expiresAt,
            MapToDto(user, roles));
    }

    public async Task<UserDto> RegisterAsync(
        RegisterRequest request)
    {
        if (!Roles.All.Contains(request.Role))
        {
            throw new DomainException("Invalid user role.");
        }

        var email = request.Email.Trim();

        var existingUser =
            await _userManager.FindByEmailAsync(email);

        if (existingUser is not null)
        {
            throw new ConflictException(
                "A user with this email already exists.");
        }

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            LockoutEnabled = true
        };

        var result = await _userManager.CreateAsync(
            user, request.Password);

        if (!result.Succeeded)
        {
            if (result.Errors.Any(x =>
                x.Code is "DuplicateEmail" or "DuplicateUserName"))
            {
                throw new ConflictException(
                    "A user with this email already exists.");
            }

            throw new DomainException(
                string.Join("; ",
                    result.Errors.Select(x => x.Description)));
        }

        var roleResult = await _userManager.AddToRoleAsync(
            user, request.Role);

        if (!roleResult.Succeeded)
        {
            var cleanupResult =
                await _userManager.DeleteAsync(user);

            if (!cleanupResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "User registration cleanup failed.");
            }

            throw new InvalidOperationException(
                "Unable to assign the requested role.");
        }

        return MapToDto(user, new[] { request.Role });
    }

    public async Task<UserDto> GetByIdAsync(Guid id)
    {
        var user = await _userManager.FindByIdAsync(
            id.ToString());

        if (user is null)
        {
            throw new NotFoundException("User", id);
        }

        var roles = await _userManager.GetRolesAsync(user);

        return MapToDto(user, roles);
    }

    private static UserDto MapToDto(
        ApplicationUser user,
        IEnumerable<string> roles)
    {
        return new UserDto(
            user.Id,
            user.Email!,
            user.FirstName,
            user.LastName,
            roles.ToList());
    }
}
