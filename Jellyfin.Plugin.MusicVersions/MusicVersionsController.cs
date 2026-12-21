using System.ComponentModel.DataAnnotations;
using Jellyfin.Plugin.MusicVersions.Configuration;
using MediaBrowser.Common.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.MusicVersions;

/// <summary>
/// The endpoints behind the settings page.
/// </summary>
/// <param name="service">The version service.</param>
[ApiController]
[Authorize(Policy = Policies.RequiresElevation)]
[Route("MusicVersions")]
[Produces("application/json")]
public class MusicVersionsController(VersionService service) : ControllerBase
{
    private const int MaxRows = 200;

    /// <summary>
    /// Lists what the given settings would hide. Takes unsaved settings and changes nothing.
    /// </summary>
    /// <param name="config">The settings to try.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>What would be hidden from each user.</returns>
    [HttpPost("Preview")]
    public ActionResult<IEnumerable<PreviewUser>> Preview([FromBody, Required] PluginConfiguration config, CancellationToken cancellationToken)
        => Ok(service.Preview(config, cancellationToken)
            .GroupBy(d => d.UserId)
            .Select(g => new PreviewUser(
                g.Key,
                g.Count(),
                g.Take(MaxRows).Select(d => new PreviewRow(d.Hidden.Path, d.Shown.Path)).ToList())));

    /// <summary>
    /// Applies the saved settings now.
    /// </summary>
    /// <returns>What was changed.</returns>
    [HttpPost("Apply")]
    public async Task<ActionResult<ApplyResult>> Apply()
        => await service.ApplyAsync(CancellationToken.None).ConfigureAwait(false);

    /// <summary>
    /// Turns the plugin off and removes everything it added.
    /// </summary>
    /// <returns>What was changed.</returns>
    [HttpPost("Remove")]
    public async Task<ActionResult<ApplyResult>> Remove()
    {
        // Turned off as well, or the next scan would hide everything again.
        var plugin = Plugin.Instance!;
        plugin.Configuration.Enabled = false;
        plugin.SaveConfiguration();
        return await service.ApplyAsync(CancellationToken.None).ConfigureAwait(false);
    }
}
