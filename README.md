---
AIGC:
    Label: "1"
    ContentProducer: 001191440300708461136T1XGW3
    ProduceID: 6491cd71091331ad1a3a0da9eb56ff2c_03a66e85d45911f1a0da525400393706
    ReservedCode1: t64hLD960epjqYxq13Ff3Z+90HlWeNxWGKKuulFbBBs8MiRMD4edW2bx/an2+vGkJFkRDVLaobX1srjx1iZzPJMxpx4pM7Jm0gciRAVFFDdHXMLoUxtckki8bTVTJAtilLDwRSuKcizKzhXlGtjRNIMwDHhiSImnlypP20seeB2Dv0XL6gdDASHgTsU=
    ContentPropagator: 001191440300708461136T1XGW3
    PropagateID: 6491cd71091331ad1a3a0da9eb56ff2c_03a66e85d45911f1a0da525400393706
    ReservedCode2: t64hLD960epjqYxq13Ff3Z+90HlWeNxWGKKuulFbBBs8MiRMD4edW2bx/an2+vGkJFkRDVLaobX1srjx1iZzPJMxpx4pM7Jm0gciRAVFFDdHXMLoUxtckki8bTVTJAtilLDwRSuKcizKzhXlGtjRNIMwDHhiSImnlypP20seeB2Dv0XL6gdDASHgTsU=
---

# ABOVE THE VOID - Unity 3D Coordinate System Framework

Current version: **v0.3.2**

> **Licence / 许可**：Non-commercial use (study, teaching, research, non-profit open source) is free with
> attribution and no monetisation of any kind; **commercial use requires a prior written licence**.
> See [LICENSE](LICENSE) and [LICENSE-COMMERCIAL.md](LICENSE-COMMERCIAL.md). © 2026 Ma Yixiao (Sean Ma). All rights reserved.
> **非商业用途免费（须署名、禁任何盈利场景），商业用途必须事先取得书面授权。** 详见下方「12. License / 许可」。

### v0.3.2

**Version bump - v0.3.1 to v0.3.2**

- The project version number moves from `v0.3.1` to `v0.3.2` (版本号由 `v0.3.1` 升到 `v0.3.2`): `Assets/Scripts/GameVersion.cs` now holds `Number` = `"0.3.2"`, so `Display` reads `v0.3.2` and the home-screen label reads `版本  v0.3.2` / `Version  v0.3.2`; `ProjectSettings` `bundleVersion` was bumped from `0.3.1` to `0.3.2` to match, and this release is tagged `v0.3.2`.

**Death replay - `Assets/Scripts/DeathReplayController.cs`**

- New `DeathReplayController` (about 1,590 lines, pure code — no prefab and no scene object to keep in sync) keeps the last moment of a run and plays it back on defeat, so game over shows how the field collapsed instead of cutting straight to the panel.
- It is mounted automatically: `GameBootstrap` (section 15.5) attaches the component at runtime, so dropping the script into the project is enough — no manual wiring in `Main.unity`.

**Shot telemetry - `CodeTower` / `FlyingBlock`**

- `CodeTower` now reports the shot that produced a hit and exposes `AimDirection` / `MuzzlePosition`, so the replay draws the laser from the real muzzle along the real aim instead of guessing.
- `FlyingBlock` notifies the replay controller when a gold `CORE` block leaks past the zero plane, which is the frame the replay keeps as the cause of the defeat.

**Defeat handover - `LivesManager`**

- `LivesManager` hands the game-over chain over to the replay (`SetGameOverPanelVisible` is now exposed), so the panel is shown when the replay finishes instead of the instant the last life is lost.

**Reproducible Windows build - `Assets/Editor/BuildWin64_031.cs`**

- New editor script `BuildWin64_031`: menu entry `ABOVE THE VOID/打包 Windows 64 位` plus a batchmode entry point (`-executeMethod BuildWin64_031.Build -logFile Logs\build-win64.log`) writing to `Build/v0.3.1/win64`.
- It pins what each release depends on (Mono2x backend, 1600×900 windowed and resizable, run-in-background, `BuildOptions.None`), collects scenes from `EditorBuildSettings` with a fallback to `Assets/Scenes/Main.unity`, then verifies the exe, the `_Data` folder, `UnityPlayer.dll` and the total package size before exiting with 0 or 1.
- `Assets/Editor/BuildWin64_032.cs` is the copy of that script for this release: class `BuildWin64_032`, log prefix `[BuildWin64_032]`, `BundleVersion` = `"0.3.2"`, output `Build/v0.3.2/win64`, menu entry `ABOVE THE VOID/打包 Windows 64 位 (v0.3.2)` and batchmode entry `-executeMethod BuildWin64_032.Build`. Older scripts are kept untouched so every past release stays reproducible.

**Housekeeping**

- `Assets/Scenes/Main.unity` carries editor-side re-serialisation only (fileID renumbering, 90 additions / 86 deletions) — no functional change.

### v0.3.1

**Version bump - v0.3.0 to v0.3.1**

- The project version number moves from `v0.3.0` to `v0.3.1` (版本号由 `v0.3.0` 升到 `v0.3.1`): `Assets/Scripts/GameVersion.cs` now holds `Number` = `"0.3.1"`, so `Display` reads `v0.3.1` and the home-screen label reads `版本  v0.3.1` / `Version  v0.3.1`; `ProjectSettings` `bundleVersion` was bumped from `0.3.0` to `0.3.1` to match, and this release is tagged `v0.3.1`.

**More block types - split / core / speed / heal**

- `FlyingBlock.BlockType` now spans six live types: red `ATTACK`, green `HEAL`, blue `BOMB`, purple `SPLIT`, gold `CORE`, cyan `SPEED`, each with its own body colour and its own on-block label.
- New `Assets/Scripts/BlockTypeCatalog.cs` is the single data exit for a block type: `GetColor` (body colour), `GetTag` (the uppercase label shown on the block, in the HUD and in `TowerObjectInfo.Type`), `GetNameZh` / `GetNameEn`, `GetHintZh` / `GetHintEn` (guide and level wording), `GetHudHint` (the short crosshair marker), `GetKillBonus`, plus the `IsCore` / `IsBomb` / `IsSpeed` / `IsLeakPenalized` predicates. `FlyingBlock.GetTypeColor` / `GetTypeText` now delegate here, so a colour or a wording is changed in exactly one place.

**Split block (purple, `SPLIT`)**

- One laser hit shatters the body instead of peeling a layer: `SplitIntoChildren()` cuts the largest axis into `SplitChildCount` (3) equal slices, each slice shrinks to 0.8 of the other two axes, and every shard keeps flying towards the origin with `splitChildSpeedMin` 1.15 ~ `splitChildSpeedMax` 1.7 times the parent speed, so the shatter is felt as an acceleration.
- Shards share the parent `BlockId` as a group id, and `IsPositionFree(center, halfExtents, ignore, splitGroup)` skips same-group pairs, so freshly born shards never block each other (or the dying parent) in the very frame they appear. Shards cannot split again (`IsSplitter` is false for them), carry 1 HP and are counted, scored and leak-penalised as purple blocks.

**Core block (gold, `CORE`) - must be hit**

- The core block is the only block whose escape ends the run: reaching the zero plane calls `LivesManager.NotifyCriticalBlockMissed()` → `ApplyCriticalMiss()`, which drops the life counter to 0 and reuses the existing `TriggerGameOver()` chain (best-score submit, `Time.timeScale` 0, spawning suspended, field cleared, defeat panel shown), so there is no second game-over path to keep in sync.
- It is deliberately readable: gold body, `CORE` label, `[MUST HIT]` appended to the crosshair info in `BlockHitIndicator`, 40 bonus points on a kill, and `coreSpawnGapMax` (22 s) as a punctual guard so a run always meets one within a reasonable window instead of relying on the dice.

**Speed block (cyan, `SPEED`)**

- The body itself flies faster (`speedBlockSpeedMultiplier` 1.9) and carries 1 ~ 3 HP, so it arrives as a tempo spike.
- Destroying it pays the player back with field-wide slow motion: `FlyingBlockSpawner.PulseSlowMotion(0.35, 2.5)` sets `GlobalSpeedScale`, which multiplies every block's motion in `Update` (`moveDir * speed * GlobalSpeedScale * Time.deltaTime`) instead of touching `Time.timeScale` — the player's laser stays at full speed while the field crawls. Repeat triggers take the slower scale and the longer remaining time, never multiply each other, and `ResetSpeedScale()` runs on clear / reset / level change so no slow motion leaks between levels.

**Heal block (green, `HEAL`)**

- The green block is the only positive pickup: it carries 1 HP, and destroying it restores 1 life through `LivesManager.NotifyBlockDestroyed` → `ApplyHealPickup()` (capped at `maxLives`, HUD flashes a green `+1`). Leaking one costs nothing, so it never turns into a second failure source.
- It also pays 6 bonus points, and its hint is kept deliberately short: `[HEAL +1]` after the type on the crosshair, matching the `[MUST HIT]` / `[SPLITS x3]` / `[SLOW-MO]` markers.

**Spawning and level gating**

- `PickBlockType()` is now a six-way weighted roll normalised over `attackChance` 160 / `bombChance` 120 / `splitChance` 30 / `coreChance` 12 / `speedChance` 24 / `healChance` 14 (about 44 / 33 / 8 / 3 / 7 / 4 percent), with `bombEnabled` false still collapsing to red `ATTACK` only, and `coreEnabled` plus an expired `coreSpawnGapMax` forcing a `CORE`.
- `LevelPresentation` keeps the teaching line readable: `splitEnabled` / `speedEnabled` follow `bombEnabled`, while `coreEnabled` and `healEnabled` additionally require `livesEnabled`, so neither winning nor losing a life can happen in a level that does not even show the life bar; the main menu switches all five special types off.
- Kill scoring flows through `ScoreManager.ApplyKill` → `BlockTypeCatalog.GetKillBonus` (core 40, speed 10, split 8 per body or shard, heal 6), and `BlockTypeCatalog.IsLeakPenalized` keeps the leak penalty on red and purple blocks only, while gold blocks end the run and blue / cyan / green blocks vanish silently.

**Block guide**

- Level 2 - Part 1 keeps its six pages but now ends on the new types: page 5 lists all six colours with hp, tactic and leak consequence, page 6 is a one-glance cheat sheet, and the older face cards no longer claim there are only `ATTACK` and `BOMB` blocks (`PageCount` = 6).

**Code editor - undo grouping**

- The undo stack is no longer one snapshot per keystroke: every snapshot carries an `UndoEditKind` (`Typing`, `Paste`, `Bulk`), and a new snapshot of the same kind inside `UndoCoalesceSeconds` (0.9 s) is folded into the open group instead of starting a new one, so a whole paste is undone by one `Ctrl+Z`.
- A group never grows past `UndoGroupMaxSpanSeconds` (5 s) for `Paste` / `Bulk`, while typing only merges the last `UndoGroupMaxSpanTypingSeconds` (2 s), so a long handwritten block still steps back in readable chunks instead of vanishing in one press.
- `Ctrl+V` / `Ctrl+X` register a paste intent (`pasteIntentUntil`) before the text changes, which is what lets a paste of hundreds of lines land as a single `Paste` group even though the field fires many change events.

**Code editor - Level 3 code persistence**

- Level 3 code now survives a defeat and a restart: `Level3CodePrefKey` (`atv.codeEditor.level3Code`) plus `Level3CodeFlagPrefKey` hold the text and the "has been edited" flag, capped at `MaxPersistedCodeChars` (200000), and only Level 3 is persisted — the teaching levels keep their skeleton code.
- It is written when the editor closes (including the forced close on game over), every `CodePersistIntervalSeconds` (2 s) while the editor is open, and on `OnApplicationQuit` / `OnApplicationFocus(false)`, so closing the window with Alt+F4 does not lose the code either.
- `codeOwnerLevel` records which level the in-memory buffer belongs to, so the moment a level switch happens the previous level's code is never saved as Level 3; only a first open with no save fills `DEFAULT_CODE`, and `/lock` clears the save together with the font sizes so a factory reset really looks like one.

**Code editor - infinite-loop guards**

- A three-stage guard replaces the old "write `while (true)` and the game is dead" case. Before compiling, `FindObviousInfiniteLoop` rejects a `while (true)` / `for (;;)` whose body contains no `break` / `return` / `throw` / `goto` / `yield` — covering the empty `;` body, `{ }`, a single statement body and a brace block, while `do { ... } while (true);` is left alone and comments / string / char literals are stripped before the scan. The hit is reported as a compile-time RE and the code is never run.
- `InjectLoopGuards` then inserts `global::LoopGuard.Tick();` at the head of every loop body, and `LoopGuard` budgets `BudgetMilliseconds` (250 ms) of loop time per frame: `BeginFrame()` resets the window before each `Run(tower)` call, so ordinary code never trips it, and an over-budget loop throws `LoopGuardException` that surfaces in the purple RE pane on the very next iteration.
- A loop that gets past both (for example a slow but finite body) is caught after the fact by `RuntimeFrameBudgetMs` (1000 ms) measured with `Stopwatch` (independent of `Time.timeScale`): `HandleFrameTimeout` stops the runner, writes the RE, and calls `LivesManager.NotifyRuntimeError`, so the run ends with the score kept and a subtitle saying so instead of the game freezing.

**Code editor - selection and caret**

- `Ctrl+A` is taken over by the controller: the native select-all only works on an already focused field, and the click guard collapses the selection to a single point in the same frame, so the selection is re-asserted every frame for `SelectAllHoldSeconds` (0.3 s).
- After undo / redo the block selection is folded back to a single caret (`historyCaretCollapsePos`, `HistoryCaretCollapseSeconds` 0.45 s), because `ActivateInputField` runs its focus select-all in a later frame and would otherwise leave the whole document highlighted.
- The red CE pane gained the same 6 px hover-lit pad above its split line as the purple RE pane (`ErrorSplitTopPadHoverAlpha` 0.30), so both panes react the same way to the pointer.

**UI - hover highlight on every button**

- Added `UIHoverWhite`, one shared hover effect for all runtime-built buttons: the fill moves 90 % of the way to white (`whiteRatio`) with an opacity floor (`hoverMinAlpha` 0.62, so a very transparent fill still reads as white), the label is darkened by `labelDarkenRatio` (0.88) so light text stays legible on the white fill, and both are restored exactly on exit (`smoothSpeed` 16, `SnapBackToBase` restores without a fade).
- Hover is decided by polling the pointer against the button rect every `hoverPollInterval` (0.05 s) with a `hoverSlackPixels` (2 px) tolerance, so a button that appears under a still pointer after a click lights up at once; `PointerEnter` / `PointerExit` stay as the immediate channel.
- Clicks are forgiving: releasing inside the rect plus `clickSlackPixels` (8 px) still counts, but `pressLeftRect` / `TrackPressSlip` cancel that grace as soon as the pointer leaves the button while held, so dragging across a row of buttons cannot fire the wrong one; `interactable` / `onClick` and the locked grey state are never touched, and a disabled button never lights up.
- `UIHoverWhiteSweeper` attaches the component to new buttons automatically (it rescans every 0.30 s to 1.50 s in 0.20 steps), skipping any button that already owns a hover highlight (an `EventTrigger` with `PointerEnter` / `PointerExit`) or was explicitly excluded via `ExcludeButton` / `DetachAndExclude`; `CodeSyntaxTutorialController` registers its progress chips through `DetachAndExclude(chipRt.gameObject)` so the chip's own grey / blue / green state colour is never fought over by the global effect, and `hoveredChipIndex` keeps exactly one chip lit while the pointer slides across the row (`ClearChipHover()` on every refresh and when the panel closes).

**Lives and game over reasons**

- `LivesManager` now carries a `GameOverReason` (`Lives`, `CriticalMiss`, `RuntimeError`): the defeat panel subtitle names the actual cause, and a runtime error keeps the current score while the gold core miss still drops the counter straight to 0.
- `ApplyRuntimeError` / `NotifyRuntimeError` are the entry the editor uses for both the injected loop guard and the frame timeout, and the RE detail is folded into one line and truncated by `TruncateForPanel` (46 chars for the subtitle) so a long stack trace cannot break the panel layout.

### v0.3.0

**Level 0 - Part 1 manual play**

- The former `Level 1 - Part 1` prologue became a playable level of its own: `TutorialController` still walks the player through `Q` (soul-cam), `WASD` / `Space` / `C` movement and the left-click laser, keeps the "blue `BOMB` block - never touch it" card (`bombWarningHoldSeconds` 5.5 s), counts `targetKills` (5) destroyed blocks and then hands over to Part 2 through `ScreenFade.PlayTransition(transitionFadeOutSeconds` 0.35, `transitionFadeInSeconds` 0.5) behind a one-shot flag, so the fade cannot fire twice.
- `LevelPresentation.ApplyLevel0()` shows the score HUD and the life bar with `bombEnabled` off (only red `ATTACK` blocks spawn), and `ScoreManager.SetLeakPenaltyEnabled(false)` keeps leaked blocks from costing score in either Level 0 part.
- The whole part is marked `LevelDirector.MarkManualPlayOnly()`: `Enter`, `Alt+O` and the `Open` entry of the code editor all return early, so the player cannot open code while the hands-on guide is still running.

**Level 0 - Part 2 free play**

- New endless part for pure left-click play: `LevelPresentation.ApplyLevel0Free()` reuses the same HUD / life layout without the guide cards, while `FlyingBlockSpawner.SetLegacyManualProfile(true)` swaps in the hand-play numbers of the early build (`legacySpawnInterval` 1.2 s, speed 0.5 ~ 1.2, `legacyMaxBlocks` 40) and restores the saved profile on `SetLegacyManualProfile(false)`, so no parameters leak between parts.
- Manual laser is legal in exactly these two parts: `CommandConsoleController` gates it on `level == 0 && (part == 1 || part == 2)`, and `/level 0 1` / `/level 0 2` are listed in the console help along with the renumbered teaching line.

**Level 1 - renumbered**

- The teaching line is now Part 1 (programming prologue) / Part 2 (editor intro) / Part 3 (C# syntax course) instead of the old 2 / 3 / 4, with `GameProgress.MaxPart` = 3, `LevelProgress.MinLevel` = 0, `MaxLevel` covering the four levels 0-3, and `NoLevel` / `NoCompleted` (`-1`) as the "no verified progress" sentinels.
- Existing saves are pulled forward once by `GameProgress.MigrateLevel0ShiftKey`: the old 1-1 becomes Level 0 - Part 1 and the old Part 2 / 3 / 4 map to the new 1 / 2 / 3. The migration runs before the "does this record belong to this part" check and is marked by a one-shot PlayerPrefs key, so progress is not shifted a second time on later launches.

**Level presentation**

- `LevelPresentation` gained the `ApplyLevel0()` / `ApplyLevel0Free()` presets on top of the four flags of `Apply(hudVisible, printScreenVisible, bombEnabled, livesEnabled)`, so the HUD, the print pane, the blue blocks and the life bar can be switched independently.

**Main menu - author GitHub**

- `MainMenuController.BuildUI` adds an `AuthorGitHubRow` directly below the author line: a 1200 x 28 row at the same centre anchor, laid out by a `HorizontalLayoutGroup` (`MiddleCenter`, 10 px spacing) that packs the official Octocat mark icon and the `AuthorGitHub` text (20 pt, `UITheme.TextSub`) left to right, so the icon always sits immediately left of the wording and the pair stays centred in both languages.
- The icon is an `Image` with `LayoutElement` locked to 24 x 24 (square, never stretched by the text length) whose sprite comes from `Resources/Sprites/github-mark.png` — a 256 x 256 white mark on a transparent background, tinted through `Image.color` (same colour as the text) so it reads on the dark home screen. `LoadGitHubMarkSprite()` tries `Resources.Load<Sprite>` first, then wraps the texture with `Sprite.Create`, and only if both fail falls back to `BuildFallbackGitHubMark()`, which draws a simplified mark at runtime so the row never loses its icon.
- Both the icon and the text are click-through links via `MakeClickableLink` / `MakeClickableIcon`: a left click on either calls `OpenAuthorGitHub()`, which runs `Application.OpenURL(AuthorGitHubUrl)` on `https://github.com/SEAN2022NAES`; hovering tints the icon and the text with the accent colour and leaving restores `UITheme.TextSub`.
- Language switches rebuild the row immediately (`LayoutRebuilder.ForceRebuildLayoutImmediate` after the text / font refresh), so the icon does not lag or drift while the labels change; window resizing is handled by the shared `CanvasScaler` (`ScaleWithScreenSize`, 1920 x 1080), so the icon and its spacing scale with the text.
- The author line now signs `作者  ·  SEAN MA` / `Author  ·  SEAN MA` (`AuthorName`), with the handle `github.com/SEAN2022NAES` (`AuthorGitHubHandle`) carried by the link row in both languages.

**Main menu - version label**

- A permanent version label sits in the bottom-left corner of the home screen (`Version` text, 18 pt, `UITheme.TextMuted`, anchored to the bottom-left corner, 220 px in from the left edge and 26 px above the bottom) and is filled from the new single source of truth, so it reads `版本  v0.3.0` / `Version  v0.3.0`.
- `Assets/Scripts/GameVersion.cs` holds `Number` (`"0.3.0"`) and `Display` (`"v" + Number`); `ProjectSettings` `bundleVersion` was bumped to `0.3.0` to match, and the label is refreshed together with the other home-screen texts in the language / font pass.

### v0.2.7

**Tutorials - editor intro**

- Added `EditorIntroTutorialController`, an 8-page `Level 1 - Part 2` course that teaches the editor itself before any C# syntax: how to open it (`Enter` / `Alt+O`), the five regions (title bar, line numbers, code area, red CE pane, purple RE pane and the split line), the caret and line numbers, `F6` compile-and-run, how to tell a red compile error from a purple run-time error, and the close / load / export keys.
- Pages 1 / 3 / 4 are gated by real actions (open the editor, put the caret into the code area, press `F6`), so `下一页` refuses to advance until the step is actually done; while the editor is open the card collapses to a narrow top strip (`Compact`) and expands back on close; `S` skips the course, `/level 1 2 n` jumps to page n, `PageCount` = 8.

**Tutorials - C# syntax course**

- `Course.Grammar` was expanded to the full 49-task C# syllabus (comments, declarations and types, `var`, `const`, operators, `if` / `else`, `switch`, `for` / `while` / `do`, arrays and `List<T>`, methods and so on), each task still passing on "the editor contains the target syntax **and** this compile succeeds", with the same three detail pages (writing, hand-holding, code animation) and the `‹ 细节 1/3 ›` pager on the card.

**Tutorials - cannon API course**

- `Course.Api` covers 15 tasks with same-family members merged into one lesson (`Print` / `PrintLine` / `ClearPrint`, the `GetAllObjects()` fields, `Fire(normal)`, `GetFireCooldown()`, `GameStart()`, `SetVisualVisible` / `SetPrintScreenVisible`); the receiver in the sample lines is no longer hard-coded to `tower.` but matched through `ApiRecv`, so a variable the player named anything still counts.

**Tutorials - Detail 3 diagrams**

- The third detail page learned to draw diagrams: `DiagramScene` / `DiaNode` / `DiaEdge` / `DiaStep` / `DiaTone` describe boxes and arrows, and concept-type tasks (control flow, call chains, mapping tables, relations) light them up step by step with a one-line "why this happens" narration (the `DS(...)` step scripts) instead of only replaying code.
- Diagrams share the memory page's slot and navigation: `PageCountOf` prefers `Mem` and falls back to `Dia`, `← →` still pages and `↓` still steps, the header "怎么读这张图" reuses one row (`DiaHeaderH` 46 px), and the stage is pre-built from pools of 14 boxes and 20 edges.

**Code editor - GlobalCode block**

- The editor now understands an in-house `GlobalCode { ... }` block (`GlobalBlockKeyword`, `ParseGlobalCode`): its declarations are hoisted to class level so they survive frames as fields, while everything else stays inside `Run(tower)`; the block is blanked in place so line numbers do not move, and a `templateLineToUser` map points template lines back to the player's own lines.
- Misuse fails before the compiler runs, with bilingual messages: a missing `{`, an unclosed `}`, more than one block, `tower` inside the block and the old `my_global` / `code_global` spellings are all called out, and the hint spells the right form `GlobalCode { int count = 0; }`.
- `GlobalCode` is highlighted in its own blue (`UITheme.SyntaxGlobal`, `#4C8CFF`, `UITheme.HexGlobal`) instead of the native keyword cyan, and `DEFAULT_CODE` / `DEFAULT_CODE_EN` now open with `GlobalCode { bool gameStarted = false; }` as the worked example.

**Block guide - cube faces**

- Cube face labels are no longer sized by guessing: `FitFaceLabel` measures the real `TextMesh` mesh bounds and sets `localScale` so the text fits inside `FaceTextMaxWidth` (0.80) of the 1-unit face, while `characterSize` stays pinned to `FaceTextBaseSize`; the label is pushed out by `FaceTextZ` (0.02) and re-fitted every frame after the text or the font changes, which removes both the "one frame of giant text" and the "words sinking into the face" cases.
- Face quads are built as double-wound geometry - one layer that stays visible whether the material culls back, front or nothing - so no co-planar second face can z-fight and no label pops out when the cube turns away.

**Cannon API - opening gate**

- Added `LevelOpeningGate`: Level 3 no longer starts on entry - the gate hides the cannon, hard-locks spawning and waits (`IsWaitingForGameStart`), and only the player's own code calling `tower.GameStart()` (`RequestStart()`, idempotent) really starts the level; `OpeningSeconds` = 5 s, and leaving the level or returning to the menu calls `Cancel()` to reset the wait.

**Cannon API - surface**

- `CodeTower.Fire(Vector3 normal)` replaces `FireAtPlane(A, B, C)`: the normal is normalised inside and a zero vector simply returns `false`. `GetAllObjects()` returns `TowerObjectInfo` with `Volume` / `InitialVolume` / `MaxHits` / `Size`, and `GameStart()` / `GetFireCooldown()` are the new entries the API course teaches.

**Origin hint**

- `OriginHintController` grew from a single course-entry bar into a state hint bar: it stacks up to two lines - `时间已静止 · 按下 E 解锁` while time is frozen and `你所在原点 · 按下 Q 解锁` while the view is locked to the origin - and hides itself on the home screen, in the pause panel, under the full-screen tutorial cards and while the editor or the course panel occupies the screen; the Level 0 - Part 1 guide card only covers the upper half of the screen, so it does not suppress the bar. `HintFontSize` = 30.
- The `开始语法课 / Start the course` jump was removed from the bar (it was not a gameplay hint); the entry now lives in the prologue card and on the last page of the editor intro.

**Spawner / presentation plumbing**

- `FlyingBlockSpawner` gained the legacy manual-play profile (`SetLegacyManualProfile`, `legacySpawnInterval` 1.2 s, `legacySpeedMin` / `legacySpeedMax` 0.5 / 1.2, `legacyMaxBlocks` 40, idempotent, with the previous values saved and restored) and its default spacing was retuned (`speedMin` 0.5 -> 0.7, `speedMax` 1.2 -> 2.2).
- `LevelPresentation.Apply(hudVisible, printScreenVisible, bombEnabled, livesEnabled)` split the life bar away from `hudVisible`, and `ScoreManager.SetLeakPenaltyEnabled` / `IsLeakPenaltyEnabled` let a level mute the leak penalty - the plumbing both Level 0 parts build on.

### v0.2.6

**Code editor - runtime error pane (RE)**

- The purple RE pane no longer keeps a fixed height and no longer has a drag grip: `GetReZoneAutoHeight()` now returns `reContentHeight + ReZoneChromeHeight` clamped between `ReZoneMinHeight` (64) and `GetReZoneMaxHeight()`, so the pane grows with the font and shrinks back with it; `BeginReSplitDrag`, `DragReSplit` and `reZoneManualHeight` were removed together with the grip.
- Top and bottom insets are symmetric around the split line (`ReTopInset` / `ReBottomInset`, the lower one counting only half the line weight), so the first and the last text lines keep the same breathing room.
- The pane background starts *below* the split line (`RuntimeErrorBg`, `offsetMax.y = -(ReSplitTopGap + ReSplitLineHeight)`) and is pushed to the first sibling, which removes the purple sliver that used to leak above the line.
- The 6 px strip above the line is now part of the split band (`RuntimeErrorSplitTopPad`): it fades in dim purple on hover (`ReSplitTopPadAlpha` 0.10 -> `ReSplitTopPadHoverAlpha` 0.30), counts as the band for hit-testing and never turns solid, so the line above keeps its weight.
- Clicking any part of the band (pad, 2 px bar or grip) collapses the pane through `ReSplitClickClose`, exactly like one `F10` press; the transparent hit area stays non-raycast so the band is not widened.
- `F11` toggles the RE pane on its own; while it is open `F10` closes it first and only moves on to the CE pane on the next press.

**Code editor - compile error pane (CE)**

- The red CE pane got the same treatment: a 6 px `ErrorSplitTopPad` above its bar fades in dim red on hover (`ErrorSplitTopPadAlpha` / `ErrorSplitTopPadHoverAlpha`), and `ErrorZoneBg` starts below the pad, so no colour leaks above the line.

**Code editor - font size**

- Minimum font sizes were raised to 14 (`ReFontSizeMin`, `ErrorFontMin`) to match the `Lang C#` label of the status bar, so a zoomed-out pane never becomes unreadable; `DefaultReFontSize` is 15.

**Tutorials - sample code**

- Every task card now labels its example block: `写法:` / `Syntax:` is followed by `示例代码:` / `Example Code:` before the code lines, 62 spots in total (18 grammar and 13 API tasks, both languages). The 4-space indent of the code lines is untouched, so the page-3 animation still locates its lines by indentation.

**Tutorials - navigation buttons**

- The footer buttons of the programming prologue (`BlockIntroController`) and of the course-intro panel (`CodeIntroTutorialController`) are laid out by `LayoutNavButtons()`: fixed 28 px gaps, the "next" width measured from the current label (`MeasureNavLabelWidth`) and clamped per panel, the whole group centred, and best-fit shrinking as a last resort, so the longest English labels no longer wrap or push out of the frame.

**Origin hint**

- Added `OriginHintController`: when the view is back at the origin and no panel is on screen, a `开始语法课 / Start the course` bar fades in at the bottom of the screen; it hides itself while soul-cam (Q) is on, while paused, or while a prologue / course / editor panel occupies the screen, and fades back in on return.

**Tuning**

- `CoordinateAxesDrawer.axisWidth` and `TutorialController.completionHoldSeconds` are serialized so both can be tweaked per scene.

### v0.2.5

**Code editor - error panel**

- The compile-error band is now a real pane with its own grip: dragging the bar above it sets `errorZoneManualHeight`, clamped between `ErrorZoneMinHeight` and `GetErrorZoneMaxHeight()` so the pane can neither disappear nor eat the code area, and `ErrorSplitGripHeight` gives the grip enough hit area to grab.
- It stays collapsed while the editor opens and pops up automatically only when a compile actually fails; F10 or the title-bar `Error Panel (F10)` button calls `ToggleErrorPanel` to bring the last diagnostics back, and the text is kept in memory while collapsed.
- Long diagnostics scroll on their own: `MeasureErrorHeight` measures the real content height, while `ApplyErrorScroll` / `UpdateErrorScrollBar` / `SetErrorScrollFromBar` / `HandleErrorWheelScroll` drive a vertical scrollbar and the wheel without touching the code caret.
- `Ctrl` + wheel zooms the error font (`HandleErrorFontZoom`, from `ErrorFontMin` up to `ErrorFontZoomMax`), so a wall of compiler text can be shrunk to fit.

**Code editor - font settings**

- Code and error font sizes are persisted under `atv.codeEditor.fontSize` / `atv.codeEditor.errorFontSize` (`LoadFontSettings` / `SaveFontSettings`) and restored the next time the editor opens, so the size chosen in one session survives a restart.

**Code editor - language and templates**

- `DEFAULT_CODE_EN` gives the starter template an English twin, and `HandleLanguageChanged` swaps the template, the title-bar chrome (F6 / F7 / F8 / F9 / F10), the hover tips and the error hints when the language is switched, so an English session no longer opens with Chinese sample code.

**Scrolling**

- The vertical scrollbar of the code area moved to its own colour (`UITheme.CodeScrollbarLight`, a light grey block) instead of reusing the thin cyan `CodeScrollbar` of the horizontal bar, so the two are told apart at a glance.

**Reset**

- `/lock` now also drops the saved font sizes (`ResetFontSettingsToDefault`, or `ClearSavedFontSettings` when the editor has not been built yet), so a factory reset really restores the default 24 / 18 instead of keeping the last hand-picked sizes.

**Block guide (Level 2 - Part 1)**

- The three footer buttons were re-spaced and the middle one widened to 300 px, so the longest English label (`Start the API course >`) no longer wraps inside its frame or collides with its neighbours.

**Grammar course - memory stage**

- The "how to read this stage" header (one box = one byte, little-endian) is now pinned to Task 2 - variables and types - through `MemHeaderTaskIndex`, instead of appearing on whichever task the player happens to be on when the memory page is first opened; every other task reclaims that height for the byte rows.

### v0.2.4

**Typography / 字体**

- Added `NotoSansMonoCJKsc-Regular.otf` (SIL OFL 1.1, 44 810 code points — exactly the coverage of the existing `NotoSansCJKsc-Regular.otf`, so no character that used to render now falls back) so Chinese can also be set in a monospaced face.
- `UIFontHelper.LoadForText` is now the single entry point for every font request and picks the face from the text itself: no CJK → `JetBrains Mono`; CJK mixed with Latin letters or digits → the monospaced CJK face; pure CJK → the proportional CJK face (`ContainsLatinLetter` / `ContainsLatinOrDigit` / `LoadChineseMono`). Every runtime-built text now goes through it, so ASCII embedded in a Chinese sentence keeps its column width.

**Code editor**

- The title bar re-labels itself on a language switch: the title, Stop (F7), Compile (F6), Open (F8), Export (F9) and the close button are all refreshed by `RefreshTitleBarChrome`, subscribed in `Awake` and released in `OnDestroy`.
- Chrome buttons are placed by measured width (`preferredWidth` plus a 12 px gap, right to left from ✕), so a longer English or Chinese label can no longer overlap its neighbour.
- Added `ResetForLevelChange()`: leaving a level clears the code text, the compiled runner, the undo stack and the `defaultCodeFilled` flag, so a `Run()` written for one level no longer keeps driving the turret in the next one. `LevelDirector.JumpTo` and the main-menu level entries both call it before any course starts.

**Grammar course — memory visualisation**

- A task can now carry a third page describing what the code does to memory: `MemScene` / `MemStep` / `MemVar` draw each variable as a labelled row, one cell per byte, with the little-endian order spelled out in the header, in-place value patches (a `for` counter changing mid-loop), ghost rows for code that allocates nothing, and badges for const / reference / stack frame / discarded.
- The stage steps by hand (↓) instead of auto-advancing, animates a new row in, re-lays itself after the editor splitter is dragged, and follows the language switch with English type names, notes and badges.
- Tasks without a memory scene keep the code-animation page, which also moved from auto-advance to manual stepping (the timer now only drives the tween).

**Reading pages (prologue and block guide)**

- Both paged readers take over the camera while open: `PlayerCameraController.SetViewBlocked` frees the cursor and disables look / WASD / E / Q / F1 while keeping ESC pause, so the camera no longer spins behind the panel as the pointer moves over it.
- `S` skips either course from any page, matching the on-panel skip button.
- Body text auto-fits: both readers step the font size down from a maximum to a floor until the longest page fits its box, so no page overflows on a shorter window.
- Block guide: the text column sits to the right of the cube viewport on fixed insets, and each face carries a single outward-facing label instead of a mirrored duplicate on the inner wall.

**Fixes**

- The pause panel now uses sorting order 260, above the block guide and the task cards, so pressing ESC inside a guide actually shows the pause panel instead of hiding it behind the guide.
- Returning to the main menu now ends the prologue and block-guide panels first — their sorting order (210) is above the menu (100), which previously left the menu invisible behind a guide.
- The command console no longer fires its laser while a reading page or the main menu holds the view.

### v0.2.3

**Licence / 许可**

- Switched the repository from the MIT licence to a custom dual licence: non-commercial use (personal study, teaching, research, non-profit open source) is free of charge but requires attribution and forbids any direct or indirect monetisation (advertising, paid downloads, in-app purchases, platform revenue sharing); any commercial use now requires a prior written licence from the author, with fees and terms negotiated per project. All rights are reserved by default.
- Rewrote `LICENSE` with an exhaustive definition of commercial use, attribution requirements, automatic termination on breach, warranty disclaimer, limitation of liability, and the author's right to interpret and to change the terms at any time.
- Added `LICENSE-COMMERCIAL.md` (commercial licensing scope, per-project / per-term / per-scope negotiation, legal consequences of unauthorised use) and `docs/COMMERCIAL-LICENSE-INQUIRY.md` (bilingual enquiry, reply and enforcement e-mail templates).
- Added `docs/LICENSE-MIGRATION-CHECKLIST.md` covering files to replace, every place that must carry a notice (README, source headers, About panel, in-game credits, store pages), and the evidence-preservation steps (Git history, software copyright registration, cold backups).
- Version note: v0.2.2 and earlier releases remain available under MIT and that grant cannot be revoked; the dual licence applies from v0.2.3 onward.

**Block guide (Level 2 - Part 1)**

- Level 2 - Part 1 is now a block guide instead of a code task: a cube spins in its own 3D stage while five pages explain its six faces — the travel face, the end-plane face, the start point, the block number, the block name and its data type — so a learner understands what `#0 ATTACK` of type `int` physically is before writing code against it.
- Each page lists the position and the facing of the highlighted face, and the last page offers "Skip the guide" to jump straight into the API course.
- The tower API course moved to Level 2 - Part 2, and the level map is now `levelBlockIntro (2,1)` + `levelApi (2,2)`.

**Programming prologue (Level 1 - Part 2)**

- Added `CodeIntroTutorialController` as a dedicated prologue that explains what a program is, what the editor does, and how a task is judged, using the same paged panel as the grammar course.

**Progress tracking**

- Task completion is now recorded per task instead of per course: `GameProgress` stores three independent done-sets (`TaskDoneKeyGrammar`, `TaskDoneKeyApi`, `TaskDoneKeyBlockIntro`), so leaving a course halfway keeps the tasks already solved.
- The course header shows the real count (`Task x/N · 已完成 n/N`) and only reports "all complete" when every task is done; otherwise it says the course was walked through with the remaining count, so the unlock condition (finish the grammar course to unlock Level 2, finish the API course to unlock Level 3) can no longer be satisfied by paging through without solving anything.
- `GameProgress.MaxPart`, `IsSupportedLocation` and `GetPartCount` now allow Level 2 to have two parts, and `ClearAll` resets all three done-sets.

**Navigation**

- `LevelDirector.JumpTo` maps `levelIntro (1,2)`, `levelGrammar (1,3)`, `levelBlockIntro (2,1)`, `levelApi (2,2)` and `level3 (3,1)`; the page count of each paged course is read from its controller.
- `CodeEditorController` suppresses the Enter prompt while either paged reading panel (the programming prologue or the block guide) is open, so pressing Enter cannot open the editor behind a tutorial page.

### v0.2.2

**UI theme**

- Added `UITheme` as the single source of colour for every runtime-built surface: the void background, the accent cyan, the on-accent (dark) text, the dimmed text, the editor and panel surfaces, and the syntax highlight colours.
- The menu, HUD, crosshair, hit indicator, lives bar, screen fade, tower print screen, developer console, developer overlay, settings panel, tutorial panel and code editor now read their colours from it instead of repeating literal `Color` values, so one edit re-colours the whole UI; text sitting on the accent colour switches to the dark on-accent colour instead of white.

**Code editor**

- The editor is segmented: past `segEnableThreshold` (15000) characters the code is split into blocks of at most `segCharBudget` (14000) characters and any block over 15500 characters is re-split, so a long file no longer hits the 16383-vertex limit of a single UI `Text`. The caret is converted between the block-local and the global index, and a cut is aligned to a blank line when one is close enough.
- The extra line each block end adds is filled with a diagonal stripe band, so the seam does not look like an editable empty line.
- Line height is measured per block (rendered preferred height divided by the rendered line count) instead of being derived from the font size, so the line numbers stay aligned with the code and no band of blank lines builds up past line 400.
- Column layout is skipped while the layout signature (text, font size, width, height) is unchanged, so typing no longer re-flows the whole document.
- Click placement is guarded for 0.5s after a click, because an `InputField` re-activates and rewrites the caret after the pointer is released: the guard hands the caret back on a drag of 6 pixels or more, on Shift, on any key press, on a change of the text length, or when the window expires, and a double click (under 0.35s and 30 pixels apart) is left to the field.
- The click position is converted to a character index through `InputField.GetCharacterIndexFromPosition` and falls back to the measured character width, so a click lands on the character under the pointer.
- The scroll follows the caret using the block-local line multiplied by the measured line height, with a two-way gate that stops a typing frame from bouncing between two rows.
- Dragging a selection outside the viewport rolls the selection back instead of letting the caret run away.
- Added a code file picker: browse folders page by page, open a `.cs` file into the editor, or save the current code to a chosen folder, with a desktop shortcut, a parent-folder entry, a remembered last directory and a hover tip on every control.
- `Alt+O` and `Ctrl+Shift+O` open the editor from anywhere; `Ctrl+O` is only honoured outside the Unity editor, because the editor consumes it for File > Open Project.

**Syntax tutorial panel**

- The panel is split left and right inside the fixed half-screen: goal, hints, checks and completion state on the left, the signature and sample code on the right, with a thin divider between them. When a task has no sample code the left column spans the full width and the right column and divider stay hidden.
- Each column picks its own font size, from its maximum down to its minimum, until the measured text fits the shared height, so a long task no longer shrinks the whole panel.
- The Level 1 laser hint is rewritten: each hit eats one layer, a block's layers equal its own maximum HP, and the bottom `HP: current/max` line is explained before the first shot.

**Maintenance**

- Added `CodeEditorCaretGuard` (`[DefaultExecutionOrder(20000)]`), the small component the editor attaches to itself to run its click-guard tick in `LateUpdate`.

### v0.2.1

**Syntax tutorial layout**

- The tutorial split is now a fixed 50/50 split: the code editor always takes the top half of the workspace and the guide panel the bottom half, whatever the window size and whatever the task text length, and the guide body font shrinks step by step (`18` down to `13`) when the text does not fit instead of growing the panel.
- A window resize recomputes the split, so the two halves stay exactly equal and the editor's bottom reserved height always matches the guide panel height.

**Tutorial task navigation**

- The progress chips in the code syntax tutorial are clickable: clicking a number switches to that task inside the same course, and hovering brightens the chip to show it responds. A jump only moves the current task pointer, so completed marks and level progress are left alone and no jump crosses into another course.
- A jump clears the stale compile snapshot, re-evaluates both the syntax and the compile checks against the current editor content, and syncs the resume checkpoint.
- The C# grammar course (Level 1 - Part 2) now opens with the comment task, so `// single line` and `/* multi line */` are introduced before any statement, and the API course (Level 2 - Part 1) runs `Print` then `PrintLine` then `ClearPrint` before the object-inspection and firing tasks.

**Code editor**

- The error and status strip at the bottom of the editor now uses the editor background colour while the split layout is active (it keeps the darker shade in the fullscreen editor), and the editor rect extends one pixel toward the guide panel, so no dark seam shows between the two halves.
- Compile errors no longer print the `CS` prefix twice (`CSCS0103`): the error number is normalised before it is shown.

**Main menu**

- Removed the hint line at the bottom of the main menu; the key reference is no longer shown there.

### v0.2.0

**Version numbering**

- The published tags were renumbered so that each release carries a patch number one lower than before: `v0.1.5` became `v0.1.4`, `v0.1.4` became `v0.1.3`, and so on down to `v0.0.2` becoming `v0.0.1`; the Foundation notes below are now `v0.0.0`.
- Every renamed tag still points at the original commit, and the old tag names were removed from the remote, so no commit content and no history were rewritten.
- The release notes in this file follow the new numbering from `v0.2.0` onwards. Commits created before this release keep their original `Release vX` messages in the Git history, so a checkout of an older tag still shows the previous numbering in its copy of this file.

**Engine migration**

- The project moved from Tuanjie `1.11.0` on `2022.3.62t17` to Unity `2022.3.62f3c1` (changeset `1623fc0bbb97`); `ProjectSettings/ProjectVersion.txt` now pins the Unity editor and the Tuanjie version key is gone.
- Serialized YAML headers were rewritten from `tag:yousandi.cn,2023` to `tag:unity3d.com,2011`, and the asset `.meta` GUIDs were regenerated as unique 32-character hex values, so Unity imports the assets as native ones instead of re-importing them as foreign files.
- Tuanjie-only project settings (`AutoStreamingSettings`, `TextureManagerSettings`, `ThreadInfoSettings`) were removed, together with the OpenHarmony platform fields, the editor encryption keys, and the WeChat mini-game slimming block.
- `Packages/manifest.json` and `Packages/packages-lock.json` no longer reference `com.unity.modules.infinity`.
- The code tower compiler toolchain is resolved at runtime from `EditorApplication.applicationContentsPath` instead of a hard-coded Tuanjie install path.

**Code editor**

- The hand-written scrollbars were rebuilt: both handles stay hidden and the content height is refreshed whenever the viewport resizes, so a paused editor (time scale 0) no longer shows a slider over empty space.

**Developer console**

- The backquote key now only opens the console: while the console is open the character is typed into the input field instead of closing it, and ESC remains the only way to close it.

### v0.1.4

**Lives and defeat**

- Added `LivesManager`: a run starts with 5 lives, and destroying a blue (BOMB) block costs one life, while red (ATTACK) blocks never cost lives.
- Added the lives HUD directly under the score HUD, with empty and danger color states, plus a defeat panel at 0 lives that offers restart and return to menu.
- Lives are re-opened on every level jump and the defeat panel is cleared; the main menu turns the whole system off, and the tutorial keeps it off.

**Block health by type**

- Block HP is now assigned by type in a single place: blue (BOMB) blocks always carry 1 HP and die in one hit without splitting into remnants, while red (ATTACK) blocks keep the random 1–6 layers.
- The crosshair block info now reports remaining HP over the block's max HP (`N/N` down to `1/N`), and the line sits above the bottom hint bar instead of overlapping it.
- The selected-block info line can be offset horizontally by the code syntax tutorial so it stays inside the left half of the split layout.

**Progression and unlock**

- Added `LevelProgress`: levels 1–3 unlock as the previous one is completed, and unlock and completion state persist across sessions.
- Added the `/unlock` developer command (alias 解锁) to unlock every level at once; the main menu greys out locked levels and refreshes as soon as an unlock lands.

**Resume and high score**

- Added `GameProgress` for save data: the resume checkpoint (level, part, section), the session position, and per-level high scores are stored in `PlayerPrefs` under the `ABOVETHEVOID.*` keys.
- A level position writes the checkpoint once it has been applied, and a `/level` jump always overwrites the old checkpoint, so a jump is never pulled back by an older save.
- Finishing a Level 3 run settles the score into the per-level high score before the score is reset.

**Settings persistence**

- The settings panel persists mouse sensitivity, field of view, and the frame rate cap to `PlayerPrefs`, one key per option, and restores them on the next launch.
- Added a field of view slider (50–110 degrees, default 90) with an `OnFieldOfViewChanged` event that the camera applies live.
- Added the V zoom key on the camera: hold to narrow smoothly toward 32 degrees over 0.3s, with sensitivity optionally scaled by zoom and a warning shown when the FOV gets too wide.

**Input routing and commands**

- Added `EscapeRouter` as the single ESC entry point, resolving in priority order: code editor open, then console open, then defeat panel, then main menu, then pause inside a level; no component reads ESC on its own any more.
- Added `/lock` (alias 锁定) as a factory reset of level progress, settings, and editor code, gated by a 15 second confirmation window in which `/lock` must be entered again.
- The code editor gained `ResetCodeToDefault` so `/lock` restores the initial sample template and drops the undo and redo stacks.
- While the main menu is visible, Enter is ignored everywhere: it neither opens the editor nor submits a focused menu button.

**Presentation**

- Added `LevelPresentation.ApplyMainMenu` and `RestoreAxes`: the main menu hides the score HUD, the print screen, the time hint, and the whole coordinate axes, and stops blue blocks from spawning.
- Entering Level 3 now forces a normal state: the code editor is closed and the editor prompt cleared, a leftover E-key time freeze is released, and `timeScale` is set back to 1.
- The code syntax tutorial moved to a top and bottom split: the editor takes the upper block and the guide panel spans the bottom of the screen, each sized to align with the other.
- The developer overlay runtime now accumulates unscaled time, so it keeps running while the game is paused.

### v0.1.3

- Fixed the level opening hold: entering Level 3 from another level with `/level` no longer spawns blocks immediately; the opening pause is now enforced by a hard timer on the spawner.
- Added `LevelOpeningGate`, `LevelPresentation`, and `ScreenFade` for unified level openings, presentation state, and fade transitions.
- Added `CodeSyntaxTutorialController` for the code syntax teaching flow.
- Simplified `CodeTower.FireAtPlane` to three parameters `(A, B, C)` for a plane that always passes through the origin.
- The code tower body stays permanently hidden; only its interface remains visible.
- Corrected coordinate axis label orientation, color, and distance compensation.
- Block HP is capped at 6 and decrements as hits land.
- Manual laser (left mouse) is limited to the Level 1 - Part 1 tutorial; other level parts rely on tower code and automatic laser scripts.
- Closing the code editor or the developer console with ESC no longer also pauses the game.
- The `/level` developer command now accepts an optional third parameter to jump directly to a chapter.
- Refined Level 1 tutorial hints and transitions.

### v0.1.2

**Scoring**

- Added `ScoreManager` for per-run scoring: destroying a block awards a base of 10 plus 20 times its initial volume plus 3 per initial HP layer.
- A red (ATTACK) block that reaches the origin plane costs 5 plus 15 times its remaining volume, so letting a worn-down remnant through costs less than losing a whole block.
- Blue (BOMB) blocks can still be cut and destroyed, but they are score-neutral: no reward and no penalty entry point exists for them.
- The score may go negative, since leak penalties always apply.
- Added the top-left score HUD showing the current score plus the last delta, which fades after 1.2s; negative scores are styled in red.
- The HUD is kept above the main menu, tutorial, and code editor, and the score resets automatically when a level starts or restarts.

**Blocks**

- Blocks now carry 1–7 randomly rolled HP layers; each laser hit removes exactly one layer whose thickness is the initial size divided by the layer count.
- A block that is cut through splits into remnant blocks that inherit the source block's HP and initial size, so an already-damaged block is never reset by the split.
- Spawning was re-tuned for score play: 0.12s interval, up to 400 active blocks, attack ratio 80 and bomb ratio 60.
- Spawner exposes a `PlayerKills` counter alongside the active block list.

**Code tower**

- Fire cooldown lowered to 0.0285s (about 35 shots per second) and the laser radius to 0.02 with a 0.15s visual, keeping high-rate fire readable.
- Added a world-space `print` screen standing on the blue X axis (world +Z) above the origin: `Print`, `PrintLine`, and `ClearPrint` write to it instead of the Unity console, auto-sizing between 5.2–9.5 m wide and 1.2–5.5 m high while retaining up to 24 lines.
- Added `GetAllObjects()` returning `TowerObjectInfo` records (index, type, HP, position, velocity, params, volume, initial volume, max layers, size) so user code can choose targets by value.
- Exposed `FireAtPlane(A, B, C, D)` and `GetFireCooldown()` for scripted aiming and rate control.

### v0.1.1

**Code editor**

- Added `CodeEditorController`: press Enter to open or close, ESC to close; it stays closed during the tutorial and while the developer console is open, and restores a visible settings panel before opening.
- Opening the editor freezes time, releases the cursor, and blocks camera input; closing restores the previous pause or freeze state.
- The layout is built purely in code: title bar, left line-number column, a code area with a transparent input field layered under a read-only rich-text view, and a bottom error/status strip.
- C# lexical highlighting colors keywords cyan, strings green, numbers pink, comments gray-green, and neutral text white, with `<` replaced by a full-width ＜ so rich-text tags are not swallowed.
- Added vertical and horizontal scrollbars with proportional thumbs, mouse-wheel paging, arrow-key character scrolling at line edges, and Ctrl + wheel font zoom anchored on the hovered line.
- Added undo/redo on a 100-step snapshot stack.

**Compile and run**

- User code is compiled at runtime through `CSharpCodeProvider` inside a generated template wrapper, with compile error line numbers mapped back to the user's own code.
- On a successful compile the editor closes and the user's `Run(tower)` is called every frame; runtime exceptions stop execution and are reported in the status strip.
- The default sample code is inserted on first open and demonstrates the tower interface syntax.

**Tower and UI**

- Added `CodeTower` at the origin with a cylinder base, a rotating barrel, and a cyan muzzle tip, colored `#3A3A3A` and built entirely from code.
- Tower laser defaults: radius 0.15, range 60, 0.9s visual, 0.25s cooldown, firing along the aim direction and triggering the existing laser-fired event.
- Public API for user code: `Position`, `AimDirection`, `CanFire`, `Cooldown01`, `CooldownLeft`, `NearestBlock`, `ActiveBlockCount`, `RandomRange`, `Log`, `DrawAimLine`, `SetVisualVisible`, `Aim`, and `FireLaser`.
- Added `UIFitScreen` to keep the new editor and tower UI fitted to the screen; hit indicator, crosshair, overlay, spawner, and level UI were updated to coexist with the editor.

### v0.1.0

**Menus and language**

- Added `MainMenuController` with project information, level entry points, and Chinese/English selection.
- Added `Localization` with a `GameLanguage` switch (Chinese / English), a lookup helper for UI strings, and font switching: Microsoft YaHei for Chinese and Consolas for English and digits.
- Bundled `msyh.ttc` so Chinese UI text renders at runtime, and routed dynamic text through `UIFontHelper` to avoid missing glyphs.

**Tutorial (Level 1 - Part 1)**

- Added `TutorialController`, a six-step guided flow: welcome overview, press Q, move, fire laser, plane kill, and a C# automation teaser.
- Movement teaching requires holding each of the six keys (WASD, Space, C) for about one second, with a green charge fill that must be recharged if released early and a brighter completed key state.
- Block spawning is suspended during the early steps and restarted at the plane-kill step, so players first watch blocks vanish on the plane and then practise destroying them.
- The tutorial can be restarted from the menu or a level jump, and leaving it hides the panel, clears the field, and suspends spawning.

**Levels**

- Added `LevelDirector` plus the developer command `/level <level> <part>`: a jump hides the menu, resets the player to the level start, clears every block, and restarts spawning.
- Only Level 1 - Part 1 is implemented; other level parts return a "not yet available" message.
- The top time hint is hidden in Level 1 - Part 1 and kept for later level parts.
- Added `AutoLaserExample` as a sample automatic firing script and improved block hit feedback for it.

### v0.0.2

**Blocks**

- Added `FlyingBlock` and `FlyingBlockSpawner`: axis-aligned blocks spawn on the faces of the ±10 region and travel toward the origin.
- Spawner defaults: 1.2s interval, 5s start delay, up to 40 active blocks, speed 0.5–1.2, and a random side sum of about 2–3 with a 0.4 minimum per side.
- Added three block types with fixed colors and on-block labels: red ATTACK, green HEAL, and blue BOMB, rolled at 50 / 20 / 30 percent.
- Blocks carry a spawn id, move direction, and geometry helpers (`GeometryCenter`, `HalfExtents`) used by hit detection.

**Aiming and feedback**

- Added `CenterMarker.shader` and a per-block center marker that inverts against the surface behind it, switching between black and white variants depending on whether the white face is being viewed.
- Added `BlockHitIndicator` so the crosshair highlights while it is aimed at a block.
- Added the laser destruction hooks `ApplyLaserHit` and `DestroyBlock` with configurable damage and a destruction reason, so the console and future towers can destroy blocks.
- Updated the coordinate axes drawer and camera controller so the new blocks and feedback render correctly in both flight modes.

### v0.0.1

**Developer tools**

- Added `CommandConsoleController`: press Enter to open or close, ESC to close; while open it freezes time, releases the cursor, and blocks camera input through the camera controller's external-block flag.
- Command handling was split into `CommandType`, `CommandData`, and `CommandParser` with case-insensitive bilingual aliases: `help`/`帮助`, `laser`/`发射激光`, `tp`/`teleport`/`传送`, `timescale`/`时间流速`.
- `laser`, `teleport`, and `timescale` are parsed and dispatched to fixed placeholder handlers, ready to be filled in later.
- Added `DevOverlayController` (F3): an upper-left panel showing world position on x / y / z, the session start time to the millisecond, and the elapsed run time.
- Added the E-key time stop on the camera controller, with elapsed time frozen while time is stopped.

**HUD**

- Added the Minecraft-style inverted crosshair (`CrosshairController`): four segments plus a center dot drawn with an inverting material (`InvertCrosshair.shader`, Blend OneMinusDstColor Zero) so it stays readable on any background.
- The crosshair falls back to a white core with a black outline when the inverting material is missing.
- Added the top-center time hint (`TimeHintController`): `mm:ss` under one hour and `HH:mm:ss` after, using Consolas from `Resources/Fonts/consolas.ttf` with an Arial fallback.
- Added `UIFontHelper` for runtime font loading, and wired the settings panel and camera controller to cooperate with the new frozen and modal states.

The core experience includes a 3D coordinate system, an origin camera, mouse look, settings, pause support, and two free-flight modes.

### v0.0.0

**Foundation**

- Initial scaffold of the Tuanjie project: `ProjectSettings/ProjectVersion.txt` pins Tuanjie `1.11.0` on the `2022.3.62t17` editor line, and `Packages/manifest.json` adds only `com.unity.ugui` on top of the built-in modules.
- Everything is assembled from code with no prefabs: the `GameSceneSetup` editor tool creates and opens `Assets/Scenes/Main.unity` on editor load (or through the `ABOVE THE VOID -> 一键搭建游戏场景` menu), switches Active Input Handling to Both, and drops a single `GameBootstrap` object into the scene.
- At runtime `GameBootstrap` reuses or creates the Main Camera at the origin, then adds the axes drawer, the camera controller, and the settings UI, each guarded by an existing-instance check.
- The starting scene is a bare dark stage: Main Camera at (0, 0, 0) with a 0.01 near clip plane and a solid (0.07, 0.07, 0.11) background, plus a directional light.

**Coordinate axes**

- Added `CoordinateAxesDrawer`, which draws the ±X / ±Y / ±Z lines, arrow heads, and 1-unit ticks with `LineRenderer` over the range [-20, 20] (`axisLength` 20, `tickStep` 1, tick length 0.08, axis width 0.06, arrow size 0.4).
- Axis convention of this version: Z is the green vertical axis, Y the red left axis, and X the blue right axis; the negative halves use inverted colors, and only the ±1 ticks keep the axis color while the remaining ticks stay white.
- The X / Y / Z letters are `TextMesh` labels kept at a constant screen size by `BillboardToCamera`, with a horizontal flip option used by the mirrored Z label.
- Axis materials prefer `Sprites/Default` so the `LineRenderer` vertex colors stay saturated, falling back to `Unlit/Color` when that shader is missing.

**Camera and input**

- Added `PlayerCameraController` with a Normal / Spirit / Paused state machine; Normal pins the camera to the origin and only rotates it.
- Mouse look uses a locked cursor with yaw 45 and pitch -35.264 at startup so all three positive axes are in view; pitch is clamped to ±85 degrees and sensitivity defaults to 1.75 (clamped to 0.1 - 50).
- Q enters strict axis movement (W / S on X, A / D on Y, Space / C on Z) and F1 enters camera-relative free flight; pressing the same key again returns the camera to the origin, while pressing the other one swaps the mode in place.
- Flight speed is 3 m/s with a 2x LeftShift sprint, and every position component is clamped to [-20, 20].
- ESC pauses in any mode: `Time.timeScale` is set to 0, the cursor is released, and the mode from before the pause is restored on resume.

**Settings UI**

- Added `SettingsPanelController`, which builds its own Screen Space Overlay canvas, `EventSystem`, top-right settings button, and centered pause card entirely in code.
- The pause card carries a sensitivity slider (0.5 - 10, default 1.75) that raises `OnSensitivityChanged`, while the settings and resume buttons raise `OnPauseRequested`, keeping the UI decoupled from the camera controller.

---

## 1. Features

| Feature | Description |
|---|---|
| 3D coordinate system | Coordinate range [-20, 20]. Z is the green vertical axis, Y is the red left axis, and X is the blue right axis. |
| Origin camera | The Main Camera remains at (0, 0, 0) in Normal mode. |
| Mouse look | Locked cursor with adjustable sensitivity in the pause/settings panel. |
| Main menu | Startup menu with project information, language selection, level entry points, an author GitHub link, and a permanent version label in the bottom-left corner. |
| Level 0 - Part 1 | Hands-on tutorial: `Q` soul-cam, `WASD` / `Space` / `C` movement, left-click laser, and the "never touch the blue block" rule; ends after 5 kills. |
| Level 0 - Part 2 | Free play: endless left-click shooting with the early hand-play spawn profile, no code and no life loss. |
| Level 1 - teaching line | Part 1 programming prologue, Part 2 editor intro (8 pages), Part 3 C# syntax course (49 tasks). |
| Flying blocks | Axis-aligned blocks travel toward the origin; six live types, each with its own colour and label: red `ATTACK` (1-6 hp, scores, leak costs score), blue `BOMB` (1 hp, costs a life, blocks rays), purple `SPLIT` (shatters into 3 faster shards), gold `CORE` (must be hit, leaking is an instant loss), cyan `SPEED` (flies faster, killing it slows the whole field), green `HEAL` (1 hp, restores a life, no score penalty). All colours / tags / wording live in `BlockTypeCatalog`. |
| Score system | Earn points for destroying Attack / Split / Speed / Core / Heal blocks (with a per-type kill bonus), receive penalties when Attack or Split blocks leak, and keep Bomb blocks score-neutral. |
| Lives | A run starts with 5 lives; destroying a Bomb block costs one, destroying a green Heal block restores one (max 5), letting a gold Core block reach the origin plane ends the run immediately, and a runtime error (RE) ends the run with the current score kept; the defeat panel names the actual cause through `GameOverReason`. |
| Level progression | Levels unlock one after another on completion and stay unlocked across sessions. |
| Save data | Resume checkpoint, per-level high scores, sensitivity, field of view, and frame rate cap persist across launches. |
| Developer console | Inspect state and navigate to supported level parts. |
| Code editor | Press Enter to edit tower code with syntax highlighting, diagnostics, undo/redo (grouped so one paste is one `Ctrl+Z`), runtime execution, and an in-house `GlobalCode { ... }` block for state that must survive frames; Level 3 code is saved across sessions, and a three-stage infinite-loop guard (static scan, injected `LoopGuard`, 1 s frame budget) turns a hang into a recoverable RE. |
| Runtime error pane | Runtime (RE) and compile (CE) errors are shown in their own panes, each with an adaptive height, a hover-lit split band, and its own scrollbar. |
| Origin hint | A state hint bar at the bottom: `时间已静止 · 按下 E 解锁` while time is frozen and `你所在原点 · 按下 Q 解锁` while the view is locked to the origin. |
| Pause | Press ESC in any gameplay mode to pause and resume. |
| Level 3 opening gate | The level waits for the player's own `tower.GameStart()` before spawning starts. |
| Q / F1 modes | Strict axis movement or camera-relative free flight. |

## 2. Requirements

- Unity **2022.3.62f3c1** (revision `1623fc0bbb97`).
- Built-in Render Pipeline or URP as supported by the installed Unity editor.
- The project uses the legacy Input Manager API (`Input.GetAxis`, `Input.GetKey`).
- Set `Project Settings -> Player -> Active Input Handling` to **Both** or **Input Manager**.

## 3. Project Structure

```
ABOVE THE VOID/
├── Assets/
│   ├── Editor/
│   │   └── GameSceneSetup.cs           # Scene setup utility
│   └── Scripts/
│       ├── GameBootstrap.cs              # Runtime scene bootstrap
│       ├── MainMenuController.cs         # Main menu and level entry points
│       ├── TutorialController.cs         # Level 0 Part 1 hands-on tutorial
│       ├── Localization.cs               # English/Chinese UI localization
│       ├── LevelDirector.cs               # Level and part navigation
│       ├── FlyingBlock.cs                 # Flying block behavior and visuals
│       ├── FlyingBlockSpawner.cs          # Block spawning and registration
│       ├── BlockHitIndicator.cs           # Crosshair hit feedback
│       ├── ScoreManager.cs                # Per-run score and HUD
│       ├── LivesManager.cs                # Lives HUD and defeat panel
│       ├── LevelProgress.cs               # Level unlock progress
│       ├── GameProgress.cs                # Save data: resume point and high scores
│       ├── EscapeRouter.cs                # Single ESC input router
│       ├── CodeEditorController.cs        # In-game code editor and runner
│       ├── CodeEditorCaretGuard.cs       # Click-caret guard tick for the editor
│       ├── CodeSyntaxTutorialController.cs  # Level 1 Part 3 grammar and Level 2 Part 2 API course panel
│       ├── EditorIntroTutorialController.cs  # Level 1 Part 2 editor intro (8 pages)
│       ├── CodeIntroTutorialController.cs   # Level 1 Part 1 programming prologue
│       ├── BlockIntroController.cs          # Level 2 Part 1 block guide (cube faces)
│       ├── OriginHintController.cs          # State hint bar (E = resume time, Q = soul-cam)
│       ├── CodeTower.cs                   # Code-controlled tower interface
│       ├── LevelOpeningGate.cs            # Level 3 gate that waits for tower.GameStart()
│       ├── UIFitScreen.cs                 # Screen-fitting UI helper
│       ├── UITheme.cs                     # Single colour source for the whole UI
│       ├── GameVersion.cs                 # Single source of truth for the version number
│       ├── PlayerCameraController.cs      # Camera and movement state machine
│       ├── CoordinateAxesDrawer.cs        # 3D coordinate axes
│       └── SettingsPanelController.cs     # Pause and settings UI
├── Packages/
│   └── manifest.json                   # Package dependencies
└── README.md
```

## 4. Quick Start

1. Open this folder with Unity Hub or the Unity editor.
2. The editor automatically creates and opens `Assets/Scenes/Main.unity` when the scene does not exist.
3. Press Play to open the main menu.
4. Choose a language and start Level 1. The tutorial controls the initial spawning sequence.

If the scene is not generated automatically, use `ABOVE THE VOID -> Setup Game Scene` in the Unity editor. The tool enables the required input handling, creates the scene, attaches `GameBootstrap`, and saves `Assets/Scenes/Main.unity`.

For a manual setup, create an empty scene, add an empty GameObject with `GameBootstrap.cs`, and press Play. The bootstrap creates or reuses the Main Camera, coordinate axes, player controller, UI, menu, tutorial, and block systems.

## 5. Manual Setup

| Step | Action |
|---|---|
| 1 | Create or confirm a Main Camera tagged `MainCamera` at position (0, 0, 0). |
| 2 | Create an empty `CoordinateAxes` object and attach `CoordinateAxesDrawer`. |
| 3 | Create a `PlayerCameraController` object and attach `PlayerCameraController`. Leave `Player Camera` empty to use `Camera.main` automatically. |
| 4 | Create a `UI_SettingsPanel` object and attach `SettingsPanelController`. |
| 5 | Press Play and verify that the main menu appears. |

> `PlayerCameraController.Start()` automatically finds `SettingsPanelController` and subscribes to sensitivity updates. Keep the UI and player controller objects in the same scene.

## 6. Controls

| Input | Action |
|---|---|
| Mouse movement | Look around. |
| W / S | Move along the X axis in Spirit mode. |
| A / D | Move along the Y axis in Spirit mode. |
| Space / C | Move along the Z axis in Spirit mode. |
| Left Shift | Sprint at 2x movement speed. |
| Q | Enter or leave strict coordinate-axis mode. |
| F1 | Enter or leave camera-relative free-flight mode. |
| E | Freeze or resume time. |
| ESC | Pause or resume gameplay. |
| `~` | Open the developer console (ESC closes it). |
| Enter | Open or close the code editor (also `Alt+O` or `Ctrl+Shift+O` from anywhere). |
| Settings button | Open the pause/settings panel. |

## 7. Camera State Machine

```
             Q                          Q
  Normal (origin look) <----------> Spirit (free flight)
       ^  |                         ^  |
       |  ESC (pause/resume)        |  ESC (pause/resume)
       |  v                         |  v
       Paused (timeScale = 0, cursor unlocked, pause panel visible)
```

- **Normal**: The camera stays at the origin and rotates in place.
- **Spirit**: The camera can move. Movement uses the camera's horizontal direction.
- **Paused**: The previous gameplay state is saved and restored on resume. Sensitivity can still be adjusted while paused.

## 8. Camera Design

The project uses a **locked cursor with adjustable sensitivity** instead of an orbit camera around the origin:

1. The Main Camera can remain at the required origin position (0, 0, 0).
2. Normal look and Spirit movement share the same mouse rotation logic.
3. FPS-style controls make sprinting, pitch limits, camera shake, and touch controls easier to add.

An orbit camera can be added later with `yaw` and `pitch`: `pos = origin + Quaternion.Euler(pitch, yaw, 0) * radius * Vector3.back`.

## 9. Adjustable Parameters

Use the Inspector to adjust:

- `CoordinateAxesDrawer`: axis length, tick spacing, line width (`axisWidth`), arrow size, and axis colors.
- Coordinate convention: X is right, Y is left, and Z is vertical. The first unit tick uses the matching axis color.
- Spirit movement is limited to X/Y/Z in [-20, 20].
- Axis labels use generated colored TextMesh objects and compensate for camera distance.
- `PlayerCameraController`: mouse sensitivity, pitch limits, movement speed, sprint multiplier, and key bindings.
- `SettingsPanelController`: sensitivity range and UI colors.
- `FlyingBlockSpawner`: spawn interval, block size limits, speed, spawn distance, and block type probabilities.
- `FlyingBlock`: size, speed, overlap margin, and externally controlled destruction.
- `UITheme`: the whole UI palette (void background, accent, on-accent text, dimmed text, editor surfaces, syntax colours).
- `CodeEditorController`: editor font sizes (RE clamped to `ReFontSizeMin` 14 / `ReFontSizeMax` 32, default 15), line height, caret blink rate, the Enter / `Alt+O` / `Ctrl+Shift+O` / `F10` / `F11` bindings, and the segment thresholds (`segEnableThreshold`, `segCharBudget`).
- `TutorialController`: `completionHoldSeconds`, how long the Level 1 completion banner stays before moving on.

## 10. Future Extensions

- Ground grid or reference planes for easier positioning.
- A player capsule and physics-based third-person Spirit mode.
- Migration to the new Input System with gamepad and touch support.
- A dedicated `GameStateManager` for menus, dialogue, and combat states.
- Save data for sensitivity, camera orientation, and world coordinates.
- Interactive coordinate markers and camera teleportation.

---

## 11. Known Notes

- The UI, coordinate axes, and gameplay systems are created at runtime. Save a manually configured scene if you need persistent scene objects.
- If axis materials render incorrectly in URP, replace the LineRenderer material with `URP/Unlit/Color`.
- Pausing uses `Time.timeScale = 0`; UGUI buttons and sliders remain interactive while paused.
- Runtime localization supports English and Simplified Chinese.

---

## 12. License / 许可

**一句话结论 / In one line**

- **学习、教学、研究、非盈利开源 —— 免费，但要署名，且不能有任何盈利。**
- **上架发行、商用集成、公司内部使用、收费课程、广告变现 —— 必须先拿到作者的书面商业授权。**
- **Free** for study, teaching, research and non-profit open-source projects, **with attribution and without any
  monetisation**. **Commercial use** — publishing, commercial integration, internal company use, paid courses,
  advertising — **requires a prior written licence from the author.**

**非商业用途可以做什么 / What non-commercial use allows**

- 下载、阅读、运行、调试本项目，学习坐标系统、相机状态机、方块系统、代码塔、运行时 C# 代码编辑器与关卡编排的实现。
- 在课堂、社团、公开课中演示讲解；在**不收费、无广告、无付费入口**的前提下分发副本。
- 修改本项目、创作衍生作品，用于个人学习或非盈利开源项目。

**非商业用途不能做什么 / What it forbids**

- 任何直接或间接盈利：付费下载、内购、广告、平台流量分成、赞助、收费课程、众包募资等。
- 在商业项目、公司内部生产、外包交付或软件即服务（SaaS）中使用。
- 删除或篡改版权声明与作者署名；改用其他许可重新发布。
- 单独或成规模提取代码与资源用于构建竞品、素材库或训练营利性模型。

**商业用途 / Commercial use**

商业授权按项目、期限、范围分别协商，不公开报价。请通过
[`LICENSE-COMMERCIAL.md`](LICENSE-COMMERCIAL.md) 了解授权范围与流程，并使用
[`docs/COMMERCIAL-LICENSE-INQUIRY.md`](docs/COMMERCIAL-LICENSE-INQUIRY.md) 中的模板发起咨询。
Commercial licences are negotiated per project, term and scope; no public price list.
See [`LICENSE-COMMERCIAL.md`](LICENSE-COMMERCIAL.md) for scope and process, and use the templates in
[`docs/COMMERCIAL-LICENSE-INQUIRY.md`](docs/COMMERCIAL-LICENSE-INQUIRY.md) to start an enquiry.

| Document | 内容 / Content |
|---|---|
| [`LICENSE`](LICENSE) | 双许可全文：默认保留所有权利、非商业许可范围、商业用途穷举清单、署名要求、终止条款、免责声明、解释与变更权 / full dual-licence terms |
| [`LICENSE-COMMERCIAL.md`](LICENSE-COMMERCIAL.md) | 商业授权说明：覆盖权利范围、按项目/期限/范围协商、未授权使用的法律后果 / commercial licensing scope and consequences |
| [`docs/COMMERCIAL-LICENSE-INQUIRY.md`](docs/COMMERCIAL-LICENSE-INQUIRY.md) | 商业授权询问、回复、交涉邮件模板（中英）/ bilingual enquiry, reply and enforcement e-mail templates |
| [`docs/LICENSE-MIGRATION-CHECKLIST.md`](docs/LICENSE-MIGRATION-CHECKLIST.md) | 仓库改造与权属留证清单 / migration checklist and evidence preservation |

**版本边界 / Version boundary**

v0.2.3 起适用本双许可；v0.2.2 及更早版本按 MIT 提供，该授权不可撤回。
The dual licence applies from v0.2.3 onward; v0.2.2 and earlier releases remain under MIT and that grant is
irrevocable.

---

© 2026 Ma Yixiao (Sean Ma). All rights reserved.
