using System;
using System.IO;
using FileNest.Models;
using FileNest.Services;
using Xunit;

namespace FileNest.Tests.Services;

public class UndoServiceTests : IDisposable
{
    private readonly UndoService _service = new();

    private readonly string _testFolder;
    private readonly string _targetFolder;

    public UndoServiceTests()
    {
        // Her test için bağımsız bir geçici klasör oluştur.
        _testFolder = Directory.CreateTempSubdirectory(
            "FileNest_UndoTests_").FullName;

        _targetFolder = Path.Combine(
            _testFolder,
            "Belgeler",
            "Metin");

        Directory.CreateDirectory(_targetFolder);
    }

    // Taşınmış bir dosyayı ve işlem kaydını hazırlar.
    private FileOperationRecord CreateMovedFile(
        string originalName = "belge.txt",
        string currentName = "belge.txt",
        OrganizationMode mode = OrganizationMode.SelectedFolder)
    {
        string originalPath = Path.Combine(
            _testFolder,
            originalName);

        string newPath = Path.Combine(
            _targetFolder,
            currentName);

        File.WriteAllText(newPath, "Test dosyası");

        return new FileOperationRecord
        {
            SessionId = Guid.NewGuid(),
            OrganizationMode = mode,
            OriginalPath = originalPath,
            NewPath = newPath,
            OperationTime = DateTimeOffset.Now,
            Status = FileOperationStatus.Moved,
            UndoTime = null
        };
    }

    // Başarılı geri alma sonrasında dosya eski konumuna dönmeli
    // ve işlem kaydı güncellenmelidir.
    [Fact]
    public void UndoFile_ValidRecord_RestoresOriginalFile()
    {
        // Arrange
        var record = CreateMovedFile();

        // Act
        _service.UndoFile(record, _testFolder);

        // Assert
        Assert.True(File.Exists(record.OriginalPath));

        Assert.False(File.Exists(record.NewPath));

        Assert.Equal(
            "Test dosyası",
            File.ReadAllText(record.OriginalPath));

        Assert.Equal(
            FileOperationStatus.Undone,
            record.Status);

        Assert.NotNull(record.UndoTime);
    }

    // İsim çakışması nedeniyle yeniden adlandırılan dosya
    // geri alındığında orijinal ismine dönmelidir.
    [Fact]
    public void UndoFile_RenamedFile_RestoresOriginalName()
    {
        var record = CreateMovedFile(
            "belge.txt",
            "belge (1).txt");

        string existingFile = Path.Combine(
            _targetFolder,
            "belge.txt");

        File.WriteAllText(existingFile, "Önceden bulunan dosya");

        _service.UndoFile(record, _testFolder);

        Assert.True(File.Exists(record.OriginalPath));

        Assert.False(File.Exists(record.NewPath));

        Assert.Equal(
            "Test dosyası",
            File.ReadAllText(record.OriginalPath));

        // İsim çakışmasına neden olan eski dosya korunmalıdır.
        Assert.Equal(
            "Önceden bulunan dosya",
            File.ReadAllText(existingFile));

        Assert.Equal(
            FileOperationStatus.Undone,
            record.Status);
    }

    // Aynı işlem ikinci kez geri alınamamalıdır.
    [Fact]
    public void UndoFile_AlreadyUndone_ThrowsInvalidOperationException()
    {
        var record = CreateMovedFile();

        _service.UndoFile(record, _testFolder);

        var firstUndoTime = record.UndoTime;

        Assert.Throws<InvalidOperationException>(() =>
            _service.UndoFile(record, _testFolder));

        Assert.True(File.Exists(record.OriginalPath));

        Assert.Equal(firstUndoTime, record.UndoTime);

        Assert.Equal(
            FileOperationStatus.Undone,
            record.Status);
    }

    // Eski konumda aynı isimli dosya varsa
    // mevcut dosyanın üzerine yazılmamalıdır.
    [Fact]
    public void UndoFile_OriginalFileExists_ProtectsExistingFile()
    {
        var record = CreateMovedFile();

        File.WriteAllText(
            record.OriginalPath,
            "Korunması gereken dosya");

        Assert.Throws<IOException>(() =>
            _service.UndoFile(record, _testFolder));

        Assert.Equal(
            "Korunması gereken dosya",
            File.ReadAllText(record.OriginalPath));

        Assert.Equal(
            "Test dosyası",
            File.ReadAllText(record.NewPath));

        Assert.Equal(
            FileOperationStatus.Moved,
            record.Status);

        Assert.Null(record.UndoTime);
    }

    // Taşıma sonrasında silinen dosya geri alınamamalıdır.
    [Fact]
    public void UndoFile_MissingFile_ThrowsFileNotFoundException()
    {
        var record = CreateMovedFile();

        File.Delete(record.NewPath);

        Assert.Throws<FileNotFoundException>(() =>
            _service.UndoFile(record, _testFolder));

        Assert.False(File.Exists(record.OriginalPath));

        Assert.Equal(
            FileOperationStatus.Moved,
            record.Status);

        Assert.Null(record.UndoTime);
    }

    // Kullanıcının onaylamadığı klasöre geri alma yapılmamalıdır.
    [Fact]
    public void UndoFile_WrongConfirmedFolder_ThrowsInvalidDataException()
    {
        var record = CreateMovedFile();

        string wrongFolder = Path.Combine(
            _testFolder,
            "YanlisKlasor");

        Directory.CreateDirectory(wrongFolder);

        Assert.Throws<InvalidDataException>(() =>
            _service.UndoFile(record, wrongFolder));

        Assert.True(File.Exists(record.NewPath));

        Assert.False(File.Exists(record.OriginalPath));

        Assert.Equal(
            FileOperationStatus.Moved,
            record.Status);

        Assert.Null(record.UndoTime);
    }

    // İşlem kaydındaki dosya isimleri uyuşmuyorsa
    // geri alma işlemi engellenmelidir.
    [Fact]
    public void UndoFile_InvalidFileName_ThrowsInvalidDataException()
    {
        var record = CreateMovedFile(
            "belge.txt",
            "farkliDosya.txt");

        Assert.Throws<InvalidDataException>(() =>
            _service.UndoFile(record, _testFolder));

        Assert.True(File.Exists(record.NewPath));

        Assert.False(File.Exists(record.OriginalPath));

        Assert.Equal(
            FileOperationStatus.Moved,
            record.Status);

        Assert.Null(record.UndoTime);
    }

    // Tanımlanmamış düzenleme modları reddedilmelidir.
    [Fact]
    public void UndoFile_InvalidMode_ThrowsInvalidDataException()
    {
        var record = CreateMovedFile(
            mode: (OrganizationMode)999);

        Assert.Throws<InvalidDataException>(() =>
            _service.UndoFile(record, _testFolder));

        Assert.True(File.Exists(record.NewPath));

        Assert.False(File.Exists(record.OriginalPath));

        Assert.Equal(
            FileOperationStatus.Moved,
            record.Status);

        Assert.Null(record.UndoTime);
    }

    // Test tamamlandığında geçici klasörü temizler.
    public void Dispose()
    {
        if (Directory.Exists(_testFolder))
        {
            Directory.Delete(_testFolder, recursive: true);
        }
    }
}