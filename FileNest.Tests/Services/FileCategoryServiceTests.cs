using System.IO;
using FileNest.Services;
using Xunit;

namespace FileNest.Tests.Services;

public class FileCategoryServiceTests
{
    // Belge dosyalarının doğru kategoriye ve alt klasöre
    // yönlendirildiğini kontrol eder.
    [Theory]
    [InlineData("rapor.pdf", "PDF")]
    [InlineData("belge.doc", "Word")]
    [InlineData("belge.docx", "Word")]
    [InlineData("tablo.xls", "Excel")]
    [InlineData("tablo.xlsx", "Excel")]
    [InlineData("sunum.ppt", "PowerPoint")]
    [InlineData("sunum.pptx", "PowerPoint")]
    [InlineData("notlar.txt", "Metin")]
    [InlineData("veriler.csv", "CSV")]
    public void Classify_DocumentFile_ReturnsCorrectSubfolder(
        string fileName,
        string expectedSubfolder)
    {
        // Arrange
        string expectedFolder = Path.Combine(
            "Belgeler",
            expectedSubfolder);

        // Act
        var result = FileCategoryService.Classify(fileName);

        // Assert
        Assert.Equal("Belgeler", result.Category);
        Assert.Equal(expectedFolder, result.TargetFolder);
    }

    // Görsel dosyalarının doğru sınıflandırılmasını kontrol eder.
    [Theory]
    [InlineData("fotograf.jpg")]
    [InlineData("fotograf.jpeg")]
    [InlineData("resim.png")]
    [InlineData("animasyon.gif")]
    [InlineData("resim.webp")]
    [InlineData("resim.bmp")]
    [InlineData("logo.svg")]
    public void Classify_ImageFile_ReturnsImagesCategory(
        string fileName)
    {
        var result = FileCategoryService.Classify(fileName);

        Assert.Equal("Görseller", result.Category);
        Assert.Equal("Görseller", result.TargetFolder);
    }

    // Video dosyalarının doğru sınıflandırılmasını kontrol eder.
    [Theory]
    [InlineData("video.mp4")]
    [InlineData("film.mkv")]
    [InlineData("video.avi")]
    [InlineData("kayit.mov")]
    [InlineData("video.webm")]
    public void Classify_VideoFile_ReturnsVideosCategory(
        string fileName)
    {
        var result = FileCategoryService.Classify(fileName);

        Assert.Equal("Videolar", result.Category);
        Assert.Equal("Videolar", result.TargetFolder);
    }

    // Ses dosyalarının doğru sınıflandırılmasını kontrol eder.
    [Theory]
    [InlineData("muzik.mp3")]
    [InlineData("ses.wav")]
    [InlineData("muzik.flac")]
    [InlineData("kayit.m4a")]
    [InlineData("ses.ogg")]
    public void Classify_AudioFile_ReturnsAudioCategory(
        string fileName)
    {
        var result = FileCategoryService.Classify(fileName);

        Assert.Equal("Sesler", result.Category);
        Assert.Equal("Sesler", result.TargetFolder);
    }

    // Arşiv dosyalarının doğru sınıflandırılmasını kontrol eder.
    [Theory]
    [InlineData("arsiv.zip")]
    [InlineData("arsiv.rar")]
    [InlineData("yedek.7z")]
    [InlineData("arsiv.tar")]
    [InlineData("yedek.gz")]
    public void Classify_ArchiveFile_ReturnsArchivesCategory(
        string fileName)
    {
        var result = FileCategoryService.Classify(fileName);

        Assert.Equal("Arşivler", result.Category);
        Assert.Equal("Arşivler", result.TargetFolder);
    }

    // Kurulum dosyalarının doğru sınıflandırılmasını kontrol eder.
    [Theory]
    [InlineData("setup.exe")]
    [InlineData("installer.msi")]
    public void Classify_InstallerFile_ReturnsInstallersCategory(
        string fileName)
    {
        var result = FileCategoryService.Classify(fileName);

        Assert.Equal("Kurulum Dosyaları", result.Category);
        Assert.Equal("Kurulum Dosyaları", result.TargetFolder);
    }

    // Büyük harfli uzantıların tanınmasını kontrol eder.
    [Fact]
    public void Classify_UppercaseExtension_ReturnsCorrectCategory()
    {
        var result = FileCategoryService.Classify("RAPOR.PDF");

        Assert.Equal("Belgeler", result.Category);

        Assert.Equal(
            Path.Combine("Belgeler", "PDF"),
            result.TargetFolder);
    }

    // Büyük ve küçük harflerin birlikte kullanıldığı uzantıları kontrol eder.
    [Fact]
    public void Classify_MixedCaseExtension_ReturnsCorrectCategory()
    {
        var result = FileCategoryService.Classify("Fotograf.JpEg");

        Assert.Equal("Görseller", result.Category);
        Assert.Equal("Görseller", result.TargetFolder);
    }

    // Uzantısız dosyaların Diğer kategorisine alınmasını kontrol eder.
    [Fact]
    public void Classify_FileWithoutExtension_ReturnsOtherCategory()
    {
        var result = FileCategoryService.Classify("BENIOKU");

        Assert.Equal("Diğer", result.Category);
        Assert.Equal("Diğer", result.TargetFolder);
    }

    // Tanımlanmayan uzantıların Diğer kategorisine alınmasını kontrol eder.
    [Fact]
    public void Classify_UnknownExtension_ReturnsOtherCategory()
    {
        var result = FileCategoryService.Classify("dosya.xyz");

        Assert.Equal("Diğer", result.Category);
        Assert.Equal("Diğer", result.TargetFolder);
    }

    // Birden fazla nokta içeren dosyalarda son uzantının
    // dikkate alındığını kontrol eder.
    [Fact]
    public void Classify_MultipleDots_UsesLastExtension()
    {
        var result = FileCategoryService.Classify(
            "proje.rapor.final.pdf");

        Assert.Equal("Belgeler", result.Category);

        Assert.Equal(
            Path.Combine("Belgeler", "PDF"),
            result.TargetFolder);
    }
}