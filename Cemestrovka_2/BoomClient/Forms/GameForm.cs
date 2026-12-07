using BoomClient.Net;
using BoomClient.Protocol;

namespace BoomClient.Forms;

public class GameForm : Form
{
    private readonly GameClient _client;

    private readonly Label _turnLabel = new() { Dock = DockStyle.Fill, Text = "Ожидание...", Font = new Font("Segoe UI", 14, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter };
    private readonly ListBox _playersList = new() { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 11) };
    private readonly FlowLayoutPanel _handPanel = new() { Dock = DockStyle.Fill, AutoScroll = true, FlowDirection = FlowDirection.TopDown, WrapContents = false };
    private readonly Button _drawBtn = new() { Dock = DockStyle.Fill, Text = "Взять карту", Font = new Font("Segoe UI", 11, FontStyle.Bold) };
    private readonly ListBox _eventLog = new() { Dock = DockStyle.Fill, Font = new Font("Consolas", 9) };
    private readonly Label _winBanner = new() { Dock = DockStyle.Fill, Text = "", Font = new Font("Segoe UI", 16, FontStyle.Bold), ForeColor = Color.DarkRed, BackColor = Color.LightYellow, TextAlign = ContentAlignment.MiddleCenter, Visible = false };

    public GameForm(GameClient client)
    {
        _client = client;
        Text = "Взрывные котята";
        Width = 1000; Height = 700; MinimumSize = new Size(800, 600);
        StartPosition = FormStartPosition.CenterScreen;

        // Главная сетка: 2 строки (верх - игра, низ - лог)
        var mainGrid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        mainGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 60F));
        mainGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 40F));

        // Верхняя сетка: 2 колонки (слева игроки, справа рука и кнопки)
        var topGrid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2 };
        topGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30F));
        topGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 70F));
        topGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F)); // для заголовка "Ваш ход"
        topGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); // для списка и руки

        // Заголовок "Ваш ход" на всю ширину
        _turnLabel.Dock = DockStyle.Fill;
        topGrid.Controls.Add(_turnLabel, 0, 0);
        topGrid.SetColumnSpan(_turnLabel, 2);

        // Слева - список игроков
        var playersGroup = new GroupBox { Text = "Игроки", Dock = DockStyle.Fill };
        playersGroup.Controls.Add(_playersList);
        topGrid.Controls.Add(playersGroup, 0, 1);

        // Справа - рука и кнопка
        var handGroup = new GroupBox { Text = "Ваша рука", Dock = DockStyle.Fill };
        var rightPanel = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1 };
        rightPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        rightPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 50F));
        
        rightPanel.Controls.Add(_handPanel, 0, 0);
        
        var btnPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 5, 0, 0) };
        _drawBtn.Dock = DockStyle.Left;
        _drawBtn.Width = 200;
        btnPanel.Controls.Add(_drawBtn);
        btnPanel.Controls.Add(_winBanner); // Баннер тоже сюда
        _winBanner.Dock = DockStyle.Fill;
        _winBanner.Visible = false;
        
        rightPanel.Controls.Add(btnPanel, 0, 1);
        handGroup.Controls.Add(rightPanel);
        topGrid.Controls.Add(handGroup, 1, 1);

        // Лог
        var logGroup = new GroupBox { Text = "События", Dock = DockStyle.Fill };
        logGroup.Controls.Add(_eventLog);

        mainGrid.Controls.Add(topGrid, 0, 0);
        mainGrid.Controls.Add(logGroup, 0, 1);
        Controls.Add(mainGrid);

        _drawBtn.Click += async (_, _) => { _drawBtn.Enabled = false; try { await _client.DrawCardAsync(); } finally { _drawBtn.Enabled = true; } };
        _client.MessageReceived += OnMessage;
        _client.Disconnected += msg => SafeInvoke(() => _eventLog.Items.Add($"[NET] {msg}"));
    }

    private void OnMessage(GameMessage msg)
    {
        SafeInvoke(() =>
        {
            switch (msg.Type)
            {
                case MessageType.GameEvent:
                    _eventLog.Items.Add($"[EVENT] {msg.Get("text")}");
                    ScrollLog();
                    break;
                case MessageType.GameState:
                    ApplyGameState(msg);
                    break;
                case MessageType.Win:
                    ShowWinner(msg.Get("winner"));
                    break;
                case MessageType.Error:
                    _eventLog.Items.Add($"[ERR] {msg.Get("message")}");
                    ScrollLog();
                    break;
            }
        });
    }

    private void ApplyGameState(GameMessage msg)
    {
        string current = msg.Get("current");
        bool finished = msg.Get("finished") == "True";
        bool myTurn = !finished && current == _client.MyName;

        _turnLabel.Text = finished ? "Игра окончена" : (myTurn ? $"★ ВАШ ХОД ({current})" : $"Сейчас ход: {current}");
        _turnLabel.ForeColor = myTurn ? Color.Green : Color.Black;

        _playersList.Items.Clear();
        var raw = msg.Get("players");
        if (!string.IsNullOrWhiteSpace(raw))
        {
            foreach (var part in raw.Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var bits = part.Split(':');
                if (bits.Length < 3) continue;
                string name = bits[0];
                string cards = bits[1];
                bool elim = bits[2] == "1";
                string prefix = elim ? "✖ " : (name == current ? "▶ " : "  ");
                string suffix = name == _client.MyName ? " (вы)" : "";
                _playersList.Items.Add($"{prefix}{name}{suffix} — карт: {cards}");
            }
        }

        _handPanel.Controls.Clear();
        _client.MyHand.Clear();
        var handRaw = msg.Get("myCards");

        if (!string.IsNullOrWhiteSpace(handRaw))
        {
            foreach (var part in handRaw.Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var bits = part.Split(':');
                if (bits.Length < 2) continue;
                int id = int.Parse(bits[0]);
                string title = bits[1];
                _client.MyHand.Add((id, title));

                var btn = new Button { Text = title, Width = 200, Height = 40, Enabled = myTurn, Tag = id, Font = new Font("Segoe UI", 10) };
                btn.Click += async (_, _) => { btn.Enabled = false; try { await _client.PlayCardAsync((int)btn.Tag); } catch { btn.Enabled = true; } };
                _handPanel.Controls.Add(btn);
            }
        }

        _drawBtn.Enabled = myTurn;
        _drawBtn.Visible = myTurn || !finished;

        if (finished && !_winBanner.Visible)
        {
            var w = msg.Get("winner");
            if (!string.IsNullOrEmpty(w)) ShowWinner(w);
        }
    }

    private void ShowWinner(string winner)
    {
        _winBanner.Text = $"🏆 {winner} ПОБЕДИЛ!";
        _winBanner.Visible = true;
        _winBanner.BringToFront();
        _drawBtn.Visible = false;
        _handPanel.Enabled = false;
        _eventLog.Items.Add($"[WIN] Победа: {winner}");
        ScrollLog();
    }

    private void ScrollLog()
    {
        if (_eventLog.Items.Count > 0) _eventLog.TopIndex = _eventLog.Items.Count - 1;
    }

    private void SafeInvoke(Action a)
    {
        if (IsDisposed) return;
        if (InvokeRequired) Invoke(a); else a();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _client.Dispose();
        base.OnFormClosing(e);
    }
}