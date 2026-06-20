using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using appBLXgiaothong.Api;
using appBLXgiaothong.Services;
using Microsoft.Maui.Authentication;
using Microsoft.Extensions.DependencyInjection;

namespace appBLXgiaothong;

public partial class LoginPage : ContentPage
{
    private readonly AuthService _auth;
    private static bool IsGoogleOAuthSupportedOnCurrentPlatform => DeviceInfo.Current.Platform != DevicePlatform.WinUI;

    // --- Thay bằng thông tin app của bạn ---
    const string GOOGLE_CLIENT_ID = "YOUR_GOOGLE_CLIENT_ID";
    const string GOOGLE_REDIRECT_URI = "com.companyname.app:/oauth2redirect"; // ví dụ: custom scheme
    const string GOOGLE_TOKEN_ENDPOINT = "https://oauth2.googleapis.com/token";
    // NOTE: Backend cần id_token (Google ID token), không dùng userinfo access_token.
    // -------------------------------------

    public LoginPage(AuthService auth)
    {
        _auth = auth;
        InitializeComponent();

        var pwd = FindByName("txtPassword") as Entry;
        var btn = FindByName("btnTogglePassword") as Button;
        if (pwd != null && btn != null)
            btn.Text = pwd.IsPassword ? "Hiện" : "Ẩn";

        if (!IsGoogleOAuthSupportedOnCurrentPlatform && btnGoogleLogin != null)
        {
            btnGoogleLogin.IsEnabled = false;
            btnGoogleLogin.Opacity = 0.6;
            btnGoogleLogin.Text = "Google login: chưa hỗ trợ trên Windows (WinUI)";
        }
    }

    public async void OnGoToRegisterClicked(object sender, TappedEventArgs e)
    {
        await Navigation.PushModalAsync(App.Services.GetRequiredService<RegisterPage>());
    }

    public async void OnLoginClicked(object sender, EventArgs e)
    {
        var emailEntry = FindByName("txtEmail") as Entry;
        var passwordEntry = FindByName("txtPassword") as Entry;

        if (emailEntry == null || passwordEntry == null)
        {
            await DisplayAlert("Lỗi", "Lỗi nội bộ: control không tìm thấy.", "OK");
            return;
        }

        if (string.IsNullOrEmpty(emailEntry.Text) || string.IsNullOrEmpty(passwordEntry.Text))
        {
            await DisplayAlert("Lỗi", "Nhập đầy đủ thông tin", "OK");
            return;
        }

        try
        {
            var resp = await _auth.LoginAsync(emailEntry.Text, passwordEntry.Text);
            Application.Current.MainPage = new NavigationPage(App.Services.GetRequiredService<HomePage>());
        }
        catch (ApiException ex)
        {
            await DisplayAlert("Lỗi", ex.TryGetServerMessage() ?? "Đăng nhập thất bại.", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Lỗi", $"Không thể kết nối API: {ex.Message}", "OK");
        }
    }

    public void OnGuestLoginClicked(object sender, EventArgs e)
    {
        Application.Current.MainPage = new NavigationPage(App.Services.GetRequiredService<HomePage>());
    }

    private async void OnGoogleLoginClicked(object sender, EventArgs e)
    {
        if (!IsGoogleOAuthSupportedOnCurrentPlatform)
        {
            await DisplayAlert(
                "Google",
                "Google OAuth bằng WebAuthenticator chưa hỗ trợ trên Windows (WinUI). Vui lòng dùng Android/iOS để đăng nhập Google, hoặc đăng nhập bằng mật khẩu trên Windows.",
                "OK");
            return;
        }

        try
        {
            // PKCE
            var codeVerifier = GenerateCodeVerifier();
            var codeChallenge = CreateCodeChallenge(codeVerifier);

            var scope = Uri.EscapeDataString("openid profile email");
            var authUrl =
                $"https://accounts.google.com/o/oauth2/v2/auth?response_type=code&client_id={GOOGLE_CLIENT_ID}" +
                $"&redirect_uri={Uri.EscapeDataString(GOOGLE_REDIRECT_URI)}&scope={scope}" +
                $"&code_challenge={codeChallenge}&code_challenge_method=S256&access_type=offline&prompt=select_account";

            var callbackUri = new Uri(GOOGLE_REDIRECT_URI);

            var authResult = await WebAuthenticator.Default.AuthenticateAsync(new Uri(authUrl), callbackUri);

            // lấy code trả về (Auth Code)
            string code = null;
            if (authResult?.Properties != null)
            {
                authResult.Properties.TryGetValue("code", out code);
                if (string.IsNullOrEmpty(code))
                {
                    // với một số nền tảng key có thể khác
                    authResult.Properties.TryGetValue("authorization_code", out code);
                }
            }

            if (string.IsNullOrEmpty(code))
            {
                await DisplayAlert("Google", "Không nhận được authorization code.", "OK");
                return;
            }

            // Trao đổi code lấy token
            var tokenResponse = await ExchangeGoogleCodeForTokensAsync(code, codeVerifier);
            if (tokenResponse == null || !tokenResponse.TryGetValue("id_token", out var idToken) || string.IsNullOrWhiteSpace(idToken))
            {
                await DisplayAlert("Google", "Không lấy được Google id_token.", "OK");
                return;
            }

            try
            {
                var resp = await _auth.LoginGoogleAsync(idToken);
                Application.Current.MainPage = new NavigationPage(App.Services.GetRequiredService<HomePage>());
            }
            catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
            {
                var choice = await DisplayActionSheet(
                    "Google chưa được liên kết. Bạn muốn?",
                    "Hủy",
                    null,
                    "Tạo tài khoản mới bằng Google",
                    "Đăng nhập mật khẩu để Link Google");

                if (choice == "Tạo tài khoản mới bằng Google")
                {
                    var resp = await _auth.RegisterGoogleAsync(idToken);
                    Application.Current.MainPage = new NavigationPage(App.Services.GetRequiredService<HomePage>());
                }
                else if (choice == "Đăng nhập mật khẩu để Link Google")
                {
                    await DisplayAlert("Hướng dẫn", "Hãy đăng nhập bằng mật khẩu trước, sau đó vào phần Cài đặt để Link Google.", "OK");
                }
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Google", $"Lỗi: {ex.Message}", "OK");
        }
    }

    private async void OnFacebookLoginClicked(object sender, EventArgs e)
        => await DisplayAlert("Facebook", "Chưa tích hợp Facebook. Hiện app dùng Password + Google (id_token) theo backend.", "OK");

    // --- Helpers ---

    private static string GenerateCodeVerifier()
    {
        using var rng = RandomNumberGenerator.Create();
        var bytes = new byte[32];
        rng.GetBytes(bytes);
        return Base64UrlEncode(bytes);
    }

    private static string CreateCodeChallenge(string codeVerifier)
    {
        using var sha = SHA256.Create();
        var challengeBytes = sha.ComputeHash(Encoding.ASCII.GetBytes(codeVerifier));
        return Base64UrlEncode(challengeBytes);
    }

    private static string Base64UrlEncode(byte[] arg)
    {
        return Convert.ToBase64String(arg)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private async Task<Dictionary<string, string>?> ExchangeGoogleCodeForTokensAsync(string code, string codeVerifier)
    {
        var http = new HttpClient();
        var pairs = new Dictionary<string, string>
        {
            { "code", code },
            { "client_id", GOOGLE_CLIENT_ID },
            { "redirect_uri", GOOGLE_REDIRECT_URI },
            { "grant_type", "authorization_code" },
            { "code_verifier", codeVerifier }
            // For mobile apps do NOT include client_secret in public clients
        };

        var content = new FormUrlEncodedContent(pairs);
        var resp = await http.PostAsync(GOOGLE_TOKEN_ENDPOINT, content);
        if (!resp.IsSuccessStatusCode) return null;

        var json = await resp.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var result = new Dictionary<string, string>();
        foreach (var prop in root.EnumerateObject())
        {
            result[prop.Name] = prop.Value.GetString() ?? string.Empty;
        }
        return result;
    }

    private void OnTogglePasswordClicked(object sender, EventArgs e)
    {
        var pwd = FindByName("txtPassword") as Entry;
        var btn = FindByName("btnTogglePassword") as Button;
        if (pwd == null) return;

        pwd.IsPassword = !pwd.IsPassword;
        if (btn != null)
            btn.Text = pwd.IsPassword ? "Hiện" : "Ẩn";
    }
}