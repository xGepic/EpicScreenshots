---
version: 1
slug: "src-epicscreenshots-editorwindow-xaml"
primary_target: "src/EpicScreenshots/EditorWindow.xaml"
related_targets: ["src/EpicScreenshots/SettingsWindow.xaml"]
---

## Scope

EpicScreenshots Editor window (src/EpicScreenshots/EditorWindow.xaml) and Settings window (src/EpicScreenshots/SettingsWindow.xaml). Native WPF. Mode: Operate. Dark only (PRODUCT.md brand commitment). Behavior fixed by docs/spec.md; this pass changes looks only.

## Audience and task

One user at work, Editor open for seconds: mark the spot (Highlight Box most, then Arrow / Text Box), Copy, paste. Eye should land on the tools first. "Too plain" is the failure to avoid.

## Direction contract

THESIS: A dark-first working surface where the Capture is the only bright thing on screen and the tools read first. It refuses the floating icon-only Fluent command bar that every Windows capture tool ships.

OWN-WORLD: Graphite ground #0D1117, panels #151A22 and #1B212B divided by 1 px #262C36 seams, never shadows. Text #E6EDF3, muted #8B949E. Blue #79C0FF is the only interactive accent: primary action and active state. Syntax hues (green #56D364, purple #C678DD, amber #E3B341) appear only as data colors in the status line. Segoe UI Variable for controls and small semibold uppercase group labels; Cascadia Mono only for figures (status line, size pickers). 4 px radii, outlined controls that fill when active.

STORY: The user sees four tools with shape icons, the active one lit blue; draws; restyles from a compact style row; reads size and zoom in the status line; presses Copy (the one filled button) or Ctrl+C.

FIRST VIEWPORT: Top panel, two seamed rows. Row 1: TOOL segmented control left (Highlight Box, Arrow, Text Box, Blur Box, icon + label), actions right (Retake, Save As, Save outlined; Copy filled blue last). Row 2: COLOR swatches + Custom, THICKNESS as five line-weight segments, FONT SIZE, Fill and Rounded toggles, each group behind a small caps label. Center: the Capture on a darker well (#0A0D12) with a 1 px border. Bottom: a 28 px mono status line: "1040 × 600 px · 100% · 2 annotations · Highlight Box", figures purple, kind blue. Signature move: that console status line, the Capture's live readout in syntax colors. Settings: same panel language, label column in small caps, seamed rows.

FORM: challenger "Dark-First Console" (digital-design-canon-dark-first-developer-console), chosen by the user in round 3 over the assigned Screening Room. seed:94aa291220498a4e

FINISH: unreviewed and undocumented is unfinished; this build ends with the finish review, the verdict, DESIGN.md, and every shipping raster carrying its provenance

## Unresolved

None.
