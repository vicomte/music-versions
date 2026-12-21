namespace Jellyfin.Plugin.MusicVersions;

/// <summary>
/// A copy to hide from a user.
/// </summary>
/// <param name="UserId">The user id.</param>
/// <param name="Hidden">The copy to hide.</param>
/// <param name="Shown">The better copy that stays visible.</param>
public sealed record Decision(Guid UserId, Track Hidden, Track Shown);
