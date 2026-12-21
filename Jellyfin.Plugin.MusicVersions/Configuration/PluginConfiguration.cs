using System.Diagnostics.CodeAnalysis;
using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.MusicVersions.Configuration;

/// <summary>
/// The plugin settings.
/// </summary>
[SuppressMessage("Performance", "CA1819:Properties should not return arrays", Justification = "Settings are saved with the XML serializer.")]
public class PluginConfiguration : BasePluginConfiguration
{
    /// <summary>
    /// Gets or sets a value indicating whether copies are hidden.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Gets or sets the library settings. Music libraries without one use <see cref="LibraryLayout.OneFolderPerAlbum"/>.
    /// </summary>
    public LibrarySetting[] Libraries { get; set; } = [];

    /// <summary>
    /// Gets or sets the user settings. Users without one see every copy.
    /// </summary>
    public UserSetting[] Users { get; set; } = [];
}
