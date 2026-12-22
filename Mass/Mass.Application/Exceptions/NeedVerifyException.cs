using System;

namespace Mass.Application.Exceptions;

public class NeedVerifyException(string reason, string verifyUrl) : Exception(reason)
{
    public string VerifyUrl { get; set; } = verifyUrl;
}
