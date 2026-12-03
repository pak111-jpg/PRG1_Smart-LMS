using System.IO;
using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace SchulApp.Tests.Ui;

/// <summary>
/// Runs test code on one shared WPF UI thread (STA) with the styles from App.xaml
/// loaded. WPF windows can only be created on such a thread, and there may only be
/// one App per process - therefore all UI tests share this one thread.
/// </summary>
internal static class WpfTestHost
{
    /// <summary>If set, the tests save screenshots of the windows into this folder (used by the CI).</summary>
    public const string ScreenshotFolderVariable = "SCHULAPP_SCREENSHOT_DIR";

    private static readonly TimeSpan s_timeout = TimeSpan.FromSeconds(60);
    private static readonly Lazy<Dispatcher> s_dispatcher = new(StartUiThread);

    /// <summary>Runs the action on the UI thread and waits for it; exceptions reach the test.</summary>
    /// <exception cref="TimeoutException">If the UI thread hangs, e.g. on a message box nobody clicks.</exception>
    public static void Run(Action action)
    {
        Exception? failure = null;

        DispatcherOperation operation = s_dispatcher.Value.InvokeAsync(() =>
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });

        if (operation.Wait(s_timeout) != DispatcherOperationStatus.Completed)
            throw new TimeoutException("The UI thread is blocked - probably by a message box that waits for a click.");

        if (failure != null)
            ExceptionDispatchInfo.Capture(failure).Throw();
    }

    /// <summary>Processes everything that is waiting on the UI thread, e.g. the Loaded event after Show().</summary>
    public static void DoEvents()
    {
        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background,
            new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }

    /// <summary>
    /// Shows the window as a modal dialog and runs the user actions inside its message
    /// loop - like a user who types and clicks while the dialog is open.
    /// </summary>
    /// <returns>The DialogResult of the window.</returns>
    public static bool? ShowDialog(Window window, Action userActions)
    {
        Exception? failure = null;

        window.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
        {
            try
            {
                userActions();
            }
            catch (Exception exception)
            {
                failure = exception;
                window.Close();
            }
        }));

        bool? result = window.ShowDialog();

        if (failure != null)
            ExceptionDispatchInfo.Capture(failure).Throw();

        return result;
    }

    /// <summary>Clicks the button the way WPF does: by raising its Click event.</summary>
    public static void Click(Button button)
    {
        button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
    }

    /// <summary>
    /// True if the element lies completely inside the window and got at least the
    /// space it asked for - otherwise its text would be cut off.
    /// </summary>
    public static bool IsFullyVisible(FrameworkElement element, Window window)
    {
        window.UpdateLayout();
        var content = (FrameworkElement)window.Content;
        Point topLeft = element.TranslatePoint(new Point(0, 0), content);
        Point bottomRight = element.TranslatePoint(new Point(element.ActualWidth, element.ActualHeight), content);

        return element.IsVisible
               && element.ActualWidth + 0.5 >= element.DesiredSize.Width
               && topLeft.X >= -0.5 && topLeft.Y >= -0.5
               && bottomRight.X <= content.ActualWidth + 0.5
               && bottomRight.Y <= content.ActualHeight + 0.5;
    }

    /// <summary>Saves what the window shows as a PNG - only if the CI asks for it.</summary>
    public static void SaveScreenshot(Window window, string name)
    {
        string? folder = Environment.GetEnvironmentVariable(ScreenshotFolderVariable);
        if (string.IsNullOrWhiteSpace(folder)) return;

        window.UpdateLayout();
        var content = (FrameworkElement)window.Content;
        var bitmap = new RenderTargetBitmap((int)Math.Ceiling(content.ActualWidth),
            (int)Math.Ceiling(content.ActualHeight), 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(content);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));

        Directory.CreateDirectory(folder);
        using var file = File.Create(Path.Combine(folder, $"{name}.png"));
        encoder.Save(file);
    }

    private static Dispatcher StartUiThread()
    {
        Dispatcher? dispatcher = null;
        Exception? startupFailure = null;
        using var started = new ManualResetEventSlim();

        var thread = new Thread(() =>
        {
            try
            {
                // Without Run(): OnStartup does not run, so no main window opens.
                var app = new App { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                app.InitializeComponent();
                dispatcher = Dispatcher.CurrentDispatcher;
            }
            catch (Exception exception)
            {
                startupFailure = exception;
            }
            finally
            {
                started.Set();
            }

            if (startupFailure == null)
                Dispatcher.Run();
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;
        thread.Start();

        started.Wait();
        if (startupFailure != null)
            throw new InvalidOperationException("App.xaml could not be loaded.", startupFailure);

        return dispatcher!;
    }
}
