using System;
using System.Globalization;
using FileNest.Converters;
using Xunit;

namespace FileNest.Tests.Converters;

public class FileSizeConverterTests
{
    // Dosya boyutlarının doğru birimlere dönüştürülmesini kontrol eder.
    [Theory]
    [InlineData(0L, "0 B")]
    [InlineData(1L, "1 B")]
    [InlineData(512L, "512 B")]
    [InlineData(1023L, "1023 B")]
    [InlineData(1024L, "1 KB")]
    [InlineData(2048L, "2 KB")]
    [InlineData(1048576L, "1 MB")]
    [InlineData(1073741824L, "1 GB")]
    [InlineData(1099511627776L, "1 TB")]
    [InlineData(1125899906842624L, "1 PB")]
    [InlineData(1152921504606846976L, "1 EB")]
    public void FormatSize_ValidBytes_ReturnsCorrectSize(
        long bytes,
        string expected)
    {
        // Act
        string result = FileSizeConverter.FormatSize(bytes);

        // Assert
        Assert.Equal(expected, result);
    }

    // Ondalıklı dosya boyutlarının doğru gösterilmesini kontrol eder.
    [Theory]
    [InlineData(1536L, 1.5, "KB")]
    [InlineData(1572864L, 1.5, "MB")]
    [InlineData(2621440L, 2.5, "MB")]
    [InlineData(1610612736L, 1.5, "GB")]
    public void FormatSize_FractionalBytes_ReturnsCorrectSize(
        long bytes,
        double expectedSize,
        string unit)
    {
        // Bilgisayarın bölgesel sayı biçimini dikkate al.
        string expected =
            $"{expectedSize.ToString("0.##", CultureInfo.CurrentCulture)} {unit}";

        string result = FileSizeConverter.FormatSize(bytes);

        Assert.Equal(expected, result);
    }

    // Negatif dosya boyutlarının kabul edilmediğini kontrol eder.
    [Fact]
    public void FormatSize_NegativeBytes_ThrowsException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => FileSizeConverter.FormatSize(-1));
    }

    // WPF dönüştürücüsünün geçerli değerleri işlemesini kontrol eder.
    [Fact]
    public void Convert_ValidLong_ReturnsFormattedSize()
    {
        var converter = new FileSizeConverter();

        var result = converter.Convert(
            1024L,
            typeof(string),
            null!,
            CultureInfo.CurrentCulture);

        Assert.Equal("1 KB", result);
    }

    // Geçersiz veri türlerinde varsayılan simge gösterilmelidir.
    [Fact]
    public void Convert_InvalidValue_ReturnsPlaceholder()
    {
        var converter = new FileSizeConverter();

        var result = converter.Convert(
            "gecersiz",
            typeof(string),
            null!,
            CultureInfo.CurrentCulture);

        Assert.Equal("—", result);
    }

    // Negatif değerlerin arayüzde güvenli gösterimini kontrol eder.
    [Fact]
    public void Convert_NegativeValue_ReturnsPlaceholder()
    {
        var converter = new FileSizeConverter();

        var result = converter.Convert(
            -1L,
            typeof(string),
            null!,
            CultureInfo.CurrentCulture);

        Assert.Equal("—", result);
    }

    // Ters dönüşümün desteklenmediğini kontrol eder.
    [Fact]
    public void ConvertBack_Always_ThrowsNotSupportedException()
    {
        var converter = new FileSizeConverter();

        Assert.Throws<NotSupportedException>(() =>
            converter.ConvertBack(
                "1 KB",
                typeof(long),
                null!,
                CultureInfo.CurrentCulture));
    }
}