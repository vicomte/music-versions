namespace Jellyfin.Plugin.MusicVersions;

/// <summary>
/// The details of a music file that decide whether it is a copy of another.
/// </summary>
/// <param name="Id">The item id.</param>
/// <param name="AlbumId">The id of the album item that holds the track.</param>
/// <param name="AlbumName">The album tag.</param>
/// <param name="AlbumArtist">The first album artist tag.</param>
/// <param name="Disc">The disc number.</param>
/// <param name="Number">The track number.</param>
/// <param name="Title">The title.</param>
/// <param name="RunTimeTicks">The length in ticks.</param>
/// <param name="Path">The file path.</param>
/// <param name="Size">The file size in bytes.</param>
public sealed record Track(
    Guid Id,
    Guid AlbumId,
    string? AlbumName,
    string? AlbumArtist,
    int? Disc,
    int? Number,
    string? Title,
    long? RunTimeTicks,
    string Path,
    long? Size);
