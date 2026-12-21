namespace Jellyfin.Plugin.MusicVersions;

/// <summary>
/// The properties used to rank copies by quality.
/// </summary>
/// <param name="Lossless">Whether the codec is lossless.</param>
/// <param name="BitDepth">The bit depth, or 0 if unknown.</param>
/// <param name="SampleRate">The sample rate in hertz, or 0 if unknown.</param>
/// <param name="Bitrate">The bitrate in bits per second, or 0 if unknown.</param>
public sealed record AudioQuality(bool Lossless, int BitDepth, int SampleRate, int Bitrate);
