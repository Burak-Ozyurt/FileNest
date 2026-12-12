using System;
using System.Collections.Generic;
using System.IO;
using FileNest.Models;

namespace FileNest.Services;

public class FileMoveService
{
    private readonly DestinationService _destinationService = new();

    public string MoveFile(
        FilePreviewItem file,
        OrganizationMode mode)
    {
        string sourcePath = file.SourcePath;

        // Tarama sonrasında dosya silinmiş veya taşınmış olabilir.
        var attributes = File.GetAttributes(sourcePath);

        if ((attributes & (FileAttributes.Directory |
                           FileAttributes.Hidden |
                           FileAttributes.System |
                           FileAttributes.ReparsePoint)) != 0)
        {
            throw new IOException(
                "Dosya türü taşıma için uygun değil.");
        }

        string sourceFolder = Path.GetDirectoryName(sourcePath)
            ?? throw new IOException("Kaynak klasör bulunamadı.");

        // Seçilen düzenleme moduna göre hedef klasörü belirle.
        string destinationFolder =
            _destinationService.GetDestinationFolder(
                sourceFolder,
                file.Name,
                mode);

        destinationFolder = Path.GetFullPath(destinationFolder);

        string plannedPath = Path.Combine(
            destinationFolder,
            file.Name);

        // Önizleme sonrasında hedef değişmişse yanlış konuma taşıma.
        if (!string.Equals(
                plannedPath,
                Path.GetFullPath(file.TargetPath),
                StringComparison.OrdinalIgnoreCase))
        {
            throw new IOException(
                "Hedef konum değişti. Lütfen yeniden tarayın.");
        }

        // Zaten hedefte bulunan dosyayı yeniden taşıma.
        if (string.Equals(
                Path.GetFullPath(sourcePath),
                plannedPath,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new IOException(
                "Dosya zaten hedef konumda.");
        }

        // Hedef klasör yalnızca taşıma sırasında oluşturulur.
        CreateTargetFolder(destinationFolder);

        string fileName =
            Path.GetFileNameWithoutExtension(file.Name);

        string extension =
            Path.GetExtension(file.Name);

        int counter = 0;

        while (true)
        {
            string newFileName = counter == 0
                ? file.Name
                : $"{fileName} ({counter}){extension}";

            string destinationPath = Path.Combine(
                destinationFolder,
                newFileName);

            // Aynı isimde bir dosya veya klasör varsa yeni isim dene.
            if (File.Exists(destinationPath) ||
                Directory.Exists(destinationPath))
            {
                counter++;
                continue;
            }

            try
            {
                // Mevcut dosyaların üzerine yazılmasını engelle.
                File.Move(
                    sourcePath,
                    destinationPath,
                    overwrite: false);

                // Gerçek hedefin tam yolunu döndür.
                return destinationPath;
            }
            catch (IOException ex) when (
                (ex.HResult & 0xFFFF) is 80 or 183)
            {
                // Taşıma anında isim çakışması oluştuysa tekrar dene.
                counter++;
            }
        }
    }

    private static void CreateTargetFolder(
        string destinationFolder)
    {
        var folders = new Stack<DirectoryInfo>();

        DirectoryInfo? currentFolder =
            new DirectoryInfo(destinationFolder);

        // Klasörleri kökten hedefe doğru kontrol etmek için sırala.
        while (currentFolder is not null)
        {
            folders.Push(currentFolder);
            currentFolder = currentFolder.Parent;
        }

        while (folders.Count > 0)
        {
            DirectoryInfo folder = folders.Pop();

            if (!folder.Exists)
            {
                folder.Create();
                folder.Refresh();
            }

            // Bağlantılı klasörlerin farklı konumlara
            // yönlendirmesini engelle.
            if ((folder.Attributes & FileAttributes.ReparsePoint) != 0)
            {
                throw new IOException(
                    "Hedef konum bir dosya sistemi bağlantısı içeriyor.");
            }
        }
    }
}