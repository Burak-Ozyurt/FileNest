using System;
using System.Globalization;
using System.Windows.Data;

namespace FileNest.Converters;

public class FileSizeConverter : IValueConverter
{
    private static readonly string[] Units =
    {
        "B", "KB", "MB", "GB", "TB", "PB", "EB"
    };

    // Bayt değerini okunabilir dosya boyutuna dönüştürür.
    public static string FormatSize(long bytes)
    {
        if (bytes < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(bytes));
        }

        double size = bytes;
        int unitIndex = 0;

        while (size >= 1024 && unitIndex < Units.Length - 1)
        {
            size /= 1024;
            unitIndex++;
        }

        return $"{size:0.##} {Units[unitIndex]}";
    }

    // WPF veri bağlama sırasında bu metodu çağırır.
    public object Convert(
        object value,
        Type targetType,
        object parameter,
        CultureInfo culture)
    {
        if (value is long bytes && bytes >= 0)
        {
            return FormatSize(bytes);
        }

        return "—";
    }

    // Dosya boyutları yalnızca görüntülendiği için
    // ters dönüşüme ihtiyaç duymuyoruz.
    public object ConvertBack(
        object value,
        Type targetType,
        object parameter,
        CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}