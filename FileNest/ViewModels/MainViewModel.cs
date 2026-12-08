using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using FileNest.Services;

namespace FileNest.ViewModels;

public class MainViewModel : INotifyPropertyChanged
{
    private readonly FileScannerService _scanner = new();
    private string? _selectedFolderPath;
    private bool _isScanning;

    public string? SelectedFolderPath
    {
        get => _selectedFolderPath;
        set
        {
            if (_selectedFolderPath == value) return;

            _selectedFolderPath = value;
            Files = Array.Empty<FileInfo>();
            Status = "";
            Notify();
            Notify(nameof(Files));
            Notify(nameof(Status));
            Notify(nameof(CanScan));
        }
    }

    public IReadOnlyList<FileInfo> Files { get; private set; } = Array.Empty<FileInfo>();
    public string Status { get; private set; } = "";
    public bool CanSelectFolder => !_isScanning;
    public bool CanScan => !_isScanning && SelectedFolderPath is not null;

    public async Task ScanAsync()
    {
        var folderPath = SelectedFolderPath;
        if (_isScanning || folderPath is null) return;

        _isScanning = true;
        Files = Array.Empty<FileInfo>();
        Status = "Dosyalar taranıyor…";
        Notify(nameof(Files));
        Notify(nameof(Status));
        Notify(nameof(CanScan));
        Notify(nameof(CanSelectFolder));

        try
        {
            Files = await _scanner.ScanAsync(folderPath);
            Status = $"{Files.Count} dosya bulundu.";
            Notify(nameof(Files));
        }
        catch (UnauthorizedAccessException)
        {
            Status = "Bu klasörü okumak için erişim iznin yok.";
        }
        catch (DirectoryNotFoundException)
        {
            Status = "Seçilen klasör bulunamadı. Taşınmış veya silinmiş olabilir.";
        }
        catch (IOException ex)
        {
            Status = $"Klasör okunamadı. {ex.Message}";
        }
        finally
        {
            _isScanning = false;
            Notify(nameof(Status));
            Notify(nameof(CanScan));
            Notify(nameof(CanSelectFolder));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void Notify([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}