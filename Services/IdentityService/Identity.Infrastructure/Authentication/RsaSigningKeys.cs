using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace Identity.Infrastructure.Authentication;

public sealed class RsaSigningKeys : IDisposable
{
    private readonly RSA _privateRsa;
    private readonly RSA _publicRsa;

    public RsaSecurityKey SigningKey { get; }

    public RsaSecurityKey ValidationKey { get; }

    public RsaSigningKeys(IOptions<JwtOptions> options)
    {
        var jwtOptions = options.Value;

        _privateRsa = RSA.Create();

        _privateRsa.ImportFromPem(
            File.ReadAllText(jwtOptions.PrivateKeyPath));

        _publicRsa = RSA.Create();

        _publicRsa.ImportFromPem(
            File.ReadAllText(jwtOptions.PublicKeyPath));

        var privatePublicKey =
            _privateRsa.ExportSubjectPublicKeyInfo();

        var publicKey =
            _publicRsa.ExportSubjectPublicKeyInfo();

        if (!privatePublicKey.SequenceEqual(publicKey))
        {
            _privateRsa.Dispose();
            _publicRsa.Dispose();

            throw new InvalidOperationException(
                "RSA signing and validation keys do not match.");
        }

        var keyId = Convert.ToHexString(
            SHA256.HashData(publicKey));

        SigningKey = new RsaSecurityKey(_privateRsa)
        {
            KeyId = keyId
        };

        ValidationKey = new RsaSecurityKey(_publicRsa)
        {
            KeyId = keyId
        };
    }

    public void Dispose()
    {
        _privateRsa.Dispose();
        _publicRsa.Dispose();
    }
}
