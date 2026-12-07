using System.Net.Sockets;
using BoomClient.Protocol;

namespace BoomClient.Net;

public sealed class GameClient : IDisposable
{
    private TcpClient? _tcp;
    private StreamReader? _reader;
    private StreamWriter? _writer;

    public string? MyName { get; private set; }

    /// <summary>Пришёл любой разобранный пакет — UI сам решит, что с ним делать.</summary>
    public event Action<GameMessage>? MessageReceived;

    /// <summary>Соединение закрылось или сломалось.</summary>
    public event Action<string>? Disconnected;

    public async Task ConnectAsync(string host, int port, string name, string mail)
    {
        if (_tcp is not null) throw new InvalidOperationException("Уже подключены");

        var tcp = new TcpClient();
        await tcp.ConnectAsync(host, port);

        var stream = tcp.GetStream();
        _tcp = tcp;
        _reader = new StreamReader(stream);
        _writer = new StreamWriter(stream) { AutoFlush = true };
        MyName = name;

        // JOIN
        var join = new GameMessage(MessageType.Join);
        join.Set("name", name);
        join.Set("mail", mail);
        await SendAsync(join);

        // Фон: читаем до конца соединения. НЕ блокирует UI, потому что await.
        _ = ReceiveLoopAsync();
    }

    public async Task SendAsync(GameMessage msg)
    {
        if (_writer is null) throw new InvalidOperationException("Нет соединения");
        await _writer.WriteLineAsync(GameProtocol.Serialize(msg));
    }

    public Task PlayCardAsync(int cardId)
    {
        var msg = new GameMessage(MessageType.PlayCard);
        msg.Set("cardId", cardId.ToString());
        return SendAsync(msg);
    }

    public Task DrawCardAsync()
    {
        return SendAsync(new GameMessage(MessageType.DrawCard));
    }

    private async Task ReceiveLoopAsync()
    {
        try
        {
            while (_reader is not null)
            {
                var line = await _reader.ReadLineAsync();
                if (line is null) break;

                var msg = GameProtocol.Deserialize(line);
                if (msg is null) continue;

                MessageReceived?.Invoke(msg);
            }
            Disconnected?.Invoke("Сервер закрыл соединение");
        }
        catch (Exception ex)
        {
            Disconnected?.Invoke($"Соединение потеряно: {ex.Message}");
        }
    }
    
    /// <summary>Карты в руке — обновляются при каждом GAME_STATE.</summary>
    public List<(int Id, string Title)> MyHand { get; } = new();

    public void Dispose()
    {
        try { _reader?.Close(); } catch { }
        try { _writer?.Close(); } catch { }
        try { _tcp?.Close(); } catch { }
        _reader = null;
        _writer = null;
        _tcp = null;
    }
}