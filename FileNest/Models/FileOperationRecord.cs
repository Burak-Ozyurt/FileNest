using System;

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

    // Dosyanın taşınmadan önceki tam yolu.
    public required string OriginalPath { get; init; }

    // İsim çakışması çözüldükten sonraki gerçek hedef yolu.
    public required string NewPath { get; init; }

    public required DateTimeOffset OperationTime { get; init; }

    public required FileOperationStatus Status { get; set; }

    // Dosya geri alınana kadar boş kalır.
    public DateTimeOffset? UndoTime { get; set; }
}