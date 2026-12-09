using System.Text;

namespace BoomClientMAUI.Protocol;

public static class Crypto
{
    private static readonly byte[] Key =
        Encoding.UTF8.GetBytes("BoomKittens2025SecretKey");

    public static string Encrypt(string plainText)
    {
        byte[] input = Encoding.UTF8.GetBytes(plainText);
        byte[] output = new byte[input.Length];

        for (int i = 0; i < input.Length; i++)
        {
            output[i] = (byte)(input[i] ^ Key[i % Key.Length]);
        }

        return Convert.ToBase64String(output);
    }

    public static string Decrypt(string cipherText)
    {
        byte[] input = Convert.FromBase64String(cipherText);
        byte[] output = new byte[input.Length];

        for (int i = 0; i < input.Length; i++)
        {
            output[i] = (byte)(input[i] ^ Key[i % Key.Length]);
        }

        return Encoding.UTF8.GetString(output);
    }
}