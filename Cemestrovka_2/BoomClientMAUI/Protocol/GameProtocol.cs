using System.Text;
using System.Text.Json;

namespace BoomClientMAUI.Protocol;

/// <summary>
/// Сериализация/десериализация сообщений протокола
/// </summary>
/// </summary>
public static class GameProtocol
{
    public static string Serialize(GameMessage message)
    {
        string json = JsonSerializer.Serialize(message.Data);
        string encrypted = Crypto.Encrypt(json);

        string typeHex = ((byte)message.Type).ToString("X2");
        return typeHex + encrypted;
    }

    public static GameMessage? Deserialize(string line)
    {
        if (string.IsNullOrWhiteSpace(line) || line.Length < 3)
            return null;

        try
        {
            string typeHex = line.Substring(0, 2);
            byte typeByte = Convert.ToByte(typeHex, 16);
            var type = (MessageType)typeByte;

            string encrypted = line.Substring(2);
            string json = Crypto.Decrypt(encrypted);

            var data = JsonSerializer.Deserialize<Dictionary<string, string>>(json)
                       ?? new Dictionary<string, string>();

            return new GameMessage(type, data);
        }
        catch
        {
            return null;
        }
    }
}