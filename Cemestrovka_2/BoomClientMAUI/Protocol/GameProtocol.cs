using System.Text;
using System.Text.Json;

namespace BoomClientMAUI.Protocol;

/// <summary>
/// Сериализация/десериализация сообщений протокола.
/// Формат на проводе (одна строка):
///     [1 байт типа (в hex)] [зашифрованный JSON payload в Base64]
/// Пример: "01eyJuYW1lIjoiVmFzeWEifQ=="
/// </summary>
public static class GameProtocol
{
    /// <summary>
    /// Объект → строка для отправки по TCP (с шифрованием).
    /// </summary>
    public static string Serialize(GameMessage message)
    {
        string json = JsonSerializer.Serialize(message.Data);
        string encrypted = Crypto.Encrypt(json);

        // Первые 2 символа — тип в hex (например "01" для Join).
        // Дальше — зашифрованный payload.
        string typeHex = ((byte)message.Type).ToString("X2");
        return typeHex + encrypted;
    }

    /// <summary>
    /// Строка из TCP → объект (с расшифровкой). null, если не распарсили.
    /// </summary>
    public static GameMessage? Deserialize(string line)
    {
        if (string.IsNullOrWhiteSpace(line) || line.Length < 3)
            return null;

        try
        {
            // Первые 2 символа — тип.
            string typeHex = line.Substring(0, 2);
            byte typeByte = Convert.ToByte(typeHex, 16);
            var type = (MessageType)typeByte;

            // Остальное — зашифрованный payload.
            string encrypted = line.Substring(2);
            string json = Crypto.Decrypt(encrypted);

            var data = JsonSerializer.Deserialize<Dictionary<string, string>>(json)
                       ?? new Dictionary<string, string>();

            return new GameMessage(type, data);
        }
        catch
        {
            // Битое сообщение — не роняем сервер, возвращаем null.
            return null;
        }
    }
}