using System;
using System.IO;
using System.Runtime.InteropServices;
using FileNest.Models;

namespace FileNest.Services;

public class DestinationService
{
    // Windows'un İndirilenler klasörüne ait sabit kimlik.
    private static readonly Guid DownloadsFolderId =
        new("374DE290-123F-4565-9164-39C4925E467B");

    public string GetDestinationFolder(
        string sourceFolder,
        string fileName,
        OrganizationMode mode)
    {
        var (category, targetFolder) =
            FileCategoryService.Classify(fileName);

        return mode switch
        {
            OrganizationMode.SelectedFolder =>
                Path.Combine(sourceFolder, targetFolder),

            OrganizationMode.WindowsFolders =>
                GetWindowsFolder(category, targetFolder),

            _ => throw new ArgumentOutOfRangeException(
                nameof(mode), "Geçersiz düzenleme modu.")
        };
    }

    private static string GetWindowsFolder(
        string category,
        string targetFolder)
    {
        return category switch
        {
            "Belgeler" => Path.Combine(
                GetSpecialFolder(Environment.SpecialFolder.MyDocuments),
                Path.GetRelativePath("Belgeler", targetFolder)),

            "Görseller" => GetSpecialFolder(
                Environment.SpecialFolder.MyPictures),

            "Videolar" => GetSpecialFolder(
                Environment.SpecialFolder.MyVideos),

            "Sesler" => GetSpecialFolder(
                Environment.SpecialFolder.MyMusic),

            "Arşivler" => Path.Combine(
                GetDownloadsFolder(), "Arşivler"),

            "Kurulum Dosyaları" => Path.Combine(
                GetDownloadsFolder(), "Kurulum Dosyaları"),

            "Diğer" => Path.Combine(
                GetDownloadsFolder(), "Diğer"),

            _ => throw new InvalidOperationException(
                "Bilinmeyen dosya kategorisi.")
        };
    }

    private static string GetSpecialFolder(
        Environment.SpecialFolder folder)
    {
        string path = Environment.GetFolderPath(folder);

        if (string.IsNullOrWhiteSpace(path))
        {
            throw new IOException(
                $"Windows klasörü bulunamadı: {folder}");
        }

        return path;
    }

    private static string GetDownloadsFolder()
    {
        IntPtr pathPointer = IntPtr.Zero;

        try
        {
            Guid folderId = DownloadsFolderId;

            int result = SHGetKnownFolderPath(
                ref folderId,
                0,
                IntPtr.Zero,
                out pathPointer);

            if (result != 0)
            {
                throw new IOException(
                    "İndirilenler klasörü bulunamadı.");
            }

            string? path = Marshal.PtrToStringUni(pathPointer);

            if (string.IsNullOrWhiteSpace(path))
            {
                throw new IOException(
                    "İndirilenler klasör yolu alınamadı.");
            }

            return path;
        }
        finally
        {
            // Windows tarafından ayrılan belleği serbest bırak.
            Marshal.FreeCoTaskMem(pathPointer);
        }
    }

    // Windows Known Folders API'sine erişim sağlar.
    [DllImport("shell32.dll", ExactSpelling = true)]
    private static extern int SHGetKnownFolderPath(
        ref Guid rfid,
        uint dwFlags,
        IntPtr hToken,
        out IntPtr ppszPath);
}