using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using FileNest.Models;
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
            SetFiles(Array.Empty<FilePreviewItem>());
            Status = "";

            Notify();
            Notify(nameof(Status));
            Notify(nameof(CanScan));
        }
    }

    public IReadOnlyList<FilePreviewItem> Files { get; private set; }
        = Array.Empty<FilePreviewItem>();

    public string Status { get; private set; } = "";

    public bool CanSelectFolder => !_isScanning;

    public bool CanScan => !_isScanning && SelectedFolderPath is not null;

    public string SelectionSummary
    {
        get
        {
            int count = 0;
            long totalBytes = 0;

            foreach (var file in Files)
            {
                if (file.IsSelected)
                {
                    count++;
                    totalBytes += file.Length;
                }
            }

            return $"{count} dosya seçili, toplam {totalBytes:N0} bayt";
        }
    }

    public async Task ScanAsync()
    {
        var folderPath = SelectedFolderPath;
        if (_isScanning || folderPath is null) return;

        _isScanning = true;
        SetFiles(Array.Empty<FilePreviewItem>());
        Status = "Dosyalar taranıyor…";

        Notify(nameof(Status));
        Notify(nameof(CanScan));
        Notify(nameof(CanSelectFolder));

        try
        {
            var scannedFiles = await _scanner.ScanAsync(folderPath);

            var previewItems = scannedFiles.Select(file =>
            {
                var (category, targetFolder) = FileCategoryService.Classify(file.Name);
                return new FilePreviewItem(file, category, targetFolder);
            }).ToList();

            SetFiles(previewItems);
            Status = $"{Files.Count} dosya bulundu.";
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

    private void SetFiles(IReadOnlyList<FilePreviewItem> newFiles)
    {
        // Yeni taramaya geçerken eski dosyaların seçim değişikliklerini dinlemeyi bırak.
        foreach (var file in Files)
            file.PropertyChanged -= OnFilePropertyChanged;

        Files = newFiles;

        foreach (var file in Files)
            file.PropertyChanged += OnFilePropertyChanged;

        Notify(nameof(Files));
        Notify(nameof(SelectionSummary));
    }

    private void OnFilePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        // Dosya listede kalır; seçim değişince yalnızca seçili sayı ve boyut özeti güncellenir.
        if (e.PropertyName == nameof(FilePreviewItem.IsSelected))
            Notify(nameof(SelectionSummary));
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void Notify([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}