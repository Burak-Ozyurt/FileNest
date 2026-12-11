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

    private async void Undo_Click(
    object sender,
    RoutedEventArgs e)
    {
        if (!_viewModel.CanUndo) return;

        string? folderPath = _viewModel.SelectedFolderPath;

        if (folderPath is null) return;

        // Kullanıcıdan geri alma işlemi için onay al.
        var result = MessageBox.Show(
            this,
            $"Seçilen klasör:\n{folderPath}\n\n" +
            "Son düzenleme işlemindeki dosyalar eski " +
            "konumlarına taşınacaktır.\n\n" +
            "Mevcut dosyaların üzerine yazılmayacaktır.\n\n" +
            "Geri alma bir yedekleme sistemi değildir. " +
            "Silinen dosyalar kurtarılamaz.\n\n" +
            "Devam etmek istiyor musunuz?",
            "Son İşlemi Geri Al",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning,
            MessageBoxResult.No);

        if (result != MessageBoxResult.Yes)
            return;

        await _viewModel.UndoAsync();
    }
}