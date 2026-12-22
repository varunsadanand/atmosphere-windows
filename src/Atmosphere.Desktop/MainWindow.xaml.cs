using System.Windows;
using Atmosphere.Desktop.ViewModels;

namespace Atmosphere.Desktop;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
