using BoomClientMAUI.Services;

namespace BoomClientMAUI;

public partial class MainPage : ContentPage
{
    private GameClient? _client;

    public MainPage()
    {
        InitializeComponent();
    }

    private async void OnConnectClicked(object sender, EventArgs e)
    {
        string name = NameEntry.Text?.Trim() ?? "";
        string mail = MailEntry.Text?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(mail))
        {
            StatusLabel.Text = "Введите ник и почту";
            return;
        }

        ConnectButton.IsEnabled = false;
        LoadingIndicator.IsVisible = true;
        LoadingIndicator.IsRunning = true;
        StatusLabel.Text = "";

        try
        {
            _client = new GameClient();
            await _client.ConnectAsync("127.0.0.1", 8888, name, mail);

            // Переход на игровую страницу. Передаём туда уже подключённый клиент.
            await Navigation.PushAsync(new GamePage(_client, name, mail));
        }
        catch (Exception ex)
        {
            StatusLabel.Text = $"Ошибка: {ex.Message}";
            _client?.Dispose();
            _client = null;
            ConnectButton.IsEnabled = true;
        }
        finally
        {
            LoadingIndicator.IsVisible = false;
            LoadingIndicator.IsRunning = false;
        }
    }
}