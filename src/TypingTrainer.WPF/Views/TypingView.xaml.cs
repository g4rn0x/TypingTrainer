using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using TypingTrainer.Domain.Models;
using TypingTrainer.WPF.ViewModels;

namespace TypingTrainer.WPF.Views;

public partial class TypingView : UserControl
{
    private TypingViewModel? _vm;

    public TypingView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Unloaded += OnUnloaded;
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (_vm != null)
        {
            _vm.TextUpdated -= RenderTextSegments;
        }
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (_vm != null)
        {
            _vm.TextUpdated -= RenderTextSegments;
        }

        _vm = e.NewValue as TypingViewModel;
        if (_vm != null)
        {
            _vm.TextUpdated += RenderTextSegments;
            RenderTextSegments();
        }
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Focus();
        RenderTextSegments();
    }

    private void RenderTextSegments()
    {
        if (_vm == null || TypingTextBlock == null) return;

        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(RenderTextSegments);
            return;
        }

        var segments = _vm.GetSegments();
        TypingTextBlock.Inlines.Clear();

        var successBrush = (Brush)FindResource("SuccessBrush");
        var errorBrush = (Brush)FindResource("ErrorBrush");
        var accentBrush = (Brush)FindResource("AccentBrush");
        var bgBrush = (Brush)FindResource("BgBrush");
        var mutedBrush = (Brush)FindResource("TextMutedBrush");

        foreach (var seg in segments)
        {
            var run = new Run(seg.Text);

            switch (seg.Type)
            {
                case SegmentType.Correct:
                    run.Foreground = successBrush;
                    run.FontWeight = FontWeights.SemiBold;
                    break;

                case SegmentType.Error:
                    run.Foreground = errorBrush;
                    run.FontWeight = FontWeights.Bold;
                    run.TextDecorations = TextDecorations.Underline;
                    break;

                case SegmentType.Active:
                    run.Foreground = bgBrush;
                    run.Background = accentBrush;
                    run.FontWeight = FontWeights.Bold;
                    break;

                case SegmentType.Remaining:
                default:
                    run.Foreground = mutedBrush;
                    break;
            }

            TypingTextBlock.Inlines.Add(run);
        }
    }

    private void OnPreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        if (_vm != null && !string.IsNullOrEmpty(e.Text))
        {
            char c = e.Text[0];
            _vm.HandleCharacterInput(c, (int)KeyInterop.VirtualKeyFromKey(Key.None));
            e.Handled = true;
        }
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (_vm == null) return;

        if (_vm.IsCompleted)
        {
            if (e.Key == Key.Enter || e.Key == Key.Escape)
            {
                _vm.RestartCommand.Execute(null);
                e.Handled = true;
            }
            return;
        }

        if (e.Key == Key.Back && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
        {
            _vm.HandleCtrlBackspace();
            e.Handled = true;
        }
        else if (e.Key == Key.Back)
        {
            _vm.HandleBackspace();
            e.Handled = true;
        }
        else if (e.Key == Key.Space)
        {
            _vm.HandleCharacterInput(' ', (int)KeyInterop.VirtualKeyFromKey(Key.Space));
            e.Handled = true;
        }
        else if (e.Key == Key.Tab)
        {
            e.Handled = true;
        }
    }
}
