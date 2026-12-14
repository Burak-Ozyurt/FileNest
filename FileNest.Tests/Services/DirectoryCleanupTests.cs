using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FileNest.Models;
using FileNest.Services;
using Xunit;

namespace FileNest.Tests.Services;

public class DirectoryCleanupTests : IDisposable
{
    private readonly FileMoveService _moveService = new();
    private readonly UndoService _undoService = new();

    private readonly DirectoryIdentityService
        _identityService = new();

    private readonly string _testFolder;
    private readonly string _documentsFolder;
    private readonly string _textFolder;

    private readonly Guid _sessionId = Guid.NewGuid();

    public DirectoryCleanupTests()
    {
        // Her test için bağımsız bir geçici klasör oluştur.
        _testFolder = Directory.CreateTempSubdirectory(
            "FileNest_CleanupTests_").FullName;

        _documentsFolder = Path.Combine(
            _testFolder,
            "Belgeler");

        _textFolder = Path.Combine(
            _documentsFolder,
            "Metin");
    }

    // Gerçek bir test dosyası oluşturur ve taşıma servisini çalıştırır.
    private FileOperationRecord MoveTestFile(
        string fileName = "belge.txt")
    {
        string sourcePath = Path.Combine(
            _testFolder,
            fileName);

        File.WriteAllText(sourcePath, "Test içeriği");

        var item = new FilePreviewItem(
            new FileInfo(sourcePath),
            "Belgeler",
            _textFolder);

        var result = _moveService.MoveFileWithDetails(
            item,
            OrganizationMode.SelectedFolder);

        return new FileOperationRecord
        {
            SessionId = _sessionId,

            OrganizationMode = OrganizationMode.SelectedFolder,

            OriginalPath = sourcePath,

            NewPath = result.DestinationPath,

            CreatedDirectories = result.CreatedDirectories,

            OperationTime = DateTimeOffset.Now,

            Status = FileOperationStatus.Moved,

            UndoTime = null
        };
    }

    // İşlem kaydını farklı klasör bilgileriyle yeniden oluşturur.
    private static FileOperationRecord CopyRecord(
        FileOperationRecord record,
        IReadOnlyList<CreatedDirectoryRecord> directories)
    {
        return new FileOperationRecord
        {
            SessionId = record.SessionId,

            OrganizationMode = record.OrganizationMode,

            OriginalPath = record.OriginalPath,

            NewPath = record.NewPath,

            CreatedDirectories = directories,

            OperationTime = record.OperationTime,

            Status = record.Status,

            UndoTime = record.UndoTime
        };
    }

    // 1. FileNest tarafından oluşturulan boş klasörler silinmelidir.
    [Fact]
    public void Cleanup_CreatedEmptyFolders_DeletesFolders()
    {
        var record = MoveTestFile();

        Assert.True(Directory.Exists(_documentsFolder));
        Assert.True(Directory.Exists(_textFolder));

        _undoService.UndoFile(record, _testFolder);

        int deletedCount =
            _undoService.CleanupCreatedDirectories(
                new[] { record },
                _testFolder);

        Assert.Equal(2, deletedCount);

        Assert.False(Directory.Exists(_textFolder));

        Assert.False(Directory.Exists(_documentsFolder));

        Assert.True(Directory.Exists(_testFolder));

        Assert.True(File.Exists(record.OriginalPath));

        Assert.Equal(
            "Test içeriği",
            File.ReadAllText(record.OriginalPath));
    }

    // 2. Önceden mevcut üst klasör korunmalıdır.
    [Fact]
    public void Cleanup_ExistingParent_PreservesParentFolder()
    {
        Directory.CreateDirectory(_documentsFolder);

        var record = MoveTestFile();

        _undoService.UndoFile(record, _testFolder);

        int deletedCount =
            _undoService.CleanupCreatedDirectories(
                new[] { record },
                _testFolder);

        Assert.Equal(1, deletedCount);

        Assert.True(Directory.Exists(_documentsFolder));

        Assert.False(Directory.Exists(_textFolder));

        Assert.True(File.Exists(record.OriginalPath));
    }

    // 3. Önceden bulunan boş klasörler silinmemelidir.
    [Fact]
    public void Cleanup_ExistingFolders_PreservesAllFolders()
    {
        Directory.CreateDirectory(_textFolder);

        var record = MoveTestFile();

        Assert.Empty(record.CreatedDirectories);

        _undoService.UndoFile(record, _testFolder);

        int deletedCount =
            _undoService.CleanupCreatedDirectories(
                new[] { record },
                _testFolder);

        Assert.Equal(0, deletedCount);

        Assert.True(Directory.Exists(_documentsFolder));

        Assert.True(Directory.Exists(_textFolder));
    }

    // 4. Kullanıcının sonradan eklediği dosya korunmalıdır.
    [Fact]
    public void Cleanup_FolderWithUserFile_PreservesContent()
    {
        var record = MoveTestFile();

        string userFile = Path.Combine(
            _textFolder,
            "kullanici.txt");

        File.WriteAllText(userFile, "Korunması gereken dosya");

        _undoService.UndoFile(record, _testFolder);

        int deletedCount =
            _undoService.CleanupCreatedDirectories(
                new[] { record },
                _testFolder);

        Assert.Equal(0, deletedCount);

        Assert.True(Directory.Exists(_textFolder));

        Assert.True(File.Exists(userFile));

        Assert.Equal(
            "Korunması gereken dosya",
            File.ReadAllText(userFile));
    }

    // 5. Gizli dosya bulunan klasör silinmemelidir.
    [Fact]
    public void Cleanup_HiddenFile_PreservesFolder()
    {
        var record = MoveTestFile();

        string hiddenFile = Path.Combine(
            _textFolder,
            "gizli.txt");

        File.WriteAllText(hiddenFile, "Gizli içerik");

        File.SetAttributes(
            hiddenFile,
            FileAttributes.Hidden);

        _undoService.UndoFile(record, _testFolder);

        int deletedCount =
            _undoService.CleanupCreatedDirectories(
                new[] { record },
                _testFolder);

        Assert.Equal(0, deletedCount);

        Assert.True(File.Exists(hiddenFile));

        Assert.True(Directory.Exists(_textFolder));
    }

    // 6. Kullanıcının eklediği boş alt klasör korunmalıdır.
    [Fact]
    public void Cleanup_UserSubfolder_PreservesFolder()
    {
        var record = MoveTestFile();

        string userFolder = Path.Combine(
            _textFolder,
            "KisiselKlasor");

        Directory.CreateDirectory(userFolder);

        _undoService.UndoFile(record, _testFolder);

        int deletedCount =
            _undoService.CleanupCreatedDirectories(
                new[] { record },
                _testFolder);

        Assert.Equal(0, deletedCount);

        Assert.True(Directory.Exists(userFolder));

        Assert.True(Directory.Exists(_textFolder));
    }

    // 7. Aynı klasöre taşınan birden fazla dosya
    // geri alındığında klasörler bir kez temizlenmelidir.
    [Fact]
    public void Cleanup_MultipleFiles_DeletesFoldersOnce()
    {
        var first = MoveTestFile("bir.txt");

        var second = MoveTestFile("iki.txt");

        var third = MoveTestFile("uc.txt");

        var records = new[] { first, second, third };

        Assert.Equal(2, first.CreatedDirectories.Count);

        Assert.Empty(second.CreatedDirectories);

        Assert.Empty(third.CreatedDirectories);

        foreach (var record in records.Reverse())
        {
            _undoService.UndoFile(record, _testFolder);
        }

        int deletedCount =
            _undoService.CleanupCreatedDirectories(
                records,
                _testFolder);

        Assert.Equal(2, deletedCount);

        Assert.False(Directory.Exists(_documentsFolder));

        Assert.False(Directory.Exists(_textFolder));

        Assert.All(records, record =>
        {
            Assert.True(File.Exists(record.OriginalPath));
        });
    }

    // 8. İşlem tamamen geri alınmadıysa klasörler korunmalıdır.
    [Fact]
    public void Cleanup_PartiallyUndoneSession_PreservesFolders()
    {
        var first = MoveTestFile("bir.txt");

        var second = MoveTestFile("iki.txt");

        _undoService.UndoFile(first, _testFolder);

        int deletedCount =
            _undoService.CleanupCreatedDirectories(
                new[] { first, second },
                _testFolder);

        Assert.Equal(0, deletedCount);

        Assert.True(Directory.Exists(_documentsFolder));

        Assert.True(Directory.Exists(_textFolder));

        Assert.True(File.Exists(second.NewPath));

        Assert.Equal(
            FileOperationStatus.Moved,
            second.Status);
    }

    // 9. Klasör kimliği uyuşmuyorsa silme yapılmamalıdır.
    [Fact]
    public void Cleanup_DifferentDirectoryIdentity_PreservesFolder()
    {
        var record = MoveTestFile();

        _undoService.UndoFile(record, _testFolder);

        // Farklı bir klasör kimliğini temsil eden kayıt oluştur.
        var changedDirectories = record.CreatedDirectories
            .Select(directory => directory with
            {
                FileId = directory.FileId ^ 1UL
            })
            .ToArray();

        var changedRecord = CopyRecord(
            record,
            changedDirectories);

        int deletedCount =
            _undoService.CleanupCreatedDirectories(
                new[] { changedRecord },
                _testFolder);

        Assert.Equal(0, deletedCount);

        Assert.True(Directory.Exists(_documentsFolder));

        Assert.True(Directory.Exists(_textFolder));
    }

    // 10. Klasör bilgisi bulunmayan eski kayıtlar
    // otomatik klasör temizliğine neden olmamalıdır.
    [Fact]
    public void Cleanup_LegacyRecord_PreservesFolders()
    {
        var record = MoveTestFile();

        _undoService.UndoFile(record, _testFolder);

        var legacyRecord = CopyRecord(
            record,
            Array.Empty<CreatedDirectoryRecord>());

        int deletedCount =
            _undoService.CleanupCreatedDirectories(
                new[] { legacyRecord },
                _testFolder);

        Assert.Equal(0, deletedCount);

        Assert.True(Directory.Exists(_documentsFolder));

        Assert.True(Directory.Exists(_textFolder));
    }

    // 11. İşlem kaydına ilgisiz bir klasör eklense bile
    // bu klasör silinmemelidir.
    [Fact]
    public void Cleanup_UnrelatedDirectory_PreservesDirectory()
    {
        var record = MoveTestFile();

        _undoService.UndoFile(record, _testFolder);

        string unrelatedFolder = Path.Combine(
            _testFolder,
            "KisiselBelgeler");

        Directory.CreateDirectory(unrelatedFolder);

        var unrelatedIdentity =
            _identityService.TryRead(unrelatedFolder);

        Assert.NotNull(unrelatedIdentity);

        var changedRecord = CopyRecord(
            record,
            new[] { unrelatedIdentity! });

        int deletedCount =
            _undoService.CleanupCreatedDirectories(
                new[] { changedRecord },
                _testFolder);

        Assert.Equal(0, deletedCount);

        Assert.True(Directory.Exists(unrelatedFolder));

        Assert.True(Directory.Exists(_testFolder));
    }

    // Yalnızca test için oluşturulan geçici klasörü temizler.
    public void Dispose()
    {
        if (Directory.Exists(_testFolder))
        {
            foreach (var file in Directory.EnumerateFiles(
                _testFolder,
                "*",
                SearchOption.AllDirectories))
            {
                File.SetAttributes(
                    file,
                    FileAttributes.Normal);
            }

            Directory.Delete(
                _testFolder,
                recursive: true);
        }
    }
}