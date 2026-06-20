using appBLXgiaothong.Api;
using Microsoft.Extensions.DependencyInjection;

namespace appBLXgiaothong;

public partial class HomePage : ContentPage
{
    private readonly AccountApi _accountApi;
    private readonly ITokenStore _tokenStore;

    public HomePage(AccountApi accountApi, ITokenStore tokenStore)
    {
        _accountApi = accountApi;
        _tokenStore = tokenStore;
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        try
        {
            var tokens = await _tokenStore.GetAsync();
            if (tokens == null || _tokenStore.IsAccessTokenExpiredOrMissing(tokens))
            {
                EmailLabel.Text = "Khách";
                return;
            }

            var me = await _accountApi.MeAsync();
            EmailLabel.Text = string.IsNullOrWhiteSpace(me.FullName) ? me.Username : me.FullName;
        }
        catch
        {
            // If API fails (network), keep app usable.
            EmailLabel.Text = "Người dùng";
        }
    }

    // --- CÁC HÀM XỬ LÝ SỰ KIỆN CHO GIAO DIỆN MỚI ---

    private async void OnTheoryClicked(object sender, TappedEventArgs e)
    {
        await Navigation.PushAsync(App.Services.GetRequiredService<PracticeMenuPage>());
    }

    private async void OnExamSetClicked(object sender, TappedEventArgs e)
    {
        await Navigation.PushAsync(App.Services.GetRequiredService<ExamListPage>());
    }

    private async void OnSignsClicked(object sender, TappedEventArgs e)
    {
        await Navigation.PushAsync(App.Services.GetRequiredService<SignsPage>());
    }

    private async void OnSituationsClicked(object sender, TappedEventArgs e)
    {
        var page = App.Services.GetRequiredService<PracticeQuizPage>();
        await page.LoadByCategoryAsync(7, "B2");
        await Navigation.PushAsync(page);
    }

    private async void OnCriticalClicked(object sender, TappedEventArgs e)
    {
        await Navigation.PushAsync(App.Services.GetRequiredService<PracticeMenuPage>());
    }

    private async void OnWrongQuestionsClicked(object sender, TappedEventArgs e)
    {
        await Navigation.PushAsync(App.Services.GetRequiredService<PracticeMenuPage>());
    }

    private async void OnTipsClicked(object sender, TappedEventArgs e)
    {
        await Navigation.PushAsync(App.Services.GetRequiredService<PracticeMenuPage>());
    }

    private async void OnAccountClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(App.Services.GetRequiredService<AccountPage>());
    }
}