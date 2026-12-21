using MediaBrowser.Controller.Library;

namespace Jellyfin.Plugin.MusicVersions;

/// <summary>
/// Picks winners again after every full library scan.
/// </summary>
/// <param name="service">The version service.</param>
public class PostScanTask(VersionService service) : ILibraryPostScanTask
{
    /// <inheritdoc />
    public Task Run(IProgress<double> progress, CancellationToken cancellationToken) => service.ApplyAsync(cancellationToken);
}
