using System;
using System.IO;
using FileNest.Models;
using System.Collections.Generic;
using System.Linq;

namespace FileNest.Services;

public class UndoService
{
    private readonly DestinationService _destinationService = new();
    private readonly DirectoryIdentityService _directoryIdentityService = new();

    public void UndoFile(
        FileOperationRecord record,
        string confirmedFolder)
    {
        if (record.Status != FileOperationStatus.Moved)
        {
            throw new InvalidOperationException(
                "Bu dosya zaten geri alınmış.");
        }

        // JSON içerisindeki dosya yollarını doğrula.
        ValidatePaths(record, confirmedFolder);

        string currentPath = Path.GetFullPath(record.NewPath);
        string originalPath = Path.GetFullPath(record.OriginalPath);

        // Dosyanın mevcut durumunu kontrol et.
        FileAttributes attributes = File.GetAttributes(currentPath);

        if ((attributes & FileAttributes.Directory) != 0)
        {
            throw new IOException(
                "Dosya yerine bir klasör bulundu.");
        }

        if ((attributes & FileAttributes.ReparsePoint) != 0)
        {
            throw new IOException(
                "Bağlantı türündeki dosyalar geri alınamaz.");
        }

        if ((attributes & (FileAttributes.Hidden |
                           FileAttributes.System)) != 0)
        {
            throw new IOException(
                "Gizli veya sistem dosyaları geri alınamaz.");
        }

        // Eski konumdaki dosya ve klasörleri koru.
        if (File.Exists(originalPath) ||
            Directory.Exists(originalPath))
        {
            throw new IOException(
                "Eski konumda aynı isimli bir dosya veya klasör var.");
        }

        // Kontrolden sonra yeni bir dosya oluşsa bile üzerine yazma.
        File.Move(currentPath, originalPath, overwrite: false);

        // Başarılı geri alma sonrasında kayıt durumunu güncelle.
        record.Status = FileOperationStatus.Undone;
        record.UndoTime = DateTimeOffset.Now;
    }

    // Geri alma tamamlandıktan sonra yalnızca FileNest tarafından
    // oluşturulmuş ve boş kalmış klasörleri temizler.
    public int CleanupCreatedDirectories(
        IReadOnlyList<FileOperationRecord> records,
        string confirmedFolder)
    {
        if (records.Count == 0 ||
            string.IsNullOrWhiteSpace(confirmedFolder) ||
            !Path.IsPathFullyQualified(confirmedFolder))
        {
            return 0;
        }

        var candidates =
            new Dictionary<string, CreatedDirectoryRecord>(
                StringComparer.OrdinalIgnoreCase);

        string rootFolder = Path.TrimEndingDirectorySeparator(
            Path.GetFullPath(confirmedFolder));

        Guid sessionId = records[0].SessionId;

        // Eksik geri alma veya farklı oturumlarda temizlik yapma.
        if (sessionId == Guid.Empty ||
            records.Any(record =>
                record.SessionId != sessionId ||
                record.Status != FileOperationStatus.Undone ||
                record.UndoTime is null))
        {
            return 0;
        }

        foreach (var record in records)
        {
            try
            {
                // JSON içerisindeki dosya yollarını tekrar doğrula.
                ValidatePaths(record, rootFolder);

                if (record.CreatedDirectories is null)
                {
                    continue;
                }

                string? destinationFolder = Path.GetDirectoryName(
                    Path.GetFullPath(record.NewPath));

                if (destinationFolder is null)
                {
                    continue;
                }

                string originalName = Path.GetFileName(
                    record.OriginalPath);

                var (category, _) =
                    FileCategoryService.Classify(originalName);

                string protectedRoot;

                if (record.OrganizationMode ==
                    OrganizationMode.SelectedFolder)
                {
                    protectedRoot = rootFolder;
                }
                else
                {
                    // Windows kişisel ana klasörlerini koru.
                    if (category is "Görseller" or "Videolar" or "Sesler")
                    {
                        continue;
                    }

                    string? parentFolder =
                        Path.GetDirectoryName(destinationFolder);

                    if (parentFolder is null)
                    {
                        continue;
                    }

                    protectedRoot = parentFolder;
                }

                var allowedFolders = new HashSet<string>(
                    StringComparer.OrdinalIgnoreCase);

                DirectoryInfo? current =
                    new DirectoryInfo(destinationFolder);

                // Yalnızca beklenen kategori klasörlerini kabul et.
                while (current is not null &&
                       !string.Equals(
                           Path.TrimEndingDirectorySeparator(
                               current.FullName),
                           protectedRoot,
                           StringComparison.OrdinalIgnoreCase))
                {
                    allowedFolders.Add(current.FullName);

                    current = current.Parent;
                }

                if (current is null)
                {
                    continue;
                }

                foreach (var directory in record.CreatedDirectories)
                {
                    if (directory is null ||
                        string.IsNullOrWhiteSpace(
                            directory.DirectoryPath) ||
                        !Path.IsPathFullyQualified(
                            directory.DirectoryPath))
                    {
                        continue;
                    }

                    string path = Path.TrimEndingDirectorySeparator(
                        Path.GetFullPath(directory.DirectoryPath));

                    // JSON kaydındaki yol beklenen kategoriye ait olmalı.
                    if (!allowedFolders.Contains(path))
                    {
                        continue;
                    }

                    // Kaynak klasörü her durumda koru.
                    if (string.Equals(
                            path,
                            rootFolder,
                            StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    // Aynı klasörü birden fazla kez işleme.
                    candidates.TryAdd(
                        path,
                        directory with { DirectoryPath = path });
                }
            }
            catch (Exception ex) when (
                ex is IOException or
                    UnauthorizedAccessException or
                    InvalidDataException or
                    InvalidOperationException or
                    ArgumentException or
                    NotSupportedException)
            {
                // Geçersiz kayıtlar varsa temizlikten vazgeç.
                return 0;
            }
        }

        int deletedCount = 0;

        // Önce en içteki klasörleri temizle.
        foreach (var directory in candidates.Values
                     .OrderByDescending(
                         item => item.DirectoryPath.Length))
        {
            try
            {
                // Üst klasörlerde bağlantı bulunmadığını tekrar kontrol et.
                ValidateDirectory(directory.DirectoryPath);

                if (_directoryIdentityService
                    .TryDeleteEmptyDirectory(directory))
                {
                    deletedCount++;
                }
            }
            catch (Exception ex) when (
                ex is IOException or
                    UnauthorizedAccessException or
                    ArgumentException or
                    NotSupportedException)
            {
                // Silinemeyen klasörü koruyarak devam et.
            }
        }

        return deletedCount;
    }

    private void ValidatePaths(
        FileOperationRecord record,
        string confirmedFolder)
    {
        if (string.IsNullOrWhiteSpace(record.OriginalPath) ||
            string.IsNullOrWhiteSpace(record.NewPath) ||
            string.IsNullOrWhiteSpace(confirmedFolder) ||
            !Path.IsPathFullyQualified(record.OriginalPath) ||
            !Path.IsPathFullyQualified(record.NewPath) ||
            !Path.IsPathFullyQualified(confirmedFolder))
        {
            throw new InvalidDataException(
                "İşlem kaydındaki dosya yolları geçersiz.");
        }

        // Geçersiz düzenleme modu içeren kayıtları reddet.
        if (!Enum.IsDefined(record.OrganizationMode))
        {
            throw new InvalidDataException(
                "İşlem kaydındaki düzenleme modu geçersiz.");
        }

        string rootFolder = Path.TrimEndingDirectorySeparator(
            Path.GetFullPath(confirmedFolder));

        string originalPath =
            Path.GetFullPath(record.OriginalPath);

        string currentPath =
            Path.GetFullPath(record.NewPath);

        string? originalFolder =
            Path.GetDirectoryName(originalPath);

        // Dosya yalnızca kullanıcının onayladığı klasöre dönebilir.
        if (!string.Equals(
                originalFolder,
                rootFolder,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException(
                "Dosyanın eski konumu onaylanan klasörle eşleşmiyor.");
        }

        string originalName =
            Path.GetFileName(originalPath);

        string currentName =
            Path.GetFileName(currentPath);

        if (string.IsNullOrWhiteSpace(originalName) ||
            string.IsNullOrWhiteSpace(currentName))
        {
            throw new InvalidDataException(
                "İşlem kaydındaki dosya adı geçersiz.");
        }

        // Taşıma sırasında kullanılan düzenleme moduna göre
        // dosyanın bulunması gereken klasörü yeniden hesapla.
        string expectedFolder = Path.GetFullPath(
            _destinationService.GetDestinationFolder(
                rootFolder,
                originalName,
                record.OrganizationMode));

        string? currentFolder =
            Path.GetDirectoryName(currentPath);

        // JSON kaydındaki hedef beklenen klasörle eşleşmeli.
        if (!string.Equals(
                currentFolder,
                expectedFolder,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException(
                "Dosyanın mevcut konumu beklenen klasörle eşleşmiyor.");
        }

        // Aynı konumlar arasında geri alma yapılmasını engelle.
        if (string.Equals(
                originalPath,
                currentPath,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException(
                "Kaynak ve hedef konumları aynı.");
        }

        // İsim çakışması sonucu oluşturulan adları doğrula.
        if (!IsValidFileName(originalName, currentName))
        {
            throw new InvalidDataException(
                "İşlem kaydındaki dosya isimleri eşleşmiyor.");
        }

        // Hem kaynak hem hedef klasörün güvenliğini kontrol et.
        ValidateDirectory(rootFolder);
        ValidateDirectory(expectedFolder);
    }

    private static void ValidateDirectory(string folderPath)
    {
        DirectoryInfo? directory = new DirectoryInfo(folderPath);

        while (directory is not null)
        {
            FileAttributes attributes =
                File.GetAttributes(directory.FullName);

            if ((attributes & FileAttributes.Directory) == 0)
            {
                throw new IOException(
                    "Geçerli bir klasör bulunamadı.");
            }

            if ((attributes & FileAttributes.ReparsePoint) != 0)
            {
                throw new IOException(
                    "Bağlantı içeren klasörlerde geri alma yapılamaz.");
            }

            directory = directory.Parent;
        }
    }

    private static bool IsValidFileName(
        string originalName,
        string currentName)
    {
        if (string.Equals(
                originalName,
                currentName,
                StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        string extension =
            Path.GetExtension(originalName);

        string nameWithoutExtension =
            Path.GetFileNameWithoutExtension(originalName);

        string prefix = $"{nameWithoutExtension} (";
        string suffix = $"){extension}";

        if (!currentName.StartsWith(
                prefix,
                StringComparison.OrdinalIgnoreCase) ||
            !currentName.EndsWith(
                suffix,
                StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        int numberLength =
            currentName.Length - prefix.Length - suffix.Length;

        if (numberLength <= 0)
        {
            return false;
        }

        string number = currentName.Substring(
            prefix.Length,
            numberLength);

        return int.TryParse(number, out int counter)
            && counter > 0
            && number == counter.ToString();
    }
}