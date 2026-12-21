using Xunit;

namespace Jellyfin.Plugin.MusicVersions.Tests;

public class PlannerTests
{
    private static readonly Guid Album = Guid.NewGuid();
    private static readonly Guid User = Guid.NewGuid();
    private readonly Dictionary<Guid, AudioQuality?> _quality = [];

    private static AudioQuality Flac(int bitrate = 900_000, int depth = 16, int rate = 44100) => new(true, depth, rate, bitrate);

    private static AudioQuality Mp3(int kbps) => new(false, 0, 44100, kbps * 1000);

    private Track Add(string path, AudioQuality? quality, int? number = 1, string? title = "Song", double seconds = 200, int? disc = null, Guid? album = null, string albumName = "Album", long? size = null)
    {
        var track = new Track(Guid.NewGuid(), album ?? Album, albumName, "Artist", disc, number, title, TimeSpan.FromSeconds(seconds).Ticks, path, size);
        _quality[track.Id] = quality;
        return track;
    }

    private IReadOnlyList<Decision> Plan(QualityProfile profile, Track[] tracks, params Track[] invisible)
        => Planner.Plan(tracks, [new Listener(User, profile, tracks.Except(invisible).Select(t => t.Id).ToHashSet())], id => _quality[id]);

    [Fact]
    public void OnlyCopyIsNeverHidden()
        => Assert.Empty(Plan(QualityProfile.BestQuality, [Add("a.mp3", Mp3(96))]));

    [Fact]
    public void LosslessBeatsLossyEvenAtLowerBitrate()
    {
        var flac = Add("a.flac", Flac(200_000));
        var mp3 = Add("a.mp3", Mp3(320));
        var decision = Assert.Single(Plan(QualityProfile.BestQuality, [mp3, flac]));
        Assert.Equal((mp3, flac), (decision.Hidden, decision.Shown));
    }

    [Fact]
    public void HigherLossyBitrateWins()
    {
        var low = Add("a.mp3", Mp3(96));
        Assert.Equal(low, Assert.Single(Plan(QualityProfile.BestQuality, [low, Add("b.mp3", Mp3(320))])).Hidden);
    }

    [Fact]
    public void HiResBeatsCdQuality()
    {
        var cd = Add("a.flac", Flac(2_000_000));
        Assert.Equal(cd, Assert.Single(Plan(QualityProfile.BestQuality, [cd, Add("b.flac", Flac(1_500_000, 24, 96000))])).Hidden);
    }

    [Fact]
    public void SmallestFilesUsesSizeAndFallsBackToBitrate()
    {
        var big = Add("a.mp3", Mp3(96), size: 9_000_000);
        Assert.Equal(big, Assert.Single(Plan(QualityProfile.SmallestFiles, [big, Add("b.mp3", Mp3(320), size: 8_000_000)])).Hidden);
        var flac = Add("a.flac", Flac());
        Assert.Equal(flac, Assert.Single(Plan(QualityProfile.SmallestFiles, [flac, Add("c.mp3", Mp3(96))])).Hidden);
    }

    [Fact]
    public void CopyTheUserCannotSeeNeverWins()
    {
        var flac = Add("a.flac", Flac());
        var high = Add("a.mp3", Mp3(320));
        var low = Add("b.mp3", Mp3(96));
        Assert.Empty(Plan(QualityProfile.BestQuality, [flac, high], flac));
        Assert.Equal((low, high), Assert.Single(Plan(QualityProfile.BestQuality, [flac, high, low], flac)) is var d ? (d.Hidden, d.Shown) : default);
    }

    [Fact]
    public void DifferentSongsDoNotCompete()
        => Assert.Empty(Plan(QualityProfile.BestQuality,
        [
            Add("a.flac", Flac()),
            Add("b.mp3", Mp3(320), number: 2),
            Add("c.mp3", Mp3(320), title: "Song (Live)"),
            Add("d.mp3", Mp3(320), disc: 2),
            Add("e.mp3", Mp3(320), seconds: 210),
            Add("f.mp3", Mp3(320), album: Guid.NewGuid()),
            Add("g.mp3", Mp3(320), albumName: "Album (Remaster)")
        ]));

    [Fact]
    public void MissingDetailsAreNotMatched()
        => Assert.Empty(Plan(QualityProfile.BestQuality,
        [
            Add("a.flac", Flac(), number: null), Add("a.mp3", Mp3(320), number: null),
            Add("b.flac", Flac(), title: " "), Add("b.mp3", Mp3(320), title: " "),
            Add("c.flac", Flac(), seconds: 0), Add("c.mp3", Mp3(320), seconds: 0),
            Add("d.flac", null, number: 9), Add("d.mp3", Mp3(320), number: 9)
        ]));

    [Fact]
    public void SmallTagAndLengthDifferencesStillMatch()
        => Assert.Single(Plan(QualityProfile.BestQuality, [Add("a.flac", Flac(), disc: 1), Add("a.mp3", Mp3(320), title: " song ", seconds: 201.5)]));

    [Fact]
    public void EqualCopiesAlwaysPickTheSameWinner()
    {
        var a = Add("a.flac", Flac());
        var b = Add("b.flac", Flac());
        Assert.Equal(b, Assert.Single(Plan(QualityProfile.BestQuality, [a, b])).Hidden);
        Assert.Equal(b, Assert.Single(Plan(QualityProfile.BestQuality, [b, a])).Hidden);
    }

    [Fact]
    public void NoProfileHidesNothing()
        => Assert.Empty(Plan(QualityProfile.None, [Add("a.flac", Flac()), Add("a.mp3", Mp3(320))]));

    [Theory]
    [InlineData("alac", true)]
    [InlineData("pcm_s16le", true)]
    [InlineData("aac", false)]
    [InlineData(null, false)]
    public void LosslessIsDecidedByCodec(string? codec, bool expected) => Assert.Equal(expected, Planner.IsLossless(codec));
}
