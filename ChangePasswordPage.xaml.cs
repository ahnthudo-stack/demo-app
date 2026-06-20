using appBLXgiaothong.Api;
using appBLXgiaothong.Services;
using Microsoft.Extensions.DependencyInjection;

namespace appBLXgiaothong;

public partial class ChangePasswordPage : ContentPage
{
    private readonly AccountApi _accountApi;
    private readonly AuthService _auth;

    public ChangePasswordPage(AccountApi accountApi, AuthService auth)
    {
        _accountApi = accountApi;
        _auth = auth;
        InitializeComponent();
    }

    private async void OnChangeClicked(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(CurrentPwd.Text) || string.IsNullOrWhiteSpace(NewPwd.Text))
        {
            await DisplayAlert("Lỗi", "Nhập đầy đủ mật khẩu.", "OK");
            return;
        }

        try
        {
            var resp = await _accountApi.ChangePasswordAsync(CurrentPwd.Text, NewPwd.Text);
            await DisplayAlert("Thành công", resp.Message, "OK");
            await _auth.LogoutAsync();
            Application.Current!.MainPage = new NavigationPage(App.Services.GetRequiredService<LoginPage>());
        }
        catch (ApiException ex)
        {
            await DisplayAlert("Lỗi", ex.TryGetServerMessage() ?? "Đổi mật khẩu thất bại.", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Lỗi", $"Đổi mật khẩu thất bại: {ex.Message}", "OK");
        }
    }
}

