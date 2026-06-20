using System;
using appBLXgiaothong.Services;
using Microsoft.Maui.Controls;

namespace appBLXgiaothong;

public partial class RegisterPage : ContentPage
{
    private readonly AuthService _auth;

    public RegisterPage(AuthService auth)
    {
        _auth = auth;
        InitializeComponent();

        var pwd = FindByName("regPassword") as Entry;
        var btn = FindByName("btnToggleRegPassword") as Button;
        if (pwd != null && btn != null)
            btn.Text = pwd.IsPassword ? "Hiện" : "Ẩn";

        var cPwd = FindByName("regConfirmPassword") as Entry;
        var cBtn = FindByName("btnToggleRegConfirm") as Button;
        if (cPwd != null && cBtn != null)
            cBtn.Text = cPwd.IsPassword ? "Hiện" : "Ẩn";
    }

    public async void OnBackToLoginClicked(object sender, TappedEventArgs e)
    {
        await Navigation.PopModalAsync();
    }

    public async void OnBackClicked(object sender, EventArgs e)
    {
        await Navigation.PopModalAsync();
    }

    public async void OnRegisterClicked(object sender, EventArgs e)
    {
        var emailEntry = FindByName("regEmail") as Entry;
        var passwordEntry = FindByName("regPassword") as Entry;
        var confirmEntry = FindByName("regConfirmPassword") as Entry;

        if (emailEntry == null || passwordEntry == null || confirmEntry == null)
        {
            await DisplayAlert("Lỗi", "Lỗi nội bộ: control không tìm thấy.", "OK");
            return;
        }

        if (string.IsNullOrEmpty(emailEntry.Text) || string.IsNullOrEmpty(passwordEntry.Text) || string.IsNullOrEmpty(confirmEntry.Text))
        {
            await DisplayAlert("Lỗi", "Nhập đầy đủ thông tin", "OK");
            return;
        }

        if (passwordEntry.Text != confirmEntry.Text)
        {
            await DisplayAlert("Lỗi", "Mật khẩu và xác nhận mật khẩu không khớp", "OK");
            return;
        }

        try
        {
            // Backend yêu cầu Username (3-50 ký tự). Ở UI hiện tại nhập email => dùng làm username luôn.
            await _auth.RegisterAsync(emailEntry.Text, passwordEntry.Text, emailEntry.Text);
            await DisplayAlert("Thành công", "Đăng ký thành công, vui lòng đăng nhập.", "OK");
            await Navigation.PopModalAsync();
        }
        catch (Api.ApiException ex)
        {
            await DisplayAlert("Lỗi", ex.TryGetServerMessage() ?? "Đăng ký thất bại.", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Lỗi", $"Không thể kết nối API: {ex.Message}", "OK");
        }
    }

    private void OnToggleRegPasswordClicked(object sender, EventArgs e)
    {
        var pwd = FindByName("regPassword") as Entry;
        var btn = FindByName("btnToggleRegPassword") as Button;
        if (pwd == null) return;
        pwd.IsPassword = !pwd.IsPassword;
        if (btn != null) btn.Text = pwd.IsPassword ? "Hiện" : "Ẩn";
    }

    private void OnToggleRegConfirmClicked(object sender, EventArgs e)
    {
        var pwd = FindByName("regConfirmPassword") as Entry;
        var btn = FindByName("btnToggleRegConfirm") as Button;
        if (pwd == null) return;
        pwd.IsPassword = !pwd.IsPassword;
        if (btn != null) btn.Text = pwd.IsPassword ? "Hiện" : "Ẩn";
    }
}