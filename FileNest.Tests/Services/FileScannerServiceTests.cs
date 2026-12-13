using System;
using System.IO;
using System.Threading.Tasks;
using FileNest.Services;
using Xunit;

namespace FileNest.Tests.Services;

public class FileScannerServiceTests : IDisposable
{
    private readonly FileScannerService _scanner = new();

    private readonly string _testFolder;

    // Her test için bağımsız bir geçici klasör oluşturur.
    public FileScannerServiceTests()
    {
        _testFolder = Directory.CreateTempSubdirectory(
            "FileNest_ScannerTests_").FullName;
    }

    // Boş klasör tarandığında boş liste dönmelidir.
    [Fact]
    public async Task ScanAsync_EmptyFolder_ReturnsEmptyList()
    {
        var result = await _scanner.ScanAsync(_testFolder);

        Assert.Empty(result);
    }

    // Klasördeki bütün normal dosyalar bulunmalıdır.
    [Fact]
    public async Task ScanAsync_MultipleFiles_ReturnsAllFiles()
    {
        // Arrange
        File.WriteAllText(
            Path.Combine(_testFolder, "belge.pdf"), "PDF");

        File.WriteAllText(
            Path.Combine(_testFolder, "notlar.txt"), "Test");

        File.WriteAllText(
            Path.Combine(_testFolder, "fotograf.jpg"), "JPG");

        // Act
        var result = await _scanner.ScanAsync(_testFolder);

        // Assert
        Assert.Equal(3, result.Count);

        Assert.Contains(result, file => file.Name == "belge.pdf");
        Assert.Contains(result, file => file.Name == "notlar.txt");
        Assert.Contains(result, file => file.Name == "fotograf.jpg");
    }

    // Alt klasörlerin içerisindeki dosyalar taranmamalıdır.
    [Fact]
    public async Task ScanAsync_Subfolder_IgnoresNestedFiles()
    {
        string subfolder = Path.Combine(_testFolder, "AltKlasor");

        Directory.CreateDirectory(subfolder);

        File.WriteAllText(
            Path.Combine(_testFolder, "ana.txt"), "Ana dosya");

        File.WriteAllText(
            Path.Combine(subfolder, "alt.txt"), "Alt dosya");

        var result = await _scanner.ScanAsync(_testFolder);

        var file = Assert.Single(result);

        Assert.Equal("ana.txt", file.Name);
    }

    // Gizli dosyalar tarama sonuçlarına dahil edilmemelidir.
    [Fact]
    public async Task ScanAsync_HiddenFile_IgnoresHiddenFile()
    {
        string hiddenFile = Path.Combine(_testFolder, "gizli.txt");

        File.WriteAllText(hiddenFile, "Gizli dosya");

        File.SetAttributes(hiddenFile, FileAttributes.Hidden);

        File.WriteAllText(
            Path.Combine(_testFolder, "normal.txt"), "Normal dosya");

        var result = await _scanner.ScanAsync(_testFolder);

        var file = Assert.Single(result);

        Assert.Equal("normal.txt", file.Name);
    }

    // Sistem dosyaları tarama sonuçlarına dahil edilmemelidir.
    [Fact]
    public async Task ScanAsync_SystemFile_IgnoresSystemFile()
    {
        string systemFile = Path.Combine(_testFolder, "sistem.txt");

        File.WriteAllText(systemFile, "Test dosyası");

        File.SetAttributes(systemFile, FileAttributes.System);

        File.WriteAllText(
            Path.Combine(_testFolder, "normal.txt"), "Normal dosya");

        var result = await _scanner.ScanAsync(_testFolder);

        var file = Assert.Single(result);

        Assert.Equal("normal.txt", file.Name);
    }

    // Uzantısız dosyalar da taranabilmelidir.
    [Fact]
    public async Task ScanAsync_FileWithoutExtension_ReturnsFile()
    {
        File.WriteAllText(
            Path.Combine(_testFolder, "BENIOKU"), "Test");

        var result = await _scanner.ScanAsync(_testFolder);

        var file = Assert.Single(result);

        Assert.Equal("BENIOKU", file.Name);
    }

    // Türkçe karakter içeren dosya isimleri korunmalıdır.
    [Fact]
    public async Task ScanAsync_TurkishCharacters_PreservesFileName()
    {
        string fileName = "öğrenci_çalışması_şüİı.txt";

        File.WriteAllText(
            Path.Combine(_testFolder, fileName), "Test");

        var result = await _scanner.ScanAsync(_testFolder);

        var file = Assert.Single(result);

        Assert.Equal(fileName, file.Name);
    }

    // Dosya boyutu doğru okunmalıdır.
    [Fact]
    public async Task ScanAsync_FileWithContent_ReturnsCorrectSize()
    {
        string filePath = Path.Combine(_testFolder, "boyut.txt");

        byte[] content = new byte[2048];

        File.WriteAllBytes(filePath, content);

        var result = await _scanner.ScanAsync(_testFolder);

        var file = Assert.Single(result);

        Assert.Equal(2048L, file.Length);
    }

    // Var olmayan klasör tarandığında uygun hata oluşmalıdır.
    [Fact]
    public async Task ScanAsync_MissingFolder_ThrowsDirectoryNotFoundException()
    {
        string missingFolder = Path.Combine(
            _testFolder,
            "OlmayanKlasor");

        await Assert.ThrowsAsync<DirectoryNotFoundException>(
            () => _scanner.ScanAsync(missingFolder));
    }

    // Test tamamlandığında oluşturulan geçici dosyaları temizler.
    public void Dispose()
    {
        if (Directory.Exists(_testFolder))
        {
            foreach (var file in Directory.EnumerateFiles(
                _testFolder,
                "*",
                SearchOption.AllDirectories))
            {
                File.SetAttributes(file, FileAttributes.Normal);
            }

            Directory.Delete(_testFolder, recursive: true);
        }
    }
}