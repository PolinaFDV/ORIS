namespace BoomServer.Game;

public sealed class Card
{
    public int Id { get; }

    public CardType Type { get; }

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
