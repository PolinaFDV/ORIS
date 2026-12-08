using System.Text;

namespace BoomClientMAUI.Protocol;

/// <summary>
/// Простое симметричное шифрование (XOR с ключом).
/// Используется для шифрования текста сообщений перед отправкой по TCP.
/// </summary>
public static class Crypto
{
    // Ключ должен совпадать на сервере и клиенте.
    // На Этапе 4 продублируем этот класс в клиенте.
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

        // Base64, чтобы в строке не было \n и прочих спецсимволов —
        // это важно, потому что сообщения разделяются переводом строки.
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