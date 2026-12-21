# Music Versions

A third-party plugin for Jellyfin. It is not affiliated with or endorsed by the Jellyfin project.

This plugin was built with LLM input and review automation.

When an album holds several copies of a song, such as a FLAC and an MP3, each user sees only the best copy for their preference. A song with one copy is always shown, whatever its quality.

Requires Jellyfin 12.4. Files are never changed.

## Preferences

An admin picks one for each user. Users without one see every copy.

- **Best quality:** lossless first, then bit depth and sample rate for lossless files, or bitrate for the rest.
- **Smallest files:** the smallest file wins.

## What counts as the same song

Two files compete only if they are in the same Jellyfin album and have the same album, album artist, disc, track number and title tags, with lengths within three seconds. Files missing a track number, title or length are left alone.

Each music library has a layout setting. Only **one folder per album** works so far. **Separate folders per version** is planned, and libraries set to it are skipped.

## How it works

Losing copies get a tag that is unique to the user, and that tag is added to the user's blocked tags. Winners are picked again after a library scan and shortly after music, users or settings change.

## Things to know

- A hidden copy also disappears from that user's playlists and favorites. The entries are kept and return if the copy is shown again.
- Hiding is for tidiness, not access control. A direct stream link to a hidden copy still works.
- The tags (`musicversionshide...`) can be visible on tracks and in blocked tag settings. The plugin puts them back if they are removed by hand.

## Install

    dotnet publish Jellyfin.Plugin.MusicVersions -c Release -o publish

Copy `Jellyfin.Plugin.MusicVersions.dll` to a `MusicVersions` folder inside the server's `plugins` folder and restart Jellyfin. Settings are under Dashboard > Plugins > Music Versions.

**Before uninstalling**, use **Turn off and remove everything** on the settings page. Otherwise hidden copies stay hidden.

## Tests

    dotnet test Jellyfin.Plugin.MusicVersions.Tests

## License

[GPL-3.0-only](LICENSE), as the plugin links against Jellyfin's GPL-licensed packages.
