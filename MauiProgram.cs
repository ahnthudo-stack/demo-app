using appBLXgiaothong.Api;
using appBLXgiaothong.Services;
using Microsoft.Extensions.Logging;

namespace appBLXgiaothong
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

#if DEBUG
    		builder.Logging.AddDebug();
#endif

            builder.Services.AddSingleton<ITokenStore, SecureTokenStore>();
            builder.Services.AddTransient<AuthenticatedHttpMessageHandler>();

            builder.Services.AddHttpClient<DrivingApiClient>(client =>
            {
                client.BaseAddress = new Uri(ApiConfig.GetBaseUrl());
                client.Timeout = TimeSpan.FromSeconds(30);
            }).AddHttpMessageHandler<AuthenticatedHttpMessageHandler>();

            builder.Services.AddTransient<AuthApi>();
            builder.Services.AddTransient<TrafficSignsApi>();
            builder.Services.AddTransient<ExamApi>();
            builder.Services.AddTransient<ExamHistoryApi>();
            builder.Services.AddTransient<PracticeApi>();
            builder.Services.AddTransient<AccountApi>();
            builder.Services.AddTransient<AdminUsersApi>();
            builder.Services.AddTransient<AuthService>();

            // Pages
            builder.Services.AddTransient<LoginPage>();
            builder.Services.AddTransient<RegisterPage>();
            builder.Services.AddTransient<HomePage>();
            builder.Services.AddTransient<SignsPage>();
            builder.Services.AddTransient<ExamListPage>();
            builder.Services.AddTransient<ExamSessionPage>();
            builder.Services.AddTransient<ExamHistoryPage>();
            builder.Services.AddTransient<ExamResultDetailPage>();
            builder.Services.AddTransient<PracticeMenuPage>();
            builder.Services.AddTransient<PracticeQuizPage>();
            builder.Services.AddTransient<AccountPage>();
            builder.Services.AddTransient<AdminPage>();
            builder.Services.AddTransient<SessionsPage>();
            builder.Services.AddTransient<ChangePasswordPage>();
            builder.Services.AddTransient<LinkGooglePage>();
            builder.Services.AddTransient<ImagePreviewPage>();

            return builder.Build();
        }
    }
}
