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
		// HABITAN_DEMO=1: sample data in its own database, never synced, so real data and OneDrive stay untouched.
		var demo = Environment.GetEnvironmentVariable("HABITAN_DEMO") == "1";
		var (clock, log, device) = (new SystemClock(), new SqliteOpLog(Path.Combine(FileSystem.AppDataDirectory, demo ? "habitan-demo.db" : "habitan.db")), DeviceId());
		if (demo && !log.Load().Any()) DemoData.Seed(log, device, clock.Now);
		var tracker = new Tracker(clock, log, device);
		var account = new OneDriveAccount();
		builder.Services.AddSingleton(tracker);
		builder.Services.AddSingleton(account);
		builder.Services.AddSingleton(new SyncService(tracker, log, device, clock, () => demo ? null : account.Store));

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
