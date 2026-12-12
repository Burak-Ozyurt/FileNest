using System;
using System.IO;
using FileNest.Models;

namespace FileNest.Services;

public class UndoService
{
    private readonly DestinationService _destinationService = new();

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