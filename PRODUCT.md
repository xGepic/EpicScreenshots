# Product

<!-- impeccable:product-schema 1 -->

## Platform

windows

Native Windows desktop app (WPF on .NET 10, single exe); not web. See docs/adr/0001-wpf-over-winui3.md.

## Users

One user: the author, at work. They take screenshots all day, usually to show a colleague one specific part of their screen in chat or email. The job is one key press, a drag, a quick markup and a paste, many times a day, with as little in the way as possible.

## Product Purpose

EpicScreenshots is a small tray app for capturing part of one monitor, marking it up, and copying or saving the result. It exists because the built-in tools take too many steps and tools like ShareX are far bigger than needed. Success: capture to paste in seconds, with no leftover files unless asked for.

## Positioning

Deliberately small: one Capture Hotkey, a Region drag on a frozen screen, an Editor with four Annotation kinds (Highlight Box, Arrow, Text Box, Blur Box), and one-click Copy, Save, Save As or Discard. Anything beyond that (uploads, history, video, extra formats) is out of scope by design.

## Operating Context

- Runs all day in the system tray; started manually, no main window.
- Used mid-conversation at work: the Editor is open for seconds, the user's attention is on the colleague and the content, not the app.
- Multiple monitors with mixed display scaling; the Editor always opens on the primary display.
- Keyboard shortcuts: Ctrl+C (Copy), Ctrl+Z / Ctrl+Y, Del, Esc.

## Capabilities and Constraints

See docs/spec.md and GLOSSARY.md for the full behavior and vocabulary (Capture, Region, Frozen Screen, Editor, Annotation, Tool Settings, Retake, Copy, Save, Save As, Discard, Screenshot Folder, Delete After Copy). Behavior is fixed by the spec; visual design is decided separately.

## Brand Commitments

- Dark UI only: the Editor and Settings are always dark, regardless of the Windows light/dark setting. Binding; never propose light directions.
- No logo, app icon, voice or colors decided otherwise. The name is "EpicScreenshots".

## Evidence on Hand

None. No users besides the author, no testimonials, no assets.

## Product Principles

- Fewest steps from key press to paste.
- Get out of the way: the Capture is the content, the app is the frame.
- Nothing is lost by accident; nothing is kept unless wanted.
- Small on purpose: say no to features outside the core job.

## Accessibility & Inclusion

- Dark mode only (see Brand Commitments).
- Standard good practice otherwise: keyboard reachable, readable contrast, screen-reader names on controls.
