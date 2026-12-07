namespace BoomServer.Game;

/// <summary>
/// Типы карт в игре.
/// </summary>
public enum CardType
{
    /// <summary>Взрывной кот. Если вытянул без Defuse — выбываешь.</summary>
    Bomb = 1,

    /// <summary>Обезвреживание. Спасает от Bomb.</summary>
    Defuse = 2,

    /// <summary>Пропуск хода. Следующий игрок пропускает.</summary>
    Skip = 3,

    /// <summary>Атака. Следующий игрок ходит дважды (упрощённо: пропускает и берёт карту).</summary>
    Attack = 4,

    /// <summary>Подсмотреть верхнюю карту колоды.</summary>
    SeeTheFuture = 5,

    /// <summary>Перетасовать колоду.</summary>
    Shuffle = 6,

    /// <summary>Пустая карта (просто сброс).</summary>
    Nope = 7
}