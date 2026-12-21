namespace Jellyfin.Plugin.MusicVersions;

/// <summary>
/// How a user wants copies of the same song ranked.
/// </summary>
public enum QualityProfile
{
    /// <summary>
    /// Show every copy, as Jellyfin does without the plugin.
    /// </summary>
    None,

    /// <summary>
    /// Prefer lossless files, then higher quality.
    /// </summary>
    BestQuality,

    /// <summary>
    /// Prefer the smallest file.
    /// </summary>
    SmallestFiles
}
