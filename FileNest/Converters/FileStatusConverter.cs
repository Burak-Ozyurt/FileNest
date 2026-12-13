using System;
using System.Globalization;
using System.Windows.Data;

namespace FileNest.Converters;

public class FileStatusConverter : IValueConverter
{
    // Ayrıntılı durum mesajlarını ortak durum türlerine dönüştürür.
    public object Convert(
        object value,
        Type targetType,
        object parameter,
        CultureInfo culture)
    {
        if (value is not string status)
            return "Unknown";

        if (status.StartsWith("Hata:", StringComparison.Ordinal))
            return "Error";

        if (status.StartsWith("Atlandı:", StringComparison.Ordinal))
            return "Skipped";

        return status switch
        {
            "Hazır" => "Ready",
            "Taşındı" => "Moved",
            "Taşınıyor..." => "Moving",
            "Zaten hedefte" => "AlreadyAtDestination",
            "Seçilmedi" => "NotSelected",
            _ => "Unknown"
        };
    }

    public object ConvertBack(
        object value,
        Type targetType,
        object parameter,
        CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}