namespace Jellyfin.Plugin.MusicVersions;

/// <summary>
/// One copy that would be hidden.
/// </summary>
/// <param name="Hidden">The path of the copy to hide.</param>
/// <param name="Shown">The path of the copy that stays visible.</param>
public sealed record PreviewRow(string Hidden, string Shown);
