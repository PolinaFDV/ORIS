using System.Collections.ObjectModel;
using BoomClientMAUI.Protocol;
using BoomClientMAUI.Services;

namespace BoomClientMAUI;

public partial class GamePage : ContentPage
{
    private readonly GameClient _client;
    private readonly string _name;
    private readonly string _mail;

    public ObservableCollection<string> Players { get; } = new();
    public ObservableCollection<CardItem> Hand { get; } = new();

    public GamePage(GameClient client, string name, string mail)
    {
        InitializeComponent();
        _client = client;
        _name = name;
        _mail = mail;

        PlayerNameLabel.Text = $"Игрок: {name}";

        PlayersCollection.ItemsSource = Players;
        HandCollection.ItemsSource = Hand;

        _client.MessageReceived += OnMessage;
        _client.Disconnected += OnDisconnected;
    }

    private void OnMessage(GameMessage msg)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            switch (msg.Type)
            {
                case MessageType.GameEvent:
                    EventLog.Text += $"• {msg.Get("text")}\n";
                    break;
                case MessageType.PlayerList:
                    var players = msg.Get("players");
                    if (!string.IsNullOrWhiteSpace(players))
                        EventLog.Text += $" Игроки: {players}\n";
                    break;
                case MessageType.GameState:
                    ApplyGameState(msg);
                    break;
                case MessageType.Win:
                    ShowWinner(msg.Get("winner"));
                    break;
                case MessageType.Error:
                    EventLog.Text += $"! {msg.Get("message")}\n";
                    DrawButton.IsEnabled = true;
                    break;
            }
        });
    }
    
    private void OnDisconnected(string reason)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            EventLog.Text += $"!!! Соединение потеряно: {reason}\n";
            DrawButton.IsVisible = false;
            TurnLabel.Text = "Соединение потеряно";
            TurnLabel.TextColor = Color.FromArgb("#FF4444");
        });
    }
    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _client.MessageReceived -= OnMessage;
        _client.Disconnected -= OnDisconnected;
    }

    private void ApplyGameState(GameMessage msg)
    {
        string current = msg.Get("current");
        bool finished = msg.Get("finished") == "True";
        bool myTurn = !finished && current == _client.MyName;

        TurnLabel.Text = finished ? "Игра окончена" : (myTurn ? "-- ВАШ ХОД --" : $"Сейчас ход: {current}");
        TurnLabel.TextColor = myTurn ? Color.FromArgb("#FFD700") : Color.FromArgb("#AAAAAA");

        Players.Clear();
        bool iAmEliminated = false;

        var raw = msg.Get("players");
        if (!string.IsNullOrWhiteSpace(raw))
        {
            foreach (var part in raw.Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var bits = part.Split(':');
                if (bits.Length < 3) continue;
                string pName = bits[0];
                string cards = bits[1];
                bool elim = bits[2] == "1";
                
                if (pName == _client.MyName && elim) iAmEliminated = true;

                string prefix = elim ? "X " : (pName == current ? "▶ " : "   ");
                string suffix = pName == _client.MyName ? " (вы)" : "";
                Players.Add($"{prefix} {pName}{suffix} — карт: {cards}");
            }
        }

        if (iAmEliminated && !finished)
        {
            LoseBanner.IsVisible = true;
            DrawButton.IsVisible = false;
            Hand.Clear();
            AnimateLose();
        }

        Hand.Clear();
        var handRaw = msg.Get("myCards");
        if (!string.IsNullOrWhiteSpace(handRaw) && !iAmEliminated)
        {
            foreach (var part in handRaw.Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var bits = part.Split(':');
                if (bits.Length < 2) continue;
                int id = int.Parse(bits[0]);
                string title = bits[1];

                string imageSource = title switch
                {
                    "Взрывной кот" => "cat_bomb.png",
                    "Обезвреживание" => "cat_defuse.png",
                    "Атака" => "cat_attack.png",
                    "Пропуск" => "cat_next.png",
                    _ => "cat_base.png"
                };

                Hand.Add(new CardItem { Id = id, Title = title, ImageSource = imageSource });
            }
        }

        DrawButton.IsVisible = myTurn && !iAmEliminated;

        if (finished && !WinBanner.IsVisible)
        {
            var w = msg.Get("winner");
            if (!string.IsNullOrEmpty(w)) ShowWinner(w);
        }
        DrawButton.IsEnabled = myTurn && !iAmEliminated;
    }

    private async void OnCardTapped(object sender, TappedEventArgs e)
    {
        if (sender is Border border && border.BindingContext is CardItem card)
        {
            if (DrawButton.IsVisible)
            {
                await _client.PlayCardAsync(card.Id);
            }
        }
    }

    private async void OnDrawClicked(object sender, EventArgs e)
    {
        DrawButton.IsEnabled = false;
        await _client.DrawCardAsync();
    }

    private void ShowWinner(string winner)
    {
        WinBanner.Text = $"ПОБЕДА: {winner}";
        WinBanner.IsVisible = true;
        LoseBanner.IsVisible = false;
        DrawButton.IsVisible = false;
        
        var animation = new Animation(v => WinBanner.Scale = v, 1, 1.05);
        animation.Commit(WinBanner, "Pulse", 16, 1000, Easing.Linear, (v, c) 
            => WinBanner.Scale = 1, () => true);
    }
    
    private void AnimateLose()
    {
        var animation = new Animation(
            v => LoseBanner.TranslationX = v,
            0, 0);   

        animation.Add(0.0, 0.15, new Animation(v => LoseBanner.TranslationX = v, 0, -10));
        animation.Add(0.15, 0.30, new Animation(v => LoseBanner.TranslationX = v, -10, 10));
        animation.Add(0.30, 0.45, new Animation(v => LoseBanner.TranslationX = v, 10, -8));
        animation.Add(0.45, 0.60, new Animation(v => LoseBanner.TranslationX = v, -8, 8));
        animation.Add(0.60, 0.75, new Animation(v => LoseBanner.TranslationX = v, 8, -5));
        animation.Add(0.75, 0.90, new Animation(v => LoseBanner.TranslationX = v, -5, 5));
        animation.Add(0.90, 1.00, new Animation(v => LoseBanner.TranslationX = v, 5, 0));

        animation.Commit(LoseBanner, "Shake", 16, 800, Easing.Linear, (v, c) => LoseBanner.TranslationX = 0);
    }
}

public class CardItem
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string ImageSource { get; set; } = "";
}
