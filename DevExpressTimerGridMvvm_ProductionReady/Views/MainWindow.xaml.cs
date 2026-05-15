using System.Windows;
using DevExpressTimerGridMvvm.ViewModels;

namespace DevExpressTimerGridMvvm.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainViewModel();
    }
}
