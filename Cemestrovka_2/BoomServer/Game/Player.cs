namespace BoomServer.Game;

public sealed class Player
{
    public string Name { get; }
    public string Mail { get; }

    public List<Card> Hand { get; } = new();

    public bool IsEliminated { get; set; }

    public Player(string name, string mail)
    {
        Name = name;
        Mail = mail;
    }

    public override string ToString() => $"{Name} ({Mail}) [{Hand.Count} карт]";
}
