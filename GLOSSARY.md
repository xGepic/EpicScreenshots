# EpicScreenshots

A Windows tray app for quickly capturing part of one monitor, marking it up, and copying or saving the result.

## Language

### Capturing

**Capture Hotkey**:
The global key combination that starts a Capture. User-configurable; defaults to Print Screen.
_Avoid_: Shortcut, trigger

**Frozen Screen**:
A still image of every monitor, all taken the moment the Capture Hotkey is pressed, on which the user drags out a Region.
_Avoid_: Overlay, live view

**Region**:
The rectangle the user drags on the Frozen Screen. Always lies within a single monitor.
_Avoid_: Area, selection, crop

**Window Area**:
A window, or one of its child windows (such as a browser's page area), recorded at the hotkey press. Hovering outlines the one under the crosshair; a click or Enter captures it as the Region.
_Avoid_: Snap, auto-detect, element

**Capture**:
The image cut from the Frozen Screen by a Region, together with any Annotations added to it.
_Avoid_: Screenshot (when meaning the in-app object), snip, image

### Editing

**Editor**:
The window that opens after a Region is chosen, where the user adds Annotations and decides what happens to the Capture.
_Avoid_: Viewer, preview

**Annotation**:
A mark the user draws on a Capture: a Highlight Box, an Arrow, a Text Box, a Blur Box, a Number Badge, or a Spotlight. Stays selectable and editable until the Capture leaves the Editor.
_Avoid_: Shape, drawing, markup

**Highlight Box**:
A rectangular outline Annotation drawn around something to draw attention to it.
_Avoid_: Red box, rectangle, frame

**Arrow**:
A line Annotation with an arrowhead pointing at something.

**Text Box**:
An Annotation containing typed text placed on the Capture.
_Avoid_: Label, caption

**Blur Box**:
A rectangular Annotation that makes the part of the Capture under it unreadable, used to hide sensitive data.
_Avoid_: Redaction, censor, mask

**Number Badge**:
An Annotation that is a filled circle with a step number, placed with one click; the next one gets the next number.
_Avoid_: Counter, step marker, bullet

**Spotlight**:
A rectangular Annotation that dims everything outside it, so the inside stands out.
_Avoid_: Focus, vignette, dim box

**Tool Settings**:
The last-used color, thickness, font size and fill choices for each kind of Annotation, kept between Captures and app restarts.
_Avoid_: Preferences, defaults

**Retake**:
Throwing away the current Capture to drag a new Region on fresh Frozen Screens. The old Capture survives until the new Region is dragged.
_Avoid_: Redo (that reverses an Undo), recapture

### Output

**Copy**:
Putting the annotated Capture on the clipboard and closing the Editor. Also saves it to the Screenshot Folder unless Delete After Copy is on.

**Instant Copy**:
Copy straight from the Frozen Screen, without the Editor: Shift held while clicking, pressing Enter or releasing a drag.
_Avoid_: Quick copy, direct copy

**Save**:
Writing the annotated Capture to the Screenshot Folder and closing the Editor. Does not touch the clipboard.

**Save As**:
Writing the annotated Capture to a file location the user picks.

**Discard**:
Ending a Capture without writing a file or touching the clipboard.
_Avoid_: Delete, cancel

**Delete After Copy**:
A setting that makes Copy leave no file behind.

**Keep 10**:
A setting that, after each Capture saved to the Screenshot Folder, moves the oldest Captures there to the Recycle Bin so only the newest 10 remain. Touches only files EpicScreenshots named.
_Avoid_: Auto-delete, cleanup, rotation

**Screenshot Folder**:
The user-configured folder where Captures are saved as files named by date and time.
_Avoid_: Output dir, save location

### App

**Main Window**:
The app's home window: a Capture button, Recent Captures, the settings and a key list. Opens at start and from the tray; closing it hides it.
_Avoid_: Dashboard, launcher, Settings window

**Recent Captures**:
The newest PNG files in the Screenshot Folder, shown as thumbnails in the Main Window.
_Avoid_: History, gallery
