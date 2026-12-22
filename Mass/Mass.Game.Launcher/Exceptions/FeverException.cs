using System;

namespace Mass.Game.Launcher.Exceptions;

public class FeverException(string message) : Exception(message)
{
}
