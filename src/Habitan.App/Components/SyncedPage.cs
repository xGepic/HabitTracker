using Habitan.Core;
using Microsoft.AspNetCore.Components;

namespace Habitan.App.Components;

/// <summary>
/// A screen that re-reads the Tracker when a sync brings in another device's changes. Only what the page cached is
/// re-read, so a half-written entry or an open editor survives the update.
/// </summary>
public abstract class SyncedPage : ComponentBase, IDisposable
{
    [Inject] protected SyncService Sync { get; set; } = null!;

    protected override void OnInitialized()
    {
        Reload();
        Sync.Merged += OnMerged;
    }

    /// <summary>Re-read whatever this page keeps from the Tracker; called on start and after each merge.</summary>
    protected virtual void Reload() { }

    void OnMerged() => InvokeAsync(() => { Reload(); StateHasChanged(); });

    public virtual void Dispose() => Sync.Merged -= OnMerged;
}
