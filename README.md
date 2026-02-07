# ScreenshotFileCopy

A background Windows utility that watches your Screenshots folder and automatically copies new images to the clipboard — exactly like selecting the file in Explorer and pressing Ctrl+C.

Take a screenshot, then immediately Ctrl+V into any chat app (Discord, Slack, Teams, ChatGPT, Claude, etc.) without opening the folder.

## Requirements

- Windows 10/11
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

## Quick Start

```powershell
dotnet run ScreenshotFileCopy.cs
```

The app runs silently with a system tray icon. Right-click the tray icon to exit.

## Install (Start on Login)

```powershell
.\Install-ScheduledTask.ps1
```

This builds the app and registers a scheduled task that launches the compiled exe at logon. No admin required.

To start immediately without rebooting:

```powershell
Start-ScheduledTask -TaskName 'ScreenshotFileCopy'
```

## Uninstall

```powershell
.\Uninstall-ScheduledTask.ps1
```

## Custom Watch Folder

By default, the app watches `%USERPROFILE%\Pictures\Screenshots` (follows OneDrive redirection). To watch a different folder:

```powershell
dotnet run ScreenshotFileCopy.cs -- "D:\MyScreenshots"
```

## How It Works

- `FileSystemWatcher` monitors the folder for new or renamed image files
- New images are placed on the clipboard as a file drop list with `DROPEFFECT_COPY` — the same clipboard format Explorer uses for Ctrl+C
- Runs as a hidden WinForms app (STA thread + message pump required for clipboard access)
- Single-instance enforced via named mutex
- Supported formats: `.png`, `.jpg`, `.jpeg`, `.bmp`, `.gif`, `.tiff`, `.tif`, `.webp`

## Project Structure

| File | Purpose |
|---|---|
| `ScreenshotFileCopy.cs` | Single-file .NET 10 projectless app (no csproj) |
| `Install-ScheduledTask.ps1` | Builds and registers the logon scheduled task |
| `Uninstall-ScheduledTask.ps1` | Removes the scheduled task and stops the process |
