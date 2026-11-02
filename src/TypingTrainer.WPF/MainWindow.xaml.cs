using System.Windows;
using TypingTrainer.WPF.ViewModels;

namespace TypingTrainer.WPF;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
