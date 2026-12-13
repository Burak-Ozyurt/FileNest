using System;
using System.Globalization;
using FileNest.Converters;
using Xunit;

namespace FileNest.Tests.Converters;

public class FileStatusConverterTests
{
    private readonly FileStatusConverter _converter = new();

    // Tanımlı dosya durumlarının doğru etiketlere
    // dönüştürülmesini kontrol eder.
    [Theory]
    [InlineData("Hazır", "Ready")]
    [InlineData("Taşındı", "Moved")]
    [InlineData("Taşınıyor...", "Moving")]
    [InlineData("Zaten hedefte", "AlreadyAtDestination")]
    [InlineData("Seçilmedi", "NotSelected")]
    public void Convert_KnownStatus_ReturnsCorrectStatus(
        string status,
        string expected)
    {
        var result = _converter.Convert(
            status,
            typeof(string),
            null!,
            CultureInfo.CurrentCulture);

        Assert.Equal(expected, result);
    }

    // Farklı hata mesajlarının Error olarak
    // sınıflandırılmasını kontrol eder.
    [Theory]
    [InlineData("Hata: Dosya bulunamadı.")]
    [InlineData("Hata: Erişim izni yok.")]
    [InlineData("Hata: Dosya başka bir uygulama tarafından kullanılıyor.")]
    public void Convert_ErrorMessage_ReturnsError(string status)
    {
        var result = _converter.Convert(
            status,
            typeof(string),
            null!,
            CultureInfo.CurrentCulture);

        Assert.Equal("Error", result);
    }

    // Atlanan dosyaların doğru sınıflandırılmasını kontrol eder.
    [Theory]
    [InlineData("Atlandı: Dosya bulunamadı.")]
    [InlineData("Atlandı: Klasör bulunamadı.")]
    public void Convert_SkippedMessage_ReturnsSkipped(string status)
    {
        var result = _converter.Convert(
            status,
            typeof(string),
            null!,
            CultureInfo.CurrentCulture);

        Assert.Equal("Skipped", result);
    }

    // Tanımlanmamış durumların güvenli şekilde
    // karşılanmasını kontrol eder.
    [Theory]
    [InlineData("")]
    [InlineData("Bilinmeyen durum")]
    [InlineData("   ")]
    public void Convert_UnknownStatus_ReturnsUnknown(string status)
    {
        var result = _converter.Convert(
            status,
            typeof(string),
            null!,
            CultureInfo.CurrentCulture);

        Assert.Equal("Unknown", result);
    }

    [Fact]
    public void Convert_NullValue_ReturnsUnknown()
    {
        var result = _converter.Convert(
            null!,
            typeof(string),
            null!,
            CultureInfo.CurrentCulture);

        Assert.Equal("Unknown", result);
    }

    [Fact]
    public void Convert_NonStringValue_ReturnsUnknown()
    {
        var result = _converter.Convert(
            123,
            typeof(string),
            null!,
            CultureInfo.CurrentCulture);

        Assert.Equal("Unknown", result);
    }

    [Fact]
    public void ConvertBack_Always_ThrowsNotSupportedException()
    {
        Assert.Throws<NotSupportedException>(() =>
            _converter.ConvertBack(
                "Ready",
                typeof(string),
                null!,
                CultureInfo.CurrentCulture));
    }
}