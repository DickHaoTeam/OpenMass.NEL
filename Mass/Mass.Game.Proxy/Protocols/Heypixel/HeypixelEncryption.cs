using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Mass.Game.Proxy.Protocols.Heypixel;

public static class HeypixelEncryption
{
    public static string Encrypt(Guid password, string data)
        => Convert.ToBase64String(Encrypt(password.ToString(), Encoding.UTF8.GetBytes(data)));

    public static byte[] Encrypt(string password, byte[] data)
    {
        var array = new byte[8];
        Random.Shared.NextBytes(array);
        var passwordDeriveBytes = new PasswordDeriveBytes(password, array, "MD5", 1000);
        var bytes = passwordDeriveBytes.GetBytes(8);
        var bytes2 = passwordDeriveBytes.GetBytes(8);
        using var dES = DES.Create();
        dES.Mode = CipherMode.CBC;
        dES.Padding = PaddingMode.PKCS7;
        using var transform = dES.CreateEncryptor(bytes, bytes2);
        using MemoryStream memoryStream = new();
        using var cryptoStream = new CryptoStream(memoryStream, transform, CryptoStreamMode.Write);
        cryptoStream.Write(data, 0, data.Length);
        cryptoStream.FlushFinalBlock();
        return [.. array, .. memoryStream.ToArray()];
    }

    public static string Decrypt(Guid password, string data)
        => Encoding.UTF8.GetString(Decrypt(password.ToString(), Convert.FromBase64String(data)));

    public static byte[] Decrypt(string password, byte[] data)
    {
        byte[] rgbSalt = [.. data.Take(8)];
        byte[] array = [.. data.Skip(8)];
        var passwordDeriveBytes = new PasswordDeriveBytes(password, rgbSalt, "MD5", 1000);
        var bytes = passwordDeriveBytes.GetBytes(8);
        var bytes2 = passwordDeriveBytes.GetBytes(8);
        using var dES = DES.Create();
        dES.Mode = CipherMode.CBC;
        dES.Padding = PaddingMode.PKCS7;
        using var transform = dES.CreateDecryptor(bytes, bytes2);
        using MemoryStream memoryStream = new();
        using var cryptoStream = new CryptoStream(memoryStream, transform, CryptoStreamMode.Write);
        cryptoStream.Write(array, 0, array.Length);
        cryptoStream.FlushFinalBlock();
        return memoryStream.ToArray();
    }

    public static byte[] Unmix(byte[] input, Guid guid)
    {
        switch (GetType(guid))
        {
            case 5:
                {
                    var num9 = input.Length;
                    var num10 = num9 / 4;
                    var num11 = num9 % 4;
                    var array8 = new byte[num9];
                    var num12 = 0;
                    for (var num13 = num10 - 1; num13 >= 0; num13--)
                    {
                        Array.Copy(input, num13 * 4, array8, num12, 4);
                        num12 += 4;
                    }

                    if (num11 > 0) Array.Copy(input, num10 * 4, array8, num12, num11);
                    return array8;
                }
            case 4:
                {
                    var array7 = new byte[input.Length];
                    for (var n = 0; n < input.Length; n++) array7[n] = (byte)(input[n] ^ 0xA5);
                    return array7;
                }
            default:
                return input;
            case 3:
                {
                    var num5 = input.Length;
                    var num6 = num5 % 5 + 1;
                    var array3 = new byte[num5];
                    Array.Copy(input, num5 - num6, array3, 0, num6);
                    Array.Copy(input, 0, array3, num6, num5 - num6);
                    return array3;
                }
            case 8:
                {
                    var num7 = input.Length;
                    var array4 = new byte[num7];
                    var array5 = GetPermutationIndices(num7);
                    for (var l = 0; l < num7; l++) array4[array5[l]] = input[l];
                    return array4;
                }
            case 6:
                {
                    var num4 = input.Length;
                    var array2 = new byte[num4];
                    for (var k = 0; k < num4; k++)
                    {
                        var b = input[k];
                        array2[k] = (byte)(((b >> 4) & 0xF) | ((b & 0xF) << 4));
                    }

                    return array2;
                }
            case 7:
                {
                    var num8 = input.Length;
                    var array6 = new byte[num8];
                    for (var m = 0; m < num8; m++) array6[m] = ReversedBit(input[m]);
                    return array6;
                }
            case 1:
                return [.. input.Reverse()];
            case 2:
                {
                    var num = input.Length;
                    var array = new byte[num];
                    var num2 = (num + 1) / 2;
                    var num3 = num / 2;
                    for (var i = 0; i < num2; i++) array[i * 2] = input[i];
                    for (var j = 0; j < num3; j++) array[j * 2 + 1] = input[num2 + j];
                    return array;
                }
        }

        static int[] GetPermutationIndices(int length)
        {
            int[] array9 = [.. Enumerable.Range(0, length)];
            var random = new Random(1592639215);
            for (var num14 = length - 1; num14 > 0; num14--)
            {
                var num15 = random.Next(num14 + 1);
                ref var reference = ref array9[num14];
                ref var reference2 = ref array9[num15];
                var num16 = array9[num15];
                var num17 = array9[num14];
                reference = num16;
                reference2 = num17;
            }

            return array9;
        }

        static byte ReversedBit(byte b2)
        {
            b2 = (byte)(((b2 >> 4) & 0xF) | ((b2 & 0xF) << 4));
            b2 = (byte)(((b2 & 0xCC) >> 2) | ((b2 & 0x33) << 2));
            b2 = (byte)(((b2 & 0xAA) >> 1) | ((b2 & 0x55) << 1));
            return b2;
        }
    }

    public static byte[] Mix(byte[] input, Guid guid)
    {
        switch (GetType(guid))
        {
            case 6:
                {
                    var num5 = input.Length;
                    var array3 = new byte[num5];
                    for (var k = 0; k < num5; k++)
                    {
                        var b = input[k];
                        array3[k] = (byte)(((b >> 4) & 0xF) | ((b & 0xF) << 4));
                    }

                    return array3;
                }
            default:
                return input;
            case 7:
                {
                    var num13 = input.Length;
                    var array8 = new byte[num13];
                    for (var n = 0; n < num13; n++) array8[n] = ReversedBit(input[n]);
                    return array8;
                }
            case 4:
                {
                    var num11 = input.Length;
                    var array5 = new byte[num11];
                    for (var l = 0; l < num11; l++) array5[l] = (byte)(input[l] ^ 0xA5);
                    return array5;
                }
            case 5:
                {
                    var num6 = input.Length;
                    var num7 = num6 / 4;
                    var num8 = num6 % 4;
                    var array4 = new byte[num6];
                    var num9 = 0;
                    for (var num10 = num7 - 1; num10 >= 0; num10--)
                    {
                        Array.Copy(input, num10 * 4, array4, num9, 4);
                        num9 += 4;
                    }

                    if (num8 > 0) Array.Copy(input, num7 * 4, array4, num9, num8);
                    return array4;
                }
            case 8:
                {
                    var num12 = input.Length;
                    var array6 = new byte[num12];
                    var array7 = GetPermutationIndices(num12);
                    for (var m = 0; m < num12; m++) array6[m] = input[array7[m]];
                    return array6;
                }
            case 1:
                return [.. input.Reverse()];
            case 2:
                {
                    var num3 = input.Length;
                    var array2 = new byte[num3];
                    var num4 = 0;
                    for (var i = 0; i < num3; i += 2) array2[num4++] = input[i];
                    for (var j = 1; j < num3; j += 2) array2[num4++] = input[j];
                    return array2;
                }
            case 3:
                {
                    var num = input.Length;
                    var num2 = num % 5 + 1;
                    var array = new byte[num];
                    Array.Copy(input, num2, array, 0, num - num2);
                    Array.Copy(input, 0, array, num - num2, num2);
                    return array;
                }
        }

        static int[] GetPermutationIndices(int length)
        {
            int[] array9 = [.. Enumerable.Range(0, length)];
            var random = new Random(1592639215);
            for (var num14 = length - 1; num14 > 0; num14--)
            {
                var num15 = random.Next(num14 + 1);
                ref var reference = ref array9[num14];
                ref var reference2 = ref array9[num15];
                var num16 = array9[num15];
                var num17 = array9[num14];
                reference = num16;
                reference2 = num17;
            }

            return array9;
        }

        static byte ReversedBit(byte b2)
        {
            b2 = (byte)(((b2 >> 4) & 0xF) | ((b2 & 0xF) << 4));
            b2 = (byte)(((b2 & 0xCC) >> 2) | ((b2 & 0x33) << 2));
            b2 = (byte)(((b2 & 0xAA) >> 1) | ((b2 & 0x55) << 1));
            return b2;
        }
    }

    public static int GetType(Guid guid)
    {
        var (num, num2) = JavaUuidCompat.ToLongs(guid);
        return (int)Mod(num ^ num2, 8u);
    }

    private static uint Mod(long value, uint modulus)
        => (uint)((value % (int)modulus + (int)modulus) % (int)modulus);

    public static byte[] Decompress(byte[] byArray)
    {
        using var stream = new MemoryStream(byArray);
        using var zLibStream = new ZLibStream(stream, CompressionMode.Decompress);
        using MemoryStream memoryStream = new();
        zLibStream.CopyTo(memoryStream);
        return memoryStream.ToArray();
    }
}
