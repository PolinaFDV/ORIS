namespace BoomServer.Game;

/// <summary>
/// Одна карта.
/// </summary>
public sealed class Card
{
    /// <summary>Уникальный id карты в пределах партии.</summary>
    public int Id { get; }

    public CardType Type { get; }

    /// <summary>Читаемое название — для отображения на клиенте.</summary>
    public string Title => Type switch
    {
        CardType.Bomb => "Взрывной кот",
        CardType.Defuse => "Обезвреживание",
        CardType.Skip => "Пропуск",
        CardType.Attack => "Атака",
        CardType.SeeTheFuture => "Взгляд в будущее",
        CardType.Shuffle => "Перемешать",
        CardType.Nope => "Пустышка",
        _ => "Неизвестно"
    };

    public Card(int id, CardType type)
    {
        Id = id;
        Type = type;
    }

    public override string ToString() => $"[{Id}] {Title}";
}