using appBLXgiaothong.Api;
using System.Collections.ObjectModel;

namespace appBLXgiaothong;

public partial class SessionsPage : ContentPage
{
    private readonly AuthApi _authApi;
    private readonly ObservableCollection<SessionVm> _items = new();

    public SessionsPage(AuthApi authApi)
    {
        _authApi = authApi;
        InitializeComponent();
        SessionsList.ItemsSource = _items;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            var list = await _authApi.GetSessionsAsync();
            _items.Clear();
            foreach (var s in list)
                _items.Add(new SessionVm(s));
        }
        catch (ApiException ex)
        {
            await DisplayAlert("Lỗi", ex.TryGetServerMessage() ?? "Không tải được sessions.", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Lỗi", $"Không tải được sessions: {ex.Message}", "OK");
        }
    }

    private async void OnReloadClicked(object sender, EventArgs e) => await LoadAsync();

    private async void OnRevokeClicked(object sender, EventArgs e)
    {
        if (sender is not Button b || b.CommandParameter is not int id)
            return;

        var ok = await DisplayAlert("Xác nhận", "Thu hồi session này?", "Thu hồi", "Hủy");
        if (!ok) return;

        try
        {
            await _authApi.RevokeSessionAsync(id);
            await LoadAsync();
        }
        catch (ApiException ex)
        {
            await DisplayAlert("Lỗi", ex.TryGetServerMessage() ?? "Thu hồi thất bại.", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Lỗi", $"Thu hồi thất bại: {ex.Message}", "OK");
        }
    }

    private sealed class SessionVm
    {
        public int Id { get; }
        public string Title { get; }
        public string Meta { get; }
        public bool CanRevoke { get; }

        public SessionVm(SessionDto dto)
        {
            Id = dto.Id;
            Title = dto.IsActive ? "Đang hoạt động" : "Đã thu hồi / hết hạn";
            Meta = $"Tạo: {dto.CreatedAt.ToLocalTime():g} • Hết hạn: {dto.ExpiresAt.ToLocalTime():g}";
            CanRevoke = dto.IsActive;
        }
    }
}

