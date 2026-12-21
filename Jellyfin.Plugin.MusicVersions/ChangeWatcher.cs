using Jellyfin.Data.Events;
using Jellyfin.Database.Implementations.Entities;
using MediaBrowser.Controller.Entities.Audio;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Plugins;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.MusicVersions;

/// <summary>
/// Picks winners again when music, users or settings change outside a full scan. Otherwise deleting
/// a winner would leave the other copy hidden until the next scan. Our own writes raise these events
/// too, which costs one extra run that finds nothing to change.
/// </summary>
public sealed class ChangeWatcher : IHostedService, IDisposable
{
    private static readonly TimeSpan QuietPeriod = TimeSpan.FromSeconds(10);

    private readonly ILibraryManager _libraryManager;
    private readonly IUserManager _userManager;
    private readonly VersionService _service;
    private readonly ILogger<ChangeWatcher> _logger;
    private readonly CancellationTokenSource _stopping = new();
    private readonly Timer _timer;

    /// <summary>
    /// Initializes a new instance of the <see cref="ChangeWatcher"/> class.
    /// </summary>
    /// <param name="libraryManager">The library manager.</param>
    /// <param name="userManager">The user manager.</param>
    /// <param name="service">The version service.</param>
    /// <param name="logger">The logger.</param>
    public ChangeWatcher(ILibraryManager libraryManager, IUserManager userManager, VersionService service, ILogger<ChangeWatcher> logger)
    {
        _libraryManager = libraryManager;
        _userManager = userManager;
        _service = service;
        _logger = logger;
        _timer = new Timer(_ => _ = RunAsync());
    }

    /// <inheritdoc />
    public Task StartAsync(CancellationToken cancellationToken)
    {
        _libraryManager.ItemAdded += OnItemChanged;
        _libraryManager.ItemUpdated += OnItemChanged;
        _libraryManager.ItemRemoved += OnItemChanged;
        _userManager.OnUserUpdated += OnUserUpdated;
        Plugin.Instance!.ConfigurationChanged += OnConfigurationChanged;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken)
    {
        _libraryManager.ItemAdded -= OnItemChanged;
        _libraryManager.ItemUpdated -= OnItemChanged;
        _libraryManager.ItemRemoved -= OnItemChanged;
        _userManager.OnUserUpdated -= OnUserUpdated;
        Plugin.Instance!.ConfigurationChanged -= OnConfigurationChanged;
        return _stopping.CancelAsync();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _timer.Dispose();
        _stopping.Dispose();
    }

    private void OnItemChanged(object? sender, ItemChangeEventArgs e)
    {
        if (e.Item is Audio)
        {
            Schedule();
        }
    }

    private void OnUserUpdated(object? sender, GenericEventArgs<User> e) => Schedule();

    private void OnConfigurationChanged(object? sender, BasePluginConfiguration e) => Schedule();

    private void Schedule()
    {
        if (!_stopping.IsCancellationRequested)
        {
            _timer.Change(QuietPeriod, Timeout.InfiniteTimeSpan);
        }
    }

    private async Task RunAsync()
    {
        try
        {
            if (_libraryManager.IsScanRunning)
            {
                // A finished scan runs the post-scan task, but a cancelled one does not.
                Schedule();
                return;
            }

            await _service.ApplyAsync(_stopping.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not update music versions");
        }
    }
}
