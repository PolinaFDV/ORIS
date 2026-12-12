using System.Net;
using System.Net.Sockets;
using BoomServer.Game;
using BoomServer.Protocol;

namespace BoomServer;

public sealed class Server
{
    private readonly int _port;
    private readonly TcpListener _listener;
    private readonly List<ClientConnection> _clients = new();
    private readonly object _clientsLock = new();
    private readonly GameState _game = new();

    public Server(int port)
    {
        _port = port;
        _listener = new TcpListener(IPAddress.Any, port);
    }

    public async Task StartAsync()
    {
        _listener.Start();
        Console.WriteLine($"[Сервер] Сервер запущен на 127.0.0.1:{_port}. Ожидание подключений...");

        while (true)
        {
            try
            {
                TcpClient tcpClient = await _listener.AcceptTcpClientAsync();
                Console.WriteLine($"[Сервер] Новое подключение: {tcpClient.Client.RemoteEndPoint}");

                var connection = new ClientConnection(tcpClient, this);
                _ = Task.Run(() => connection.ProcessAsync());
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Сервер] Ошибка приёма: {ex.Message}");
            }
        }
    }

    public async Task OnPlayerJoinedAsync(ClientConnection conn)
    {
        bool nameTaken;
        lock (_clientsLock)
        {
            nameTaken = _clients.Any(player => player.PlayerName == conn.PlayerName || player.PlayerMail == conn.PlayerMail);
        }

        if (nameTaken)
        {
            await conn.SendErrorAsync("Игрок с таким именем или почтой уже есть");
            conn.Close();
            conn.IsJoined = false;
            return;
        }
        
        bool added = _game.TryAddPlayer(conn.PlayerName ?? "?", conn.PlayerMail ?? "");
        if (!added)
        {
            await conn.SendErrorAsync("Не удалось войти: лобби заполнено или игра уже идёт");
            conn.Close();
            return;
        }
        lock (_clientsLock) _clients.Add(conn);
        conn.IsJoined =  true;

        Console.WriteLine($"[Сервер] Игрок {conn.PlayerName} добавлен в игру ({_game.Players.Count}/4)");

        await BroadcastPlayerListAsync();

        if (_game.Players.Count == 4 && !_game.IsStarted)
        {
            if (_game.TryStart())
            {
                Console.WriteLine("[Сервер] !Игра началась!");
                await BroadcastGameEventAsync("Игра началась! Раздача карт...");
                await BroadcastGameStateAsync();
            }
        }
    }

    public async Task OnPlayCardAsync(ClientConnection conn, int cardId)
    {
        if (_game.PlayCard(conn.PlayerName ?? "", cardId, out var log))
        {
            await BroadcastGameEventAsync(log);
            await BroadcastGameStateAsync();
            await TryAnnounceWinAsync();
        }
        else
        {
            await conn.SendErrorAsync(log);
        }
    }

    public async Task OnDrawCardAsync(ClientConnection conn)
    {
        if (_game.DrawCard(conn.PlayerName ?? "", out var log))
        {
            await BroadcastGameEventAsync(log);
            await BroadcastGameStateAsync();
            await TryAnnounceWinAsync();
        }
        else
        {
            await conn.SendErrorAsync(log);
        }
    }


    public async Task BroadcastPlayerListAsync()
    {
        List<ClientConnection> copy;
        lock (_clientsLock) copy = _clients.ToList();

        string names = string.Join(", ", copy.Select(c => c.PlayerName ?? "?"));
        Console.WriteLine($"[Сервер] -> PLAYER_LIST ({copy.Count}): {names}");

        foreach (var client in copy)
        {
            var msg = new GameMessage(MessageType.PlayerList);
            msg.Set("players", names);
            msg.Set("count", copy.Count.ToString());
            try { await client.SendAsync(msg); } catch { }
        }
    }
    
    public async Task BroadcastGameEventAsync(string text)
    {
        Console.WriteLine($"[Сервер] -> GAME_EVENT: {text}");
        List<ClientConnection> copy;
        lock (_clientsLock) copy = _clients.ToList();

        foreach (var client in copy)
        {
            var msg = new GameMessage(MessageType.GameEvent);
            msg.Set("text", text);
            try { await client.SendAsync(msg); } catch { }
        }
    }

    public async Task BroadcastGameStateAsync()
    {
        var dto = _game.ToDto();

        List<ClientConnection> copy;
        lock (_clientsLock) copy = _clients.ToList();

        foreach (var client in copy)
        {
            var msg = new GameMessage(MessageType.GameState);
            foreach (var kv in dto) msg.Set(kv.Key, kv.Value);

            msg.Set("myCards", _game.GetMyCards(client.PlayerName ?? ""));

            try { await client.SendAsync(msg); } catch { }
        }
    }

    private async Task TryAnnounceWinAsync()
    {
        if (_game.IsFinished && _game.WinnerName is not null)
        {
            Console.WriteLine($"[Сервер] !!! ПОБЕДИТЕЛЬ: {_game.WinnerName} !!!");
            List<ClientConnection> copy;
            lock (_clientsLock) copy = _clients.ToList();

            foreach (var client in copy)
            {
                var msg = new GameMessage(MessageType.Win);
                msg.Set("winner", _game.WinnerName);
                try { await client.SendAsync(msg); } catch { }
            }
        }
    }

    public void RemoveConnection(ClientConnection connection)
    {
        lock (_clientsLock) _clients.Remove(connection);
        connection.Close();
        Console.WriteLine("[Сервер] Клиент отключён.");
    }
}
