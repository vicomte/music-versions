namespace Jellyfin.Plugin.MusicVersions;

/// <summary>
/// The outcome of applying the settings.
/// </summary>
/// <param name="Hidden">The number of copies hidden across all users.</param>
/// <param name="TracksChanged">The number of tracks updated by this run.</param>
/// <param name="UsersChanged">The number of user updates made by this run.</param>
public sealed record ApplyResult(int Hidden, int TracksChanged, int UsersChanged);
