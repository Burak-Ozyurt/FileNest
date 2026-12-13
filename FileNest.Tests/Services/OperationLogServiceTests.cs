using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using FileNest.Models;
using FileNest.Services;
using Xunit;

namespace FileNest.Tests.Services;

public class OperationLogServiceTests : IDisposable
{
    private readonly string _testFolder;
    private readonly string _logFilePath;
    private readonly OperationLogService _service;

    public OperationLogServiceTests()
    {
        // Gerçek işlem geçmişinden bağımsız test klasörü oluştur.
        _testFolder = Directory.CreateTempSubdirectory(
            "FileNest_LogTests_").FullName;

        _logFilePath = Path.Combine(
            _testFolder,
            "operations.json");

        _service = new OperationLogService(_testFolder);
    }

    // Testlerde kullanılacak örnek işlem kaydı.
    private FileOperationRecord CreateRecord(
        string fileName = "belge.txt")
    {
        return new FileOperationRecord
        {
            SessionId = Guid.NewGuid(),

            OrganizationMode = OrganizationMode.SelectedFolder,

            OriginalPath = Path.Combine(
                _testFolder,
                fileName),

            NewPath = Path.Combine(
                _testFolder,
                "Belgeler",
                "Metin",
                fileName),

            OperationTime = DateTimeOffset.Now,

            Status = FileOperationStatus.Moved,

            UndoTime = null
        };
    }

    // JSON dosyası bulunmadığında boş liste dönmelidir.
    [Fact]
    public async Task LoadAsync_MissingFile_ReturnsEmptyList()
    {
        var result = await _service.LoadAsync();

        Assert.Empty(result);
    }

    // Kaydedilen işlem bilgileri eksiksiz okunabilmelidir.
    [Fact]
    public async Task SaveAndLoadAsync_ValidRecord_PreservesData()
    {
        var record = CreateRecord();

        await _service.SaveAsync(
            new List<FileOperationRecord> { record });

        Assert.True(File.Exists(_logFilePath));

        var result = await _service.LoadAsync();

        var loadedRecord = Assert.Single(result);

        Assert.Equal(record.SessionId, loadedRecord.SessionId);

        Assert.Equal(
            record.OrganizationMode,
            loadedRecord.OrganizationMode);

        Assert.Equal(
            record.OriginalPath,
            loadedRecord.OriginalPath);

        Assert.Equal(
            record.NewPath,
            loadedRecord.NewPath);

        Assert.Equal(
            record.OperationTime,
            loadedRecord.OperationTime);

        Assert.Equal(
            FileOperationStatus.Moved,
            loadedRecord.Status);

        Assert.Null(loadedRecord.UndoTime);
    }

    // Birden fazla işlem kaydı doğru sırayla saklanmalıdır.
    [Fact]
    public async Task SaveAsync_MultipleRecords_SavesAllRecords()
    {
        var records = new List<FileOperationRecord>
        {
            CreateRecord("bir.txt"),
            CreateRecord("iki.txt"),
            CreateRecord("uc.txt")
        };

        await _service.SaveAsync(records);

        var result = await _service.LoadAsync();

        Assert.Equal(3, result.Count);

        Assert.Equal(records[0].OriginalPath, result[0].OriginalPath);
        Assert.Equal(records[1].OriginalPath, result[1].OriginalPath);
        Assert.Equal(records[2].OriginalPath, result[2].OriginalPath);
    }

    // Geri alma sonrasında güncellenen kayıtlar korunmalıdır.
    [Fact]
    public async Task SaveAsync_UpdatedRecord_PreservesUndoInformation()
    {
        var record = CreateRecord();

        var records = new List<FileOperationRecord>
        {
            record
        };

        await _service.SaveAsync(records);

        record.Status = FileOperationStatus.Undone;
        record.UndoTime = DateTimeOffset.Now;

        await _service.SaveAsync(records);

        var result = await _service.LoadAsync();

        var loadedRecord = Assert.Single(result);

        Assert.Equal(
            FileOperationStatus.Undone,
            loadedRecord.Status);

        Assert.NotNull(loadedRecord.UndoTime);

        Assert.Equal(
            record.UndoTime,
            loadedRecord.UndoTime);
    }

    // Geçersiz JSON dosyası güvenli şekilde reddedilmelidir.
    [Fact]
    public async Task LoadAsync_CorruptedJson_ThrowsInvalidDataException()
    {
        await File.WriteAllTextAsync(
            _logFilePath,
            "{ bozuk json dosyasi ");

        await Assert.ThrowsAsync<InvalidDataException>(
            () => _service.LoadAsync());
    }

    // Başarılı kayıt sonrasında geçici dosya kalmamalıdır.
    [Fact]
    public async Task SaveAsync_Success_RemovesTemporaryFiles()
    {
        var records = new List<FileOperationRecord>
        {
            CreateRecord()
        };

        await _service.SaveAsync(records);

        var temporaryFiles = Directory.GetFiles(
            _testFolder,
            "*.tmp");

        Assert.Empty(temporaryFiles);

        Assert.True(File.Exists(_logFilePath));
    }

    public void Dispose()
    {
        if (Directory.Exists(_testFolder))
        {
            Directory.Delete(_testFolder, recursive: true);
        }
    }
}