using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;

namespace FileNest.Models;

public class FilePreviewItem : INotifyPropertyChanged
{
    private bool _isSelected = true;
    private bool _isMoved;
    private string _targetPath;
    private string? _operationStatus;

    public string Name { get; }
    public long Length { get; }
    public string SourcePath { get; }
    public string Category { get; }

    public FilePreviewItem(FileInfo file, string category, string targetFolder)
    {
        Name = file.Name;
        Length = file.Length;
        SourcePath = file.FullName;
        Category = category;
        _targetPath = Path.Combine(targetFolder, file.Name);
    }

    // İsim çakışması durumunda gerçek hedef yolu güncelleyebilmek için.
    public string TargetPath
    {
        get => _targetPath;
        set
        {
            if (_targetPath == value) return;

            _targetPath = value;
            Notify();
        }
    }

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value || IsMoved) return;

            _isSelected = value;

            Notify();
            Notify(nameof(Status));
        }
    }

    // Başarıyla taşınan dosyanın tekrar işlenmesini engeller.
    public bool IsMoved
    {
        get => _isMoved;
        private set
        {
            if (_isMoved == value) return;

            _isMoved = value;

            Notify();
            Notify(nameof(CanSelect));
        }
    }

    public bool CanSelect => !IsMoved;

    public string Status =>
        _operationStatus ?? (IsSelected ? "Hazır" : "Seçilmedi");

    public void MarkAsMoving()
    {
        SetOperationStatus("Taşınıyor...");
    }

    public void MarkAsMoved(string actualTargetPath)
    {
        TargetPath = actualTargetPath;
        IsSelected = false;
        IsMoved = true;

        SetOperationStatus("Taşındı");
    }

    public void MarkAsSkipped(string reason)
    {
        SetOperationStatus($"Atlandı: {reason}");
    }

    public void MarkAsFailed(string reason)
    {
        SetOperationStatus($"Hata: {reason}");
    }

    private void SetOperationStatus(string status)
    {
        _operationStatus = status;
        Notify(nameof(Status));
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void Notify([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(
            this,
            new PropertyChangedEventArgs(propertyName)
        );
    }
}