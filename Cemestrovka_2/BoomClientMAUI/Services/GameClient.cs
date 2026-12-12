using System.Net.Sockets;
using BoomClientMAUI.Protocol;

namespace BoomClientMAUI.Services;

public sealed class GameClient : IDisposable
{
    private TcpClient? _tcp;
    private StreamReader? _reader;
    private StreamWriter? _writer;

    public string? MyName { get; private set; }
    public string? MyMail { get; private set; }

    public event Action<GameMessage>? MessageReceived;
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
        MyMail = mail;

        var join = new GameMessage(MessageType.Join);
        join.Set("name", name);
        join.Set("mail", mail);
        await SendAsync(join);
        
        var firstLine = await _reader.ReadLineAsync();
        if (firstLine is null)
            throw new InvalidOperationException("Сервер закрыл соединение");

        var firstMsg = GameProtocol.Deserialize(firstLine);
        if (firstMsg is null)
            throw new InvalidOperationException("Не удалось разобрать ответ сервера");

        if (firstMsg.Type == MessageType.Error)
            throw new InvalidOperationException(firstMsg.Get("message"));

        _ = ReceiveLoopAsync();
        
        MessageReceived?.Invoke(firstMsg);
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