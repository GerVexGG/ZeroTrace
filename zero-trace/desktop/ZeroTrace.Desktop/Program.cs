using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using ZeroTrace.Contracts;
using ZeroTrace.Session;

namespace ZeroTrace.Desktop;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        if (new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator))
        {
            MessageBox.Show("Откройте ZERO//TRACE без повышения прав.", "ZERO//TRACE");
            return;
        }
        new Application().Run(new MainWindow());
    }
}

internal sealed class MainWindow : Window
{
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(nint window, int key, ref int value, int size);

    private readonly WebView2 _browser = new() { DefaultBackgroundColor = System.Drawing.Color.FromArgb(5,2,4) };
    private readonly WebBridge _bridge;
    private bool _closed;
    private bool _closing;

    public MainWindow()
    {
        Title = "ZERO//TRACE   —   Инвентаризация программ";
        Width = Math.Min(1480, SystemParameters.WorkArea.Width);
        Height = Math.Min(920, SystemParameters.WorkArea.Height);
        MinWidth = 640;
        MinHeight = 440;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = new SolidColorBrush(Color.FromRgb(5,2,4));
        Icon = new DrawingImage(new GeometryDrawing(null, new Pen(Brushes.Crimson, 2),
            Geometry.Parse("M 1,3 H 17 V 19 H 1 Z M 16,0 L 2,22")));
        Content = _browser;
        string worker = Path.Combine(AppContext.BaseDirectory, "worker", "ZeroTrace.Inventory.exe");
        _bridge = new WebBridge(Send, a => Dispatcher.Invoke(a), (job, push, ct) => WorkerClient.Run(worker,job,push,ct));
        SourceInitialized += (_, _) =>
        {
            int dark = 1;
            DwmSetWindowAttribute(new WindowInteropHelper(this).Handle, 20, ref dark, 4);
        };
        Loaded += Initialize;
        Closing += async (_, e) =>
        {
            if (_closed) return;
            e.Cancel = true;
            if (_closing) return;
            _closing = true;
            await _bridge.ShutdownAsync();
            _closed = true;
            await Dispatcher.InvokeAsync(Close);
        };
        Closed += (_, _) => { _bridge.Dispose(); _browser.Dispose(); };
    }

    private void Send(Message message)
    {
        if (!_closed && _browser.CoreWebView2?.Source == WebBridge.Page)
            _browser.CoreWebView2.PostWebMessageAsJson(Protocol.Encode(message));
    }

    private async void Initialize(object sender, RoutedEventArgs args)
    {
        var web = Path.Combine(AppContext.BaseDirectory, "web");
        if (!File.Exists(Path.Combine(web,"index.html"))) { Fail("Не найдены файлы интерфейса в каталоге web."); return; }
        try
        {
            var profile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "ZeroTrace", "WebView2");
            var env = await CoreWebView2Environment.CreateAsync(userDataFolder: profile);
            if (_closed) return;
            await _browser.EnsureCoreWebView2Async(env);
            if (_closed) return;
            var core = _browser.CoreWebView2;
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.AreHostObjectsAllowed = false;
            core.Settings.AreDefaultContextMenusEnabled = false;
            core.Settings.IsPasswordAutosaveEnabled = false;
            core.Settings.IsGeneralAutofillEnabled = false;
            core.Settings.AreDefaultScriptDialogsEnabled = false;
            _browser.AllowExternalDrop = false;
            core.SetVirtualHostNameToFolderMapping("zt.local", web, CoreWebView2HostResourceAccessKind.DenyCors);
            core.NavigationStarting += (_, e) => e.Cancel = e.Uri != WebBridge.Page;
            core.FrameNavigationStarting += (_, e) => e.Cancel = true;
            core.NewWindowRequested += (_, e) => e.Handled = true;
            core.PermissionRequested += (_, e) => e.State = CoreWebView2PermissionState.Deny;
            core.DownloadStarting += (_, e) => e.Cancel = true;
            core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All);
            core.WebResourceRequested += (_, e) =>
            {
                if (!e.Request.Uri.StartsWith("https://zt.local/",StringComparison.Ordinal))
                    e.Response = env.CreateWebResourceResponse(null, 403, "Forbidden", "");
            };
            core.WebMessageReceived += async (_, e) =>
            {
                if (!_closed && core.Source == WebBridge.Page)
                    await _bridge.Receive(e.Source, e.WebMessageAsJson);
            };
            core.NavigationCompleted += (_, e) =>
            {
                if (!e.IsSuccess && !_closed) Fail("Страница интерфейса недоступна. Проверьте комплектность сборки.");
            };
            core.Navigate(WebBridge.Page);
        }
        catch (WebView2RuntimeNotFoundException) { Fail("Для запуска нужен Microsoft Edge WebView2 Runtime."); }
        catch (Exception e) { Fail($"Не удалось открыть локальный интерфейс. Код {e.HResult:X8}."); }
    }

    private void Fail(string message)
    {
        if (_closed) return;
        MessageBox.Show(this, message, "ZERO//TRACE", MessageBoxButton.OK, MessageBoxImage.Error);
        Close();
    }
}
