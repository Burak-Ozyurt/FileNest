namespace FileNest.Models;

// FileNest tarafından oluşturulan klasörün kimlik bilgilerini saklar.
public sealed record CreatedDirectoryRecord
{
    // Oluşturulan klasörün tam yolu.
    public required string DirectoryPath { get; init; }

    // Klasörün bulunduğu disk biriminin seri numarası.
    public required uint VolumeSerialNumber { get; init; }

    // Windows dosya sistemindeki klasör kimliği.
    public required ulong FileId { get; init; }

    // Klasörün oluşturulma zamanı.
    public required long CreationTimeUtcTicks { get; init; }
}