using Identity.Application.DTOs.Auth;
using System;
using System.Collections.Generic;
using System.Text;

namespace Identity.Application.Interfaces;

public interface IAuthService
{
    Task<RegisterResponse> RegisterAsync(
        RegisterRequest request);

    Task<AuthResponse> LoginAsync(
        LoginRequest request);
}
