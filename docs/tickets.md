# EpicScreenshots: Tickets

Built from [spec.md](spec.md). Vocabulary follows [GLOSSARY.md](../GLOSSARY.md). Work the frontier: any ticket whose blockers are all done.

| #  | Ticket                                          | Blocked by     | Done |
|----|-------------------------------------------------|----------------|------|
| 01 | Walking skeleton: hotkey → Region → Editor → Copy | none           | [x]  |
| 02 | Settings store, first start, Copy saves file    | 01             | [x]  |
| 03 | Save, Save As, Discard                          | 02             | [x]  |
| 04 | Region selection details and mixed DPI          | 01             | [x]  |
| 05 | Retake                                          | 01             | [x]  |
| 06 | Annotation model with Highlight Box             | 01             | [x]  |
| 07 | Restyling, color presets, Tool Settings         | 02, 06         | [x]  |
| 08 | Arrow                                           | 07             | [x]  |
| 09 | Text Box                                        | 07             | [x]  |
| 10 | Blur Box                                        | 06             | [x]  |
| 11 | Settings window and full tray menu              | 02             | [x]  |
| 12 | Visual design pass (impeccable)                 | 08, 09, 10, 11 | [x]  |
| 13 | App icon (impeccable)                           | 12             | [x]  |
| 14 | Main Window                                     | 12             | [x]  |
| 15 | Select and delete Recent Captures               | 14             | [x]  |
| 16 | Window Areas (click to capture a window or page) | 04             | [x]  |
| 17 | Drag and copy Recent Captures                   | 15             | [x]  |
| 18 | Number Badge                                    | 07             | [x]  |
| 19 | Finish note                                     | 03             | [x]  |
| 20 | Keep 10                                         | 14             | [x]  |
| 21 | Instant Copy                                    | 16, 19         | [ ]  |
| 22 | Spotlight                                       | 07             | [ ]  |

---

## 01: Walking skeleton: hotkey → Region → Editor → Copy

**What to build:** I start the exe and it sits in the tray. Starting it again while it runs does nothing. Pressing Print Screen freezes all monitors, and I drag a Region on one of them. The Editor opens on the primary display and shows the Capture at 100% if it fits, scaled down if not. Copy (button or Ctrl+C) puts the Capture on the clipboard and closes the Editor. The Capture Session is headless and talks to the outside only through ports (screen grabber, clipboard). This ticket sets the test pattern: tests drive the Capture Session with fakes and check only external results.

**Blocked by:** None (can start immediately)

**Status:** ready-for-agent

- [ ] WPF solution on .NET 10 with an app project, a headless Capture Session project (no WPF types) and a test project
- [ ] App runs with only a tray icon (Exit menu item is enough for now); no main window
- [ ] Second instance exits immediately while the first is running
- [ ] Print Screen registered as the Capture Hotkey via `RegisterHotKey`
- [ ] All monitors grabbed before any window appears; one borderless topmost Frozen Screen window per monitor
- [ ] Dragging a Region opens the Editor on the primary display; only one Editor at a time
- [ ] Capture shown at 100% when it fits, scaled down otherwise
- [ ] Copy and Ctrl+C put the Capture on the clipboard and close the Editor
- [ ] Test: fake screen grabber + a Region drag + Copy → fake clipboard receives exactly the Region's pixels

## 02: Settings store, first start, Copy saves file

**What to build:** On first start, a folder picker asks for my Screenshot Folder; cancelling exits the app and it asks again next start. Settings live in a JSON file in app data and survive restarts. Copy now also writes a PNG named by date and time to the Screenshot Folder, unless Delete After Copy is on (off by default).

**Blocked by:** 01

**Status:** ready-for-agent

- [ ] Settings store port with a JSON implementation in the user's app data folder (Screenshot Folder, Capture Hotkey, Delete After Copy, room for Tool Settings)
- [ ] No Screenshot Folder set → folder picker on start; cancel exits the app
- [ ] Copy writes a PNG to the Screenshot Folder, named by date and time to the second
- [ ] Delete After Copy defaults to off; when on, Copy writes no file
- [ ] Tests: first start with picker cancelled and with a folder chosen; Copy with Delete After Copy off and on (fake file store and clipboard)

## 03: Save, Save As, Discard

**What to build:** Save writes the Capture to the Screenshot Folder and closes the Editor without touching the clipboard. Save As lets me pick a location, writes there and closes the Editor. Closing the Editor with X Discards: no file, no clipboard change. If the Screenshot Folder no longer exists on Save, I'm asked for a new one.

**Blocked by:** 02

**Status:** ready-for-agent

- [ ] Save button writes a PNG to the Screenshot Folder, leaves the clipboard alone, closes the Editor
- [ ] Save As opens a file picker (PNG), writes to the chosen path, closes the Editor
- [ ] Cancelling the Save As picker keeps the Editor open
- [ ] X Discards: nothing written, clipboard untouched
- [ ] Missing Screenshot Folder on Save → folder picker; chosen folder is stored and the file is written there
- [ ] Tests for all of the above through the fakes

## 04: Region selection details and mixed DPI

**What to build:** While selecting, I see a crosshair, a live size readout, and everything outside the Region dimmed. A drag stays inside the monitor where it started. Esc cancels with no Capture. On monitors with different scaling, the Capture comes out at the monitor's real pixel resolution.

**Blocked by:** 01

**Status:** ready-for-agent

- [ ] Crosshair cursor on the Frozen Screen
- [ ] Live size readout in physical pixels while dragging
- [ ] Area outside the Region dimmed while dragging
- [ ] Drag clamped to the monitor where it started
- [ ] Esc closes all Frozen Screen windows; no Editor, no Capture
- [ ] Tests: clamping across a monitor edge; output size equals the Region's physical pixel size on a 150% monitor next to a 100% one

## 05: Retake

**What to build:** A Retake button in the Editor hides it and freezes the screens again. Pressing the Capture Hotkey while the Editor is open does the same. Esc during a Retake brings back my old Capture with its Annotations. The old Capture is only thrown away once I've dragged a new Region.

**Blocked by:** 01

**Status:** ready-for-agent

- [ ] Retake button hides the Editor before the screens are grabbed, so it isn't in the new Frozen Screen
- [ ] Capture Hotkey while the Editor is open behaves exactly like Retake
- [ ] Esc during Retake restores the old Capture unchanged
- [ ] Dragging a new Region replaces the old Capture
- [ ] Tests: Retake + Esc → Copy yields the old Capture; Retake + drag → Copy yields the new one; same via the hotkey

## 06: Annotation model with Highlight Box

**What to build:** I can draw Highlight Boxes on the Capture (default style), several of them. I can click one to select it, move it, resize it, and delete it with Del. Ctrl+Z and Ctrl+Y undo and redo every change. Copy, Save and Save As output includes the Annotations.

**Blocked by:** 01

**Status:** ready-for-agent

- [ ] Annotation model in the Capture Session: add, select, move, resize, delete, undo/redo
- [ ] Renderer flattens Capture + Annotations at physical pixel resolution
- [ ] Highlight Box tool in the Editor with selection handles
- [ ] Del deletes the selected Annotation; Ctrl+Z / Ctrl+Y undo and redo
- [ ] Tests through Copy output: outline pixels have the box color; move, resize, delete and undo/redo change the output as expected

## 07: Restyling, color presets, Tool Settings

**What to build:** Highlight Boxes get an outline color (preset colors plus "Custom…"), thickness, optional semi-transparent fill and optional rounded corners. I can restyle a selected Annotation, and restyling is undoable. Each tool remembers its last choices (Tool Settings), even across restarts.

**Blocked by:** 02, 06

**Status:** ready-for-agent

- [ ] Preset color set plus a "Custom…" color picker
- [ ] Highlight Box options: color, thickness, fill on/off, rounded corners on/off
- [ ] Changing a style with an Annotation selected restyles it; undo/redo covers restyling
- [ ] Tool Settings stored per Annotation kind in the settings store and applied to new Annotations
- [ ] Tests: restyle shows in Copy output; Tool Settings survive a new Capture and a fresh Capture Session over the same settings store

## 08: Arrow

**What to build:** I can draw an Arrow with a chosen color and thickness, select and move it, drag its end points, and the Arrow tool remembers its settings.

**Blocked by:** 07

**Status:** ready-for-agent

- [ ] Arrow tool: line with arrowhead, color and thickness
- [ ] Select, move, drag either end point, delete, undo/redo
- [ ] Arrow Tool Settings persisted
- [ ] Tests: Arrow pixels in Copy output; end-point drag changes the output

## 09: Text Box

**What to build:** I can place a Text Box and type into it, with a color, font size and optional background fill. Double-clicking edits the text. The Text Box tool remembers its settings.

**Blocked by:** 07

**Status:** ready-for-agent

- [ ] Text Box tool: click to place, type immediately
- [ ] Color, font size, optional background fill
- [ ] Double-click edits the text; edits are undoable
- [ ] Select, move, delete, restyle
- [ ] Text Box Tool Settings persisted
- [ ] Tests: Text Box with fill changes Copy output in its bounds; text edit + undo restores the old text

## 10: Blur Box

**What to build:** I can draw a Blur Box over sensitive data, and the content under it is unreadable in the output. There are no blur settings. I can move, resize and delete it like a Highlight Box.

**Blocked by:** 06

**Status:** ready-for-agent

- [ ] Blur Box tool with a fixed strong blur, no user parameters
- [ ] Blur visible live in the Editor and baked into the output by the Renderer
- [ ] Select, move, resize, delete, undo/redo
- [ ] Tests: pixels under the Blur Box no longer match the source; a high-contrast text pattern under it is flattened to near-uniform

## 11: Settings window and full tray menu

**What to build:** The tray menu has Capture, Open Screenshot Folder, Settings and Exit, and Exit is the only way to quit. The Settings window lets me change the Screenshot Folder, rebind the Capture Hotkey by pressing the new combination, and toggle Delete After Copy. Closing it only hides it. If a hotkey can't be registered, at startup or when changing it, I get a warning, and on a change the old hotkey stays.

**Blocked by:** 02

**Status:** ready-for-agent

- [ ] Tray menu: Capture (starts a Capture), Open Screenshot Folder, Settings, Exit
- [ ] Settings window: folder picker, hotkey capture field, Delete After Copy toggle; changes persist
- [ ] Closing the Settings window hides it; app keeps running
- [ ] Failed hotkey change → warning, previous hotkey stays registered and stored
- [ ] Failed registration at startup → warning that names the Windows setting ("Use the Print screen key to open screen capture")
- [ ] Manual check: tray menu items, hotkey rebinding, both warnings

## 12: Visual design pass (impeccable)

**What to build:** The Editor (toolbar, color picker, style controls) and the Settings window get their look through the `/impeccable` skill. Behavior stays the same.

**Blocked by:** 08, 09, 10, 11

**Status:** ready-for-agent

- [ ] Design direction chosen with `/impeccable`
- [ ] Editor toolbar, color presets/"Custom…" and style controls restyled
- [ ] Settings window restyled
- [ ] All Capture Session tests still pass; manual check of every Editor tool and Settings control

## 13: App icon (impeccable)

**What to build:** EpicScreenshots gets its own icon, designed with `/impeccable` to fit the dark look in DESIGN.md. One multi-size .ico is used for the exe, the tray icon and every window, so the taskbar button shows it too.

**Blocked by:** 12

**Status:** ready-for-agent

- [ ] Icon designed with `/impeccable`, readable at 16 px in the tray
- [ ] Multi-size .ico (16, 20, 24, 32, 48, 64, 256) in the app project
- [ ] Used by the exe (ApplicationIcon), the tray icon and all windows
- [ ] Manual check: tray, taskbar, title bars, exe in Explorer

## 14: Main Window

**What to build:** A Main Window opens when I start the app (after the first-start folder prompt) and when I click the tray icon; tray Settings opens it too. It has a big Capture button with the Capture Hotkey shown, my Recent Captures as thumbnails (newest 12 PNGs in the Screenshot Folder, click opens in the default viewer, refreshed whenever shown), the settings that used to be in the Settings window, and a short key list. Closing it hides it to the tray. Any Capture (button, hotkey or tray) hides it before the screens are grabbed, and it stays hidden afterwards. Its look follows DESIGN.md.

**Blocked by:** 12

**Status:** ready-for-agent

- [ ] Main Window opens at start and on tray-icon click; tray Settings opens it; X hides it
- [ ] Capture button with the hotkey shown; the window is hidden before the grab and stays hidden
- [ ] Recent Captures: newest 12 PNGs, thumbnails, click opens the file, refresh on show, empty state
- [ ] Settings controls moved in from the Settings window (behavior unchanged); the Settings window is removed
- [ ] Key list
- [ ] All tests still pass; manual check of every item above

## 15: Select and delete Recent Captures

**What to build:** In the Main Window, one click on a Recent Capture selects it; a double-click opens it in the default viewer. Del moves the selected file to the Recycle Bin, refreshes the list and selects the next one.

**Blocked by:** 14

**Status:** ready-for-agent

- [ ] Click selects (visible selected state); double-click opens
- [ ] Del sends the selected file to the Recycle Bin; list refreshes; next one selected
- [ ] A file that is already gone or locked shows a message and the list refreshes
- [ ] Manual check of all three

## 16: Window Areas (click to capture a window or web page)

**What to build:** When the screens freeze, the app also records every visible window and its child windows. Hovering the Frozen Screen outlines the Window Area under the crosshair (the smallest child window in the topmost window there, clipped to the monitor). A click without dragging, or Enter, captures it. Dragging still selects a Region by hand.

**Blocked by:** 04

**Status:** ready-for-agent

- [ ] Screen grabber port also returns Window Areas, recorded before any window appears
- [ ] Capture Session: area under a point (smallest part, topmost window wins, clipped to the monitor, mixed DPI); click/Enter captures it
- [ ] Frozen Screen: outline on hover; click under the drag distance or Enter captures; drag unchanged
- [ ] Tests at the Capture Session for the area rules
- [ ] Manual check: Chrome/Edge page area, a whole window, the taskbar, a second monitor

## 17: Drag and copy Recent Captures

**What to build:** Dragging a Recent Capture starts a file drag into any app that accepts files. Ctrl+C on the selected one copies the image and the file.

**Blocked by:** 15

**Status:** ready-for-agent

- [ ] Drag a thumbnail out as a file (copy)
- [ ] Ctrl+C on the selected thumbnail: image + file on the clipboard
- [ ] Manual check: drag into Explorer and a chat; paste after Ctrl+C

## 18: Number Badge

**What to build:** A fifth tool places numbered circles: each click adds the next number (highest + 1) as one undo step. Color and size are Tool Settings; badges select, move, restyle and delete like other Annotations.

**Blocked by:** 07

**Status:** ready-for-agent

- [ ] Tests: clicks number 1, 2, 3; after deleting the highest, the next is highest + 1; undo; badge color in Copy output
- [ ] Editor: tool segment with a drawn icon; COLOR and SIZE in the style row; status line name
- [ ] Renderer: filled circle, contrasting bold number

## 19: Finish note

**What to build:** After Copy, Save and Save As a small note near the tray says what happened ("Copied 1040 × 600") for about 1.5 s. It never takes focus, ignores clicks and never appears in a Capture.

**Blocked by:** 03

**Status:** ready-for-agent

- [ ] Tests: the view gets the message after Copy, Save and Save As, and none after Discard
- [ ] Shell: non-activating, click-through, capture-excluded note window

## 20: Keep 10

**What to build:** A Keep 10 setting in the Main Window (off by default). When on, each Capture written to the Screenshot Folder sends the oldest Captures there to the Recycle Bin so only the newest 10 remain. Only files with EpicScreenshots' own names count.

**Blocked by:** 14

**Status:** ready-for-agent

- [ ] Tests: 11th Capture recycles the oldest; other files untouched; off by default; Save As doesn't prune; same-second names ordered right
- [ ] File store port: list and recycle
- [ ] Main Window switch

## 21: Instant Copy

**What to build:** Holding Shift while clicking a Window Area, pressing Enter, or releasing a drag copies the Capture straight away, without the Editor, by Copy's rules.

**Blocked by:** 16, 19

**Status:** ready-for-agent

- [ ] Tests: Shift-click and Shift-drag copy without opening the Editor; file, Delete After Copy and note as Copy
- [ ] Frozen Screen passes Shift through

## 22: Spotlight

**What to build:** A sixth tool draws Spotlights: everything outside them is dimmed. Several Spotlights all stay bright. No settings.

**Blocked by:** 07

**Status:** ready-for-agent

- [ ] Tests: outside dimmed, inside unchanged; two Spotlights both bright
- [ ] Editor: tool segment with drawn icon; "no settings" line

