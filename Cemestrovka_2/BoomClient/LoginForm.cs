using BoomClient.Net;
using BoomClient.Protocol;

namespace BoomClient;

public partial class LoginForm : Form
{
    private GameClient? _client;

    private readonly TextBox _nameBox = new() { Left = 20, Top = 20, Width = 340, Height = 28, PlaceholderText = "Ник" };
    private readonly TextBox _mailBox = new() { Left = 20, Top = 60, Width = 340, Height = 28, PlaceholderText = "Почта" };
    private readonly Button _connectBtn = new() { Left = 20, Top = 100, Width = 200, Height = 36, Text = "Подключиться", Font = new Font("Segoe UI", 11) };
    private readonly ListBox _log = new() { Left = 20, Top = 150, Width = 340, Height = 200, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom };

    public LoginForm()
    {
        Text = "Взрывные котята — вход";
        Width = 400;
        Height = 420;
        MinimumSize = new Size(400, 420);
        StartPosition = FormStartPosition.CenterScreen;

        Controls.Add(_nameBox);
        Controls.Add(_mailBox);
        Controls.Add(_connectBtn);
        Controls.Add(_log);

        _connectBtn.Click += async (_, _) => await ConnectAsync();
    }

    private async Task ConnectAsync()
    {
        string name = _nameBox.Text.Trim();
        string mail = _mailBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(mail))
        {
            MessageBox.Show("Введите ник и почту", "Ошибка");
            return;
        }

        _connectBtn.Enabled = false;

        try
        {
            _client = new GameClient();
            await _client.ConnectAsync("127.0.0.1", 8888, name, mail);

            _log.Items.Add($"[OK] Подключён как {name}");

            var game = new Forms.GameForm(_client);
            game.Show();
            Hide();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка: {ex.Message}");
            _connectBtn.Enabled = true;
            _client?.Dispose();
            _client = null;
        }
    }
}