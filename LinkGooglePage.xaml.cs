using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using appBLXgiaothong.Api;
using appBLXgiaothong.Services;

namespace appBLXgiaothong;

public partial class LinkGooglePage : ContentPage
{
    private readonly AuthService _auth;
    private static bool IsGoogleOAuthSupportedOnCurrentPlatform => DeviceInfo.Current.Platform != DevicePlatform.WinUI;

    // Cần set đúng theo Google OAuth client của bạn
    private const string GOOGLE_CLIENT_ID = "413041521506-uuph7svt8q8p44n735k191eenhk7ba7k.apps.googleusercontent.com";
    private const string GOOGLE_REDIRECT_URI = "https://localhost:7023/signin-google";
    private const string GOOGLE_TOKEN_ENDPOINT = "https://oauth2.googleapis.com/token";

    public LinkGooglePage(AuthService auth)
    {
        _auth = auth;
        InitializeComponent();

        if (!IsGoogleOAuthSupportedOnCurrentPlatform && btnLinkGoogle != null)
        {
            btnLinkGoogle.IsEnabled = false;
            btnLinkGoogle.Opacity = 0.6;
            btnLinkGoogle.Text = "Link Google: chưa hỗ trợ trên Windows (WinUI)";
        }
    }

    private async void OnLinkClicked(object sender, EventArgs e)
    {
        if (!IsGoogleOAuthSupportedOnCurrentPlatform)
        {
            await DisplayAlert(
                "Google",
                "Link Google bằng WebAuthenticator chưa hỗ trợ trên Windows (WinUI). Vui lòng thao tác này trên Android/iOS.",
                "OK");
            return;
        }

        try
        {
            var idToken = await GetGoogleIdTokenAsync();
            if (string.IsNullOrWhiteSpace(idToken))
            {
                await DisplayAlert("Google", "Không lấy được id_token.", "OK");
                return;
            }

            await _auth.LinkGoogleAsync(idToken);
            await DisplayAlert("Thành công", "Đã link Google.", "OK");
        }
        catch (ApiException ex)
        {
            await DisplayAlert("Lỗi", ex.TryGetServerMessage() ?? "Link Google thất bại.", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Lỗi", ex.Message, "OK");
        }
    }

    private async Task<string?> GetGoogleIdTokenAsync()
    {
        var codeVerifier = GenerateCodeVerifier();
        var codeChallenge = CreateCodeChallenge(codeVerifier);
        var scope = Uri.EscapeDataString("openid profile email");
        var authUrl =
            $"https://accounts.google.com/o/oauth2/v2/auth?response_type=code&client_id={GOOGLE_CLIENT_ID}" +
            $"&redirect_uri={Uri.EscapeDataString(GOOGLE_REDIRECT_URI)}&scope={scope}" +
            $"&code_challenge={codeChallenge}&code_challenge_method=S256&access_type=offline&prompt=select_account";

        var callbackUri = new Uri(GOOGLE_REDIRECT_URI);
        var authResult = await Microsoft.Maui.Authentication.WebAuthenticator.Default.AuthenticateAsync(new Uri(authUrl), callbackUri);

        authResult.Properties.TryGetValue("code", out var code);
        if (string.IsNullOrWhiteSpace(code))
            return null;

        var tokenResponse = await ExchangeGoogleCodeForTokensAsync(code, codeVerifier);
        if (tokenResponse == null || !tokenResponse.TryGetValue("id_token", out var idToken))
            return null;

        return idToken;
    }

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
        => Convert.ToBase64String(arg).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static async Task<Dictionary<string, string>?> ExchangeGoogleCodeForTokensAsync(string code, string codeVerifier)
    {
        var http = new HttpClient();
        var pairs = new Dictionary<string, string>
        {
            { "code", code },
            { "client_id", GOOGLE_CLIENT_ID },
            { "redirect_uri", GOOGLE_REDIRECT_URI },
            { "grant_type", "authorization_code" },
            { "code_verifier", codeVerifier }
        };

        var resp = await http.PostAsync(GOOGLE_TOKEN_ENDPOINT, new FormUrlEncodedContent(pairs));
        if (!resp.IsSuccessStatusCode) return null;

        var json = await resp.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        var result = new Dictionary<string, string>();
        foreach (var prop in doc.RootElement.EnumerateObject())
            result[prop.Name] = prop.Value.GetString() ?? string.Empty;
        return result;
    }
}

