using System.Collections.Generic;

namespace FileNest.Models;

// Başarılı bir dosya taşıma işleminin sonucunu temsil eder.
public sealed record FileMoveResult(
    string DestinationPath,
    IReadOnlyList<CreatedDirectoryRecord> CreatedDirectories
);