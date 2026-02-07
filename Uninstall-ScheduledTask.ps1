$taskName = "ScreenshotFileCopy"

Stop-ScheduledTask -TaskName $taskName -ErrorAction SilentlyContinue
Unregister-ScheduledTask -TaskName $taskName -Confirm:$false -ErrorAction SilentlyContinue

# Also kill the child process that dotnet run spawns
Stop-Process -Name ScreenshotFileCopy -Force -ErrorAction SilentlyContinue

Write-Host "Scheduled task '$taskName' removed and process stopped." -ForegroundColor Green
