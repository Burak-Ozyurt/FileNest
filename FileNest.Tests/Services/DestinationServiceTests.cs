using System;
using System.IO;
using FileNest.Models;
using FileNest.Services;
using Xunit;

namespace FileNest.Tests.Services;

public class DestinationServiceTests
{
    private readonly DestinationService _service = new();

    private readonly string _sourceFolder =
        Path.Combine(Path.GetTempPath(), "FileNest_Test");

    // Seçilen klasör modunda belgelerin doğru alt klasöre
    // yönlendirilmesini kontrol eder.
    [Fact]
    public void GetDestinationFolder_SelectedFolder_PdfReturnsCorrectPath()
    {
        string expected = Path.Combine(
            _sourceFolder,
            "Belgeler",
            "PDF");

        string result = _service.GetDestinationFolder(
            _sourceFolder,
            "rapor.pdf",
            OrganizationMode.SelectedFolder);

        Assert.Equal(expected, result);
    }

    // Görseller seçilen klasörün altında saklanmalıdır.
    [Fact]
    public void GetDestinationFolder_SelectedFolder_ImageReturnsCorrectPath()
    {
        string expected = Path.Combine(
            _sourceFolder,
            "Görseller");

        string result = _service.GetDestinationFolder(
            _sourceFolder,
            "fotograf.jpg",
            OrganizationMode.SelectedFolder);

        Assert.Equal(expected, result);
    }

    // PDF dosyaları Windows Belgeler klasörünün
    // PDF alt klasörüne yönlendirilmelidir.
    [Fact]
    public void GetDestinationFolder_WindowsFolders_PdfReturnsDocumentsPath()
    {
        string documents = Environment.GetFolderPath(
            Environment.SpecialFolder.MyDocuments);

        string expected = Path.Combine(documents, "PDF");

        string result = _service.GetDestinationFolder(
            _sourceFolder,
            "rapor.pdf",
            OrganizationMode.WindowsFolders);

        Assert.Equal(expected, result);
    }

    // Görseller Windows Resimler klasörüne yönlendirilmelidir.
    [Fact]
    public void GetDestinationFolder_WindowsFolders_ImageReturnsPicturesPath()
    {
        string expected = Environment.GetFolderPath(
            Environment.SpecialFolder.MyPictures);

        string result = _service.GetDestinationFolder(
            _sourceFolder,
            "fotograf.png",
            OrganizationMode.WindowsFolders);

        Assert.Equal(expected, result);
    }

    // Videolar Windows Videolar klasörüne yönlendirilmelidir.
    [Fact]
    public void GetDestinationFolder_WindowsFolders_VideoReturnsVideosPath()
    {
        string expected = Environment.GetFolderPath(
            Environment.SpecialFolder.MyVideos);

        string result = _service.GetDestinationFolder(
            _sourceFolder,
            "video.mp4",
            OrganizationMode.WindowsFolders);

        Assert.Equal(expected, result);
    }

    // Ses dosyaları Windows Müzikler klasörüne yönlendirilmelidir.
    [Fact]
    public void GetDestinationFolder_WindowsFolders_AudioReturnsMusicPath()
    {
        string expected = Environment.GetFolderPath(
            Environment.SpecialFolder.MyMusic);

        string result = _service.GetDestinationFolder(
            _sourceFolder,
            "muzik.mp3",
            OrganizationMode.WindowsFolders);

        Assert.Equal(expected, result);
    }

    // İndirilenler altında kullanılan kategori klasörlerinin
    // isimlerini ve tam yol üretildiğini kontrol eder.
    [Theory]
    [InlineData("arsiv.zip", "Arşivler")]
    [InlineData("setup.exe", "Kurulum Dosyaları")]
    [InlineData("bilinmeyen.xyz", "Diğer")]
    public void GetDestinationFolder_WindowsFolders_ReturnsExpectedSubfolder(
        string fileName,
        string expectedSubfolder)
    {
        string result = _service.GetDestinationFolder(
            _sourceFolder,
            fileName,
            OrganizationMode.WindowsFolders);

        Assert.True(Path.IsPathFullyQualified(result));

        Assert.Equal(
            expectedSubfolder,
            Path.GetFileName(result));
    }

    // Geçersiz düzenleme modunun kabul edilmemesini kontrol eder.
    [Fact]
    public void GetDestinationFolder_InvalidMode_ThrowsException()
    {
        var invalidMode = (OrganizationMode)999;

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _service.GetDestinationFolder(
                _sourceFolder,
                "rapor.pdf",
                invalidMode));
    }
}