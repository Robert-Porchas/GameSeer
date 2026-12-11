using System.ComponentModel;
using System.Windows;
using System.Windows.Threading;
using Trainer.Core.Profiles;
using Trainer.Desktop.ViewModels;

namespace Trainer.Desktop.Views;

public partial class ProfileEditorWindow : Window
{
    private readonly ProfileEditorViewModel _model;
    private bool _closeWhenReady;

    internal ProfileEditorWindow(ProfileEditorViewModel model)
    {
        _model = model;
        InitializeComponent();
        DataContext = model;
        model.Saved += OnSaved;
        model.PropertyChanged += OnEditorChanged;
    }

    internal LoadedProfile? Result { get; private set; }

    internal void RequestClose()
    {
        if (_model.IsBusy)
            _closeWhenReady = true;
        else if (IsVisible)
            Close();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        e.Cancel |= _model.IsBusy;
    }

    protected override void OnClosed(EventArgs e)
    {
        _model.Saved -= OnSaved;
        _model.PropertyChanged -= OnEditorChanged;
        base.OnClosed(e);
    }

    private void OnEditorChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_closeWhenReady && e.PropertyName == nameof(ProfileEditorViewModel.IsBusy) && !_model.IsBusy)
            Dispatcher.BeginInvoke(RequestClose, DispatcherPriority.Normal);
    }

    private void OnSaved(LoadedProfile saved)
    {
        if (IsVisible && !_closeWhenReady)
        {
            Result = saved;
            DialogResult = true;
        }
    }
}
