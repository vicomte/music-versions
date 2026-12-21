namespace Jellyfin.Plugin.MusicVersions.Configuration;

/// <summary>
/// The preference chosen for a user.
/// </summary>
public class UserSetting
{
    /// <summary>
    /// Gets or sets the user id.
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Gets or sets the preference.
    /// </summary>
    public QualityProfile Profile { get; set; }
}
