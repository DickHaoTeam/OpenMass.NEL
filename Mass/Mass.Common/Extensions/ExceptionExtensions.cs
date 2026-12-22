using System;

namespace Mass.Common.Extensions;

public static class ExceptionExtensions
{
    public static bool IsArgumentException(this Exception e)
    {
        if (e is ArgumentException || e is FormatException || e is OverflowException) return true;
        return false;
    }
}
