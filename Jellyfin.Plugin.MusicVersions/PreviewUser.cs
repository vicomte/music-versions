namespace Jellyfin.Plugin.MusicVersions;

/// <summary>
/// What would be hidden from one user.
/// </summary>
/// <param name="UserId">The user id.</param>
/// <param name="Total">The number of copies that would be hidden.</param>
/// <param name="Rows">The first of those copies.</param>
public sealed record PreviewUser(Guid UserId, int Total, IReadOnlyList<PreviewRow> Rows);
