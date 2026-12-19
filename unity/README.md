# Tome • portrait playtest

The Unity player runs local duels using the August v2 design. The older web client and API are independent. No network or account is required to play.

## Play

Open **Tome.exe** in `%LOCALAPPDATA%\TomeTCG\Game`. Keep the adjacent data and runtime folders with it.

Choose **Begin duel**. Three pages fly into your hand. Tap a side scroll or swipe to bring your quest to the front, then tap any pages to redraw. **Ready** keeps the open quest, makes the requested swaps and draws your fourth page. Each turn you can learn a red spell and still attack with blue.

1. **Learn a page or skip.** Hover to inspect a page. Tap it to queue its first colour, or drag it to a matching tome. Fire, vines or water appear on the page as you hover over a valid target. A queued page rests loosely on the cover. The engraving counts only bound pages. Drag the loose page to another matching tome to change colours. To cancel, drag it back to your hand or tap the strip marked **×**.
2. **Choose your attack.** Tap one of your tomes to pin it open. Tap a page or its **Choose** button, or use **No spell** for a basic attack. The lightning number previews the total before shields and separate hit effects. A hidden rival page can still change Star Chart’s bonus. You can skip learning by going straight to a tome. Changing the queued page or its colour clears your attack choice.
3. **Cast.** Check the name and lightning total on the **Cast** button. Hover or hold **Cast** to preview the element, then release on the button to reveal both moves. Red beats green, green beats blue, and blue beats red. Ties hurt both players. Shields absorb damage before HP.

**Cast** binds the queued page before the clash. Both players’ books open in learning order, with any pending page previewed at the end. Casting an older spell makes it active without moving its page. Losing a clash leaves the page bound unless a spell effect removes it. For example, Gale can return the active page of the opposing attack tome. The recap names the returned spell, then it flies back into the hand.

**Skip** replaces **Cast** during the 2.2-second clash and 2.4-second recap. The gold bar above it counts down to the next turn. Tap **Skip** to advance immediately. Damage resolves at cast time. Quest progress, rewards and the next draw wait until the recap closes or you skip. The same log entry updates once, even after a trip through the journal. On a lethal hit, the final result handles the last reward. The final result stays until you choose **Home** or **Rematch**.

Open **Battle log** from the duel menu or tap **Log** on a recap. Use **Older** and **Newer** to browse three turns at a time, newest first. Tap a turn to compare spells, learned pages, health, power and shields. **More** and **Previous** page through longer event lists. **Back** returns to the same log page. Leaving the log restarts the recap timer if you opened it there. A new duel clears the log.

Hover over either side’s tomes to open a preview. **No spell** is also available from the hover preview of your unlocked tomes. The board softens behind the book and returns to focus when it closes. Your pile briefly shows its count as pages are drawn. Tap either draw pile to check its count. Each face-down sheet along the top represents one page in Pip’s hand. Hover over the fan or tap it for a brief count. Swipe across an open tome or tap its outer corners to turn the printed pages.

Hover over either quest scroll to turn it towards you. Pip’s scroll has a plum title and wax seal. Tap to bring the scroll to the centre. Completed tasks unroll above the current objective and upcoming tasks below it. Tap outside to roll it back up. Completing a task crosses it out as the scroll rolls to the next objective. Signed changes linger while the shield and lightning meters count to their new values. Finishing a whole quest triggers rising gold rings and a short fanfare.

On your own scroll, **Abandon quest** requires confirmation and uses your learning action. Reopen the scroll and choose **Keep quest** to undo before casting.

**Reach turn** uses the duel turn number. A milestone pays as that turn begins, or immediately on unlocking a quest if the turn has already passed. **Survive** objectives instead count full turns since the objective became active. Completed scrolls roll shut and burn away before the next one opens.

The top-right menu offers **How to play**, **Mute** and **Concede** with confirmation. Tap outside to resume.

Flick vertically or use the mouse wheel to scroll through **My deck** and **Card admin**. **My deck** saves 13 distinct spells. Tap **Sleeves** in the upper right, then choose **Plain**, **Sun** or **Moon**. Tap **Save deck** to keep the finish. Look for the varnished design on your draw pile. Sleeves are cosmetic.

**Card admin** creates or edits spells using the included art and effects. Pip uses the first 13 definitions, so editing those affects both sides. Saves use Unity PlayerPrefs on this computer.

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

Run `.\Tome.exe -tomeTest` from the build folder for an automated duel. Keep the window visible so Unity processes input and renders each capture. Use `.\Tome.exe -gallery` to capture the opening flow through turn one. Add a flag to `-gallery` for extra previews. Screenshots go beside the executable.

| Flag | Preview |
| --- | --- |
| `-sleeveCheck` | Plain, Sun and Moon finishes together in `sleeves.png` without saving changes |
| `-finaleCheck` | Victory, draw and defeat reactions |
| `-castCheck` | Neutral Cast, elemental hover and press states |
| `-gridCheck` | Deck before and after a scroll |
| `-leafCheck` | Rival hand count, printed pages, corner curl and page turn |
| `-choiceCheck` | Fireball, hover, selected attack, No spell and the matching recap |
| `-dropCheck` | Drag the first page into its tome and undo it using the title strip |
| `-galeCheck` | Gale returns Fireball after a clash, including the recap and flight back to hand |
| `-awardCheck` | Quest completion, reward celebration and scroll transition |
| `-bothAwards` | With `-awardCheck`, complete both sides’ quests together |
| `-dealCheck` | Choose a different scroll, redraw a page and hover an empty book |
| `-journalCheck` | Six sample turns, menu, battle log pages and a turn breakdown |
| `-elementCheck` | Fire and water through the lift, page turn and settling animation |
| `-greenCheck` | Leaves as both green tomes open |
| `-bookmarkCheck` | Bookmark combinations and potency badges |
| `-paperCheck` | Quest scrolls and elemental effects on dragged pages |
| `-barCheck` | Compare the default health bars in `board.png` with the alternate design in `alternate.png` |

## Scope

This is a solo prototype. No server, store, campaign or mobile packages are included. The rules use seeded random filtering and select the strongest opposing active spell for the Deep Study reward.

Wizard costumes are configured in code. In `Assets/WizardLoadout.cs`, the hero and Pip presets each choose a hat, outfit and weapon independently. Pass a custom loadout to `WizardView` to test a combination. A new weapon factory mounts its model on the supplied grip along local +Y. Its `IWizardWeapon` implementation animates through `Pose` and supplies the beam origin through `CastOrigin`.

The painted books, torn pages, scroll rollers and board art live in `Assets/Resources/Design`. The health bars pair a faceted crystal with gold trim and a stitched leather tab. The same folder includes Alegreya SC, Almendra and Crimson Text with their respective SIL Open Font Licenses.
