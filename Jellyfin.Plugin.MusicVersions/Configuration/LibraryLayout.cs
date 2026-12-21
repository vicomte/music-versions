namespace Jellyfin.Plugin.MusicVersions.Configuration;

/// <summary>
/// How the versions of an album are stored in a library.
/// </summary>
public enum LibraryLayout
{
    /// <summary>
    /// All formats of an album share its folder: compare copies within each album.
    /// </summary>
    OneFolderPerAlbum,

    /// <summary>
    /// Each format has its own album folder. Not implemented yet, so these libraries are skipped.
    /// </summary>
    SeparateFolders,

    /// <summary>
    /// Show every copy in this library.
    /// </summary>
    Off
}
