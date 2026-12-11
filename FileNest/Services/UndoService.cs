using System;
using System.IO;
using FileNest.Models;

namespace FileNest.Services;

public class UndoService
{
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

        string currentPath = record.NewPath;
        string originalPath = record.OriginalPath;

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

        // Eski konumdaki dosya veya klasörleri koru.
        if (File.Exists(originalPath) ||
            Directory.Exists(originalPath))
        {
            throw new IOException(
                "Eski konumda aynı isimli bir dosya veya klasör var.");
        }

        // Kontrolden sonra başka bir dosya oluşsa bile üzerine yazma.
        File.Move(currentPath, originalPath, overwrite: false);

        // Başarılı taşımanın ardından kayıt durumunu güncelle.
        record.Status = FileOperationStatus.Undone;
        record.UndoTime = DateTimeOffset.Now;
    }

    private static void ValidatePaths(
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

        string rootFolder = Path.TrimEndingDirectorySeparator(
            Path.GetFullPath(confirmedFolder));

        string originalPath = Path.GetFullPath(record.OriginalPath);
        string currentPath = Path.GetFullPath(record.NewPath);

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

        string originalName = Path.GetFileName(originalPath);

        var (_, targetFolder) =
            FileCategoryService.Classify(originalName);

        string expectedFolder = Path.GetFullPath(
            Path.Combine(rootFolder, targetFolder));

        string? currentFolder =
            Path.GetDirectoryName(currentPath);

        // Kayıttaki hedef klasör dosyanın kategorisiyle eşleşmeli.
        if (!string.Equals(
                currentFolder,
                expectedFolder,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException(
                "Dosyanın mevcut konumu beklenen klasörle eşleşmiyor.");
        }

        string currentName = Path.GetFileName(currentPath);

        if (!IsValidFileName(originalName, currentName))
        {
            throw new InvalidDataException(
                "İşlem kaydındaki dosya isimleri eşleşmiyor.");
        }

        // Bağlantı üzerinden başka klasörlere yönlendirmeyi engelle.
        DirectoryInfo? directory = new DirectoryInfo(expectedFolder);

        while (directory is not null)
        {
            if ((File.GetAttributes(directory.FullName)
                & FileAttributes.ReparsePoint) != 0)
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

        string extension = Path.GetExtension(originalName);

        string nameWithoutExtension =
            Path.GetFileNameWithoutExtension(originalName);

        string prefix = $"{nameWithoutExtension} (";
        string suffix = $"){extension}";

        if (!currentName.StartsWith(
                prefix, StringComparison.OrdinalIgnoreCase) ||
            !currentName.EndsWith(
                suffix, StringComparison.OrdinalIgnoreCase))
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
            prefix.Length, numberLength);

        return int.TryParse(number, out int counter)
            && counter > 0
            && number == counter.ToString();
    }
}