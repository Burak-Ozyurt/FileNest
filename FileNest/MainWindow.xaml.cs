using System.Windows;
using FileNest.ViewModels;
using Microsoft.Win32;

namespace FileNest;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel = new();

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _viewModel;
    }

    private void SelectFolder_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Düzenlemek istediğin klasörü seç"
        };

        if (dialog.ShowDialog(this) == true)
        {
            _viewModel.SelectedFolderPath = dialog.FolderName;
        }
    }

    private async void Scan_Click(object sender, RoutedEventArgs e)
    {
        await _viewModel.ScanAsync();
    }

    private async void Organize_Click(object sender, RoutedEventArgs e)
    {
        await _viewModel.OrganizeAsync();
    }
}