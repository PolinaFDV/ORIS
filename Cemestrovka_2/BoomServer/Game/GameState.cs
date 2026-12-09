namespace BoomServer.Game;

/// <summary>
/// Состояние одной партии. Не знает про сеть — только правила.
/// Все публичные методы потокобезопасны через lock.
/// </summary>
public sealed class GameState
{
    private readonly object _lock = new();
    private readonly List<Player> _players = new();
    private readonly List<Card> _deck = new();
    private readonly List<Card> _discard = new();
    private int _nextCardId = 1;
    private int _currentPlayerIndex;
    private readonly Random _random = new();
    private int _extraTurns;

    public bool IsStarted { get; private set; }
    public bool IsFinished { get; private set; }
    public string? WinnerName { get; private set; }

    public IReadOnlyList<Player> Players
    {
        get { lock (_lock) return _players.ToList(); }
    }

    /// <summary>Добавить игрока перед стартом.</summary>
    public bool TryAddPlayer(string name, string mail)
    {
        lock (_lock)
        {
            if (IsStarted) return false;
            if (_players.Count >= 4) return false;
            if (_players.Any(p => p.Name == name)) return false;

            _players.Add(new Player(name, mail));
            return true;
        }
    }

    /// <summary>Запустить партию. Нужно ровно 4 игрока.</summary>
    /// <summary>Запустить партию. Нужно ровно 4 игрока.</summary>
    public bool TryStart()
    {
        lock (_lock)
        {
            if (IsStarted) return false;
            if (_players.Count != 4) return false;

            IsStarted = true;

            // 1. Собираем колоду (пока не перемешивая).
            BuildDeck();

            // 2. Гарантированно выдаём каждому по 1 Defuse (прямо из свежей колоды).
            foreach (var player in _players)
            {
                var defuse = _deck.First(c => c.Type == CardType.Defuse);
                _deck.Remove(defuse);
                player.Hand.Add(defuse);
            }

            // 3. Перемешиваем оставшуюся колоду.
            ShuffleDeckInternal();

            // 4. Раздаём по 4 карты каждому из перемешанной колоды.
//    Только Bomb не раздаём — Defuse уже выдан ранее и остаётся в руке.
            for (int i = 0; i < 4; i++)
            {
                foreach (var player in _players)
                {
                    Card card;
                    do
                    {
                        card = DrawFromDeckInternal();
                        if (card.Type == CardType.Bomb)
                            _deck.Add(card); // Bomb возвращаем в колоду
                    }
                    while (card.Type == CardType.Bomb);
                    player.Hand.Add(card);
                }
            }

            _extraTurns = 0;  
            return true;
        }
    }

    /// <summary>Чей сейчас ход.</summary>
    public string? CurrentPlayerName
    {
        get
        {
            lock (_lock)
            {
                if (!IsStarted || IsFinished) return null;
                return _players[_currentPlayerIndex].Name;
            }
        }
    }

    /// <summary>
    /// Сыграть карту. Возвращает true, если ход принят.
    /// </summary>
    public bool PlayCard(string playerName, int cardId, out string logMessage)
    {
        logMessage = "";
        lock (_lock)
        {
            if (!IsStarted || IsFinished) { logMessage = "Игра не идёт"; return false; }

            var player = _players[_currentPlayerIndex];
            if (player.Name != playerName) { logMessage = "Не ваш ход"; return false; }

            var card = player.Hand.FirstOrDefault(c => c.Id == cardId);
            if (card is null) { logMessage = "Карты нет в руке"; return false; }

            // Defuse играть нельзя просто так — только как реакцию на бомбу (пока упрощённо: нельзя).
            if (card.Type == CardType.Defuse) { logMessage = "Defuse играется только в ответ на бомбу"; return false; }

            // Bomb из руки сыграть нельзя — она только в колоде.
            if (card.Type == CardType.Bomb) { logMessage = "Бомбу нельзя сыграть"; return false; }

            player.Hand.Remove(card);
            _discard.Add(card);

            logMessage = $"{player.Name} сыграл {card.Title}";

            switch (card.Type)
            {
                case CardType.Skip:
                    _extraTurns = 0;   // Skip сбрасывает доп. ходы
                    MoveToNextAlivePlayer();   // к следующему
                    MoveToNextAlivePlayer();   // через одного (пропуск)
                    logMessage += ". Следующий игрок пропускает ход";
                    return true;

                case CardType.Attack:
                    _extraTurns = 0; 
                    MoveToNextAlivePlayer();   // переходим к жертве
                {
                    var victim = _players[_currentPlayerIndex];
                    var taken = DrawFromDeckInternal();
                    logMessage += $". {victim.Name} получает карту";

                    if (taken.Type == CardType.Bomb)
                    {
                        var defuse = victim.Hand.FirstOrDefault(c => c.Type == CardType.Defuse);
                        if (defuse is not null)
                        {
                            victim.Hand.Remove(defuse);
                            _discard.Add(defuse);
                            _deck.Insert(_random.Next(0, _deck.Count), taken);
                            logMessage += ". Defuse спас, бомба вернулась в колоду";
                        }
                        else
                        {
                            victim.IsEliminated = true;
                            _discard.Add(taken);
                            logMessage += $". {victim.Name} выбывает!";
                            CheckWin(logMessage);
                            _extraTurns = 0;
                            if (IsFinished) return true;  
                        }
                        if (!victim.IsEliminated)  
                            _extraTurns = 1;
                    }
                    else
                    {
                        victim.Hand.Add(taken);
                    }
                    _extraTurns = 1;
                }
                    return true; 

                case CardType.Nope:
                case CardType.SeeTheFuture:
                case CardType.Shuffle:
                default:
                    EndTurn();
                    return true;
            }
        }
    }

    /// <summary>
    /// Взять карту из колоды.
    /// </summary>
    public bool DrawCard(string playerName, out string logMessage)
    {
        logMessage = "";
        lock (_lock)
        {
            if (!IsStarted || IsFinished) { logMessage = "Игра не идёт"; return false; }

            var player = _players[_currentPlayerIndex];
            if (player.Name != playerName) { logMessage = "Не ваш ход"; return false; }

            var card = DrawFromDeckInternal();
            logMessage = $"{player.Name} берёт карту ({card.Title})";

            if (card.Type == CardType.Bomb)
            {
                // Если есть Defuse — тратит его и бомба уходит обратно в колоду.
                var defuse = player.Hand.FirstOrDefault(c => c.Type == CardType.Defuse);
                if (defuse is not null)
                {
                    player.Hand.Remove(defuse);
                    _discard.Add(defuse);// Bomb уходит в нижнюю половину колоды, чтобы не выпасть сразу снова.
                    _deck.Insert(_random.Next(0, _deck.Count), card);
                    logMessage += ". Сработал Defuse, бомба вернулась в колоду";
                    EndTurn();
                    return true;
                }
                else
                {
                    player.IsEliminated = true;
                    logMessage += $". {player.Name} выбывает!";
                    _discard.Add(card);
                    CheckWin(logMessage);
                    if (!IsFinished)
                    {
                        _extraTurns = 0;
                        EndTurn();
                    }
                    return true;
                }
            }

            player.Hand.Add(card);
            EndTurn();
            return true;
        }
    }

    /// <summary>
    /// Сериализуемое состояние для отправки клиентам.
    /// </summary>
    public Dictionary<string, string> ToDto()
    {
        lock (_lock)
        {
            var dto = new Dictionary<string, string>();
            dto["started"] = IsStarted.ToString();
            dto["finished"] = IsFinished.ToString();
            dto["winner"] = WinnerName ?? "";
            dto["current"] = CurrentPlayerName ?? "";
            dto["deckCount"] = _deck.Count.ToString();

            // Игроки: name1:handCount1:eliminated1;name2:...
            dto["players"] = string.Join(";", _players.Select(p =>
                $"{p.Name}:{p.Hand.Count}:{(p.IsEliminated ? "1" : "0")}"));

            return dto;
        }
    }

    // --- Внутренние методы ---

    private void BuildDeck()
    {
        _deck.Clear();
        _discard.Clear();

        void Add(CardType type, int count)
        {
            for (int i = 0; i < count; i++)
                _deck.Add(new Card(_nextCardId++, type));
        }

        Add(CardType.Bomb, 4);
        Add(CardType.Defuse, 4);
        Add(CardType.Skip, 6);
        Add(CardType.Attack, 5);
        Add(CardType.SeeTheFuture, 5);
        Add(CardType.Shuffle, 5);
        Add(CardType.Nope, 6);
    }

    private void ShuffleDeckInternal()
    {
        for (int i = _deck.Count - 1; i > 0; i--)
        {
            int j = _random.Next(i + 1);
            (_deck[i], _deck[j]) = (_deck[j], _deck[i]);
        }
    }

    private Card DrawFromDeckInternal()
    {
        if (_deck.Count == 0)
        {
            // Если колода кончилась — замешиваем сброс.
            _deck.AddRange(_discard);
            _discard.Clear();
            ShuffleDeckInternal();
        }

        var card = _deck[0];
        _deck.RemoveAt(0);
        return card;
    }

    private void MoveToNextAlivePlayer()
    {
        do
        {
            _currentPlayerIndex = (_currentPlayerIndex + 1) % _players.Count;
        }
        while (_players[_currentPlayerIndex].IsEliminated);
    }
    /// <summary>
    /// Завершить текущий ход: если есть дополнительные ходы (от Attack) — потратить один,
    /// иначе — перейти к следующему живому игроку.
    /// </summary>
    private void EndTurn()
    {
        if (_extraTurns > 0)
        {
            _extraTurns--;
            return;   // ход остаётся у текущего игрока
        }
        MoveToNextAlivePlayer();
    }

    private void CheckWin(string log)
    {
        var alive = _players.Where(p => !p.IsEliminated).ToList();
        if (alive.Count == 1)
        {
            IsFinished = true;
            WinnerName = alive[0].Name;
        }
    }
    /// <summary>
    /// Карты конкретного игрока (для отправки только ему).
    /// Формат: "id1:title1;id2:title2".
    /// </summary>
    public string GetMyCards(string playerName)
    {
        lock (_lock)
        {
            var p = _players.FirstOrDefault(x => x.Name == playerName);
            if (p is null) return "";
            return string.Join(";", p.Hand.Select(c => $"{c.Id}:{c.Title}"));
        }
    }
}