# EpicScreenshots

A small Windows tray app for capturing part of the screen, marking it up and pasting it into a chat or an email. One key press, a drag, a quick markup and a paste, with no leftover files unless asked for.

## What it does

- **One key freezes every monitor** (Print Screen by default), so tooltips, menus and videos stay as they were.
- **Drag a region** on any monitor, at its real pixel resolution, also with mixed display scaling.
- **Editor with six kinds of annotation**: highlight box, arrow, text box, blur box, number badge and spotlight. Colours and sizes are remembered.
- **Finish with one click**: Copy, Save, Save As or Discard. Retake drags a new region without losing the old capture.
- **Stays out of the way**: lives in the tray, and Delete After Copy leaves no file behind.

## Built with

C# on .NET 10 and WPF.

## Run it

Needs Windows 10 or 11 and the .NET 10 SDK.

```powershell
dotnet run --project src/EpicScreenshots   # start the app
./install.ps1                              # or publish it to %LOCALAPPDATA%\EpicScreenshots and start it in the tray
```

## Tests

```powershell
dotnet test
```

Runs the xUnit tests.

## Project layout

| Folder | Contents |
|---|---|
| [src/EpicScreenshots.Core/](src/EpicScreenshots.Core/) | Captures, annotations and settings, without any UI |
| [src/EpicScreenshots.Rendering/](src/EpicScreenshots.Rendering/) | Draws a capture with its annotations |
| [src/EpicScreenshots/](src/EpicScreenshots/) | The WPF app: tray, main window, frozen screen and editor |
| [tests/EpicScreenshots.Tests/](tests/EpicScreenshots.Tests/) | The tests |
| [website/](website/) | The product page: static, with a 3D screen. `npm start` in the folder shows it |
| [docs/](docs/) | Spec, decision and tickets |

## More

- [Spec](docs/spec.md), [decision for WPF](docs/adr/0001-wpf-over-winui3.md) and [glossary](GLOSSARY.md)
- [Product](PRODUCT.md) and [design](DESIGN.md)
