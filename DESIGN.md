---
name: EpicScreenshots
description: A dark-first Windows capture editor where the Capture is the only bright thing on screen and the tools read first.
colors:
  graphite-ground: "#0D1117"
  capture-well: "#0A0D12"
  panel: "#151A22"
  elevated: "#1B212B"
  pressed: "#232A35"
  seam: "#262C36"
  hover-edge: "#3A4250"
  ink: "#E6EDF3"
  muted-ink: "#8B949E"
  signal-blue: "#79C0FF"
  signal-tint: "#16263A"
  tool-active: "#1C3A5E"
  action-blue: "#1F6FEB"
  action-blue-hover: "#388BFD"
  action-blue-pressed: "#1A5FCC"
  figure-purple: "#C678DD"
typography:
  body:
    fontFamily: "Segoe UI Variable Text, Segoe UI"
    fontSize: "13px"
    fontWeight: 400
  label:
    fontFamily: "Segoe UI Variable Text, Segoe UI"
    fontSize: "11px"
    fontWeight: 600
  helper:
    fontFamily: "Segoe UI Variable Text, Segoe UI"
    fontSize: "12px"
    fontWeight: 400
  figure:
    fontFamily: "Cascadia Mono, Consolas"
    fontSize: "12px"
    fontWeight: 400
rounded:
  control: "4px"
  well: "6px"
  switch: "8px"
spacing:
  segment-inset: "2px"
  control-gap: "6px"
  panel-y: "10px"
  panel-x: "12px"
  well-pad: "16px"
  group-gap: "24px"
components:
  button:
    backgroundColor: "{colors.panel}"
    textColor: "{colors.ink}"
    rounded: "{rounded.control}"
    padding: "0 14px"
    height: "30px"
  button-hover:
    backgroundColor: "{colors.elevated}"
  button-pressed:
    backgroundColor: "{colors.pressed}"
  button-primary:
    backgroundColor: "{colors.action-blue}"
    textColor: "#FFFFFF"
    rounded: "{rounded.control}"
    padding: "0 14px"
    height: "30px"
  button-primary-hover:
    backgroundColor: "{colors.action-blue-hover}"
  button-primary-pressed:
    backgroundColor: "{colors.action-blue-pressed}"
  button-ghost:
    backgroundColor: "transparent"
    textColor: "{colors.muted-ink}"
    rounded: "{rounded.control}"
    padding: "0 14px"
    height: "30px"
  button-ghost-hover:
    backgroundColor: "{colors.elevated}"
    textColor: "{colors.ink}"
  segment-group:
    backgroundColor: "{colors.graphite-ground}"
    rounded: "{rounded.well}"
    padding: "2px"
  segment:
    backgroundColor: "transparent"
    textColor: "{colors.muted-ink}"
    rounded: "{rounded.control}"
    padding: "0 10px"
    height: "28px"
  segment-checked:
    backgroundColor: "{colors.signal-tint}"
    textColor: "{colors.signal-blue}"
  tool-segment:
    backgroundColor: "transparent"
    textColor: "{colors.ink}"
    rounded: "{rounded.control}"
    padding: "0 12px"
    height: "34px"
  tool-segment-checked:
    backgroundColor: "{colors.tool-active}"
    textColor: "{colors.signal-blue}"
  swatch:
    rounded: "{rounded.well}"
    size: "26px"
  text-field:
    backgroundColor: "{colors.graphite-ground}"
    textColor: "{colors.ink}"
    rounded: "{rounded.control}"
    padding: "5px 8px"
  status-line:
    backgroundColor: "{colors.panel}"
    textColor: "{colors.muted-ink}"
    typography: "{typography.figure}"
    padding: "0 12px"
    height: "28px"
---

# Design System: EpicScreenshots

## Overview

**Creative North Star: "The Dark-First Console"**

EpicScreenshots is a working surface, open for seconds at a time: mark the spot, Copy, paste. The console reading holds that job. A graphite ground, flat panels split by 1 px seams, one blue that means "active" and one blue that means "do it". Everything around the Capture is dimmer than the Capture, so the screenshot is the only bright thing on screen, and the tool picker is the first thing the eye lands on in the chrome.

Density is desktop-tool tight: 34 px tool segments, 30 px buttons, 28 px status line, 12 px panel insets. There are no shadows, no gradients, no translucency. Depth is tonal: well, ground, panel, elevated, pressed, each a small step lighter. The signature is the status line along the bottom, a monospaced live readout of the Capture whose figures are set in purple and whose current tool is set in blue, the way a code editor colors literals and keywords.

Dark only is a binding product commitment. There is no light theme and no theme switch; the title bar is forced dark through DWM immersive dark mode with its caption tinted to the panel color (#151A22), so the window chrome is continuous with the top panel. The floating, icon-only Fluent command bar that most Windows capture tools ship is the rejected reference: tools here are labeled segments with icons that draw the mark the tool makes.

**Key Characteristics:**
- Graphite tonal stack, seams instead of shadows.
- One interactive accent (signal blue) for active state; one filled action (Copy) in action blue.
- Tool picker outranks the actions: taller, full-strength, deeper active fill.
- Mono only for figures.
- Window chrome forced dark to match the panels.

## Colors

A cool graphite stack with one blue for state, one deeper blue for the single committed action, and purple reserved for figures.

### Primary
- **Signal Blue** (signal-blue): the only interactive accent. Checked segment text and edge, chosen-swatch ring, focus ring, switch hover edge, text-field focus border, and the tool name in the status line. It marks state; it never fills a button that carries white text.
- **Signal Tint** (signal-tint): fill behind a checked style segment (thickness, font size).
- **Tool Active Fill** (tool-active): the deeper fill behind the checked tool segment, so the active tool reads before the active style.
- **Action Blue** (action-blue): the fill of the one primary button per window (Copy in the Editor), the checked switch track, text selection, and the selection handles and frames drawn over annotations. Hover lightens to action-blue-hover, press darkens to action-blue-pressed.

### Secondary
- **Figure Purple** (figure-purple): numbers in the status line (dimensions, zoom percent, annotation count). Data color only; never on a control.

### Neutral
- **Capture Well** (capture-well): the darkest field, behind the Capture only, so the image is the brightest thing in the window.
- **Graphite Ground** (graphite-ground): window background, segment-group wells, text-field fill.
- **Panel** (panel): top rows, status line, the Main Window header and settings column, buttons at rest, and the DWM caption color.
- **Elevated** (elevated): hover fill for buttons and segments; tooltip background.
- **Pressed** (pressed): button press fill.
- **Seam** (seam): every 1 px divider and control border; also the switch track at rest.
- **Hover Edge** (hover-edge): button border on hover, swatch ring on hover, switch track border.
- **Ink** (ink): primary text, tool labels, caret.
- **Muted Ink** (muted-ink): group labels, ghost buttons at rest, style segments at rest, status-line separators, helper text.

### Named Rules
**The Two Blues Rule.** Signal blue marks what is active; action blue fills what you commit. White text sits only on action blue (white on signal blue is about 1.9:1 and fails). Copy is action blue for that reason.

**The Brightest Thing Rule.** Nothing in the chrome is lighter or more saturated than it needs to be; the Capture, on the darkest well, owns the brightness.

**The Data Color Rule.** Purple appears only on figures in the status line. It is never a control color.

## Typography

**Body Font:** Segoe UI Variable Text (with Segoe UI)
**Mono Font:** Cascadia Mono (with Consolas)

**Character:** The native Windows text face does all the talking; the mono face is a measuring instrument, used only where the user reads a number.

### Hierarchy
- **Body** (400, 13px): every control label, button, field, and checkbox caption. Window default.
- **Helper** (400, 12px): muted explanatory lines under a field in the Main Window, and the "Blur Box has no settings" note.
- **Label** (600, 11px, uppercase, muted): names a control group (COLOR, THICKNESS, FONT SIZE) in the Editor's style row and the field labels in the Main Window (SCREENSHOT FOLDER, CAPTURE HOTKEY). A form label, attached to its controls; in the Main Window it is a real Label with an access key.
- **Figure** (400, 12px mono): the status line and the font-size picker faces.

### Named Rules
**The Mono Is For Figures Rule.** Cascadia Mono sets numbers the user reads: the status line and the font-size picker. It never sets labels, buttons, or prose.

## Layout

The Editor is a DockPanel: two seamed rows on top, a 28 px status line at the bottom, the Capture centered in a 16 px well between them. Row 1 puts the tool segmented control on the left and the actions on the right (Retake, Save As, Save, then Copy last), with a flexible gap of at least 24 px. Row 2 is a wrap panel of style groups, each behind its caps label, separated by 24 px; only the groups the current tool uses are shown.

Row 2 holds a fixed ItemHeight of 34 px so showing or hiding groups never changes the row's height and never shifts the Capture. The window sizes itself to the Capture once (SizeToContent), then switches to manual sizing after first layout, so switching tools never resizes the window. The Capture shows at 100% and only scales down to fit the primary display's working area.

The Main Window is 1000 px wide in two columns split by a seam. Left, on the ground: a panel header with the big Capture button (the window's one filled control) and "or press [hotkey] anywhere", then RECENT CAPTURES as a wrap of thumbnails, four per row. Right, a 360 px panel column: SETTINGS with each field's caps label stacked above it (20 px insets, 18 px between fields), then a seam and KEYS as a key-cap column beside muted descriptions. The window sizes to its height and does not resize.

Spacing rhythm: 2 px segment inset, 6 px between adjacent buttons, 8 px to 12 px panel insets, 16 px well padding, 24 px between groups.

## Elevation & Depth

Flat. There are no shadows anywhere. Depth is tonal and structural: capture-well, graphite-ground, panel, elevated, pressed step lighter in that order, and 1 px seams separate regions. Hover raises a control one tonal step; press raises it one more.

### Named Rules
**The Seams Not Shadows Rule.** Regions are separated by a 1 px seam line, never by a shadow or a gap of contrasting color.

## Shapes

Small, consistent corners. Controls and inner segments use a 4 px radius; the segment-group well and the swatch ring use 6 px so the inner shape nests inside the outer with a 2 px inset; the switch track is a full pill (8 px on 16 px). The Capture's frame is square-cornered with a 1 px seam border: the image is never rounded. Tool icons are 16 px stroked paths (1.5 px, round caps and joins) that draw the mark each tool makes, stroked in the segment's current text color.

## Components

### Buttons
Restrained and outlined; only one button per window is filled.
- **Shape:** gently rounded (4px), 30 px minimum height, 14 px side padding.
- **Default:** panel fill, 1 px seam border, ink text. Hover lifts to elevated with a hover-edge border; press goes to pressed. Disabled drops to 45% opacity.
- **Primary:** action blue fill and border, white semibold text. Hover action-blue-hover, press action-blue-pressed. One per window: Copy in the Editor.
- **Ghost:** no fill and no border at rest, muted text; hover brings the elevated box and ink text. Retake, Save As and Save are ghosts so Copy is the only boxed action in Row 1.
- **Focus:** a 1.5 px signal-blue ring, 3 px outside the control, 5 px radius.

### Segmented Controls
A run of choices inside one seamed well; the checked one lights blue.
- **Well:** graphite ground, 1 px seam border, 6 px radius, 2 px inset.
- **Style segment** (thickness, font size): 28 px high, muted text at rest, elevated on hover, signal-tint fill with signal-blue text and a 1 px signal-blue edge when checked. Thickness faces draw the line they make; font-size faces show the figure in mono.
- **Tool segment:** 34 px high, 12 px side padding, ink text at rest, tool-active fill with signal-blue text and edge when checked. Icon plus label, never icon only.

### Swatches
- **Style:** 26 px chip; the color fills an inner 3 px-radius square with a faint white edge (25% white), inside a 2 px ring with a 6 px radius.
- **State:** ring is transparent at rest, hover-edge on hover, signal blue when chosen.

### Switches
- **Style:** 30 by 16 px pill track in seam with a hover-edge border, 10 px muted thumb at the left; label 8 px to the right.
- **On:** track fills action blue, thumb turns white and moves right. Hover sets the track border to signal blue.

### Inputs / Fields
- **Style:** graphite-ground fill, 1 px seam border, 4 px radius, 5 px by 8 px padding, ink text and caret, action-blue selection.
- **Focus:** border turns signal blue; no separate focus ring.
- **Context menu:** none on the read-only settings fields (the stock menu is light-only). The Text Box typing field on the Capture keeps the stock field look and its menu, since removing them would change behavior.

### Key Caps
A key name as printed on the keyboard: elevated fill, 1 px seam border with a 2 px bottom edge, 4 px radius, 7 px by 1 px padding, ink text in the UI font (key names are words, not figures). Used for the hotkey beside the Capture button and in the KEYS list.

### Recent Capture Thumbnails
A 140 by 79 px frame on the well with a 1 px seam border, 4 px radius and 4 px inset; the image fits inside. Below it, the file time in 11px mono, muted. Hover lifts the frame edge to the hover edge. Selected: a 2 px signal-blue ring and the time in signal blue. Click selects, double-click opens, Del sends it to the Recycle Bin. With no files, a muted line says so instead.

### App Icon
`src/EpicScreenshots/app.ico`, used by the exe, the tray and every window (via the DarkWindow style). Four signal-blue crop corners frame a solid action-blue square: the Region and the mark. Drawn per size on whole pixels, never scaled from one master, so 16 px stays crisp in the tray. Frames 16, 20, 24, 32, 48, 64, 256, stored as PNG. Geometry for size s (all values rounded to whole pixels):
- **Plate:** panel graphite, corner radius max(3, 0.2s), seam edge max(1, s/48) wide, edge color #2E3644.
- **Corners:** arm thickness 1 px up to 20 px, else 0.07s; inset 0.19s; arm length 0.27s.
- **Center:** square of 0.30s (adjusted to center on whole pixels), action blue.

### Number Badge
An Annotation on the Capture, not chrome: a filled circle in the chosen preset color, diameter 1.5 × the size choice, the number bold Segoe UI centered in black or white (whichever contrasts). Its tool segment icon is a drawn circle with a "1" stroke. The style row shows COLOR and SIZE for it.

### Spotlight
An Annotation, not chrome: everything outside the union of all Spotlights takes a fixed 55% black, drawn directly above the Capture (and inside Blur Boxes), so other Annotations stay at full strength. No outline of its own; when selected it shows the usual dashed selection frame and corner handles. Tool icon: a small frame inside a larger one. No settings, so the style row shows the muted "no settings" line, as for the Blur Box.

### Finish Note
After Copy, Save and Save As: an elevated-fill card with a 1 px seam and 6 px radius, a 2 px signal-blue check and the message in ink ("Copied 1040 × 600"), 12 px above the tray corner of the primary display. Lasts 1.5 s; never takes focus, ignores clicks, and is excluded from screen capture.

### Status Line (signature)
A 28 px panel strip under a top seam, 12px mono, muted separators, figures in purple and the current tool in signal blue: `1040 × 600 px · 100% · 2 annotations · Highlight Box`. It is the Capture's live readout and updates on zoom.

### Selection Overlay
Selected annotations show a 1 px action-blue frame and 9 px white handles with an action-blue stroke, kept at constant screen size regardless of zoom.

### Tooltips
Elevated fill, seam border, ink text, 8 px by 4 px padding.

## Do's and Don'ts

### Do:
- **Do** keep every surface dark: new windows use the DarkWindow style and call the dark-title-bar helper (immersive dark mode, caption #151A22).
- **Do** separate regions with 1 px seam (#262C36) lines and tonal steps, never shadows.
- **Do** keep exactly one filled action-blue button per window; secondary actions are ghost buttons.
- **Do** put white text only on action blue (#1F6FEB); use signal blue (#79C0FF) for active state, rings, and focus.
- **Do** make the tool picker the tallest, strongest control in the chrome (34 px, ink labels, #1C3A5E active fill).
- **Do** name control groups with the 11 px semibold uppercase muted label.
- **Do** set figures, and only figures, in Cascadia Mono.
- **Do** fix row heights that change content (Row 2 ItemHeight 34) so tool switches never move the Capture.

### Don't:
- **Don't** add a light theme or a theme switch; dark only is a product commitment.
- **Don't** fill a button with signal blue under white text (about 1.9:1).
- **Don't** use an icon-only floating command bar for tools; tools are labeled segments.
- **Don't** use Cascadia Mono for labels, buttons, or prose.
- **Don't** use figure purple on any control.
- **Don't** ship a stock WPF context menu or popup that renders light; remove it or restyle it dark.
- **Don't** round or shadow the Capture itself.
