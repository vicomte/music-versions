namespace Jellyfin.Plugin.MusicVersions;

/// <summary>
/// A user whose copies are being chosen.
/// </summary>
/// <param name="UserId">The user id.</param>
/// <param name="Profile">The user's preference.</param>
/// <param name="Visible">The tracks the user may see when the plugin's own tags are ignored.</param>
public sealed record Listener(Guid UserId, QualityProfile Profile, IReadOnlySet<Guid> Visible);
