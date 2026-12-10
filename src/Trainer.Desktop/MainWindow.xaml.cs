using System.ComponentModel;
using System.Windows;
using System.Windows.Interop;
using Trainer.Desktop.Services;
using Trainer.Desktop.ViewModels;
using Trainer.Windows.Hotkeys;

namespace Trainer.Desktop;

public partial class MainWindow : Window
{
    private HwndSource? _source;
    private WindowsHotkeyService? _hotkeys;
    private MainViewModel? _viewModel;
    private bool _closing;
    private bool _readyToClose;

    public MainWindow() => InitializeComponent();

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var hwnd = new WindowInteropHelper(this).Handle;
        _source = HwndSource.FromHwnd(hwnd) ?? throw new InvalidOperationException("Window handle is unavailable.");
        var diagnostics = new DiagnosticBuffer();
        _hotkeys = new WindowsHotkeyService(hwnd, diagnostics);
        _viewModel = new MainViewModel(Dispatcher, _hotkeys, diagnostics);
        DataContext = _viewModel;
        _source.AddHook(HandleMessage);
        Loaded += Start;
    }

    private async void Start(object sender, RoutedEventArgs args)
    {
        Loaded -= Start;
        if (_viewModel is not null)
            await _viewModel.StartAsync();
    }

    private nint HandleMessage(nint hwnd, int message, nint wParam, nint lParam, ref bool handled)
    {
        if (_hotkeys?.HandleMessage(message, wParam, lParam) == true)
            handled = true;

        return 0;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        if (e.Cancel || _readyToClose)
            return;

        e.Cancel = true;
        if (!_closing)
        {
            _closing = true;
            _ = FinishCloseAsync();
        }
    }

    private async Task FinishCloseAsync()
    {
        await Task.Yield();
        try
        {
            if (_viewModel is not null)
                await _viewModel.DisposeAsync();
        }
        catch (Exception error)
        {
            _viewModel?.Report(error);
        }
        finally
        {
            _source?.RemoveHook(HandleMessage);
            _readyToClose = true;
            Close();
        }
    }
}
