# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

A single-file .NET 10 projectless Windows app that monitors the Screenshots folder and automatically copies new image files to the clipboard as file drops (identical to selecting a file in Explorer and pressing Ctrl+C). Designed to run silently in the background via Task Scheduler.

## Build and Run

```powershell
# Build (no csproj — uses #:property directives in the .cs file)
dotnet build ScreenshotFileCopy.cs

# Run directly (spawns a child process; the dotnet parent exits immediately)
dotnet run ScreenshotFileCopy.cs

# Run with custom watch folder
dotnet run ScreenshotFileCopy.cs -- "D:\MyScreenshots"

# Install as scheduled task (runs compiled exe at logon, no admin required)
.\Install-ScheduledTask.ps1

# Uninstall
.\Uninstall-ScheduledTask.ps1

# Stop running instance
Stop-Process -Name ScreenshotFileCopy -Force
```

Compiled output lands in `%LOCALAPPDATA%\Temp\dotnet\runfile\<hash>\bin\debug\`.

## Architecture

Single file: `ScreenshotFileCopy.cs` — top-level statements + one sealed class.

**Startup flow:** Top-level code resolves the watch folder, acquires a named mutex (single-instance guard), then spins up an STA thread running `Application.Run(ScreenshotMonitor)`. The STA thread is required because Windows clipboard APIs demand it.

**ScreenshotMonitor** extends `Form` but is never visible (`SetVisibleCore` always passes `false`). It exists to provide:
- A window handle for `BeginInvoke` (cross-thread marshalling from FileSystemWatcher events to the STA thread)
- A WinForms message pump via `Application.Run`

**Event flow:** `FileSystemWatcher.Created/Renamed` → filter by image extension → debounce → `ThreadPool` (waits for file write to complete) → `BeginInvoke` → `CopyToClipboard` on STA thread.

**Clipboard format:** `DataObject` with `FileDrop` (CF_HDROP) + `Preferred DropEffect` = `DROPEFFECT_COPY | DROPEFFECT_LINK` (value 5, little-endian DWORD). `SetDataObject(data, copy: true)` persists data after the app exits.

## Key Constraints

- **`#:property PublishTrimmed=false`** is mandatory — file-based apps enable trimming by default, which is incompatible with WinForms (NETSDK1175).
- **`OutputType=WinExe`** suppresses console window. The install script runs the compiled exe directly (not `dotnet run`) to avoid the dotnet CLI's own console window.
- **`dotnet run` for file-based apps spawns a child process** — the parent `dotnet.exe` exits immediately. Process tracking must use the `ScreenshotFileCopy` process name, not the dotnet PID.
- Screenshots folder may redirect to OneDrive — `Environment.GetFolderPath(SpecialFolder.MyPictures)` handles this correctly.
