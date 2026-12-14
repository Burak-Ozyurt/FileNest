using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using FileNest.Models;
using Microsoft.Win32.SafeHandles;
using System.Linq;

namespace FileNest.Services;

public class DirectoryIdentityService
{
    private const uint FileReadAttributes = 0x80;

    private const uint OpenExisting = 3;

    private const uint FileFlagBackupSemantics = 0x02000000;

    private const uint FileFlagOpenReparsePoint = 0x00200000;

    // Windows tarafından döndürülen dosya sistemi bilgileri.
    [StructLayout(LayoutKind.Sequential)]
    private struct ByHandleFileInformation
    {
        public uint FileAttributes;

        public System.Runtime.InteropServices.ComTypes.FILETIME
            CreationTime;

        public System.Runtime.InteropServices.ComTypes.FILETIME
            LastAccessTime;

        public System.Runtime.InteropServices.ComTypes.FILETIME
            LastWriteTime;

        public uint VolumeSerialNumber;

        public uint FileSizeHigh;

        public uint FileSizeLow;

        public uint NumberOfLinks;

        public uint FileIndexHigh;

        public uint FileIndexLow;
    }

    // Klasörün kimlik bilgilerini okumayı dener.
    // Bilgiler doğrulanamazsa null döndürür.
    public CreatedDirectoryRecord? TryRead(string directoryPath)
    {
        if (string.IsNullOrWhiteSpace(directoryPath))
        {
            return null;
        }

        try
        {
            string fullPath = Path.TrimEndingDirectorySeparator(
                Path.GetFullPath(directoryPath));

            // Ağ klasörlerinde otomatik temizleme yapma.
            if (fullPath.StartsWith(
                    @"\\",
                    StringComparison.Ordinal))
            {
                return null;
            }

            string? root = Path.GetPathRoot(fullPath);

            if (string.IsNullOrWhiteSpace(root))
            {
                return null;
            }

            var drive = new DriveInfo(root);

            if (drive.DriveType != DriveType.Fixed)
            {
                return null;
            }

            // Klasörü yalnızca kimlik bilgilerini okumak için aç.
            using SafeFileHandle handle = CreateFileW(
                fullPath,
                FileReadAttributes,
                FileShare.Read | FileShare.Write | FileShare.Delete,
                IntPtr.Zero,
                OpenExisting,
                FileFlagBackupSemantics | FileFlagOpenReparsePoint,
                IntPtr.Zero);

            if (handle.IsInvalid)
            {
                return null;
            }

            // İlk sürümde yalnızca NTFS klasörlerini takip et.
            if (!IsNtfs(handle))
            {
                return null;
            }

            if (!GetFileInformationByHandle(
                    handle,
                    out var information))
            {
                return null;
            }

            var attributes =
                (FileAttributes)information.FileAttributes;

            // Normal dosyalar klasör olarak kaydedilmemelidir.
            if ((attributes & FileAttributes.Directory) == 0)
            {
                return null;
            }

            // Bağlantılı, gizli ve sistem klasörlerini koru.
            if ((attributes & (
                    FileAttributes.ReparsePoint |
                    FileAttributes.Hidden |
                    FileAttributes.System)) != 0)
            {
                return null;
            }

            // Windows'un iki ayrı parçada döndürdüğü
            // 64 bit klasör kimliğini birleştir.
            ulong fileId =
                ((ulong)information.FileIndexHigh << 32) |
                information.FileIndexLow;

            if (fileId == 0)
            {
                return null;
            }

            long creationFileTime =
                ((long)information.CreationTime.dwHighDateTime << 32) |
                (uint)information.CreationTime.dwLowDateTime;

            if (creationFileTime <= 0)
            {
                return null;
            }

            DateTime creationTime =
                DateTime.FromFileTimeUtc(creationFileTime);

            return new CreatedDirectoryRecord
            {
                DirectoryPath = fullPath,

                VolumeSerialNumber =
                    information.VolumeSerialNumber,

                FileId = fileId,

                CreationTimeUtcTicks = creationTime.Ticks
            };
        }
        catch (Exception ex) when (
            ex is IOException or
                UnauthorizedAccessException or
                ArgumentException or
                NotSupportedException)
        {
            // Kimliği doğrulanamayan klasör temizlenmeyecek.
            return null;
        }
    }

    // Kayıtlı klasör ile mevcut klasörün kimliğini karşılaştırır.
    public bool Matches(CreatedDirectoryRecord record)
    {
        var current = TryRead(record.DirectoryPath);

        if (current is null)
        {
            return false;
        }

        return string.Equals(
                   current.DirectoryPath,
                   record.DirectoryPath,
                   StringComparison.OrdinalIgnoreCase)
               &&
               current.VolumeSerialNumber ==
                   record.VolumeSerialNumber
               &&
               current.FileId == record.FileId
               &&
               current.CreationTimeUtcTicks ==
                   record.CreationTimeUtcTicks;
    }

    // Kimliği doğrulanan boş klasörü silmeyi dener.
    internal bool TryDeleteEmptyDirectory(
        CreatedDirectoryRecord record)
    {
        const uint deleteAccess = 0x00010000;
        const int fileDispositionInfo = 4;

        try
        {
            string path = record.DirectoryPath;

            if (!Directory.Exists(path))
            {
                return false;
            }

            // Klasörü doğrulama ve silme boyunca açık tut.
            using SafeFileHandle handle = CreateFileW(
                path,
                FileReadAttributes | deleteAccess,
                FileShare.Read | FileShare.Write,
                IntPtr.Zero,
                OpenExisting,
                FileFlagBackupSemantics | FileFlagOpenReparsePoint,
                IntPtr.Zero);

            if (handle.IsInvalid || !IsNtfs(handle))
            {
                return false;
            }

            if (!GetFileInformationByHandle(
                    handle,
                    out var information))
            {
                return false;
            }

            var attributes =
                (FileAttributes)information.FileAttributes;

            // Normal klasörler dışındaki girdileri koru.
            if ((attributes & FileAttributes.Directory) == 0 ||
                (attributes & (FileAttributes.ReparsePoint |
                               FileAttributes.Hidden |
                               FileAttributes.System)) != 0)
            {
                return false;
            }

            ulong fileId =
                ((ulong)information.FileIndexHigh << 32) |
                information.FileIndexLow;

            long creationFileTime =
                ((long)information.CreationTime.dwHighDateTime << 32) |
                (uint)information.CreationTime.dwLowDateTime;

            if (fileId == 0 || creationFileTime <= 0)
            {
                return false;
            }

            long creationTicks =
                DateTime.FromFileTimeUtc(creationFileTime).Ticks;

            // Kayıtlı klasör kimliği ile mevcut kimlik eşleşmeli.
            if (record.VolumeSerialNumber !=
                    information.VolumeSerialNumber ||
                record.FileId != fileId ||
                record.CreationTimeUtcTicks != creationTicks)
            {
                return false;
            }

            // Gizli dosyalar dahil herhangi bir içerik varsa koru.
            if (Directory.EnumerateFileSystemEntries(path).Any())
            {
                return false;
            }

            // Doğrulanan klasörün kendisini sil.
            // Alt dosya veya klasörleri silen bir işlem uygulanmaz.
            byte deleteFile = 1;

            return SetFileInformationByHandle(
                handle,
                fileDispositionInfo,
                ref deleteFile,
                1);
        }
        catch (Exception ex) when (
            ex is IOException or
                UnauthorizedAccessException or
                ArgumentException or
                NotSupportedException)
        {
            // Temizlenemeyen klasör geri alma işlemini engellemesin.
            return false;
        }
    }

    [DllImport(
        "kernel32.dll",
        SetLastError = true,
        ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetFileInformationByHandle(
        SafeFileHandle fileHandle,
        int fileInformationClass,
        ref byte fileInformation,
        uint bufferSize);

    // Açılan klasörün bulunduğu dosya sistemini doğrular.
    private static bool IsNtfs(SafeFileHandle handle)
    {
        var fileSystemName = new StringBuilder(64);

        bool success = GetVolumeInformationByHandleW(
            handle,
            IntPtr.Zero,
            0,
            IntPtr.Zero,
            IntPtr.Zero,
            IntPtr.Zero,
            fileSystemName,
            (uint)fileSystemName.Capacity);

        return success &&
               string.Equals(
                   fileSystemName.ToString(),
                   "NTFS",
                   StringComparison.OrdinalIgnoreCase);
    }

    [DllImport(
        "kernel32.dll",
        CharSet = CharSet.Unicode,
        SetLastError = true,
        ExactSpelling = true)]
    private static extern SafeFileHandle CreateFileW(
        string fileName,
        uint desiredAccess,
        FileShare shareMode,
        IntPtr securityAttributes,
        uint creationDisposition,
        uint flagsAndAttributes,
        IntPtr templateFile);

    [DllImport(
        "kernel32.dll",
        SetLastError = true,
        ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetFileInformationByHandle(
        SafeFileHandle fileHandle,
        out ByHandleFileInformation fileInformation);

    [DllImport(
        "kernel32.dll",
        CharSet = CharSet.Unicode,
        SetLastError = true,
        ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetVolumeInformationByHandleW(
        SafeFileHandle fileHandle,
        IntPtr volumeNameBuffer,
        uint volumeNameSize,
        IntPtr volumeSerialNumber,
        IntPtr maximumComponentLength,
        IntPtr fileSystemFlags,
        StringBuilder fileSystemNameBuffer,
        uint fileSystemNameSize);
}