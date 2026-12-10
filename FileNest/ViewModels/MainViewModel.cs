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
    private readonly FileMoveService _moveService = new();

    private string? _selectedFolderPath;
    private bool _isBusy;
    private int _progressValue;

    public string? SelectedFolderPath
    {
        get => _selectedFolderPath;
        set
        {
            if (_selectedFolderPath == value || IsBusy) return;

            _selectedFolderPath = value;

            // Yeni klasör seçildiğinde eski tarama sonuçlarını temizle.
            SetFiles(Array.Empty<FilePreviewItem>());
            Status = "";
            ProgressValue = 0;

            Notify();
            Notify(nameof(Status));
            Notify(nameof(CanScan));
        }
    }

    public IReadOnlyList<FilePreviewItem> Files { get; private set; }
        = Array.Empty<FilePreviewItem>();

    public string Status { get; private set; } = "";

    // Tarama ve taşıma işlemlerinin aynı anda başlamasını engeller.
    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (_isBusy == value) return;

            _isBusy = value;

            Notify();
            Notify(nameof(CanSelectFolder));
            Notify(nameof(CanScan));
            Notify(nameof(CanOrganize));
            Notify(nameof(CanEditSelection));
        }
    }

    public bool CanSelectFolder => !IsBusy;

    public bool CanScan =>
        !IsBusy && SelectedFolderPath is not null;

    public bool CanEditSelection => !IsBusy;

    // En az bir seçili ve henüz taşınmamış dosya olmalı.
    public bool CanOrganize =>
        !IsBusy && Files.Any(file => file.IsSelected && !file.IsMoved);

    public int ProgressValue
    {
        get => _progressValue;
        private set
        {
            if (_progressValue == value) return;

            _progressValue = value;
            Notify();
        }
    }

    public string SelectionSummary
    {
        get
        {
            int count = 0;
            long totalBytes = 0;

            foreach (var file in Files)
            {
                if (file.IsSelected && !file.IsMoved)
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

        if (IsBusy || folderPath is null) return;

        IsBusy = true;
        ProgressValue = 0;

        SetFiles(Array.Empty<FilePreviewItem>());

        Status = "Dosyalar taranıyor...";
        Notify(nameof(Status));

        try
        {
            var scannedFiles = await _scanner.ScanAsync(folderPath);

            var previewItems = scannedFiles.Select(file =>
            {
                var (category, targetFolder) =
                    FileCategoryService.Classify(file.Name);

                return new FilePreviewItem(
                    file, category, targetFolder);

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
            Status = "Seçilen klasör bulunamadı.";
        }
        catch (IOException ex)
        {
            Status = $"Klasör okunamadı. {ex.Message}";
        }
        finally
        {
            IsBusy = false;
            Notify(nameof(Status));
        }
    }

    public async Task OrganizeAsync()
    {
        if (!CanOrganize) return;

        // İşlem boyunca aynı dosya listesini kullan.
        var selectedFiles = Files
            .Where(file => file.IsSelected && !file.IsMoved)
            .ToList();

        IsBusy = true;
        ProgressValue = 0;

        int movedCount = 0;
        int skippedCount = 0;
        int failedCount = 0;

        try
        {
            for (int i = 0; i < selectedFiles.Count; i++)
            {
                var file = selectedFiles[i];

                file.MarkAsMoving();

                Status = $"İşleniyor: {i + 1}/{selectedFiles.Count}";

                Notify(nameof(Status));

                try
                {
                    // Dosya işlemini arka planda çalıştır.
                    string actualTargetPath = await Task.Run(
                        () => _moveService.MoveFile(file));

                    // Çakışma varsa kullanılan gerçek dosya adını göster.
                    file.MarkAsMoved(actualTargetPath);

                    movedCount++;
                }
                catch (FileNotFoundException)
                {
                    file.MarkAsSkipped("Dosya bulunamadı.");
                    skippedCount++;
                }
                catch (DirectoryNotFoundException)
                {
                    file.MarkAsSkipped("Klasör bulunamadı.");
                    skippedCount++;
                }
                catch (UnauthorizedAccessException)
                {
                    file.MarkAsFailed("Erişim izni yok.");
                    failedCount++;
                }
                // Windows'ta paylaşım ve dosya kilidi hatalarını yönet.
                catch (IOException ex) when (
                    (ex.HResult & 0xFFFF) is 32 or 33)
                {
                    file.MarkAsFailed(
                        "Dosya başka bir uygulama tarafından kullanılıyor.");

                    failedCount++;
                }
                catch (IOException)
                {
                    file.MarkAsFailed(
                        "Dosya taşınırken bir dosya sistemi hatası oluştu.");

                    failedCount++;
                }

                // Başarısız ve atlanan dosyalar da işlenmiş sayılır.
                ProgressValue = (int)(
                    (i + 1) * 100.0 / selectedFiles.Count);
            }

            Status = $"{movedCount} dosya taşındı, " +
                     $"{skippedCount} dosya atlandı, " +
                     $"{failedCount} dosya taşınamadı.";
        }
        finally
        {
            // Hata durumunda da arayüzü tekrar kullanılabilir yap.
            IsBusy = false;

            Notify(nameof(Status));
            Notify(nameof(SelectionSummary));
        }
    }

    private void SetFiles(IReadOnlyList<FilePreviewItem> newFiles)
    {
        // Eski dosyaların seçim değişikliklerini dinlemeyi bırak.
        foreach (var file in Files)
            file.PropertyChanged -= OnFilePropertyChanged;

        Files = newFiles;

        foreach (var file in Files)
            file.PropertyChanged += OnFilePropertyChanged;

        Notify(nameof(Files));
        Notify(nameof(SelectionSummary));
        Notify(nameof(CanOrganize));
    }

    private void OnFilePropertyChanged(
        object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(FilePreviewItem.IsSelected) ||
            e.PropertyName == nameof(FilePreviewItem.IsMoved))
        {
            Notify(nameof(SelectionSummary));
            Notify(nameof(CanOrganize));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void Notify([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(
            this,
            new PropertyChangedEventArgs(propertyName)
        );
    }
}