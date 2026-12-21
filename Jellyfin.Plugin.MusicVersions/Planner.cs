using System.Text.RegularExpressions;

namespace Jellyfin.Plugin.MusicVersions;

/// <summary>
/// Decides which copies to hide. Has no side effects, so preview and apply share it.
/// </summary>
public static partial class Planner
{
    private static readonly long Tolerance = TimeSpan.FromSeconds(3).Ticks;

    private static readonly HashSet<string> LosslessCodecs = new(StringComparer.OrdinalIgnoreCase)
    {
        "flac", "alac", "ape", "wavpack", "tta", "tak", "mlp", "truehd", "shorten", "wmalossless", "als", "mp4als"
    };

    /// <summary>
    /// Gets whether a codec is lossless. The file extension is not enough, as .m4a can hold ALAC or AAC.
    /// </summary>
    /// <param name="codec">The codec name reported by ffprobe.</param>
    /// <returns><c>true</c> if the codec is lossless.</returns>
    public static bool IsLossless(string? codec)
        => codec is not null
            && (LosslessCodecs.Contains(codec)
                || codec.StartsWith("pcm_", StringComparison.OrdinalIgnoreCase)
                || codec.StartsWith("dsd_", StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Groups copies of the same song within one album. Songs with a single copy are left out.
    /// </summary>
    /// <param name="tracks">The tracks to group.</param>
    /// <returns>The groups, each with at least two copies.</returns>
    public static IEnumerable<IReadOnlyList<Track>> GroupCopies(IEnumerable<Track> tracks)
    {
        var songs = tracks
            // Without all of these there is not enough evidence that two files are the same song.
            .Where(t => t.Number.HasValue && t.RunTimeTicks > 0 && !string.IsNullOrWhiteSpace(t.Title))
            .GroupBy(t => (
                t.AlbumId,
                Album: Normalize(t.AlbumName),
                Artist: Normalize(t.AlbumArtist),
                Disc: t.Disc ?? 1,
                t.Number,
                Title: Normalize(t.Title)));

        foreach (var song in songs)
        {
            var copies = new List<Track>();
            foreach (var track in song.OrderBy(t => t.RunTimeTicks).ThenBy(t => t.Path, StringComparer.Ordinal))
            {
                if (copies.Count > 0 && track.RunTimeTicks - copies[0].RunTimeTicks > Tolerance)
                {
                    if (copies.Count > 1)
                    {
                        yield return copies;
                    }

                    copies = [];
                }

                copies.Add(track);
            }

            if (copies.Count > 1)
            {
                yield return copies;
            }
        }
    }

    /// <summary>
    /// Picks a winner in every group for every listener.
    /// </summary>
    /// <param name="tracks">The tracks to consider.</param>
    /// <param name="listeners">The users to choose for.</param>
    /// <param name="qualityOf">Gets the quality of a track. Only called for tracks that have another copy.</param>
    /// <returns>The copies to hide.</returns>
    public static IReadOnlyList<Decision> Plan(
        IEnumerable<Track> tracks,
        IReadOnlyList<Listener> listeners,
        Func<Guid, AudioQuality?> qualityOf)
    {
        var decisions = new List<Decision>();
        foreach (var group in GroupCopies(tracks))
        {
            // Copies that have not been probed yet neither win nor get hidden.
            var copies = group
                .Select(t => (Track: t, Quality: qualityOf(t.Id)))
                .Where(c => c.Quality is not null)
                .Select(c => (c.Track, Quality: c.Quality!))
                .ToList();

            foreach (var listener in listeners.Where(l => l.Profile != QualityProfile.None))
            {
                var ranked = Rank(copies.Where(c => listener.Visible.Contains(c.Track.Id)), listener.Profile).ToList();
                decisions.AddRange(ranked.Skip(1).Select(loser => new Decision(listener.UserId, loser, ranked[0])));
            }
        }

        return decisions;
    }

    private static IEnumerable<Track> Rank(IEnumerable<(Track Track, AudioQuality Quality)> copies, QualityProfile profile)
    {
        var ranked = profile == QualityProfile.SmallestFiles
            ? copies.OrderBy(c => c.Track.Size ?? EstimateSize(c.Track, c.Quality))
            : copies
                .OrderByDescending(c => c.Quality.Lossless)
                .ThenByDescending(c => c.Quality.Lossless ? c.Quality.BitDepth : 0)
                .ThenByDescending(c => c.Quality.Lossless ? c.Quality.SampleRate : 0)
                .ThenByDescending(c => c.Quality.Bitrate);

        // The path keeps the winner stable between runs when copies are otherwise equal.
        return ranked.ThenBy(c => c.Track.Path, StringComparer.Ordinal).Select(c => c.Track);
    }

    private static long EstimateSize(Track track, AudioQuality quality)
        => (long)(quality.Bitrate / 8.0 * TimeSpan.FromTicks(track.RunTimeTicks ?? 0).TotalSeconds);

    private static string Normalize(string? value)
        => Whitespace().Replace(value ?? string.Empty, " ").Trim().ToUpperInvariant();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
