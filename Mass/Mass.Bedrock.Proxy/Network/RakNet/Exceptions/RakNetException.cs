using System;

namespace Mass.Bedrock.Proxy.Network.RakNet.Exceptions;

public class RakNetException(string message) : Exception(message)
{
}
