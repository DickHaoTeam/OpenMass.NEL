using Org.BouncyCastle.Crypto.Engines;
using Org.BouncyCastle.Crypto.Parameters;

namespace Mass.Application.Desktop.Security;

public class ChaChaX : ChaCha7539Engine
{
    public static readonly byte[] ChaChaIv = "163 NetEase\n"u8.ToArray();

    public override string AlgorithmName => "ChaCha" + rounds;

    public ChaChaX(byte[] key, byte[] iv, int rounds, bool forEncryption)
    {
        base.rounds = rounds;
        Init(forEncryption, new ParametersWithIV(new KeyParameter(key), iv));
    }
}
