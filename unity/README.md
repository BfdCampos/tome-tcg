# Tome • portrait playtest

The Unity player runs local duels using the August v2 design. The older web client and API are independent. No network or account is required to play.

## Play

Open **Tome.exe** in `%LOCALAPPDATA%\TomeTCG\Game`. Keep the adjacent data and runtime folders with it.

Choose **Duel Pip**, pick a quest and mark any starting pages to replace. Each turn you can learn a red spell and still attack with blue.

1. **Learn a page or skip.** Hover to inspect a page. Tap it to queue it and use **⇄** to switch colours, or drag it to a matching tome. Fire, vines or water appear on the page as you hover over a valid target. An invalid drop returns the page to your hand. Tap the queued page again to cancel.
2. **Choose your attack.** Tap one of your tomes to pin it open. Select the queued page, an older spell or **Power** alone, even from an empty tome. You can skip learning by going straight to a tome. Changing the queued page or its colour clears your attack choice.
3. **Cast.** Check the lightning bolt above your chosen tome. Tap **Cast** to reveal both moves. Red beats green, green beats blue, and blue beats red. Ties hurt both players. Shields absorb damage before HP. Each turn recap lasts 2.4 seconds. Tap to skip or open **Log** to pause. Closing the log restarts the timer. The final result stays until you choose **Home** or **Rematch**.

Open the duel menu and choose **Battle log**, or tap **Log** on a recap. The log shows this duel’s clashes newest first. Tap a turn for spell art, learned pages, changes to health, power and shield, and the event sequence. Back returns to the same log page. A new duel starts with an empty log.

Hover over either side’s tomes to open a preview. The board softens behind the book and returns to focus when it closes. Tap a draw pile to briefly show its page count.

Hover over either quest scroll to turn it towards you and reveal the current objective and reward. Tap to bring it to the centre. The parchment grows as the rollers unwind, revealing all three objectives with completed tasks crossed out. Tap outside to roll it back up.

On your own scroll, **Abandon quest** requires confirmation and uses your learning action. Reopen the scroll and choose **Keep quest** to undo before casting.

The top-right menu offers **How to play**, **Mute** and **Concede** with confirmation. Tap outside to resume.

**My deck** saves 13 distinct spells. **Card admin** creates or edits spells using the included art and effects. Pip uses the first 13 definitions, so editing those affects both sides. Saves use Unity PlayerPrefs on this computer.

Set zero to three bookmarks per spell. Each bookmark allows that tome and has its own potency and effect. Bookmarks and potency badges stay in red, green, blue order. A colourless page has no bookmarks and uses one grey potency badge and the same effect in any tome.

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

The build script stages Unity files under local app data to keep generated Unity files off the WSL share. It imports the original web card art, creates the duel scene and exports a windowed Windows player. Open the staged project in Unity Hub for editor work. Make lasting changes in the source folder. The test project uses .NET 10 and runs without Unity.

## Visual checks

Run `.\Tome.exe -tomeTest` from the build folder for an automated duel. Use `.\Tome.exe -gallery` to capture the opening flow through turn one. Add a flag to `-gallery` for extra previews. Screenshots go beside the executable.

| Flag | Preview |
| --- | --- |
| `-journalCheck` | Six sample turns, menu, battle log pages and a turn breakdown |
| `-elementCheck` | Fire and water through the lift, page turn and settling animation |
| `-greenCheck` | Leaves as both green tomes open |
| `-bookmarkCheck` | Bookmark combinations and potency badges |
| `-paperCheck` | Quest scrolls and elemental effects on dragged pages |
| `-barCheck` | Compare the default health bars in `board.png` with the alternate design in `alternate.png` |

## Scope

This is a solo prototype. No server, store, campaign or mobile packages are included. The current wizard appearances are authored sets. The rules use seeded random filtering and select the strongest opposing active spell for the Deep Study reward.

The painted books, torn pages, scroll rollers and board art live in `Assets/Resources/Design`. The health bars pair a faceted crystal with gold trim and a stitched leather tab. The same folder includes Alegreya SC, Almendra and Crimson Text with their respective SIL Open Font Licenses.
