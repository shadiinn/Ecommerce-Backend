using System;
using System.Collections.Generic;
using System.Text;

namespace Identity.Application.DTOs.Auth;

public sealed record RegisterResponse(
    Guid UserId,
    string Message
);