using System.Windows;
using System.Windows.Threading;

namespace Trainer.TestTarget;

public partial class MainWindow : Window
{
    private readonly FixtureMemory _fixture;
    private readonly DispatcherTimer _clock;
    private DateTime _nextStep = DateTime.UtcNow.AddSeconds(2);

    internal MainWindow(FixtureMemory fixture)
    {
        _fixture = fixture;
        InitializeComponent();
        ProcessLabel.Text = $"Process {Environment.ProcessId}";
        RefreshValues();

        _clock = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        _clock.Tick += OnTick;
        _clock.Start();
    }

    protected override void OnClosed(EventArgs e)
    {
        _clock.Stop();
        _clock.Tick -= OnTick;
        base.OnClosed(e);
    }

    private void OnTick(object? sender, EventArgs e)
    {
        var now = DateTime.UtcNow;
        if (now >= _nextStep)
        {
            if (AutoStep.IsChecked == true)
                _fixture.Step();

            _nextStep = now.AddSeconds(2);
        }

        RefreshValues();
    }

    private void OnStep(object sender, RoutedEventArgs e)
    {
        _fixture.Step();
        RefreshValues();
    }

    private void OnRaiseMaximumHealth(object sender, RoutedEventArgs e)
    {
        _fixture.RaiseMaximumHealth();
        RefreshValues();
    }

    private void OnReset(object sender, RoutedEventArgs e)
    {
        _fixture.Reset();
        RefreshValues();
    }

    private void RefreshValues() => Values.DataContext = _fixture.Read();
}
