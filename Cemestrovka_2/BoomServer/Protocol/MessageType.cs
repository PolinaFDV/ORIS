namespace BoomServer.Protocol;

public enum MessageType : byte
{

    /// <summary>Клиент → сервер: вход в игру. Данные: ник, почта.</summary>
    Join = 1,

    /// <summary>Сервер → всем: список подключённых игроков.</summary>
    PlayerList = 2,

    /// <summary>Сервер → клиенту: ошибка (например, "лобби заполнено").</summary>
    Error = 4,

    // --- Игровые (добавим на Этапе 3, сейчас просто объявим) ---

    /// <summary>Сервер → всем: полное состояние игры (чей ход, руки, колода).</summary>
    GameState = 10,

    /// <summary>Клиент → сервер: сыграть карту. Данные: id карты.</summary>
    PlayCard = 11,

    /// <summary>Клиент → сервер: взять карту из колоды.</summary>
    DrawCard = 12,

    /// <summary>Сервер → всем: игровое событие (для анимаций и лога).</summary>
    GameEvent = 13,

    /// <summary>Сервер → всем: игра окончена, победитель.</summary>
    Win = 14
}