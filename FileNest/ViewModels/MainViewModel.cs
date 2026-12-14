using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using FileNest.Converters;
using FileNest.Models;
using FileNest.Services;

namespace FileNest.ViewModels;

public class MainViewModel : INotifyPropertyChanged
{
    private readonly FileScannerService _scanner = new();
    private readonly FileMoveService _moveService = new();
    private readonly OperationLogService _logService;
    private readonly UndoService _undoService = new();
    private readonly DestinationService _destinationService = new();

    private string? _selectedFolderPath;
    private bool _isBusy;
    private int _progressValue;
    private bool _isUpdatingSelection;

    // Uygulama çalışırken varsayılan işlem kayıt servisini kullanır.
    public MainViewModel()
        : this(new OperationLogService())
    {
    }

    // Testlerde bağımsız bir kayıt klasörü kullanılmasını sağlar.
    public MainViewModel(OperationLogService logService)
    {
        _logService = logService
            ?? throw new ArgumentNullException(nameof(logService));
    }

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
            Notify(nameof(CanUndo));
        }
    }

    public IReadOnlyList<FilePreviewItem> Files { get; private set; }
        = Array.Empty<FilePreviewItem>();

    public string Status { get; private set; } = "";

    // Aynı anda birden fazla işlem başlatılmasını engeller.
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
            Notify(nameof(CanEditSelection));
            Notify(nameof(CanChangeMode));
            Notify(nameof(CanUndo));

            NotifySelectionState();
        }
    }

    public bool CanSelectFolder => !IsBusy;

    public bool CanScan =>
        !IsBusy && SelectedFolderPath is not null;

    public bool CanEditSelection => !IsBusy;

    public bool CanChangeMode => !IsBusy;

    public bool CanUndo =>
        !IsBusy && SelectedFolderPath is not null;

    // Seçilebilen ancak henüz seçilmemiş dosya varsa aktif olur.
    public bool CanSelectAll =>
        !IsBusy &&
        Files.Any(file => file.CanSelect && !file.IsSelected);

    // En az bir seçilebilir dosya işaretliyse aktif olur.
    public bool CanClearSelection =>
        !IsBusy &&
        Files.Any(file => file.CanSelect && file.IsSelected);

    // Varsayılan düzenleme modu.
    public OrganizationMode SelectedMode { get; private set; }
        = OrganizationMode.SelectedFolder;

    public bool IsSelectedFolderMode =>
        SelectedMode == OrganizationMode.SelectedFolder;

    public bool IsWindowsFoldersMode =>
        SelectedMode == OrganizationMode.WindowsFolders;

    // Her iki düzenleme modunda da uygun dosyalar taşınabilir.
    public bool CanOrganize =>
        !IsBusy &&
        Files.Any(file => file.IsSelected && file.CanSelect);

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

    // Seçilen dosyaların sayısını ve toplam boyutunu hesaplar.
    public string SelectionSummary
    {
        get
        {
            int count = 0;
            long totalBytes = 0;

            foreach (var file in Files)
            {
                if (file.IsSelected && file.CanSelect)
                {
                    count++;
                    totalBytes += file.Length;
                }
            }

            string formattedSize =
                FileSizeConverter.FormatSize(totalBytes);

            return $"{count} dosya seçili, toplam {formattedSize}";
        }
    }

    // Seçim değiştiğinde ilgili arayüz bileşenlerini günceller.
    private void NotifySelectionState()
    {
        Notify(nameof(SelectionSummary));
        Notify(nameof(CanOrganize));
        Notify(nameof(CanSelectAll));
        Notify(nameof(CanClearSelection));
    }

    // Aynı hedef klasörün tekrar tekrar hesaplanmasını engeller.
    private string[] ResolveFolders(
        string sourceFolder,
        string[] names,
        OrganizationMode mode)
    {
        var cache = new Dictionary<string, string>(
            StringComparer.OrdinalIgnoreCase);

        var folders = new string[names.Length];

        for (int i = 0; i < names.Length; i++)
        {
            var (_, relativeFolder) =
                FileCategoryService.Classify(names[i]);

            if (!cache.TryGetValue(relativeFolder, out var destination))
            {
                destination = _destinationService.GetDestinationFolder(
                    sourceFolder,
                    names[i],
                    mode);

                cache.Add(relativeFolder, destination);
            }

            folders[i] = destination;
        }

        return folders;
    }

    private string PreviewSummary()
    {
        int alreadyAtDestination = Files.Count(
            file => file.IsAlreadyAtDestination);

        string summary = $"{Files.Count} dosya bulundu.";

        if (alreadyAtDestination > 0)
        {
            summary +=
                $" {alreadyAtDestination} dosya zaten hedef konumda.";
        }

        return summary;
    }

    // Düzenleme modu değiştiğinde hedef konumları günceller.
    public async Task ChangeModeAsync(OrganizationMode mode)
    {
        if (IsBusy || mode == SelectedMode) return;

        string? folder = SelectedFolderPath;

        IsBusy = true;

        try
        {
            if (folder is not null && Files.Count > 0)
            {
                // Başarıyla taşınmış dosyaların bilgilerini koru.
                var items = Files
                    .Where(file => !file.IsMoved)
                    .ToArray();

                var names = items
                    .Select(file => file.Name)
                    .ToArray();

                // Bütün hedefler hesaplanmadan önizlemeyi değiştirme.
                var folders = await Task.Run(
                    () => ResolveFolders(folder, names, mode));

                for (int i = 0; i < items.Length; i++)
                {
                    items[i].UpdateDestination(folders[i]);
                }
            }

            SelectedMode = mode;

            if (Files.Count > 0)
            {
                ProgressValue = 0;
                Status = PreviewSummary();
            }
            else
            {
                Status = "";
            }
        }
        catch (Exception ex) when (
            ex is IOException or
                UnauthorizedAccessException or
                InvalidOperationException or
                ArgumentException or
                NotSupportedException)
        {
            Status = $"Hedef klasör belirlenemedi. {ex.Message}";
        }
        finally
        {
            Notify(nameof(SelectedMode));
            Notify(nameof(IsSelectedFolderMode));
            Notify(nameof(IsWindowsFoldersMode));
            Notify(nameof(Status));

            IsBusy = false;
        }
    }

    // Seçilebilen tüm dosyaları işaretler.
    public void SelectAll()
    {
        if (!CanSelectAll) return;

        UpdateSelection(true);
    }

    // Seçilebilen tüm dosyaların işaretini kaldırır.
    public void ClearSelection()
    {
        if (!CanClearSelection) return;

        UpdateSelection(false);
    }

    // Toplu seçim işlemlerini tek noktadan yönetir.
    private void UpdateSelection(bool isSelected)
    {
        if (IsBusy || Files.Count == 0) return;

        _isUpdatingSelection = true;

        try
        {
            foreach (var file in Files)
            {
                if (file.CanSelect)
                {
                    file.IsSelected = isSelected;
                }
            }
        }
        finally
        {
            _isUpdatingSelection = false;

            NotifySelectionState();
        }
    }

    // Manuel tarama ve geri alma sonrası otomatik tarama
    // aynı önizleme oluşturma metodunu kullanır.
    private async Task<IReadOnlyList<FilePreviewItem>>
        CreatePreviewAsync(
            string folderPath,
            OrganizationMode mode)
    {
        var scannedFiles = await _scanner.ScanAsync(folderPath);

        return await Task.Run(() =>
        {
            var files = scannedFiles.ToArray();

            var names = files
                .Select(file => file.Name)
                .ToArray();

            var folders = ResolveFolders(
                folderPath,
                names,
                mode);

            return files.Select((file, index) =>
            {
                var (category, _) =
                    FileCategoryService.Classify(file.Name);

                return new FilePreviewItem(
                    file,
                    category,
                    folders[index]);

            }).ToList();
        });
    }

    // Kullanıcının Tara butonuyla başlattığı işlem.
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
            var previewItems = await CreatePreviewAsync(
                folderPath,
                SelectedMode);

            SetFiles(previewItems);

            Status = PreviewSummary();
        }
        catch (UnauthorizedAccessException)
        {
            Status = "Kaynak veya hedef klasöre erişim iznin yok.";
        }
        catch (DirectoryNotFoundException)
        {
            Status = "Kaynak veya hedef klasör bulunamadı.";
        }
        catch (Exception ex) when (
            ex is IOException or
                InvalidOperationException or
                ArgumentException or
                NotSupportedException)
        {
            Status = $"Önizleme hazırlanamadı. {ex.Message}";
        }
        finally
        {
            IsBusy = false;

            Notify(nameof(Status));
        }
    }

    // Seçili dosyaları belirlenen hedef klasörlere taşır.
    // Seçili dosyaları belirlenen hedef klasörlere taşır.
    public async Task OrganizeAsync()
    {
        if (!CanOrganize) return;

        var selectedFiles = Files
            .Where(file => file.IsSelected && file.CanSelect)
            .ToList();

        if (selectedFiles.Count == 0) return;

        IsBusy = true;
        ProgressValue = 0;

        int movedCount = 0;
        int skippedCount = 0;
        int failedCount = 0;

        // Her düzenleme işlemi için benzersiz bir oturum oluştur.
        Guid sessionId = Guid.NewGuid();

        var records = new List<FileOperationRecord>();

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
                    // Taşıma sonucunu ve oluşturulan klasörleri al.
                    var moveResult = await Task.Run(
                        () => _moveService.MoveFileWithDetails(
                            file,
                            SelectedMode));

                    movedCount++;

                    file.MarkAsMoved(moveResult.DestinationPath);

                    // Gerçek hedef yolunu ve oluşturulan klasörleri
                    // geri alma işleminde kullanılmak üzere kaydet.
                    var record = new FileOperationRecord
                    {
                        SessionId = sessionId,
                        OrganizationMode = SelectedMode,
                        OriginalPath = file.SourcePath,
                        NewPath = moveResult.DestinationPath,
                        CreatedDirectories = moveResult.CreatedDirectories,
                        OperationTime = DateTimeOffset.Now,
                        Status = FileOperationStatus.Moved,
                        UndoTime = null
                    };

                    // Her başarılı taşıma için yalnızca bir kayıt oluştur.
                    records.Add(record);

                    // Her başarılı taşımadan sonra JSON kaydını güncelle.
                    try
                    {
                        await _logService.SaveAsync(records);
                    }
                    catch (Exception ex) when (
                        ex is IOException or UnauthorizedAccessException)
                    {
                        Status =
                            $"{movedCount} dosya taşındı. " +
                            "Son taşımanın işlem kaydı kaydedilemedi. " +
                            "Geri alma eksik kalabilir. " +
                            "Düzenleme durduruldu.";

                        Notify(nameof(Status));

                        ProgressValue =
                            (i + 1) * 100 / selectedFiles.Count;

                        return;
                    }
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
                catch (IOException ex)
                    when ((ex.HResult & 0xFFFF) is 32 or 33)
                {
                    file.MarkAsFailed(
                        "Dosya başka bir uygulama tarafından kullanılıyor.");

                    failedCount++;
                }
                catch (IOException ex)
                {
                    file.MarkAsFailed(ex.Message);

                    failedCount++;
                }

                ProgressValue =
                    (i + 1) * 100 / selectedFiles.Count;
            }

            Status =
                $"{movedCount} dosya taşındı, " +
                $"{skippedCount} dosya atlandı, " +
                $"{failedCount} dosya taşınamadı.";

            Notify(nameof(Status));
        }
        finally
        {
            IsBusy = false;
        }
    }

    // Son düzenleme oturumundaki dosyaları eski konumlarına taşır.
    public async Task UndoAsync()
    {
        string? folderPath = SelectedFolderPath;

        if (IsBusy || folderPath is null) return;

        IsBusy = true;
        ProgressValue = 0;

        int undoneCount = 0;
        int skippedCount = 0;
        int failedCount = 0;

        var errors = new List<string>();

        try
        {
            Status = "İşlem kayıtları okunuyor...";

            Notify(nameof(Status));

            var records = await _logService.LoadAsync();

            if (records.Count == 0)
            {
                Status = "Geri alınabilecek bir işlem kaydı bulunamadı.";

                return;
            }

            // Bozuk veya eksik kayıtlarla işlem yapma.
            if (records.Any(record =>
                record is null ||
                record.SessionId == Guid.Empty ||
                string.IsNullOrWhiteSpace(record.OriginalPath) ||
                string.IsNullOrWhiteSpace(record.NewPath)))
            {
                Status = "İşlem kayıtları eksik veya geçersiz.";

                return;
            }

            Guid lastSessionId = records[^1].SessionId;

            // Yalnızca son oturumdaki geri alınmamış kayıtları seç.
            var recordsToUndo = records
                .Where(record =>
                    record.SessionId == lastSessionId &&
                    record.Status == FileOperationStatus.Moved)
                .Reverse()
                .ToList();

            if (recordsToUndo.Count == 0)
            {
                Status = "Son düzenleme işlemi zaten geri alınmış.";

                return;
            }

            string selectedFolder = Path.TrimEndingDirectorySeparator(
                Path.GetFullPath(folderPath));

            // Başka klasöre ait oturumun geri alınmasını engelle.
            if (recordsToUndo.Any(record =>
                !string.Equals(
                    Path.GetDirectoryName(record.OriginalPath),
                    selectedFolder,
                    StringComparison.OrdinalIgnoreCase)))
            {
                Status =
                    "Son düzenleme işlemi farklı bir klasöre ait. " +
                    "Lütfen ilgili klasörü seçin.";

                return;
            }

            for (int i = 0; i < recordsToUndo.Count; i++)
            {
                var record = recordsToUndo[i];

                string fileName = Path.GetFileName(
                    record.OriginalPath);

                Status =
                    $"Geri alınıyor: {i + 1}/{recordsToUndo.Count}";

                Notify(nameof(Status));

                try
                {
                    await Task.Run(() =>
                        _undoService.UndoFile(record, selectedFolder));

                    undoneCount++;

                    // Her başarılı geri almadan sonra JSON'u güncelle.
                    try
                    {
                        await _logService.SaveAsync(records);
                    }
                    catch (Exception ex) when (
                        ex is IOException or UnauthorizedAccessException)
                    {
                        Status =
                            $"{undoneCount} dosya geri alındı. " +
                            "İşlem kaydı güncellenemedi. " +
                            "Geri alma durduruldu.";

                        ProgressValue =
                            (i + 1) * 100 / recordsToUndo.Count;

                        return;
                    }
                }
                catch (FileNotFoundException)
                {
                    skippedCount++;

                    errors.Add(
                        $"{fileName}: Dosya bulunamadı.");
                }
                catch (DirectoryNotFoundException)
                {
                    skippedCount++;

                    errors.Add(
                        $"{fileName}: Klasör bulunamadı.");
                }
                catch (UnauthorizedAccessException)
                {
                    failedCount++;

                    errors.Add(
                        $"{fileName}: Erişim izni yok.");
                }
                catch (IOException ex)
                    when ((ex.HResult & 0xFFFF) is 32 or 33)
                {
                    failedCount++;

                    errors.Add(
                        $"{fileName}: Dosya başka bir uygulama " +
                        "tarafından kullanılıyor.");
                }
                catch (IOException ex)
                {
                    failedCount++;

                    errors.Add($"{fileName}: {ex.Message}");
                }
                catch (Exception ex) when (
                    ex is InvalidDataException or
                        InvalidOperationException or
                        ArgumentException or
                        NotSupportedException)
                {
                    failedCount++;

                    errors.Add(
                        $"{fileName}: Geçersiz işlem kaydı.");
                }

                ProgressValue =
                    (i + 1) * 100 / recordsToUndo.Count;
            }

            int deletedDirectoryCount = 0;

            // Bütün dosyalar başarıyla geri alındıysa
            // bu oturumun oluşturduğu boş klasörleri temizle.
            if (undoneCount > 0 &&
                skippedCount == 0 &&
                failedCount == 0)
            {
                var sessionRecords = records
                    .Where(record =>
                        record.SessionId == lastSessionId)
                    .ToList();

                deletedDirectoryCount = await Task.Run(() =>
                    _undoService.CleanupCreatedDirectories(
                        sessionRecords,
                        selectedFolder));
            }

            Status =
                $"{undoneCount} dosya geri alındı, " +
                $"{skippedCount} dosya atlandı, " +
                $"{failedCount} dosya geri alınamadı.";

            if (deletedDirectoryCount > 0)
            {
                Status +=
                    $" {deletedDirectoryCount} boş klasör temizlendi.";
            }

            if (errors.Count > 0)
            {
                Status += Environment.NewLine +
                    string.Join(Environment.NewLine, errors);
            }
        }
        catch (InvalidDataException ex)
        {
            Status = ex.Message;
        }
        catch (UnauthorizedAccessException)
        {
            Status = "İşlem kayıtlarına erişim izni yok.";
        }
        catch (IOException ex)
        {
            Status = $"İşlem kayıtları okunamadı. {ex.Message}";
        }
        catch (Exception ex) when (
            ex is ArgumentException or NotSupportedException)
        {
            Status = "İşlem kayıtlarındaki klasör yolu geçersiz.";
        }
        finally
        {
            try
            {
                // Başarılı geri alma sonrasında önizlemeyi yenile.
                if (undoneCount > 0)
                {
                    await RefreshAfterUndoAsync(folderPath);
                }
            }
            finally
            {
                IsBusy = false;

                Notify(nameof(Status));
            }
        }
    }

    // Geri alma sonucunu koruyarak klasörü otomatik tarar.
    private async Task RefreshAfterUndoAsync(string folderPath)
    {
        string undoResult = Status;

        Status = "Dosya önizlemesi güncelleniyor...";

        Notify(nameof(Status));

        try
        {
            var previewItems = await CreatePreviewAsync(
                folderPath,
                SelectedMode);

            SetFiles(previewItems);

            // Tarama mesajının geri alma sonucunu ezmesini engelle.
            Status = undoResult;
        }
        catch (Exception ex) when (
            ex is IOException or
                UnauthorizedAccessException or
                InvalidOperationException or
                ArgumentException or
                NotSupportedException)
        {
            // Eski dosya konumlarının gösterilmesini engelle.
            SetFiles(Array.Empty<FilePreviewItem>());

            Status =
                undoResult +
                Environment.NewLine +
                $"Önizleme güncellenemedi. {ex.Message} " +
                "Lütfen tekrar tarayın.";
        }
    }

    private void SetFiles(IReadOnlyList<FilePreviewItem> newFiles)
    {
        // Eski dosyaların değişikliklerini dinlemeyi bırak.
        foreach (var file in Files)
        {
            file.PropertyChanged -= OnFilePropertyChanged;
        }

        Files = newFiles;

        // Yeni dosyaların seçim değişikliklerini dinle.
        foreach (var file in Files)
        {
            file.PropertyChanged += OnFilePropertyChanged;
        }

        Notify(nameof(Files));

        NotifySelectionState();
    }

    private void OnFilePropertyChanged(
        object? sender,
        PropertyChangedEventArgs e)
    {
        // Toplu seçim sırasında gereksiz hesaplamaları engelle.
        if (_isUpdatingSelection) return;

        if (e.PropertyName == nameof(FilePreviewItem.IsSelected) ||
            e.PropertyName == nameof(FilePreviewItem.IsMoved) ||
            e.PropertyName == nameof(FilePreviewItem.CanSelect) ||
            e.PropertyName == nameof(FilePreviewItem.IsAlreadyAtDestination))
        {
            NotifySelectionState();
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void Notify(
        [CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(
            this,
            new PropertyChangedEventArgs(propertyName)
        );
    }
}