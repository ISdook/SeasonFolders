<p align="center"><img src="docs/logo.png" width="96" alt="Season Folders logo"></p>
<h1 align="center">Season Folders</h1>
<p align="center">A helper tool for <a href="https://github.com/iiiPingo/blend">Blend</a>: one folder for every anime you are watching this season.</p>
<p align="center"><a href="../../releases/latest"><b>Download the latest release</b></a></p>

An unofficial helper tool for **[Blend](https://github.com/iiiPingo/blend)**, the fast, minimal video player for Windows with AniSkip.

**What it is for:** if you watch seasonal anime and play it in Blend, this makes one folder for every show you are
watching right now, straight from your AniList or MyAnimeList *Watching* list, and tells Blend which anime each folder is.
Blend then uses AniSkip (intro/outro skip), the Discord poster and AniList/MAL progress sync for files in those folders
without guessing from file names.

## Use
1. Download `SeasonFolders.exe` from [Releases](../../releases/latest) and double-click it. It is one file and needs nothing installed or unzipped. If SmartScreen warns, click **More info > Run anyway** (the exe is unsigned).
   Or build it yourself: run `build.bat` (only Windows is needed; it uses the C# compiler that ships with it) and open `build\SeasonFolders.exe`.
2. Pick AniList or MyAnimeList, type your username, pick the library folder (default `Videos\Anime`).
3. **Get my list**, untick anything you don't want, **Create folders**.
4. Restart Blend. It reads its folder map when it starts.

Only shows that are airing now and on your Watching list get a folder.
Folders are named with the English title, the way Blend shows anime (a show with no English title keeps its romaji one; characters Windows rejects become spaces).
Existing folders are left alone, and a folder you picked an anime for by hand in Blend is never overwritten.
With "Tell Blend which anime each folder is" on, the app adds each folder to Blend's `animefolders.ini` (the same entry Blend saves when you pick an anime by hand). In Blend, turn on AniSkip in its settings, and connect AniList/MAL there for list sync.

- **AniList**: your list must be public. No login, no key.
- **MyAnimeList**: needs a free Client ID. In MyAnimeList mode, **Get Client ID** opens <https://myanimelist.net/apiconfig> and **Step-by-step guide** walks you through the form (App Type "other").
  It is filled in from Blend's `settings.ini` if you already set one there. Your list must be public.

## Command line
```
SeasonFolders.exe --run anilist|mal <user> <library> [clientId] [--nomap]
SeasonFolders.exe --selftest
```
Set `BLEND_DATA` to a folder to keep Blend's real data out of a test run.

## Credits
Made for Blend by iiiPingo; this tool is not part of Blend and is not affiliated with it. The look follows Blend's own dark theme.
Lexend (`fonts\`) is under the SIL Open Font License, see `fonts\OFL.txt`.
