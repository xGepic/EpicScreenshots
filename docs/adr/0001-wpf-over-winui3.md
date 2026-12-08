# WPF instead of WinUI 3

WinUI 3 was the first preference for its modern Windows 11 look, but we chose WPF on .NET 10 (LTS). The app's hard parts all favor WPF. The Frozen Screen needs borderless topmost windows on each monitor, placed in physical pixels. Editable Annotations need a vector canvas we can hit-test and render to a PNG with a blur. The app should ship as one plain exe, with no Windows App SDK runtime to install. The modern look would only show in short-lived Editor and Settings windows, so it wasn't worth the extra Win32 interop, the Win2D dependency and the packaging overhead.
