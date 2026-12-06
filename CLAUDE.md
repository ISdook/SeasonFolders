# CLAUDE.md

Season Folders for Blend: a small WinForms app. `SeasonFolders.cs` = logic (AniList/MAL fetch, folders, Blend map merge, CLI, selftest),
`Kit.cs` = Blend-style UI kit (Theme palette copied from Blend's Dark theme, Lexend font, owner-drawn Btn/Seg/Toggle/Field/ShowList), `MainForm.cs` = the window, `Guide.cs` = the MAL Client ID guide window + `Links`, `FolderPicker.cs` = Explorer's folder dialog (IFileOpenDialog COM, FolderBrowserDialog only as fallback). `icon.ico` is drawn by `tools\make-icon.ps1` (run with `powershell -ExecutionPolicy Bypass -File`). It reads a user's airing *Watching* list from AniList or MAL,
creates one folder per show, and writes Blend's `animefolders.ini` entries so Blend knows each folder's anime.
Blend is <https://github.com/iiiPingo/blend> (`src/Features/AnimeFolders.cs` is the format's source of truth).

## Build and test
- Build: `.\build.bat` → `build\SeasonFolders.exe`. It uses Windows' own `csc.exe`, which only speaks **C# 5**:
  no `$""`, `?.`, `out var`, `is T x`, `=>` members, tuples or local functions. `async`/`await` and LINQ are fine.
- Selftest and CLI need a console build (the real exe is `winexe`, so output is lost): same `csc` line as `build.bat` but `/target:exe`, all five .cs files (and no manifest/icon needed) and the two font `/resource:` args,
  then `sf-console.exe --selftest`.
- UI check without clicking: load `build\SeasonFolders.exe` by reflection in PowerShell, create `SeasonFolders.MainForm`, `Show()`, `DrawToBitmap`, view the PNG.
- UI rules: keep it matching Blend (`src/Theme/` in iiiPingo/blend): Bg 32, Card 45, Accent `#6B829E` with dark ink, 7-10px radii, Lexend via the embedded `fonts.*` resources. Controls on the card use a transparent BackColor; a TextBox is hidden while empty so its placeholder shows.
- **Always set `BLEND_DATA` to a temp folder when testing**, or the real `%APPDATA%\Blend\animefolders.ini` is edited.
- To check the file against Blend's own parser, load an installed `Blend.exe` by reflection and call the internal
  `Blend.AnimeFolderStore` (`Get`, `IsConfirmed`, then a `SetNoAsk` to prove its `Save` keeps our lines).

## Rules that must hold
- `map` line has 15 tab-separated fields, `Manual` = `1`; a missing AniList/MAL id is empty there but **`0` in the `ok` line**.
- Merge line by line: keep every line we don't own, never touch a folder that already has a `map` line with flag `1`,
  drop that folder's `miss`/`noask` lines. UTF-8 without BOM, temp file then `File.Replace`, under the named mutex `Blend.AnimeFolders.v1`.
- `ServicePointManager.SecurityProtocol = Tls12` in `Main`, or csc-built exes fail the TLS handshake with AniList/MAL.
- GraphQL variables go through `JavaScriptSerializer`, never string concatenation; `idMal_in` pages are capped at 50 and need `type: ANIME`.
- `build.bat` fails if the exe is running; rename `build\SeasonFolders.exe` aside first (a running exe can be renamed).
