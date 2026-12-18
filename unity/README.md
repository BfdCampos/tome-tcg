# Tome • portrait playtest

The Unity player runs local duels using the August v2 design. The older web client and API are independent. No network or account is required to play.

## Play

Open **Tome.exe** in `%LOCALAPPDATA%\TomeTCG-Meadow\Game`. Keep the adjacent data and runtime folders with it.

- **Duel Pip** offers three opening quests. Pick one and mark any starting pages to replace.
- Click a page to prepare it and select its spell. Switch selects the other profile of a two-colour page. Click the chosen page again to cancel the prepare.
- Hover to inspect a tome or tap to open it. Select an older spell or use power alone. Pip commits before you choose. Click Cast to resolve both actions.
- Red beats green, green beats blue, blue beats red. A tie chips both players. Shields absorb damage before HP. Review the recap, then advance.
- Tap a quest scroll for progress and the option to abandon your quest instead of preparing a page. Menu opens the guide and concede control.
- **My deck** saves exactly 13 distinct spells. The seven quests are shared. **Card admin** creates or edits spells using the included illustrations and effect presets. Pip uses the first 13 definitions, so editing those affects both sides. Saves use Unity PlayerPrefs on this computer.

## Build from source

Close the Game build before rebuilding. Run the following from the repository root in PowerShell with Unity 6000.5.10f1 and Windows build support installed and activated.

```powershell
pwsh -NoProfile -ExecutionPolicy Bypass -File .\unity\build.ps1
dotnet run --project rules.tests -c Release
```

The build script stages Unity files under local app data to keep generated Unity files off the WSL share. It imports the original web card art, creates the duel scene and exports a windowed Windows player. Open the staged project in Unity Hub for editor work. Make lasting changes in the source folder. The test project uses .NET 10 and runs without Unity. The Windows player supports `-gallery` to show the opening flow and stop at turn one, and `-tomeTest` for an automated duel in a visible window.

## Scope

This is a solo prototype. No server, store, campaign or mobile packages are included. The current wizard appearances are authored sets. The meadow, artwork and fonts live in Assets/Resources/Design. Almendra and Crimson Text are bundled under their respective SIL Open Font Licenses. The rules use seeded random filtering and select the strongest opposing active spell for the Deep Study reward.
