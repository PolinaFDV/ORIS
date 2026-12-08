namespace BoomClientMAUI.Protocol;

/// <summary>
/// Одно сообщение протокола: тип + набор пар "ключ-значение".
/// Например: Join + { "name": "Вася", "mail": "vasya@mail.ru" }.
/// </summary>
public sealed class GameMessage
{
    public MessageType Type { get; set; }

    /// <summary>
    /// Полезная нагрузка: произвольные пары строка→строка.
    /// </summary>
    public Dictionary<string, string> Data { get; set; } = new();

    public GameMessage() { }

    public GameMessage(MessageType type, Dictionary<string, string>? data = null)
    {
        Type = type;
        Data = data ?? new Dictionary<string, string>();
    }

    // --- Удобные хелперы, чтобы не писать Data["..."] везде ---

    public string Get(string key) =>
        Data.TryGetValue(key, out var value) ? value : string.Empty;

    public void Set(string key, string value) =>
        Data[key] = value;
}