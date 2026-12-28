using Habitan.Core;
using Microsoft.AspNetCore.Components;

namespace Habitan.App.Components;

/// <summary>
/// A screen that re-reads the Tracker when a sync brings in another device's changes, or when something outside the
/// page changes it (the bell's check-off and Mood). Only what the page cached is re-read, so a half-written entry or an
/// open editor survives the update.
/// </summary>
public abstract class SyncedPage : ComponentBase, IDisposable
{
    [Inject] protected SyncService Sync { get; set; } = null!;
    [Inject] Tracker Changes { get; set; } = null!;

    protected override void OnInitialized()
    {
        Reload();
        Sync.Merged += OnMerged;
        Changes.Changed += OnMerged; // also fires for the page's own changes: re-reading twice is harmless
    }

    /// <summary>Re-read whatever this page keeps from the Tracker; called on start, after each merge and after each change.</summary>
    protected virtual void Reload() { }

    void OnMerged() => InvokeAsync(() => { Reload(); StateHasChanged(); });

    public virtual void Dispose()
    {
        Sync.Merged -= OnMerged;
        Changes.Changed -= OnMerged;
        GC.SuppressFinalize(this);
    }
}
