using Microsoft.Extensions.Logging;
using journal_app.Services;

namespace journal_app
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            // Initialize database
            DatabaseHelper.Initialize();

            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                });

            builder.Services.AddMauiBlazorWebView();

#if DEBUG
    		builder.Services.AddBlazorWebViewDeveloperTools();
    		builder.Logging.AddDebug();
#endif

            // Register services
            builder.Services.AddScoped<UserService>();
            builder.Services.AddScoped<JournalService>();
            builder.Services.AddScoped<CategoryService>();
            builder.Services.AddSingleton<PdfExportService>();
            builder.Services.AddSingleton<AppLockService>();

            return builder.Build();
        }
    }
}