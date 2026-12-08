using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace FileNest.Services;

public class FileScannerService
{
    public Task<List<FileInfo>> ScanAsync(string folderPath)
    {
        return Task.Run(() =>
        {
            var options = new EnumerationOptions
            {
                RecurseSubdirectories = false,
                AttributesToSkip = FileAttributes.Hidden | FileAttributes.System,
                IgnoreInaccessible = false
            };

            var folder = new DirectoryInfo(folderPath);
            return new List<FileInfo>(folder.EnumerateFiles("*", options));
        });
    }
}