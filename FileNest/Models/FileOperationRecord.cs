using System;
using System.Collections.Generic;

namespace FileNest.Models;

public enum FileOperationStatus
{
    Moved,
    Undone
}

public class FileOperationRecord
{
    // Aynı düzenleme işlemindeki dosyaları gruplandırır.
    public required Guid SessionId { get; init; }

    // Eski JSON kayıtlarıyla uyumluluğu korumak için
    // varsayılan olarak seçilen klasör modunu kullan.
    public OrganizationMode OrganizationMode { get; init; }
        = OrganizationMode.SelectedFolder;

    // Dosyanın taşınmadan önceki tam yolu.
    public required string OriginalPath { get; init; }

    // İsim çakışması çözüldükten sonraki gerçek hedef yolu.
    public required string NewPath { get; init; }

    // Yalnızca bu taşıma sırasında FileNest tarafından
    // oluşturulan klasörlerin bilgilerini saklar.
    public IReadOnlyList<CreatedDirectoryRecord> CreatedDirectories
    {
        get;
        init;
    } = Array.Empty<CreatedDirectoryRecord>();

    public required DateTimeOffset OperationTime { get; init; }

    public required FileOperationStatus Status { get; set; }

    // Dosya geri alınana kadar boş kalır.
    public DateTimeOffset? UndoTime { get; set; }
}