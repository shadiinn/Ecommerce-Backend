using Identity.Application.DTOs.Auth;
using Identity.Application.Exceptions;
using Identity.Application.Interfaces;
using Identity.Domain.Constants;
using Identity.Infrastructure.Identity;
using Identity.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace Identity.Infrastructure.Services;

public sealed class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ITokenService _tokenService;
    private readonly IdentityDbContext _dbContext;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ITokenService tokenService,
        IdentityDbContext dbContext)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _tokenService = tokenService;
        _dbContext = dbContext;
    }

    public async Task<RegisterResponse> RegisterAsync(
        RegisterRequest request)
    {
        var email = request.Email.Trim();

        var existingUser =
            await _userManager.FindByEmailAsync(email);

        if (existingUser is not null)
        {
            throw new AuthException(
                AuthError.Conflict,
                "An account with this email already exists.");
        }

        var firstName = request.FirstName.Trim();
        var lastName = request.LastName.Trim();

        if (string.IsNullOrWhiteSpace(firstName) ||
            string.IsNullOrWhiteSpace(lastName))
        {
            throw new AuthException(
                AuthError.Validation,
                "First name and last name are required.");
        }

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync();

        try
        {
            var user = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                FirstName = firstName,
                LastName = lastName,
                Email = email,
                UserName = email,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var createResult =
                await _userManager.CreateAsync(
                    user,
                    request.Password);

            if (!createResult.Succeeded)
            {
                var duplicate = createResult.Errors.Any(
                    error => error.Code is
                        "DuplicateEmail" or "DuplicateUserName");

                if (duplicate)
                {
                    throw new AuthException(
                        AuthError.Conflict,
                        "An account with this email already exists.");
                }

                var errors = string.Join(
                    " ",
                    createResult.Errors.Select(
                        error => error.Description));

                throw new AuthException(
                    AuthError.Validation,
                    errors);
            }

            var roleResult =
                await _userManager.AddToRoleAsync(
                    user,
                    Roles.Customer);

            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Failed to assign the customer role.");
            }

            await transaction.CommitAsync();

            return new RegisterResponse(
                user.Id,
                "Registration completed successfully.");
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is SqlException sql &&
                  sql.Number is 2601 or 2627)
        {
            throw new AuthException(
                AuthError.Conflict,
                "An account with this email already exists.");
        }
    }

    public async Task<AuthResponse> LoginAsync(
        LoginRequest request)
    {
        var user = await _userManager.FindByEmailAsync(
            request.Email.Trim());

        if (user is null || !user.IsActive)
        {
            throw InvalidCredentials();
        }

        var signInResult =
            await _signInManager.CheckPasswordSignInAsync(
                user,
                request.Password,
                lockoutOnFailure: true);

        if (!signInResult.Succeeded)
        {
            throw InvalidCredentials();
        }

        var roles = await _userManager.GetRolesAsync(user);

        if (roles.Count == 0)
        {
            throw new AuthException(
                AuthError.AccountUnavailable,
                "Unable to sign in.");
        }

        var roleList = roles.ToArray();

        var accessToken =
            _tokenService.GenerateAccessToken(
                user.Id,
                user.Email!,
                roleList);

        var userResponse = new UserResponse(
            user.Id,
            user.FirstName,
            user.LastName,
            user.Email!,
            roleList);

        return new AuthResponse(
            accessToken.Token,
            "Bearer",
            accessToken.ExpiresAt,
            userResponse);
    }

    private static AuthException InvalidCredentials()
    {
        return new AuthException(
            AuthError.InvalidCredentials,
            "Invalid email or password.");
    }
}
