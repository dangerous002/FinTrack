using System.Windows;
using FinTrack.Wpf.ViewModels;

namespace FinTrack.Wpf;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}