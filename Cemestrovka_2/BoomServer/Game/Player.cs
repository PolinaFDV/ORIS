namespace BoomServer.Game;

/// <summary>
/// Игрок за столом.
/// </summary>
public sealed class Player
{
    public string Name { get; }
    public string Mail { get; }

    /// <summary>Карты в руке.</summary>
    public List<Card> Hand { get; } = new();

    /// <summary>Выбыл ли игрок из игры.</summary>
    public bool IsEliminated { get; set; }

    public Player(string name, string mail)
    {
        Name = name;
        Mail = mail;
    }

    public override string ToString() => $"{Name} ({Mail}) [{Hand.Count} карт]";
}