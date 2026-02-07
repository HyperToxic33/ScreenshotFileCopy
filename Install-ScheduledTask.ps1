$scriptDir = $PSScriptRoot
$csFile = Join-Path $scriptDir "ScreenshotFileCopy.cs"

if (-not (Test-Path $csFile)) {
    Write-Error "ScreenshotFileCopy.cs not found in $scriptDir"
    exit 1
}

$dotnetPath = (Get-Command dotnet -ErrorAction SilentlyContinue).Source
if (-not $dotnetPath) {
    Write-Error "dotnet CLI not found. Install .NET 10 SDK from https://dotnet.microsoft.com"
    exit 1
}

# Build to get the exe path (WinExe — no console window)
Write-Host "Building..."
& $dotnetPath build $csFile 2>&1 | Out-Null
if ($LASTEXITCODE -ne 0) {
    Write-Error "Build failed"
    exit 1
}

# Locate the compiled exe
$buildDir = & $dotnetPath build $csFile --getProperty:OutputPath 2>$null
$exePath = Join-Path $buildDir.Trim() "ScreenshotFileCopy.exe"
if (-not (Test-Path $exePath)) {
    # Fallback: search known location
    $exePath = Get-ChildItem "$env:LOCALAPPDATA\Temp\dotnet\runfile" -Filter "ScreenshotFileCopy.exe" -Recurse -ErrorAction SilentlyContinue |
        Sort-Object LastWriteTime -Descending | Select-Object -First 1 -ExpandProperty FullName
}

if (-not $exePath -or -not (Test-Path $exePath)) {
    Write-Error "Could not find compiled ScreenshotFileCopy.exe"
    exit 1
}

Write-Host "Exe: $exePath"

$taskName = "ScreenshotFileCopy"

# Remove existing task if present
Unregister-ScheduledTask -TaskName $taskName -Confirm:$false -ErrorAction SilentlyContinue

$action = New-ScheduledTaskAction -Execute $exePath

$trigger = New-ScheduledTaskTrigger -AtLogOn -User $env:USERNAME

$settings = New-ScheduledTaskSettingsSet `
    -AllowStartIfOnBatteries `
    -DontStopIfGoingOnBatteries `
    -StartWhenAvailable

# No execution time limit (runs indefinitely)
$settings.ExecutionTimeLimit = 'PT0S'

Register-ScheduledTask `
    -TaskName $taskName `
    -Action $action `
    -Trigger $trigger `
    -Settings $settings `
    -Description "Monitors Screenshots folder and copies new images to clipboard (like Ctrl+C)" `
    -RunLevel Limited

Write-Host ""
Write-Host "Scheduled task '$taskName' registered successfully." -ForegroundColor Green
Write-Host "  Trigger: At logon for $env:USERNAME"
Write-Host "  Exe:     $exePath"
Write-Host ""
Write-Host "To start now:  Start-ScheduledTask -TaskName '$taskName'"
Write-Host "To stop:       Stop-ScheduledTask  -TaskName '$taskName'"
Write-Host "To remove:     .\Uninstall-ScheduledTask.ps1"
Write-Host ""
Write-Host "NOTE: After editing ScreenshotFileCopy.cs, re-run this script to rebuild and update the task."
