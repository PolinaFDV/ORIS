namespace BoomClientMAUI.Protocol;

/// <summary>
/// Одно сообщение протокола: тип + набор пар "ключ-значение"
/// </summary>
public sealed class GameMessage
{
    public MessageType Type { get; set; }

    public Dictionary<string, string> Data { get; set; } = new();

    public GameMessage() { }

    public GameMessage(MessageType type, Dictionary<string, string>? data = null)
    {
        Type = type;
        Data = data ?? new Dictionary<string, string>();
    }


    public string Get(string key) =>
        Data.TryGetValue(key, out var value) ? value : string.Empty;

    public void Set(string key, string value) =>
        Data[key] = value;
}