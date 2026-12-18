# Tome • portrait playtest

The Unity player runs local duels using the August v2 design. The older web client and API are independent. No network or account is required to play.

## Play

Open **Tome.exe** in `%LOCALAPPDATA%\TomeTCG\Game`. Keep the adjacent data and runtime folders with it.

Choose **Duel Pip**, pick a quest and mark any starting pages to replace. Each turn you can learn a red spell and still attack with blue.

1. **Learn a page or skip.** Hover over your hand to inspect a page. Tap it to queue it, or drag it onto a matching tome. An invalid drop returns it to your hand. Tap the queued page again to cancel. For a two-colour page, drop it on either matching tome or use **⇄** to switch.
2. **Choose your attack.** Tap one of your tomes to pin it open. Select the queued page, an older spell or **Power** alone, even from an empty tome. You can skip learning by going straight to a tome. Changing the queued page or its colour clears your attack choice.
3. **Cast.** Check the lightning bolt above your chosen tome. Tap **Cast** to reveal both moves. Red beats green, green beats blue, and blue beats red. Ties hurt both players. Shields absorb damage before HP. Open **Log** for details or **Next** to continue.

Hover over either side’s tomes to preview them. Tap a stack to see its page count or a scroll to inspect its quest. Abandoning your quest uses your learning action. The top-right menu offers **How to play**, **Mute** and **Concede** with confirmation. Tap outside to resume.

**My deck** saves 13 distinct spells. **Card admin** creates or edits spells using the included art and effects. Pip uses the first 13 definitions, so editing those affects both sides. Saves use Unity PlayerPrefs on this computer.

## Build from source

Run the following from the repository root in PowerShell with Unity 6000.5.10f1 and Windows build support installed and activated. Close the player in the destination folder before rebuilding it.

```powershell
pwsh -NoProfile -ExecutionPolicy Bypass -File .\unity\build.ps1
dotnet run --project rules.tests -c Release
```

To keep an existing game open while testing a revision, choose another output folder.

```powershell
pwsh -NoProfile -ExecutionPolicy Bypass -File .\unity\build.ps1 -OutputName Play
```

This prints the path to `%LOCALAPPDATA%\TomeTCG\Play\Tome.exe`. Allowed names are `Game` (the default), `Play`, or `Play` followed by digits, such as `Play2`. Builds share the staged Unity project, so run one build at a time. Side-by-side players share local deck and card saves.

The build script stages Unity files under local app data to keep generated Unity files off the WSL share. It imports the original web card art, creates the duel scene and exports a windowed Windows player. Open the staged project in Unity Hub for editor work. Make lasting changes in the source folder. The test project uses .NET 10 and runs without Unity. The Windows player supports `-gallery` to show the opening flow and stop at turn one, and `-tomeTest` for an automated duel in a visible window.

## Scope

This is a solo prototype. No server, store, campaign or mobile packages are included. The current wizard appearances are authored sets. The playmat, meadow, artwork and fonts live in Assets/Resources/Design. Almendra and Crimson Text are bundled under their respective SIL Open Font Licenses. The rules use seeded random filtering and select the strongest opposing active spell for the Deep Study reward.
