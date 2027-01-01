using System;
using System.Collections.Generic;
using System.Text;

namespace Identity.Application.Exceptions;

public enum AuthError
{
    Validation,
    Conflict,
    InvalidCredentials,
    AccountUnavailable
}
public sealed class AuthException : Exception
{
    public AuthError Error { get; }

    public AuthException(
        AuthError error,
        string message) : base(message)
    {
        Error = error;
    }
}
