using System;
using System.Collections.Generic;
using System.Text;

namespace Identity.Application.Models;

public sealed record AccessTokenResult(
    string Token,
    DateTime ExpiresAt
);
