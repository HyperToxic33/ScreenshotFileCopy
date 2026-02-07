#:property TargetFramework=net10.0-windows
#:property UseWindowsForms=true
#:property OutputType=WinExe
#:property PublishTrimmed=false

using System;
using System.Collections.Specialized;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

var folder = args.Length > 0
    ? args[0]
    : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Screenshots");

if (!Directory.Exists(folder))
    Directory.CreateDirectory(folder);

using var mutex = new Mutex(true, @"Local\ScreenshotFileCopy", out var created);
if (!created) return;

var sta = new Thread(() =>
{
    Application.EnableVisualStyles();
    Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
    Application.Run(new ScreenshotMonitor(folder));
});
sta.SetApartmentState(ApartmentState.STA);
sta.Start();
sta.Join();

sealed class ScreenshotMonitor : Form
{
    private readonly FileSystemWatcher _watcher;
    private readonly NotifyIcon _tray;
    private string _lastPath = "";
    private DateTime _lastTime;

    private static readonly HashSet<string> ImageExts =
        new(StringComparer.OrdinalIgnoreCase)
        { ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".tiff", ".tif", ".webp" };

    public ScreenshotMonitor(string watchFolder)
    {
        ShowInTaskbar = false;

        _tray = new NotifyIcon
        {
            Icon = SystemIcons.Information,
            Text = $"Screenshot File Copy\nWatching: {watchFolder}",
            Visible = true,
            ContextMenuStrip = new ContextMenuStrip()
        };
        _tray.ContextMenuStrip.Items.Add("Exit", null, (_, _) =>
        {
            _tray.Visible = false;
            Application.Exit();
        });

        _watcher = new FileSystemWatcher(watchFolder)
        {
            NotifyFilter = NotifyFilters.FileName,
            EnableRaisingEvents = true
        };
        _watcher.Created += (_, e) => HandleFile(e.FullPath);
        _watcher.Renamed += (_, e) => HandleFile(e.FullPath);
    }

    protected override void SetVisibleCore(bool value)
    {
        if (!IsHandleCreated) CreateHandle();
        base.SetVisibleCore(false);
    }

    private void HandleFile(string path)
    {
        if (!ImageExts.Contains(Path.GetExtension(path))) return;

        var now = DateTime.UtcNow;
        if (path == _lastPath && (now - _lastTime).TotalSeconds < 2) return;
        _lastPath = path;
        _lastTime = now;

        ThreadPool.QueueUserWorkItem(_ =>
        {
            if (!WaitForFile(path)) return;
            try { BeginInvoke(() => CopyToClipboard(path)); }
            catch (ObjectDisposedException) { }
            catch (InvalidOperationException) { }
        });
    }

    private void CopyToClipboard(string path)
    {
        if (!File.Exists(path)) return;

        var data = new DataObject();
        var files = new StringCollection { path };
        data.SetFileDropList(files);

        // DROPEFFECT_COPY | DROPEFFECT_LINK — matches Explorer Ctrl+C behavior
        byte[] effect = [5, 0, 0, 0];
        data.SetData("Preferred DropEffect", new MemoryStream(effect));

        Clipboard.SetDataObject(data, copy: true);
    }

    private static bool WaitForFile(string path, int maxRetries = 40)
    {
        for (var i = 0; i < maxRetries; i++)
        {
            try
            {
                using var fs = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None);
                return true;
            }
            catch (IOException) { Thread.Sleep(250); }
            catch (UnauthorizedAccessException) { return false; }
        }
        return false;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _watcher.EnableRaisingEvents = false;
            _watcher.Dispose();
            _tray.Visible = false;
            _tray.Dispose();
        }
        base.Dispose(disposing);
    }
}
