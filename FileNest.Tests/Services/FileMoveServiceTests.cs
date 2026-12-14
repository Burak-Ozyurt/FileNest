using System;
using System.IO;
using FileNest.Models;
using FileNest.Services;
using Xunit;

namespace FileNest.Tests.Services;

public class FileMoveServiceTests : IDisposable
{
    private readonly FileMoveService _service = new();

    private readonly string _testFolder;

    public FileMoveServiceTests()
    {
        // Her test için bağımsız bir geçici klasör oluştur.
        _testFolder = Directory.CreateTempSubdirectory(
            "FileNest_MoveTests_").FullName;
    }

    // Test dosyası ve önizleme nesnesi oluşturur.
    private FilePreviewItem CreateTestFile(
        string fileName,
        string content = "Test içeriği")
    {
        string sourcePath = Path.Combine(
            _testFolder,
            fileName);

        File.WriteAllText(sourcePath, content);

        var (category, targetFolder) =
            FileCategoryService.Classify(fileName);

        string destinationFolder = Path.Combine(
            _testFolder,
            targetFolder);

        return new FilePreviewItem(
            new FileInfo(sourcePath),
            category,
            destinationFolder);
    }

    // Normal taşıma işleminde dosyanın doğru hedefe
    // taşındığını ve içeriğinin korunduğunu kontrol eder.
    [Fact]
    public void MoveFile_ValidFile_MovesToCorrectFolder()
    {
        // Arrange
        var file = CreateTestFile(
            "rapor.pdf",
            "Örnek PDF içeriği");

        string expectedPath = Path.Combine(
            _testFolder,
            "Belgeler",
            "PDF",
            "rapor.pdf");

        // Act
        string result = _service.MoveFile(
            file,
            OrganizationMode.SelectedFolder);

        // Assert
        Assert.Equal(expectedPath, result);

        Assert.True(File.Exists(expectedPath));

        Assert.False(File.Exists(file.SourcePath));

        Assert.Equal(
            "Örnek PDF içeriği",
            File.ReadAllText(expectedPath));
    }

    // Aynı isimli dosya varsa mevcut dosya korunmalı
    // ve yeni dosyanın adına (1) eklenmelidir.
    [Fact]
    public void MoveFile_ExistingFile_AppendsCounter()
    {
        var file = CreateTestFile(
            "rapor.pdf",
            "Yeni içerik");

        string targetFolder = Path.Combine(
            _testFolder,
            "Belgeler",
            "PDF");

        Directory.CreateDirectory(targetFolder);

        string existingPath = Path.Combine(
            targetFolder,
            "rapor.pdf");

        File.WriteAllText(existingPath, "Eski içerik");

        string result = _service.MoveFile(
            file,
            OrganizationMode.SelectedFolder);

        string expectedPath = Path.Combine(
            targetFolder,
            "rapor (1).pdf");

        Assert.Equal(expectedPath, result);

        Assert.True(File.Exists(expectedPath));

        Assert.False(File.Exists(file.SourcePath));

        // Mevcut dosyanın içeriği değişmemeli.
        Assert.Equal(
            "Eski içerik",
            File.ReadAllText(existingPath));

        Assert.Equal(
            "Yeni içerik",
            File.ReadAllText(expectedPath));
    }

    // Birden fazla isim çakışmasında uygun sayaç kullanılmalıdır.
    [Fact]
    public void MoveFile_MultipleConflicts_UsesNextAvailableName()
    {
        var file = CreateTestFile(
            "belge.txt",
            "Üçüncü dosya");

        string targetFolder = Path.Combine(
            _testFolder,
            "Belgeler",
            "Metin");

        Directory.CreateDirectory(targetFolder);

        string firstPath = Path.Combine(
            targetFolder,
            "belge.txt");

        string secondPath = Path.Combine(
            targetFolder,
            "belge (1).txt");

        File.WriteAllText(firstPath, "Birinci dosya");

        File.WriteAllText(secondPath, "İkinci dosya");

        string result = _service.MoveFile(
            file,
            OrganizationMode.SelectedFolder);

        string expectedPath = Path.Combine(
            targetFolder,
            "belge (2).txt");

        Assert.Equal(expectedPath, result);

        Assert.Equal(
            "Birinci dosya",
            File.ReadAllText(firstPath));

        Assert.Equal(
            "İkinci dosya",
            File.ReadAllText(secondPath));

        Assert.Equal(
            "Üçüncü dosya",
            File.ReadAllText(expectedPath));

        Assert.False(File.Exists(file.SourcePath));
    }

    // Aynı isimde klasör bulunması durumunda
    // yeni bir dosya adı oluşturulmalıdır.
    [Fact]
    public void MoveFile_ExistingDirectory_AppendsCounter()
    {
        var file = CreateTestFile("resim.jpg");

        string targetFolder = Path.Combine(
            _testFolder,
            "Görseller");

        string existingDirectory = Path.Combine(
            targetFolder,
            "resim.jpg");

        Directory.CreateDirectory(existingDirectory);

        string result = _service.MoveFile(
            file,
            OrganizationMode.SelectedFolder);

        string expectedPath = Path.Combine(
            targetFolder,
            "resim (1).jpg");

        Assert.Equal(expectedPath, result);

        Assert.True(Directory.Exists(existingDirectory));

        Assert.True(File.Exists(expectedPath));

        Assert.False(File.Exists(file.SourcePath));
    }

    // Tarama sonrasında silinen dosya taşınamamalıdır.
    [Fact]
    public void MoveFile_DeletedSource_ThrowsFileNotFoundException()
    {
        var file = CreateTestFile("silinecek.txt");

        File.Delete(file.SourcePath);

        Assert.Throws<FileNotFoundException>(() =>
            _service.MoveFile(
                file,
                OrganizationMode.SelectedFolder));

        Assert.False(File.Exists(file.TargetPath));
    }

    // Önizleme sonrasında hedef değişmişse
    // yanlış konuma dosya taşınması engellenmelidir.
    [Fact]
    public void MoveFile_ChangedDestination_ThrowsIOException()
    {
        var file = CreateTestFile("rapor.pdf");

        string originalTarget = file.TargetPath;

        string incorrectFolder = Path.Combine(
            _testFolder,
            "YanlisKlasor");

        file.UpdateDestination(incorrectFolder);

        Assert.Throws<IOException>(() =>
            _service.MoveFile(
                file,
                OrganizationMode.SelectedFolder));

        Assert.True(File.Exists(file.SourcePath));

        Assert.False(File.Exists(file.TargetPath));

        Assert.False(File.Exists(originalTarget));
    }

    // Tarama sonrasında gizli hale getirilen dosya taşınmamalıdır.
    [Fact]
    public void MoveFile_HiddenFile_ThrowsIOException()
    {
        var file = CreateTestFile("gizli.txt");

        File.SetAttributes(
            file.SourcePath,
            FileAttributes.Hidden);

        Assert.Throws<IOException>(() =>
            _service.MoveFile(
                file,
                OrganizationMode.SelectedFolder));

        Assert.True(File.Exists(file.SourcePath));

        Assert.False(File.Exists(file.TargetPath));
    }

    // Sistem dosyalarının taşınması engellenmelidir.
    [Fact]
    public void MoveFile_SystemFile_ThrowsIOException()
    {
        var file = CreateTestFile("sistem.txt");

        File.SetAttributes(
            file.SourcePath,
            FileAttributes.System);

        Assert.Throws<IOException>(() =>
            _service.MoveFile(
                file,
                OrganizationMode.SelectedFolder));

        Assert.True(File.Exists(file.SourcePath));

        Assert.False(File.Exists(file.TargetPath));
    }

    // FileNest tarafından oluşturulan yeni klasörler
    // taşıma sonucunda kaydedilmelidir.
    [Fact]
    public void MoveFileWithDetails_NewFolders_RecordsCreatedDirectories()
    {
        var file = CreateTestFile("rapor.pdf");

        var result = _service.MoveFileWithDetails(
            file,
            OrganizationMode.SelectedFolder);

        string documentsFolder = Path.Combine(
            _testFolder,
            "Belgeler");

        string pdfFolder = Path.Combine(
            documentsFolder,
            "PDF");

        Assert.Equal(2, result.CreatedDirectories.Count);

        Assert.Contains(
            result.CreatedDirectories,
            directory => directory.DirectoryPath == documentsFolder);

        Assert.Contains(
            result.CreatedDirectories,
            directory => directory.DirectoryPath == pdfFolder);

        Assert.All(result.CreatedDirectories, directory =>
        {
            Assert.NotEqual(0UL, directory.FileId);

            Assert.True(directory.CreationTimeUtcTicks > 0);
        });

        Assert.True(File.Exists(result.DestinationPath));
    }

    // Önceden mevcut klasörler oluşturulan klasörler
    // listesine eklenmemelidir.
    [Fact]
    public void MoveFileWithDetails_ExistingParent_RecordsOnlyNewFolder()
    {
        string documentsFolder = Path.Combine(
            _testFolder,
            "Belgeler");

        Directory.CreateDirectory(documentsFolder);

        var file = CreateTestFile("rapor.pdf");

        var result = _service.MoveFileWithDetails(
            file,
            OrganizationMode.SelectedFolder);

        var createdFolder = Assert.Single(
            result.CreatedDirectories);

        string expectedFolder = Path.Combine(
            documentsFolder,
            "PDF");

        Assert.Equal(
            expectedFolder,
            createdFolder.DirectoryPath);

        Assert.True(Directory.Exists(documentsFolder));

        Assert.True(File.Exists(result.DestinationPath));
    }

    // Test tamamlandığında geçici dosyaları temizler.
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

            Directory.Delete(_testFolder, recursive: true);
        }
    }
}