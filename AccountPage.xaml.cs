using appBLXgiaothong.Api;
using appBLXgiaothong.Services;
using Microsoft.Extensions.DependencyInjection;

namespace appBLXgiaothong;

public partial class AccountPage : ContentPage
{
    private readonly AccountApi _accountApi;
    private readonly AuthService _auth;

    public AccountPage(AccountApi accountApi, AuthService auth)
    {
        _accountApi = accountApi;
        _auth = auth;
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            var me = await _accountApi.MeAsync();
            MeLabel.Text = $"{me.Username} • {me.Role}";
            AdminButton.IsVisible = string.Equals(me.Role, "admin", StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            MeLabel.Text = "Không tải được thông tin.";
            AdminButton.IsVisible = false;
        }
    }

    private async void OnSessionsClicked(object sender, EventArgs e)
        => await Navigation.PushAsync(App.Services.GetRequiredService<SessionsPage>());

    private async void OnLinkGoogleClicked(object sender, EventArgs e)
        => await Navigation.PushAsync(App.Services.GetRequiredService<LinkGooglePage>());

    private async void OnChangePasswordClicked(object sender, EventArgs e)
        => await Navigation.PushAsync(App.Services.GetRequiredService<ChangePasswordPage>());

    private async void OnAdminClicked(object sender, EventArgs e)
        => await Navigation.PushAsync(App.Services.GetRequiredService<AdminPage>());

    private async void OnLogoutClicked(object sender, EventArgs e)
    {
        await _auth.LogoutAsync();
        Application.Current!.MainPage = new NavigationPage(App.Services.GetRequiredService<LoginPage>());
    }
}

