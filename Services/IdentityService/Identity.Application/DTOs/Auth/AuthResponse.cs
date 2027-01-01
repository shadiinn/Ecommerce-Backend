using System;
using System.Collections.Generic;
using System.Text;

namespace Identity.Application.DTOs.Auth;

public sealed record AuthResponse(
    string AccessToken,
    string TokenType,
    DateTime ExpiresAt,
    UserResponse User
);
