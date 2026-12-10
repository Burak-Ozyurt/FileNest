using System;
using System.IO;
using FileNest.Models;

namespace FileNest.Services;

public class FileMoveService
{
    public string MoveFile(FilePreviewItem file)
    {
        string sourcePath = file.SourcePath;

        // Tarama sonrasında dosya silinmiş veya taşınmış olabilir.
        var attributes = File.GetAttributes(sourcePath);

        if ((attributes & (FileAttributes.Directory |
                           FileAttributes.Hidden |
                           FileAttributes.System |
                           FileAttributes.ReparsePoint)) != 0)
        {
            throw new IOException("Dosya türü taşıma için uygun değil.");
        }

        string sourceFolder = Path.GetDirectoryName(sourcePath)
            ?? throw new IOException("Kaynak klasör bulunamadı.");

        var (_, targetFolder) = FileCategoryService.Classify(file.Name);

        string destinationFolder = CreateTargetFolder(
            sourceFolder, targetFolder);

        string fileName = Path.GetFileNameWithoutExtension(file.Name);
        string extension = Path.GetExtension(file.Name);

        int counter = 0;

        while (true)
        {
            string newFileName = counter == 0
                ? file.Name
                : $"{fileName} ({counter}){extension}";

            string destinationPath = Path.Combine(
                destinationFolder, newFileName);

            // Aynı isimde bir dosya veya klasör varsa yeni isim dene.
            if (File.Exists(destinationPath) ||
                Directory.Exists(destinationPath))
            {
                counter++;
                continue;
            }

            try
            {
                // Kontrolden sonra başka bir dosya oluşsa bile üzerine yazma.
                File.Move(sourcePath, destinationPath, overwrite: false);

                return Path.GetRelativePath(
                    sourceFolder, destinationPath);
            }
            catch (IOException ex) when (
                (ex.HResult & 0xFFFF) is 80 or 183)
            {
                // Taşıma anında isim çakışması oluştuysa tekrar dene.
                counter++;
            }
        }
    }

    private static string CreateTargetFolder(
        string sourceFolder, string targetFolder)
    {
        string currentFolder = sourceFolder;

        foreach (string folder in targetFolder.Split(
                     Path.DirectorySeparatorChar))
        {
            currentFolder = Path.Combine(currentFolder, folder);

            var directory = Directory.CreateDirectory(currentFolder);

            // Bağlantılı klasörlerin farklı bir konuma yönlendirmesini önle.
            if ((directory.Attributes & FileAttributes.ReparsePoint) != 0)
            {
                throw new IOException(
                    "Hedef klasör bir dosya sistemi bağlantısı.");
            }
        }

        return currentFolder;
    }
}