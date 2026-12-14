using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using FileNest.Models;

namespace FileNest.Services;

public class FileMoveService
{
    private readonly DestinationService _destinationService = new();

    private readonly DirectoryIdentityService
        _directoryIdentityService = new();

    private const int ErrorAlreadyExists = 183;

    // Yalnızca hedef yoluna ihtiyaç duyan çağrılar için
    // mevcut metodu koru.
    public string MoveFile(
        FilePreviewItem file,
        OrganizationMode mode)
    {
        return MoveFileWithDetails(file, mode).DestinationPath;
    }

    // Dosyayı taşır ve oluşturulan klasörleri döndürür.
    public FileMoveResult MoveFileWithDetails(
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

        // Yalnızca FileNest tarafından oluşturulabilecek
        // alt klasörlerin sınırını belirle.
        string protectedRoot = GetProtectedRoot(
            sourceFolder,
            destinationFolder,
            file.Name,
            mode);

        // Oluşturulan klasörlerin kimlik bilgilerini kaydet.
        var createdDirectories = CreateTargetFolder(
            destinationFolder,
            protectedRoot);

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

            // Aynı isimde dosya veya klasör varsa yeni isim dene.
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

                return new FileMoveResult(
                    destinationPath,
                    createdDirectories);
            }
            catch (IOException ex) when (
                (ex.HResult & 0xFFFF) is 80 or 183)
            {
                // Taşıma anında isim çakışması oluştuysa tekrar dene.
                counter++;
            }
        }
    }

    // Kaynak klasörü ve Windows kişisel ana klasörlerini
    // oluşturulacak klasörlerin dışında tutar.
    private static string GetProtectedRoot(
        string sourceFolder,
        string destinationFolder,
        string fileName,
        OrganizationMode mode)
    {
        if (mode == OrganizationMode.SelectedFolder)
        {
            return Path.TrimEndingDirectorySeparator(
                Path.GetFullPath(sourceFolder));
        }

        var (category, _) =
            FileCategoryService.Classify(fileName);

        // Bu kategoriler doğrudan Windows kişisel klasörlerine gider.
        if (category is "Görseller" or "Videolar" or "Sesler")
        {
            return Path.TrimEndingDirectorySeparator(
                destinationFolder);
        }

        // Belgeler ve İndirilenler içerisindeki kategori
        // klasörlerinin bir üst dizini korunur.
        return Path.GetDirectoryName(destinationFolder)
            ?? throw new IOException(
                "Korunacak ana klasör belirlenemedi.");
    }

    private IReadOnlyList<CreatedDirectoryRecord> CreateTargetFolder(
        string destinationFolder,
        string protectedRoot)
    {
        var createdDirectories =
            new List<CreatedDirectoryRecord>();

        var folders = new Stack<DirectoryInfo>();

        var root = new DirectoryInfo(protectedRoot);

        // Ana klasör eksikse uygulama tarafından yeniden oluşturma.
        if (!root.Exists)
        {
            throw new DirectoryNotFoundException(
                "Hedef ana klasör bulunamadı.");
        }

        DirectoryInfo? currentFolder =
            new DirectoryInfo(destinationFolder);

        // Hedeften başlayarak korunacak ana klasöre kadar ilerle.
        while (currentFolder is not null &&
               !string.Equals(
                   Path.TrimEndingDirectorySeparator(
                       currentFolder.FullName),
                   Path.TrimEndingDirectorySeparator(
                       root.FullName),
                   StringComparison.OrdinalIgnoreCase))
        {
            folders.Push(currentFolder);

            currentFolder = currentFolder.Parent;
        }

        if (currentFolder is null)
        {
            throw new IOException(
                "Hedef klasör izin verilen konumun dışında.");
        }

        // Ana klasörü ve üst dizinlerini bağlantılara karşı kontrol et.
        DirectoryInfo? ancestor = root;

        while (ancestor is not null)
        {
            FileAttributes attributes =
                File.GetAttributes(ancestor.FullName);

            if ((attributes & FileAttributes.ReparsePoint) != 0)
            {
                throw new IOException(
                    "Hedef konum bir dosya sistemi bağlantısı içeriyor.");
            }

            ancestor = ancestor.Parent;
        }

        // Alt klasörleri dıştan içe doğru oluştur.
        while (folders.Count > 0)
        {
            DirectoryInfo folder = folders.Pop();

            bool created = false;

            if (!folder.Exists)
            {
                created = CreateDirectoryW(
                    folder.FullName,
                    IntPtr.Zero);

                if (!created)
                {
                    int errorCode = Marshal.GetLastWin32Error();

                    // Başka bir işlem klasörü oluşturmuş olabilir.
                    if (errorCode != ErrorAlreadyExists)
                    {
                        throw new IOException(
                            $"Hedef klasör oluşturulamadı. " +
                            new Win32Exception(errorCode).Message);
                    }
                }
            }

            folder.Refresh();

            if (!folder.Exists)
            {
                throw new IOException(
                    "Hedef klasör oluşturulamadı.");
            }

            // Bağlantılı klasörler üzerinden işlem yapma.
            if ((folder.Attributes & FileAttributes.ReparsePoint) != 0)
            {
                throw new IOException(
                    "Hedef konum bir dosya sistemi bağlantısı içeriyor.");
            }

            // Önceden mevcut klasörleri işlem kaydına ekleme.
            if (!created) continue;

            var identity = _directoryIdentityService.TryRead(
                folder.FullName);

            // Kimliği okunamayan klasör otomatik temizlenmeyecek.
            if (identity is not null)
            {
                createdDirectories.Add(identity);
            }
        }

        return createdDirectories.AsReadOnly();
    }

    [DllImport(
        "kernel32.dll",
        CharSet = CharSet.Unicode,
        SetLastError = true,
        ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CreateDirectoryW(
        string path,
        IntPtr securityAttributes);
}