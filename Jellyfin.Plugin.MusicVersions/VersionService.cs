using Jellyfin.Data.Enums;
using Jellyfin.Plugin.MusicVersions.Configuration;
using MediaBrowser.Controller.Dto;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Audio;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Entities;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.MusicVersions;

/// <summary>
/// Hides losing copies by tagging them with a per-user tag that is in that user's blocked tags.
/// Tags are per user, not per profile, because parental controls can give two users with the
/// same profile different winners.
/// </summary>
/// <param name="libraryManager">The library manager.</param>
/// <param name="userManager">The user manager.</param>
/// <param name="logger">The logger.</param>
public sealed class VersionService(ILibraryManager libraryManager, IUserManager userManager, ILogger<VersionService> logger) : IDisposable
{
    /// <summary>
    /// The start of every tag the plugin adds. Lowercase letters and digits only, because Jellyfin
    /// normalizes everything else when comparing tags.
    /// </summary>
    public const string TagPrefix = "musicversionshide";

    private readonly SemaphoreSlim _lock = new(1, 1);

    /// <summary>
    /// Gets the tag that hides a track from a user.
    /// </summary>
    /// <param name="userId">The user id.</param>
    /// <returns>The tag.</returns>
    public static string TagFor(Guid userId) => TagPrefix + userId.ToString("N");

    private static bool IsOurs(string tag) => tag.StartsWith(TagPrefix, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Works out what the given settings would hide, without changing anything.
    /// </summary>
    /// <param name="config">The settings, which need not be saved.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The copies that would be hidden.</returns>
    public IReadOnlyList<Decision> Preview(PluginConfiguration config, CancellationToken cancellationToken)
        => config.Enabled ? Plan(config, LoadAudio(), cancellationToken) : [];

    /// <summary>
    /// Hides and reveals copies to match the saved settings. Removes everything the plugin added if it is turned off.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>What was changed.</returns>
    public async Task<ApplyResult> ApplyAsync(CancellationToken cancellationToken)
    {
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var config = Plugin.Instance!.Configuration;
            var audio = LoadAudio();
            var decisions = config.Enabled ? Plan(config, audio, cancellationToken) : [];
            var wanted = decisions.ToLookup(d => d.Hidden.Id, d => TagFor(d.UserId));
            var active = config.Enabled
                ? config.Users.Where(u => u.Profile != QualityProfile.None).Select(u => u.UserId).ToHashSet()
                : [];

            // At every step a song must keep a visible copy: stop blocking first, reveal new
            // winners before hiding losers, and start blocking last.
            var users = await SetBlockedTagsAsync(id => active.Contains(id), addMissing: false).ConfigureAwait(false);
            var changed = new HashSet<Guid>();
            foreach (var hide in new[] { false, true })
            {
                foreach (var item in audio)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var target = wanted[item.Id].ToHashSet(StringComparer.OrdinalIgnoreCase);
                    if (await UpdateTagsAsync(item, target, hide, cancellationToken).ConfigureAwait(false))
                    {
                        changed.Add(item.Id);
                    }
                }
            }

            users += await SetBlockedTagsAsync(id => active.Contains(id), addMissing: true).ConfigureAwait(false);
            var result = new ApplyResult(decisions.Count, changed.Count, users);
            logger.LogInformation(
                "Music versions: {Hidden} copies hidden, {Tracks} tracks and {Users} users updated",
                result.Hidden,
                result.TracksChanged,
                result.UsersChanged);
            return result;
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <inheritdoc />
    public void Dispose() => _lock.Dispose();

    private List<Audio> LoadAudio()
        => libraryManager.GetItemList(new InternalItemsQuery
        {
            IncludeItemTypes = [BaseItemKind.Audio],
            Recursive = true,
            DtoOptions = new DtoOptions(false)
        }).OfType<Audio>().ToList();

    private IReadOnlyList<Decision> Plan(PluginConfiguration config, List<Audio> audio, CancellationToken cancellationToken)
    {
        var listeners = new List<Listener>();
        foreach (var setting in config.Users.Where(u => u.Profile != QualityProfile.None))
        {
            if (userManager.GetUserById(setting.UserId) is not { } user)
            {
                continue;
            }

            // Ask what the user could see without our tags, so a copy hidden from them for another
            // reason, such as parental controls, can never be picked as the winner.
            var query = new InternalItemsQuery(user) { IncludeItemTypes = [BaseItemKind.Audio], Recursive = true };
            query.ExcludeInheritedTags = query.ExcludeInheritedTags.Where(t => !IsOurs(t)).ToArray();
            listeners.Add(new Listener(setting.UserId, setting.Profile, libraryManager.GetItemIds(query).ToHashSet()));
        }

        if (listeners.Count == 0)
        {
            return [];
        }

        var included = new HashSet<Guid>();
        foreach (var library in libraryManager.GetVirtualFolders().Where(f => f.CollectionType == CollectionTypeOptions.music))
        {
            var id = Guid.Parse(library.ItemId);
            var layout = config.Libraries.FirstOrDefault(l => l.LibraryId == id)?.Layout ?? LibraryLayout.OneFolderPerAlbum;
            if (layout == LibraryLayout.OneFolderPerAlbum)
            {
                // Not GetItemIds: it does not resolve a library's ParentId and finds nothing.
                included.UnionWith(libraryManager.GetItemList(new InternalItemsQuery
                {
                    ParentId = id,
                    IncludeItemTypes = [BaseItemKind.Audio],
                    Recursive = true,
                    DtoOptions = new DtoOptions(false)
                }).Select(i => i.Id));
            }
        }

        cancellationToken.ThrowIfCancellationRequested();
        var byId = audio.ToDictionary(a => a.Id);
        var tracks = audio
            .Where(a => included.Contains(a.Id))
            .Select(a => (Audio: a, Album: a.AlbumEntity))
            .Where(a => a.Album is not null)
            .Select(a => new Track(
                a.Audio.Id,
                a.Album.Id,
                a.Audio.Album,
                a.Audio.AlbumArtists is [var artist, ..] ? artist : null,
                a.Audio.ParentIndexNumber,
                a.Audio.IndexNumber,
                a.Audio.Name,
                a.Audio.RunTimeTicks,
                a.Audio.Path,
                a.Audio.Size));

        return Planner.Plan(tracks, listeners, id => GetQuality(byId[id]));
    }

    private static AudioQuality? GetQuality(Audio audio)
    {
        var stream = audio.GetMediaStreams().FirstOrDefault(s => s.Type == MediaStreamType.Audio);
        return stream is null
            ? null
            : new AudioQuality(
                Planner.IsLossless(stream.Codec),
                stream.BitDepth ?? 0,
                stream.SampleRate ?? 0,
                stream.BitRate ?? audio.TotalBitrate ?? 0);
    }

    private async Task<bool> UpdateTagsAsync(Audio listed, HashSet<string> wanted, bool hide, CancellationToken cancellationToken)
    {
        if (!NeedsChange(listed.Tags, wanted, hide))
        {
            return false;
        }

        // Saving writes every field, so change the server's full copy and not the query result.
        if (libraryManager.GetItemById(listed.Id) is not Audio item || !NeedsChange(item.Tags, wanted, hide))
        {
            return false;
        }

        item.Tags = hide
            ? item.Tags.Union(wanted, StringComparer.OrdinalIgnoreCase).ToArray()
            : item.Tags.Where(t => !IsOurs(t) || wanted.Contains(t)).ToArray();
        await libraryManager.UpdateItemAsync(item, item.GetParent(), ItemUpdateType.None, cancellationToken).ConfigureAwait(false);
        return true;
    }

    private static bool NeedsChange(string[] tags, HashSet<string> wanted, bool hide)
        => hide
            ? wanted.Except(tags, StringComparer.OrdinalIgnoreCase).Any()
            : tags.Any(t => IsOurs(t) && !wanted.Contains(t));

    private async Task<int> SetBlockedTagsAsync(Func<Guid, bool> isActive, bool addMissing)
    {
        var changed = 0;
        foreach (var user in userManager.GetUsers().ToList())
        {
            var policy = userManager.GetUserDto(user).Policy;
            var current = policy.BlockedTags ?? [];
            var own = TagFor(user.Id);
            var keepOwn = isActive(user.Id);
            var updated = current.Where(t => !IsOurs(t) || (keepOwn && t == own)).ToList();
            if (addMissing && keepOwn && !updated.Contains(own))
            {
                updated.Add(own);
            }

            if (!updated.SequenceEqual(current))
            {
                policy.BlockedTags = updated.ToArray();
                await userManager.UpdatePolicyAsync(user.Id, policy).ConfigureAwait(false);
                changed++;
            }
        }

        return changed;
    }
}
