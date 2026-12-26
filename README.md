# K.L.E.P.T.O.

A compact Windows x64 control panel and in-game overlay for the Steam version of R.E.P.O. Use the menu to highlight monsters, valuables, players, heads for reviving teammates, extraction points, and the truck. The interface and object names are in English.

[Download the EXE](https://github.com/MEGO874/K.L.E.P.T.O/releases/latest) · [MIT license](LICENSE)

## Getting started

1. Close the game. If the previous session ended unexpectedly, let the panel restore the game files.
2. Run `K.L.E.P.T.O.exe`. The default game folder is `C:\Program Files (x86)\Steam\steamapps\common\REPO`.
3. Click **Start R.E.P.O.** You can minimize the panel while playing. After you quit the game, wait for the status to return to **Ready**.

| Key | Action |
| --- | --- |
| Insert or Home | Open or close the menu |
| F8 | Toggle all markers |
| P | Toggle No Death |
| O | Toggle No Damage |
| I | Toggle Inf Stamina |
| ← and → | Switch tabs |
| ↑ and ↓ | Select a row |
| Enter or Space | Toggle a setting or increase its value |
| − and + | Decrease or increase a value |
| Esc | Close the menu |

The panel stores your profile and support files in `%LOCALAPPDATA%\K.L.E.P.T.O`. On first launch, it imports your previous Contour profile if one is available.

## Valuables and money bags

After a level loads, press **Insert** or **Home**. The right panel lists valuables from all seven size categories on the current map in alphabetical order. Changing levels clears the selection. Equipment and upgrades are excluded.

1. Click **Search valuables** to filter by English name. Press Enter or Esc to leave the search field. Use the wheel or arrows to change pages.
2. Select a row and click **Spawn item**. Leave enough space on the floor in front of your character.
3. To spawn a **Money bag**, choose a value between $500 and $100,000. Use the wheel or the + and − buttons for $500 steps. Hold Shift when clicking for $5,000 steps. The bag is a physical valuable that can take damage. Deliver it to an extraction point to collect its value.

Spawning requires a living character in single-player or the host of a multiplayer room. It is disabled in the lobby, shop, tutorial, and arena.

## Protection and stamina

Click a mode in the bottom row to toggle it. Click its key button to rebind it to A–Z or F1–F12, except F8. Esc cancels. Bindings are saved in `hotkeys.txt` next to the profile. Mode shortcuts are suspended while you type in chat or search for valuables.

All three modes start off, affect only your character, and work independently of the markers.

- **No Death** lets ordinary hits reduce your health to 1 HP. Pits, acid, lava, and recognized map traps remain lethal. The overlay checks for Trudge's attack component and no longer treats every hit without an enemy reference as a map trap.
- **No Damage** blocks HP loss through the damage handler, including environmental damage. Knockback and stuns can still occur. This mode takes priority over No Death. Turning it off restores the selected No Death behavior.
- **Inf Stamina** refills energy to your current maximum, including upgrades. Turning it off resumes normal consumption.

### Damage checks for Steam build 26893562

The reviewed build has 16 calls to `PlayerHealth.Hurt`, seven to `HurtOther`, and five to `PlayerAvatar.PlayerDeath`. Several attacks share the same call site.

| Source | Handling |
| --- | --- |
| Trudge, enemy hitboxes, and map hazards | Checks the source of each hit, including detached attacks and repeated hits |
| Direct hits, collisions, tumble damage, HP drain, and self-damage | Applies the selected mode in Hurt |
| Damage routed through HurtOther | The game passes the damage to Hurt after its own checks |
| SemiAffectExploding | Both protection modes prevent direct death when resolved locally |
| Three scripted ArenaRace deaths | Unchanged |

Protection does not reverse a death already confirmed by the host. Unusual hazards without recognizable components or names can be misclassified. The automated tests use simulated objects and do not run the game.

## In-game status

Starting with version 5.1.1, the overlay writes `status.txt` on a background thread. If the file is busy, the panel keeps the last status on screen and retries the read without opening a dialog. After 10 seconds without an update, the panel displays **Waiting for Unity**. It refreshes automatically when a new status arrives.

**ClientTimeout** in the game log refers to the Photon connection. To diagnose a disconnect, compare the `network disconnect report` and `Voice Disconnected` entries in `%USERPROFILE%\AppData\LocalLow\semiwork\Repo\Player.log` and `Player-prev.log`. The second entry refers to voice chat. Remove player and room IDs before sharing any log excerpts.

## Checking compatibility after a game update

Close the game and click **Dump** in the desktop panel. The panel reads the metadata of the installed DLLs and both Unity manifests from disk. The game stays closed and its files remain unchanged.

The latest report is saved to `%LOCALAPPDATA%\K.L.E.P.T.O\Reports\latest.json`. The same folder holds earlier reports identified by build number and content fingerprint. From the results window, you can open the folder with the report selected. Diagnostics run entirely offline.

| Result | Meaning | Next step |
| --- | --- | --- |
| `reference` | The files match the reference version, 0.5.4, Steam Build 26893562. | Launch as usual. |
| `unverified` | The build or files have changed, but the required declarations and JSON structure are intact. | The panel displays a warning and asks for confirmation before launch. |
| `blocked` | The check found a conflict, an inaccessible file, or a change in the data structure. | Open `Problems`. The panel blocks new sessions until you resolve the issue. |

The panel runs the same checks at launch. If the build has changed or is incompatible, it saves a report before writing to the game directory. `ChangedFiles` lists differences from the reference build. `Sha256` contains checksums. `Verified` lists the types, methods, fields, and states the panel found. The check covers the overlay's direct references and the fields it reads by name.

If a field type or method signature has changed, compare the expected and actual declarations in `Problems`. You may need to update the source and rebuild. Matching signatures alone cannot guarantee that the game still behaves the same way. Reports exclude method bodies, memory contents, saved games, and game DLLs.

### Command line

To run diagnostics only, open PowerShell in the folder containing the EXE.

```powershell
$check = Start-Process -FilePath .\K.L.E.P.T.O.exe -ArgumentList '--dump' -Wait -PassThru
$check.ExitCode
Get-Content "$env:LOCALAPPDATA\K.L.E.P.T.O\Reports\latest.json" -Raw | ConvertFrom-Json
```

Use `K.L.E.P.T.O.exe --dump [game-folder] [reports-folder]`. Quote paths that contain spaces. If you specify only the game folder, the panel saves reports in the default location under your profile.

| Exit code | Result |
| --- | --- |
| 0 | The check passed. See `Result` to distinguish the reference build from a new one. |
| 2 | Launch was blocked and a report was created. |
| 1 | Diagnostics could not finish. For example, the reports folder might be inaccessible. |
| 64 | Invalid arguments. |

## Session files

When you launch the game through the panel, it temporarily modifies `ScriptingAssemblies.json` and `RuntimeInitializeOnLoads.json` under `REPO_Data` and adds `KleptoRuntime.dll` to `Managed`. It stores backups and a recovery journal alongside your profile. If you close the panel while playing, it waits for the game to exit.

During recovery, the panel checks the fingerprints of the original and temporary files. If Steam has already replaced a manifest with a clean copy, the panel keeps it. If a changed file still contains the overlay entry, automatic recovery stops. Keep the journal and backups, close the game, and verify the integrity of the game files in Steam. Then reopen the panel. Version 5.0 journals are supported.

## Building and testing

You need Windows x64, PowerShell, .NET Framework 4.8 with the C# compiler, and the installed R.E.P.O. libraries. On its first run, the script downloads Mono.Cecil 0.11.6 and Lib.Harmony 2.4.2 from NuGet and checks both SHA-256 checksums. For an offline build, place `mono.cecil.0.11.6.nupkg` and `lib.harmony.2.4.2.nupkg` in `build` beforehand.

```powershell
git clone https://github.com/MEGO874/K.L.E.P.T.O.git
Set-Location K.L.E.P.T.O
.\build.ps1 -Test
```

If you use a different Steam library, pass `-GameDirectory 'D:\SteamLibrary\steamapps\common\REPO'` to the build script. This sets the source of compiler references and test data. The panel still uses the default path listed under [Getting started](#getting-started).

The build produces a single EXE in the repository root. Close R.E.P.O. before running the tests. They use a separate temporary directory to check the interface, profiles, markers, reports, and file recovery. The game stays closed throughout. Intermediate files and interface screenshots remain in `build`.

| Directory | Contents |
| --- | --- |
| Desktop/Compatibility | Metadata reading, Unity structure checks, and JSON reports |
| Desktop/Session | Steam launch, backups, and recovery |
| Desktop | Windows interface and menu rendering |
| Shared | Settings, profile, control layout, and symbols |
| Runtime | Unity menu, scene objects, projection, and rendering |
| Runtime/Spawn | Map catalog, item placement, and money bags |
| Runtime/Protection | Damage sources, protection modes, and stamina |
| Tests | Isolated checks and an example of an incompatible build |

## License

The K.L.E.P.T.O. source code is licensed under the [MIT license](LICENSE). The EXE includes [Mono.Cecil and Lib.Harmony](THIRD-PARTY-NOTICES.txt). R.E.P.O. libraries and assets are excluded from the distribution. This project is independent of the game's developers.
