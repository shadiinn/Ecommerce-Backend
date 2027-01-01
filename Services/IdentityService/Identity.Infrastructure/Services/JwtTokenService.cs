using Identity.Application.Interfaces;
using Identity.Application.Models;
using Identity.Infrastructure.Authentication;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Identity.Infrastructure.Services;

public sealed class JwtTokenService : ITokenService
{
    private readonly JwtOptions _jwtOptions;
    private readonly RsaSigningKeys _keys;

    public JwtTokenService(
        IOptions<JwtOptions> options,
        RsaSigningKeys keys)
    {
        _jwtOptions = options.Value;
        _keys = keys;
    }

    public AccessTokenResult GenerateAccessToken(
        Guid userId,
        string email,
        IReadOnlyCollection<string> roles)
    {
        var now = DateTime.UtcNow;

        var expiresAt = now.AddMinutes(
            _jwtOptions.AccessTokenExpirationMinutes);

        var claims = new List<Claim>
        {
            new(
                JwtRegisteredClaimNames.Sub,
                userId.ToString()),

            new(
                JwtRegisteredClaimNames.Email,
                email),

            new(
                JwtRegisteredClaimNames.Jti,
                Guid.NewGuid().ToString()),

            new(
                JwtRegisteredClaimNames.Iat,
                new DateTimeOffset(now)
                    .ToUnixTimeSeconds()
                    .ToString(),
                ClaimValueTypes.Integer64)
        };

        claims.AddRange(
            roles.Select(role => new Claim("role", role)));

        var signingCredentials = new SigningCredentials(
            _keys.SigningKey,
            SecurityAlgorithms.RsaSha256);

        var jwt = new JwtSecurityToken(
            issuer: _jwtOptions.Issuer,
            audience: _jwtOptions.Audience,
            claims: claims,
            notBefore: now,
            expires: expiresAt,
            signingCredentials: signingCredentials);

        var token = new JwtSecurityTokenHandler()
            .WriteToken(jwt);

        return new AccessTokenResult(
            token,
            expiresAt);
    }
}
