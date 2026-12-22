using System.Security.Cryptography;

namespace Mass.Bedrock.Proxy.Network.Minecraft;

public static class EcDsaExtensions
{
    public static byte[] ComputeSharedSecret(this ECDsa key, byte[] x5U, byte[] salt)
    {
        ECParameters parameters = key.ExportParameters(includePrivateParameters: true);
        var eCDiffieHellman = ECDiffieHellman.Create();
        eCDiffieHellman.ImportParameters(parameters);
        using var eCDiffieHellman2 = ECDiffieHellman.Create();
        eCDiffieHellman2.ImportSubjectPublicKeyInfo(x5U, out var _);
        var array = eCDiffieHellman.DeriveRawSecretAgreement(eCDiffieHellman2.PublicKey);
        using var sHA = SHA256.Create();
        sHA.TransformBlock(salt, 0, salt.Length, null, 0);
        sHA.TransformFinalBlock(array, 0, array.Length);
        return sHA.Hash!;
    }
}
