namespace BoomClientMAUI.Protocol;

public enum MessageType : byte
{
    /// <summary>Клиент - сервер: вход в игру. Данные: ник, почта.</summary>
    Join = 1,

    /// <summary>Сервер - всем: список подключённых игроков.</summary>
    PlayerList = 2,

    /// <summary>Сервер - клиенту: ошибка.</summary>
    Error = 3,

    /// <summary>Сервер - всем: полное состояние игры (чей ход, карты, колода).</summary>
    GameState = 4,

    /// <summary>Клиент - сервер: сыграть карту. Данные: id карты.</summary>
    PlayCard = 5,

    /// <summary>Клиент - сервер: взять карту из колоды.</summary>
    DrawCard = 6,

    /// <summary>Сервер - всем: игровое событие (для анимаций и лога).</summary>
    GameEvent = 7,

    /// <summary>Сервер - всем: игра окончена, победитель.</summary>
    Win = 8
}