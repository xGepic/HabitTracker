using Habitan.Core;

namespace Habitan.App;

public partial class App : Application
{
	readonly SyncService sync;

	public App(SyncService sync)
	{
		InitializeComponent();
		this.sync = sync;
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		var window = new Window(new MainPage()) { Title = "Habitan" };
		window.Resumed += (_, _) => _ = sync.SyncNowAsync(); // back in the foreground counts as opening the app
		return window;
	}
}
