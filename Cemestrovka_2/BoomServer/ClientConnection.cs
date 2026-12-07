using System.Net.Sockets;
using BoomServer.Protocol;

namespace BoomServer;

public sealed class ClientConnection
{
    private readonly TcpClient _tcpClient;
    private readonly Server _server;
    private readonly StreamReader _reader;
    private readonly StreamWriter _writer;

    public string? PlayerName { get; private set; }
    public string? PlayerMail { get; private set; }

    public ClientConnection(TcpClient tcpClient, Server server)
    {
        _tcpClient = tcpClient;
        _server = server;

        NetworkStream stream = tcpClient.GetStream();
        _reader = new StreamReader(stream);
        _writer = new StreamWriter(stream) { AutoFlush = true };
    }

    public async Task ProcessAsync()
    {
        try
        {
            string? firstLine = await _reader.ReadLineAsync();
            if (firstLine is null) return;

            var firstMsg = GameProtocol.Deserialize(firstLine);
            if (firstMsg is null || firstMsg.Type != MessageType.Join)
            {
                await SendErrorAsync("Первое сообщение должно быть JOIN");
                return;
            }

            PlayerName = firstMsg.Get("name");
            PlayerMail = firstMsg.Get("mail");
            Console.WriteLine($"[Сервер] ← JOIN от {PlayerName} (mail: {PlayerMail})");

            await _server.OnPlayerJoinedAsync(this);

            while (true)
            {
                string? line = await _reader.ReadLineAsync();
                if (line is null) break;

                var msg = GameProtocol.Deserialize(line);
                if (msg is null)
                {
                    await SendErrorAsync("Не удалось разобрать сообщение");
                    continue;
                }

                await HandleMessageAsync(msg);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Сервер] Ошибка у клиента {PlayerName}: {ex.Message}");
        }
        finally
        {
            _server.RemoveConnection(this);
        }
    }

    private async Task HandleMessageAsync(GameMessage msg)
    {
        switch (msg.Type)
        {
            case MessageType.Chat:
                await _server.BroadcastChatAsync(PlayerName ?? "?", msg.Get("text"), except: this);
                break;

            case MessageType.PlayCard:
                if (int.TryParse(msg.Get("cardId"), out int cardId))
                    await _server.OnPlayCardAsync(this, cardId);
                break;

            case MessageType.DrawCard:
                await _server.OnDrawCardAsync(this);
                break;

            default:
                await SendErrorAsync($"Неизвестный тип: {msg.Type}");
                break;
        }
    }

    public async Task SendAsync(GameMessage msg)
        => await _writer.WriteLineAsync(GameProtocol.Serialize(msg));

    public Task SendErrorAsync(string message)
    {
        var err = new GameMessage(MessageType.Error);
        err.Set("message", message);
        return SendAsync(err);
    }

    public Task SendChatAsync(string text)
    {
        var chat = new GameMessage(MessageType.Chat);
        chat.Set("text", text);
        return SendAsync(chat);
    }

    public void Close()
    {
        try { _writer.Close(); } catch { }
        try { _reader.Close(); } catch { }
        try { _tcpClient.Close(); } catch { }
    }
}