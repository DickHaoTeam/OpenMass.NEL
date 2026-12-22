using System;
using Mass.Application.Models;

namespace Mass.Application.Exceptions;

public class MassException(MassResponse response) : Exception(response.ResultMessage)
{
    public MassResponse Response { get; set; } = response;
}
