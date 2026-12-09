using System.IO;

namespace FileNest.Services;

public static class FileCategoryService
{
    public static (string Category, string TargetFolder) Classify(string fileName)
    {
        string extension = Path.GetExtension(fileName).ToLowerInvariant();

        return extension switch
        {
            ".pdf" => Document("PDF"),
            ".doc" or ".docx" => Document("Word"),
            ".xls" or ".xlsx" => Document("Excel"),
            ".ppt" or ".pptx" => Document("PowerPoint"),
            ".txt" => Document("Metin"),
            ".csv" => Document("CSV"),

            ".jpg" or ".jpeg" or ".png" or ".gif" or ".webp" or ".bmp" or ".svg"
                => ("Görseller", "Görseller"),

            ".mp4" or ".mkv" or ".avi" or ".mov" or ".webm"
                => ("Videolar", "Videolar"),

            ".mp3" or ".wav" or ".flac" or ".m4a" or ".ogg"
                => ("Sesler", "Sesler"),

            ".zip" or ".rar" or ".7z" or ".tar" or ".gz"
                => ("Arşivler", "Arşivler"),

            ".exe" or ".msi"
                => ("Kurulum Dosyaları", "Kurulum Dosyaları"),

            _ => ("Diğer", "Diğer")
        };
    }

    private static (string Category, string TargetFolder) Document(string subfolder)
    {
        return ("Belgeler", Path.Combine("Belgeler", subfolder));
    }
}