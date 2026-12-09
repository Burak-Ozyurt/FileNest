using System.ComponentModel;
using System.IO;

namespace FileNest.Models;

public class FilePreviewItem : INotifyPropertyChanged
{
    private bool _isSelected = true;

    public string Name { get; }
    public long Length { get; }
    public string SourcePath { get; }
    public string Category { get; }
    public string TargetPath { get; }

    public FilePreviewItem(FileInfo file, string category, string targetFolder)
    {
        Name = file.Name;
        Length = file.Length;
        SourcePath = file.FullName;
        Category = category;
        TargetPath = Path.Combine(targetFolder, file.Name);
    }

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value) return;

            _isSelected = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Status)));
        }
    }

    public string Status => IsSelected ? "Hazır" : "Seçilmedi";

    public event PropertyChangedEventHandler? PropertyChanged;
}