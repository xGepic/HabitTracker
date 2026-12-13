using Habitan.Core;
using Microsoft.Extensions.Logging;

namespace Habitan.App;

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
			});

		builder.Services.AddMauiBlazorWebView();
		builder.Services.AddSingleton(new Tracker(new SystemClock(),
			new SqliteOpLog(Path.Combine(FileSystem.AppDataDirectory, "habitan.db")), DeviceId()));

#if DEBUG
		builder.Services.AddBlazorWebViewDeveloperTools();
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}

	// Names this install in the sync files (ticket 15); made once and kept.
	static string DeviceId()
	{
		var id = Preferences.Get("device", null);
		if (id == null) Preferences.Set("device", id = Guid.NewGuid().ToString("N"));
		return id;
	}
}
