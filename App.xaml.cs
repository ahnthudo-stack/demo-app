using appBLXgiaothong.Api;
using Microsoft.Extensions.DependencyInjection;

namespace appBLXgiaothong;

public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;
    private readonly IServiceProvider _services;
    private readonly ITokenStore _tokenStore;

    public App(IServiceProvider services, ITokenStore tokenStore)
    {
        _services = services;
        Services = services;
        _tokenStore = tokenStore;

        InitializeComponent();

        MainPage = new NavigationPage(new ContentPage
        {
            Content = new Grid
            {
                Children =
                {
                    new ActivityIndicator { IsRunning = true, VerticalOptions = LayoutOptions.Center, HorizontalOptions = LayoutOptions.Center },
                    new Label { Text = "Đang khởi động...", VerticalOptions = LayoutOptions.Center, HorizontalOptions = LayoutOptions.Center, Margin = new Thickness(0,60,0,0) }
                }
            }
        });

        _ = BootstrapAsync();
    }

    private async Task BootstrapAsync()
    {
        try
        {
            var tokens = await _tokenStore.GetAsync();
            var isLoggedIn = tokens != null && !_tokenStore.IsAccessTokenExpiredOrMissing(tokens);

            if (isLoggedIn)
            {
                // Extra safety: verify token works by calling /me once.
                try
                {
                    var accountApi = _services.GetRequiredService<AccountApi>();
                    _ = await accountApi.MeAsync();
                }
                catch
                {
                    await _tokenStore.ClearAsync();
                    isLoggedIn = false;
                }
            }

            MainThread.BeginInvokeOnMainThread(() =>
            {
                if (isLoggedIn)
                    MainPage = new NavigationPage(_services.GetRequiredService<HomePage>());
                else
                    MainPage = new NavigationPage(_services.GetRequiredService<LoginPage>());
            });
        }
        catch
        {
            MainThread.BeginInvokeOnMainThread(() =>
                MainPage = new NavigationPage(_services.GetRequiredService<LoginPage>()));
        }
    }
}