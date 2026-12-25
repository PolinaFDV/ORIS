using System.Text.Json;
using DotAndGame.Services;

namespace DotAndGame;

public partial class MainPage : ContentPage
{
    private readonly TcpChatClient _client = new();
    private readonly GameDrawable _drawable = new();

    public MainPage()
    {
        InitializeComponent();

        GameView.Drawable = _drawable;

        _client.MessageReceived += OnMessageReceived;
    }

    private async void ConnectButton_Clicked(object sender, EventArgs e)
    {
        string userName = UserNameEntry.Text?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(userName))
        {
            await DisplayAlertAsync("Ошибка", "Введите имя пользователя", "ОК");
            return;
        }

        try
        {
            await _client.ConnectAsync("127.0.0.1", 8888, userName);

            UserNameLabel.Text = $"Пользователь: {userName}";

            LoginLayout.IsVisible = false;
            GameLayout.IsVisible = true;
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Ошибка подключения", ex.Message, "ОК");
        }
    }

    private async void GameView_StartInteraction(object sender, TouchEventArgs e)
    {
        if (e.Touches.Length == 0) return;

        var touch = e.Touches[0];

        float width = (float)GameView.Width;
        float height = (float)GameView.Height;

        if (width <= 0 || height <= 0) return;

        double x = touch.X / width;
        double y = touch.Y / height;

        x = Math.Clamp(x, 0, 1);
        y = Math.Clamp(y, 0, 1);

        string msg = JsonSerializer.Serialize(new
        {
            Type = "PlacePoint",
            X = x,
            Y = y
        });

        try
        {
            await _client.SendMessageAsync(msg);
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Ошибка отправки", ex.Message, "ОК");
        }
    }

    private void OnMessageReceived(string message)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            try
            {
                using var doc = JsonDocument.Parse(message);
                string type = doc.RootElement.GetProperty("Type").GetString() ?? "";

                if (type == "State")
                {
                    var points = new List<GamePoint>();
                    foreach (var p in doc.RootElement.GetProperty("Points").EnumerateArray())
                    {
                        points.Add(new GamePoint
                        {
                            X = p.GetProperty("X").GetDouble(),
                            Y = p.GetProperty("Y").GetDouble(),
                            PlayerId = p.GetProperty("PlayerId").GetString() ?? ""
                        });
                    }
                    _drawable.Points = points;
                    GameView.Invalidate();
                }
                else if (type == "Players")
                {
                    var names = new List<string>();
                    foreach (var p in doc.RootElement.GetProperty("Players").EnumerateArray())
                    {
                        names.Add(p.GetProperty("Name").GetString() ?? "");
                    }
                    PlayersLabel.Text = "Игроки: " + string.Join(", ", names);
                }
            }
            catch { }
        });
    }
}