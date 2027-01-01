using System;
using System.Collections.Generic;
using System.Text;

namespace Identity.Application.DTOs.Auth;

public sealed record UserResponse(
    Guid Id,
    string FirstName,
    string LastName,
    string Email,
    IReadOnlyList<string> Roles
);
