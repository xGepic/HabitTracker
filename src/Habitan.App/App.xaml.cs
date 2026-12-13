using Habitan.Core;

namespace Habitan.App;

public partial class App : Application
{
	readonly SyncService sync;
	readonly OneDriveAccount account;

	public App(SyncService sync, OneDriveAccount account)
	{
		InitializeComponent();
		(this.sync, this.account) = (sync, account);
	}

	async Task ResumeAsync()
	{
		await account.TrySilentAsync(); // started offline: sign in from the cache now
		await sync.SyncNowAsync();
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		var window = new Window(new MainPage()) { Title = "Habitan" };
		window.Resumed += (_, _) => _ = ResumeAsync(); // back in the foreground counts as opening the app
		return window;
	}
}
