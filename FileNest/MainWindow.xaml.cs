using System.Windows;
using FileNest.Models;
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

    // Kullanıcının düzenlemek istediği klasörü seçmesini sağlar.
    private void SelectFolder_Click(
        object sender,
        RoutedEventArgs e)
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

    // Seçilen klasördeki dosyaları tarar.
    private async void Scan_Click(
        object sender,
        RoutedEventArgs e)
    {
        await _viewModel.ScanAsync();
    }

    // Seçilen klasör içerisinde düzenleme moduna geçer.
    private async void SelectedFolderMode_Click(
        object sender,
        RoutedEventArgs e)
    {
        await _viewModel.ChangeModeAsync(
            OrganizationMode.SelectedFolder);
    }

    // Windows'un kişisel klasörlerine düzenleme moduna geçer.
    private async void WindowsFoldersMode_Click(
        object sender,
        RoutedEventArgs e)
    {
        await _viewModel.ChangeModeAsync(
            OrganizationMode.WindowsFolders);
    }

    // Tüm uygun dosyaları seçer.
    private void SelectAll_Click(
        object sender,
        RoutedEventArgs e)
    {
        _viewModel.SelectAll();
    }

    // Mevcut dosya seçimlerini temizler.
    private void ClearSelection_Click(
        object sender,
        RoutedEventArgs e)
    {
        _viewModel.ClearSelection();
    }

    // Seçilen dosyaların düzenlenmesini başlatır.
    private async void Organize_Click(
        object sender,
        RoutedEventArgs e)
    {
        await _viewModel.OrganizeAsync();
    }

    // Son düzenleme oturumunu kullanıcı onayıyla geri alır.
    private async void Undo_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (!_viewModel.CanUndo) return;

        string? folderPath = _viewModel.SelectedFolderPath;

        if (folderPath is null) return;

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