using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using FileNest.Models;

namespace FileNest.Services;

public class OperationLogService
{
    private readonly string _logDirectory;
    private readonly string _logFilePath;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,

        Converters =
        {
            new JsonStringEnumConverter(allowIntegerValues: false)
        }
    };

    // Uygulama normal çalışırken varsayılan kayıt klasörünü kullanır.
    public OperationLogService()
        : this(GetDefaultLogDirectory())
    {
    }

    // Testlerde bağımsız bir kayıt klasörü kullanılabilmesini sağlar.
    public OperationLogService(string logDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(logDirectory);

        _logDirectory = Path.GetFullPath(logDirectory);

        _logFilePath = Path.Combine(
            _logDirectory,
            "operations.json");
    }

    private static string GetDefaultLogDirectory()
    {
        string localAppData = Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData);

        if (string.IsNullOrWhiteSpace(localAppData))
        {
            throw new InvalidOperationException(
                "Uygulama veri klasörü bulunamadı.");
        }

        return Path.Combine(localAppData, "FileNest");
    }

    public async Task SaveAsync(
        IReadOnlyList<FileOperationRecord> records)
    {
        Directory.CreateDirectory(_logDirectory);

        // Yazma yarıda kesilirse mevcut kayıtları koru.
        string tempPath = Path.Combine(
            _logDirectory,
            $"{Guid.NewGuid():N}.tmp");

        try
        {
            await using (var stream = new FileStream(
                tempPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 4096,
                useAsync: true))
            {
                await JsonSerializer.SerializeAsync(
                    stream,
                    records,
                    JsonOptions);

                await stream.FlushAsync();
            }

            // Geçici dosya başarıyla yazıldıktan sonra kaydı güncelle.
            File.Move(
                tempPath,
                _logFilePath,
                overwrite: true);
        }
        finally
        {
            // Yalnızca uygulamanın oluşturduğu geçici dosyayı temizle.
            try
            {
                File.Delete(tempPath);
            }
            catch (IOException)
            {
                // Geçici dosya temizlenemese de asıl hatayı koru.
            }
            catch (UnauthorizedAccessException)
            {
                // Temizlik hatası kayıt sonucunu değiştirmesin.
            }
        }
    }

    public async Task<List<FileOperationRecord>> LoadAsync()
    {
        try
        {
            await using var stream = new FileStream(
                _logFilePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                bufferSize: 4096,
                useAsync: true);

            var records = await JsonSerializer
                .DeserializeAsync<List<FileOperationRecord>>(
                    stream,
                    JsonOptions);

            if (records is null)
            {
                throw new InvalidDataException(
                    "İşlem kayıtları geçersiz.");
            }

            return records;
        }
        catch (FileNotFoundException)
        {
            return new List<FileOperationRecord>();
        }
        catch (DirectoryNotFoundException)
        {
            return new List<FileOperationRecord>();
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException(
                "İşlem kayıt dosyası bozuk veya geçersiz.",
                ex);
        }
    }
}