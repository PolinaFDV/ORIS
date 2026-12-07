using BoomServer;
using BoomServer.Protocol;

Console.WriteLine("=== BoomServer (game v1) ===");

var server = new Server(8888);
var serverTask = server.StartAsync();
await Task.Delay(500);

// 4 тестовых клиента. На Этапе 4 их заменит WinForms.
for (int i = 1; i <= 4; i++)
{
    int playerNum = i;
    //_ = Task.Run(() => RunTestClientAsync(playerNum));
    //await Task.Delay(200); // чтобы подключались по очереди
}

await serverTask;

// --- Тестовый клиент ---
static async Task RunTestClientAsync(int playerNum)
{
    string name = $"Player{playerNum}";
    try
    {
        using var tcp = new System.Net.Sockets.TcpClient();
        await tcp.ConnectAsync("127.0.0.1", 8888);

        using var stream = tcp.GetStream();
        using var reader = new StreamReader(stream);
        using var writer = new StreamWriter(stream) { AutoFlush = true };

        // JOIN
        var join = new GameMessage(MessageType.Join);
        join.Set("name", name);
        join.Set("mail", $"{name.ToLower()}@mail.ru");
        await writer.WriteLineAsync(GameProtocol.Serialize(join));

        // Фоновое чтение
        _ = Task.Run(async () =>
        {
            while (true)
            {
                string? line = await reader.ReadLineAsync();
                if (line is null) break;

                var msg = GameProtocol.Deserialize(line);
                if (msg is null) continue;

                switch (msg.Type)
                {
                    case MessageType.PlayerList:
                        // тихо
                        break;

                    case MessageType.Chat:
                        Console.WriteLine($"[{name}] ← CHAT: {msg.Get("text")}");
                        break;

                    case MessageType.GameState:
                        // Когда придёт состояние и игра идёт — делаем ход,
                        // если сейчас наш ход.
                        if (msg.Get("started") == "True" && msg.Get("finished") != "True"
                            && msg.Get("current") == name)
                        {
                            await Task.Delay(300); // чуть пауза для читаемости
                            await MakeAutoMoveAsync(name, msg, writer);
                        }
                        break;

                    case MessageType.GameEvent:
                        Console.WriteLine($"[{name}] ← EVENT: {msg.Get("text")}");
                        break;

                    case MessageType.Win:
                        Console.WriteLine($"[{name}] ← ★ WIN: {msg.Get("winner")}");
                        break;
                }
            }
        });

        // Ждём, пока игра не закончится (или отключат)
        await Task.Delay(TimeSpan.FromSeconds(60));
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[{name}] Ошибка: {ex.Message}");
    }
}

// --- Автоход тестового клиента ---
static async Task MakeAutoMoveAsync(string name, GameMessage state, StreamWriter writer)
{
    var draw = new GameMessage(MessageType.DrawCard);
    await writer.WriteLineAsync(GameProtocol.Serialize(draw));
}