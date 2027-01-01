using Identity.Application.Interfaces;
using Identity.Infrastructure.Authentication;
using Identity.Infrastructure.Identity;
using Identity.Infrastructure.Persistence;
using Identity.Infrastructure.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Text;

namespace Identity.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString =
            configuration.GetConnectionString(
                "IdentityDatabase")
            ?? throw new InvalidOperationException(
                "Identity database connection string not found.");

        services.AddDbContext<IdentityDbContext>(options =>
        {
            options.UseSqlServer(connectionString);
        });

        // Data Protection
        services.AddDataProtection();

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.Issuer),
                "JWT issuer is required.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.Audience),
                "JWT audience is required.")
            .Validate(
                options => options.AccessTokenExpirationMinutes
                    is >= 1 and <= 60,
                "JWT expiration must be between 1 and 60 minutes.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(
                    options.PrivateKeyPath),
                "JWT private key path is required.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(
                    options.PublicKeyPath),
                "JWT public key path is required.")
            .ValidateOnStart();

        services.AddSingleton<RsaSigningKeys>();

        services.AddSingleton<ITokenService, JwtTokenService>();

        services.AddScoped<IAuthService, AuthService>();
        services.AddIdentityCore<ApplicationUser>(options =>
        {
            // Password configuration
            options.Password.RequiredLength = 8;

            options.Password.RequireDigit = true;

            options.Password.RequireLowercase = true;

            options.Password.RequireUppercase = true;

            options.Password.RequireNonAlphanumeric = true;

            // User configuration
            options.User.RequireUniqueEmail = true;

            // Lockout configuration
            options.Lockout.AllowedForNewUsers = true;

            options.Lockout.MaxFailedAccessAttempts = 5;

            options.Lockout.DefaultLockoutTimeSpan =
                TimeSpan.FromMinutes(15);

            // Email verification will be implemented later
            options.SignIn.RequireConfirmedEmail = false;
        })
        .AddRoles<IdentityRole<Guid>>()
        .AddEntityFrameworkStores<IdentityDbContext>()
        .AddSignInManager()
        .AddDefaultTokenProviders();

        return services;
    }
}
