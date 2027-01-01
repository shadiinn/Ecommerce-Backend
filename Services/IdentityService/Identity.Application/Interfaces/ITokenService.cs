using Identity.Application.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Identity.Application.Interfaces;

public interface ITokenService
{
    AccessTokenResult GenerateAccessToken(
        Guid userId,
        string email,
        IReadOnlyCollection<string> roles);
}
