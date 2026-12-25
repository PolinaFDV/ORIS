using System.Net;
using System.Net.Sockets;
using System.Text.Json;

ServerObject server = new ServerObject();
await server.ListenAsync();

class Player
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
}

class PointDto
{
    public double X { get; set; }
    public double Y { get; set; }
    public string PlayerId { get; set; } = "";
}

class ServerObject
{
    TcpListener tcpListener = new TcpListener(IPAddress.Any, 8888);
    List<ClientObject> clients = new List<ClientObject>();
    List<Player> players = new List<Player>();
    List<PointDto> points = new List<PointDto>();

    protected internal void RemoveConnection(string id)
    {
        ClientObject? client = clients.FirstOrDefault(c => c.Id == id);
        if (client != null) clients.Remove(client);
        client?.Close();

        players.RemoveAll(p => p.Id == id);
        points.RemoveAll(p => p.PlayerId == id);

        _ = BroadcastPlayersAsync();
        _ = BroadcastStateAsync();
    }

    protected internal async Task ListenAsync()
    {
        try
        {
            tcpListener.Start();
            Console.WriteLine("Сервер запущен. Ожидание подключений...");

            while (true)
            {
                TcpClient tcpClient = await tcpListener.AcceptTcpClientAsync();
                ClientObject clientObject = new ClientObject(tcpClient, this);
                clients.Add(clientObject);
                _ = Task.Run(clientObject.ProcessAsync);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
        }
        finally
        {
            Disconnect();
        }
    }

    protected internal async Task BroadcastAsync(string message, string? exceptId = null)
    {
        foreach (var client in clients)
        {
            if (client.Id == exceptId) continue;
            try
            {
                await client.Writer.WriteLineAsync(message);
                await client.Writer.FlushAsync();
            }
            catch { }
        }
    }

    protected internal async Task BroadcastPlayersAsync()
    {
        var msg = JsonSerializer.Serialize(new
        {
            Type = "Players",
            Players = players
        });
        await BroadcastAsync(msg);
    }

    protected internal async Task BroadcastStateAsync()
    {
        var msg = JsonSerializer.Serialize(new
        {
            Type = "State",
            Points = points
        });
        await BroadcastAsync(msg);
    }

    protected internal void AddPlayer(string id, string name)
    {
        players.Add(new Player { Id = id, Name = name });
    }

    protected internal void AddPoint(double x, double y, string playerId)
    {
        points.Add(new PointDto { X = x, Y = y, PlayerId = playerId });
    }

    protected internal string GetPlayersJson()
    {
        return JsonSerializer.Serialize(new
        {
            Type = "Players",
            Players = players
        });
    }

    protected internal string GetStateJson()
    {
        return JsonSerializer.Serialize(new
        {
            Type = "State",
            Points = points
        });
    }

    protected internal void Disconnect()
    {
        foreach (var client in clients)
        {
            client.Close();
        }
        tcpListener.Stop();
    }
}

class ClientObject
{
    protected internal string Id { get; } = Guid.NewGuid().ToString();
    protected internal StreamWriter Writer { get; }
    protected internal StreamReader Reader { get; }

    TcpClient client;
    ServerObject server;

    public ClientObject(TcpClient tcpClient, ServerObject serverObject)
    {
        client = tcpClient;
        server = serverObject;
        var stream = client.GetStream();
        Reader = new StreamReader(stream);
        Writer = new StreamWriter(stream);
    }

    public async Task ProcessAsync()
    {
        try
        {
            string? joinLine = await Reader.ReadLineAsync();
            if (joinLine == null) return;

            using var joinDoc = JsonDocument.Parse(joinLine);
            string name = joinDoc.RootElement.GetProperty("Name").GetString() ?? "Player";

            server.AddPlayer(Id, name);
            Console.WriteLine($"{name} вошел в игру");

            await server.BroadcastPlayersAsync();
            await server.BroadcastStateAsync();

            while (true)
            {
                string? line = await Reader.ReadLineAsync();
                if (line == null) break;

                try
                {
                    using var doc = JsonDocument.Parse(line);
                    string type = doc.RootElement.GetProperty("Type").GetString() ?? "";

                    if (type == "PlacePoint")
                    {
                        double x = doc.RootElement.GetProperty("X").GetDouble();
                        double y = doc.RootElement.GetProperty("Y").GetDouble();
                        server.AddPoint(x, y, Id);
                        await server.BroadcastStateAsync();
                    }
                }
                catch { }
            }
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
        }
        finally
        {
            server.RemoveConnection(Id);
            Console.WriteLine("Клиент отключился");
        }
    }

    protected internal void Close()
    {
        Writer.Close();
        Reader.Close();
        client.Close();
    }
}