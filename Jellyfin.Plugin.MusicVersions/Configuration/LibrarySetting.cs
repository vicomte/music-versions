namespace Jellyfin.Plugin.MusicVersions.Configuration;

/// <summary>
/// The layout chosen for a library.
/// </summary>
public class LibrarySetting
{
    /// <summary>
    /// Gets or sets the library id.
    /// </summary>
    public Guid LibraryId { get; set; }

    /// <summary>
    /// Gets or sets the layout.
    /// </summary>
    public LibraryLayout Layout { get; set; }
}
