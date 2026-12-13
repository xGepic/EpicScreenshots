# EpicScreenshots: Spec

Vocabulary follows [GLOSSARY.md](../GLOSSARY.md). Framework choice: [ADR 0001](adr/0001-wpf-over-winui3.md).

## Problem Statement

I take screenshots all day at work, usually to show a colleague one specific part of my screen. The built-in tools take too many steps. I have to capture, open the image somewhere, draw a box around the important part, copy it, then clean up the file I never wanted to keep. Tools like ShareX can do it, but they're far bigger than I need. I want one key press, a drag, a quick markup and a paste, without leftover files unless I ask for them.

## Solution

EpicScreenshots is a small Windows tray app with a Main Window that opens when I start it or click the tray icon. The Main Window has a big Capture button, my Recent Captures, the settings and a short list of keys; closing it hides it to the tray. Pressing the Capture Hotkey (Print Screen by default) freezes all monitors. I drag a Region on any one of them, and the Editor opens on my primary display. There I can add Annotations: Highlight Boxes, Arrows, Text Boxes and Blur Boxes, each with color and size options that the app remembers. I finish with one click. **Copy** puts the image on the clipboard. **Save** writes it to my Screenshot Folder. **Save As** writes it anywhere I choose. Closing the window Discards it. If I captured the wrong thing, **Retake** lets me drag a new Region without losing the old Capture until the new one exists. A Delete After Copy setting makes Copy leave no file behind.

## User Stories

### App lifecycle
1. As a user, I want to start the app manually and have it stay in the system tray when I close its Main Window, so that it's ready all day without a window in my way.
2. As a user, I want the app not to start automatically with Windows, so that I decide when it runs.
3. As a user, I want a tray menu with Capture, Open Screenshot Folder, Settings and Exit, so that I can reach everything from the tray. Settings opens the Main Window.
4. As a user, I want closing the Main Window to only hide it, so that the app keeps running in the tray.
5. As a user, I want Exit in the tray menu to be the only way to quit, so that I don't stop the app by accident.
6. As a user, I want starting the exe again to do nothing while the app is already running, so that two copies never fight over the Capture Hotkey.
7. As a first-time user, I want to be asked for my Screenshot Folder on first start, so that Captures go where I want from the beginning.
8. As a first-time user, I want the app to exit if I cancel the folder prompt and ask again next start, so that it never runs half-configured.

### Capture Hotkey
9. As a user, I want Print Screen to be the default Capture Hotkey, so that capturing works the way I already expect.
10. As a user, I want to change the Capture Hotkey in Settings by pressing the new key combination, so that I can pick a key that suits me.
11. As a user, I want a warning when the chosen hotkey can't be registered, and the old hotkey kept, so that capturing never silently stops working.
12. As a user, I want a warning at startup if the Capture Hotkey can't be registered (for example because Windows' Snipping Tool owns Print Screen), so that I know to change the Windows setting or pick another key.
13. As a user, I want Capture in the tray menu to start a Capture too, so that I can capture even without the hotkey.

### Frozen Screen and Region
14. As a user, I want all monitors to freeze the moment I press the Capture Hotkey, so that tooltips, menus and videos stay exactly as they were.
15. As a user with three monitors, I want to drag a Region on any one of them, so that I can capture whichever screen holds what I need.
16. As a user, I want a drag to stay inside the monitor where it started, so that a Capture never crosses screens.
17. As a user, I want a crosshair cursor while selecting, so that I can start the Region precisely.
18. As a user, I want a live size readout while dragging, so that I know how big the Capture will be.
19. As a user, I want everything outside the Region dimmed while dragging, so that I can see what will be captured.
20. As a user, I want Esc to cancel the selection, so that I can back out without creating a Capture.
21. As a user with monitors at different scaling, I want the Capture at the monitor's real pixel resolution, so that it's sharp and the right size.

### Editor
22. As a user, I want the Editor to open as soon as I finish dragging a Region, so that I can mark it up right away.
23. As a user, I want the Editor to always open on my Windows primary display, so that I always know where to look.
24. As a user, I want only one Editor open at a time, so that I never juggle half-finished Captures.
25. As a user, I want the Capture shown at 100% when it fits and scaled down when it doesn't, so that I can see all of it while editing.

### Annotations
26. As a user, I want to draw a Highlight Box around something, so that the reader sees what matters.
27. As a user, I want to set a Highlight Box's outline color and thickness, so that it stands out against any background.
28. As a user, I want an optional semi-transparent fill on a Highlight Box, so that I can highlight an area like a marker pen.
29. As a user, I want optional rounded corners on a Highlight Box, so that it looks softer when I prefer it.
30. As a user, I want to draw an Arrow with a chosen color and thickness, so that I can point at something.
31. As a user, I want to place a Text Box and type into it, so that I can explain what the reader is looking at.
32. As a user, I want to set a Text Box's color, font size and optional background fill, so that the text stays readable on busy screenshots.
33. As a user, I want to double-click a Text Box to edit its text, so that I can fix typos.
34. As a user, I want to draw a Blur Box over sensitive data, so that names, emails and secrets can't be read in the shared image.
35. As a user, I want the Blur Box to be strong enough that the content is truly unreadable, with no settings to tune, so that I can trust it without thinking.
36. As a user, I want to draw several Annotations of any kind on one Capture, so that I can mark multiple things.
37. As a user, I want to click an Annotation to select it, so that I can change it.
38. As a user, I want to move a selected Annotation, so that I can fix its position.
39. As a user, I want to resize a selected Highlight Box or Blur Box and drag an Arrow's end points, so that I can adjust them without redrawing.
40. As a user, I want to change the color, thickness, font size or fill of a selected Annotation, so that I can restyle it after drawing.
41. As a user, I want Del to delete the selected Annotation, so that I can remove mistakes quickly.
42. As a user, I want Ctrl+Z to undo and Ctrl+Y to redo Annotation changes, so that I can experiment safely.
43. As a user, I want a set of preset colors plus a "Custom…" option, so that common colors are one click away and any color is possible.
44. As a user, I want each tool to remember its last color, thickness, font size and fill (Tool Settings), even across restarts, so that I don't set them up every time.

### Finishing a Capture
45. As a user, I want Copy (button or Ctrl+C) to put the annotated Capture on the clipboard and close the Editor, so that I can paste it straight into chat or email.
46. As a user, I want Copy to also save the Capture to the Screenshot Folder by default, so that I have a record unless I opt out.
47. As a user, I want a Delete After Copy setting that makes Copy leave no file behind, so that my folder doesn't fill up with throwaway images.
48. As a user, I want Delete After Copy off on first start, so that nothing is lost before I've decided.
49. As a user, I want Save to write the annotated Capture to the Screenshot Folder and close the Editor without touching the clipboard, so that saving and copying stay separate.
50. As a user, I want Save As to let me choose a file location, then close the Editor, so that I can occasionally save somewhere special.
51. As a user, I want saved files to be PNG and named by date and time, so that they sort chronologically and look sharp.
52. As a user, I want closing the Editor with X to Discard the Capture with no file and no clipboard change, so that mistakes leave no trace.
53. As a user, I want Save to ask for a new Screenshot Folder if the configured one no longer exists, so that a Capture is never silently lost.

### Retake
54. As a user, I want a Retake button in the Editor, so that I can capture again when I picked the wrong Region.
55. As a user, I want the Editor hidden while the screens are frozen for a Retake, so that it doesn't appear in the new Capture.
56. As a user, I want Esc during a Retake to bring me back to my old Capture with its Annotations, so that an accidental Retake costs nothing.
57. As a user, I want pressing the Capture Hotkey while the Editor is open to behave exactly like Retake, so that starting a new Capture is always one key press.
58. As a user, I want the old Capture only discarded once I've dragged the new Region, so that I never lose work by cancelling.

### Settings
59. As a user, I want the settings in the Main Window, where I can change the Screenshot Folder, the Capture Hotkey and Delete After Copy, so that everything configurable is in one place.
60. As a user, I want my settings kept between restarts, so that I configure the app once.

### Main Window
61. As a user, I want the Main Window to open when I start the app and when I click the tray icon, so that I have a home for the app.
62. As a user, I want a big Capture button in the Main Window, with the Capture Hotkey shown next to it, so that I can start a Capture and learn the key.
63. As a user, I want the Main Window hidden before the screens are grabbed, and to stay hidden after the Capture, so that it never appears in a Capture.
64. As a user, I want my Recent Captures (the newest PNGs in the Screenshot Folder) shown as thumbnails, newest first, so that I can find a recent screenshot quickly.
65. As a user, I want clicking a Recent Capture to select it and double-clicking it to open it in my default image viewer, so that I can pick one without opening it, or look at it and share it.
66. As a user, I want the Recent Captures to refresh whenever the Main Window is shown, so that new files appear.
67. As a user, I want a short list of the keys (Capture Hotkey, Esc, Del, Ctrl+Z, Ctrl+Y, Ctrl+C, double-click to edit a Text Box) in the Main Window, so that I can look them up.
68. As a user, I want the app to have its own icon in the tray, the taskbar, its windows and the exe, so that I can recognise it.
69. As a user, I want Del to move the selected Recent Capture from the Screenshot Folder to the Recycle Bin, with the next one selected, so that I can clean up old screenshots without leaving the app, and undo a mistake from the Recycle Bin.

### Window Areas
70. As a user, I want the Window Area under the crosshair outlined while I hover over the Frozen Screen, so that I can see what a click would capture (for example only the web page, without the browser's tabs, address bar and bookmarks).
71. As a user, I want a click (without dragging) to capture the outlined Window Area, so that I can capture a window or a web page without dragging precisely.
72. As a user, I want Enter to capture the outlined Window Area too, so that I can capture it from the keyboard.
73. As a user, I want dragging to keep selecting a Region by hand, so that I can still capture exactly what I want.
74. As a user, I want the Window Area to be the smallest window part under the cursor in the topmost window there, clipped to that monitor, so that the outline matches what I see.

### More from Recent Captures, Number Badges, feedback, Keep 10
75. As a user, I want to drag a Recent Capture out of the Main Window into a chat, an email or a folder, so that I can send an older screenshot without opening Explorer.
76. As a user, I want Ctrl+C on the selected Recent Capture to copy it (as an image and as a file), so that I can paste it again.
77. As a user, I want a Number Badge tool that places a filled circle with the next number (1, 2, 3, …) at each click, so that I can show steps in order.
78. As a user, I want the next Number Badge to be one more than the highest one on the Capture, so that deleting or undoing never produces two of the same number by accident.
79. As a user, I want to set a Number Badge's color and size, remembered like other Tool Settings, and move, restyle and delete it like other Annotations, so that badges behave like the rest.
80. As a user, I want a short note near the tray after Copy, Save and Save As ("Copied 1040 × 600"), so that I know it worked before I paste.
81. As a user, I want a Keep 10 setting that, when a new Capture is saved to the Screenshot Folder, moves the oldest Captures there to the Recycle Bin so only the newest 10 remain, so that the folder never fills up.
82. As a user, I want Keep 10 to touch only files EpicScreenshots named itself, and to be off on first start, so that my other images are never deleted.

### Instant Copy and Spotlight
83. As a user, I want to hold Shift while I click or press Enter on a Window Area, or when I let go of a drag, to Copy right away without the Editor, so that a capture I don't need to mark up costs one gesture.
84. As a user, I want Instant Copy to follow Copy's rules (clipboard, file unless Delete After Copy, Keep 10, the note), so that it behaves exactly like opening the Editor and pressing Copy.
85. As a user, I want a Spotlight Annotation that dims everything outside its rectangle, so that the reader's eye goes straight to the bright part.
86. As a user, I want several Spotlights to all stay bright, and Spotlights to have no settings, so that they are quick to use and never fight each other.

## Implementation Decisions

- **Platform and stack:** Windows only, C# with WPF on .NET 10 (LTS), shipped as a single exe. See ADR 0001 for why not WinUI 3.
- **Modules:**
  - **Capture Session** (headless, no WPF types): the deep module that owns the flow from a Capture request to a finished Capture. It takes Frozen Screen bitmaps, Region drags, Annotation commands and finishing actions (Copy, Save, Save As, Discard, Retake) and produces clipboard and file effects. It holds the Retake rules (old Capture kept until a new Region is dragged, Esc restores it), the Delete After Copy rule, the single-Editor rule, and clamping a Region to the monitor where the drag started.
  - **Annotation model:** the list of Annotations on a Capture, with select, move, resize, restyle, delete and undo/redo. Part of the Capture Session.
  - **Renderer:** flattens a Capture and its Annotations into the final bitmap at physical pixel resolution, including the fixed strong blur under Blur Boxes.
  - **Screenshot Folder** (headless): names and writes Captures there (date and time, " (n)" on a clash), runs Keep 10, lists Recent Captures and recycles one of them. Used by the Capture Session and the Main Window.
  - **Ports** (interfaces the Capture Session depends on): screen grabber (one bitmap per monitor, with bounds and DPI scale), clipboard, file store, settings store, and folder/file pickers.
  - **Shell** (thin WPF/Win32 glue): tray icon and menu, global hotkey registration, single-instance guard, Frozen Screen windows (one borderless topmost window per monitor), the Editor window, the Main Window (which hides itself before any Capture starts, and shows the Screenshot Folder's Recent Captures). It translates UI events into Capture Session calls.
- **Settings persistence:** a JSON file in the user's app data folder. It holds the Screenshot Folder, Capture Hotkey, Delete After Copy and Tool Settings per Annotation kind.
- **First start:** with no Screenshot Folder set, a folder picker opens. Cancelling exits the app.
- **Hotkey:** registered with Win32 `RegisterHotKey`, default Print Screen. A failed registration produces a visible warning. A failed change in Settings keeps the previous hotkey.
- **Frozen Screen:** all monitors are grabbed at the moment of the hotkey, before any window appears.
- **Window Areas:** recorded together with the Frozen Screen, through the screen grabber port: every visible, uncloaked, non-click-through top-level window in z-order (topmost first) with the rectangles of its visible child windows, in physical pixels. On hover the Frozen Screen outlines the smallest child rectangle under the cursor in the topmost window there (or the whole window), clipped to the monitor. A click that moves less than the system drag distance, or Enter, captures it; a longer drag selects a Region as before. No mouse-wheel stepping. Browsers that put the page in its own child window (Chrome, Edge) give the page alone; others give the whole window.
- **Editor placement:** always the Windows primary display.
- **Finishing actions:** Copy, Save and Save As all close the Editor. X is a Discard. Copy writes a file unless Delete After Copy is on. Save never touches the clipboard.
- **Files:** PNG only, named by date and time down to the second.
- **Keep 10:** a setting, off by default. After Copy or Save writes a file to the Screenshot Folder, the Screenshot Folder module lists the folder's Captures (files named `yyyy-MM-dd_HH-mm-ss.png` or `… (n).png`, oldest by that name) and sends all but the newest 10 to the Recycle Bin through the file store port. Other files are never touched. Save As (anywhere) does not prune.
- **Number Badge:** a fifth Annotation kind. A click with the tool where no Annotation is hit places a badge centered on the click, numbered one more than the highest badge on the Capture, as one undo step. Style: color and size (font-size choices; diameter 1.5 × size). No resize handles; select, move, restyle, delete, undo like the others. The number is white or black, whichever contrasts with the color.
- **Finish note:** after Copy, Save and Save As the session tells the view a short message ("Copied W × H", "Saved W × H"). The Shell shows it for about 1.5 s in a small non-activating, click-through window near the tray, excluded from screen capture.
- **Instant Copy:** Shift held at the click, at Enter, or when a drag is released on the Frozen Screen. The session crops the Region or Window Area and runs Copy without showing the Editor. During a Retake the old Capture is discarded, as with any new Region.
- **Spotlight:** a sixth Annotation kind, a rectangle drawn like a Highlight Box. Everything outside the union of all Spotlights is covered with a fixed 55% black, drawn right above the Capture (and over Blur Boxes outside them), so other Annotations stay bright. No settings; hit on its edge only, so you can draw inside it; resize handles like a box.
- **Recent Captures, more:** dragging a thumbnail starts a file drag (copy). Ctrl+C on the selected one puts the image and the file on the clipboard.
- **Blur Box:** a strong blur with a fixed strength and no user parameter. It has to be strong enough that text can't be reconstructed.
- **Main Window:** opens at start (after the first-start folder prompt) and on a tray-icon click; tray Settings opens it too. The separate Settings window is gone; its controls move into the Main Window unchanged. Recent Captures: the newest 12 PNG files in the Screenshot Folder by modified time. Click selects, double-click opens, Del moves the selected file to the Recycle Bin (no confirmation, since the Recycle Bin is the undo). Closing hides it; Exit in the tray menu still quits.
- **App icon:** one multi-size .ico (16 to 256 px) used for the exe, the tray icon and every window. Designed with the impeccable design skill.
- **Visual design** (color picker presentation, toolbar layout, Editor and Settings look) is decided separately with the impeccable design skill. This spec fixes behavior only.

## Testing Decisions

- **One seam: the Capture Session.** Tests drive it the way the Shell would (hotkey pressed, drag, Annotation commands, finishing actions) and check only external results: what the fake clipboard received, what the fake file store wrote and under which name, and what the settings store holds. They don't check internal state or how the module is structured.
- **Second seam: the Screenshot Folder** is tested directly for what only the Main Window uses: Recent Captures (newest by modified time, any name, empty when the folder is gone) and recycling (a file in use throws for Del; Keep 10 skips it).
- **Exception: the JSON settings store** is tested directly against a temp file (defaults, round trip across a restart, corrupt file), because the Capture Session only ever sees a fake store.
- **Fakes at the ports:** the screen grabber returns known bitmaps for several monitors, including mixed DPI scales. The clipboard, file store, settings store and pickers record calls and return scripted answers.
- **Rendering is tested through Copy output:** for example, pixels at a Highlight Box's outline have its color, the area under a Blur Box no longer matches the source pixels, and the output size equals the Region's physical pixel size on a scaled monitor.
- **Covered behaviors:** Instant Copy (click, drag; no Editor; Copy's rules); Spotlight (dims outside, several stay bright); Keep 10 (only own names, oldest first, off by default, Save As exempt); Number Badges (numbering, next after delete/undo, output pixels); finish notes; Window Area choice (smallest part, topmost window wins, clipped to the monitor, mixed DPI); Region clamping and mixed-DPI output size; Copy with Delete After Copy on and off; Save without clipboard; Save As destination; Discard writes nothing; Retake and hotkey-during-Editor keep the old Capture until a new Region, with Esc restoring it; Annotation add, move, resize, restyle, delete and undo/redo; Tool Settings remembered across Captures and restarts; first start without a Screenshot Folder; a missing Screenshot Folder on Save.
- **Not automated (manual check):** hotkey registration, tray icon and menu, single-instance guard, Frozen Screen windows, the Main Window (hiding before a Capture, thumbnails, Del's focus, drag-out and Ctrl+C), Editor and Main Window appearance, the app icon.
- **Prior art:** none. This is a new repository, and these tests set the pattern.

## Out of Scope

- macOS and Linux
- Starting with Windows
- A magnifier during Region selection; detecting areas inside a window's content (only real child windows count as Window Areas)
- Captures that cross monitors
- Tool keyboard shortcuts (only Ctrl+Z, Ctrl+Y, Del, Ctrl+C, Esc)
- Image formats other than PNG
- Font choice for Text Boxes
- Adjustable blur strength or pixelation
- Uploading or sharing to online services, capture history beyond the Recent Captures list, video or GIF recording
- More than one Editor at a time

## Further Notes

- Windows 11 assigns Print Screen to the Snipping Tool by default. To use the default Capture Hotkey, turn off **Settings → Accessibility → Keyboard → "Use the Print screen key to open screen capture"**. The startup warning should say so.
