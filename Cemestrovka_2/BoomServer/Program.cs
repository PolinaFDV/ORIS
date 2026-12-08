using BoomServer;

Console.WriteLine("=== BoomServer ===");

var server = new Server(8888);
var serverTask = server.StartAsync();

await serverTask;
