using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;

namespace FileNest.Models;

public class FilePreviewItem : INotifyPropertyChanged
{
    private bool _isSelected = true;
    private bool _isMoved;
    private bool _isAlreadyAtDestination;
    private string _targetPath;
    private string? _operationStatus;

    public string Name { get; }
    public long Length { get; }
    public string SourcePath { get; }
    public string Category { get; }

    public FilePreviewItem(
        FileInfo file,
        string category,
        string targetFolder)
    {
        Name = file.Name;
        Length = file.Length;
        SourcePath = file.FullName;
        Category = category;

        _targetPath = Path.Combine(targetFolder, file.Name);

        _isAlreadyAtDestination = IsSamePath(
            SourcePath, _targetPath);
    }

    // Düzenleme modu veya gerçek hedef değiştiğinde güncellenir.
    public string TargetPath
    {
        get => _targetPath;
        private set
        {
            if (_targetPath == value) return;

            _targetPath = value;
            Notify();
        }
    }

    public bool IsSelected
    {
        get => _isSelected && CanSelect;
        set
        {
            if (!CanSelect || _isSelected == value) return;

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
            Notify(nameof(IsSelected));
        }
    }

    // Dosyanın zaten hedef konumda olup olmadığını belirtir.
    public bool IsAlreadyAtDestination
    {
        get => _isAlreadyAtDestination;
        private set
        {
            if (_isAlreadyAtDestination == value) return;

            _isAlreadyAtDestination = value;

            Notify();
            Notify(nameof(CanSelect));
            Notify(nameof(IsSelected));
            Notify(nameof(Status));
        }
    }

    public bool CanSelect =>
        !IsMoved && !IsAlreadyAtDestination;

    public string Status =>
        _operationStatus ??
        (IsAlreadyAtDestination
            ? "Zaten hedefte"
            : IsSelected ? "Hazır" : "Seçilmedi");

    // Mod değiştiğinde dosyayı taşımadan önizlemeyi günceller.
    public void UpdateDestination(string targetFolder)
    {
        if (IsMoved) return;

        TargetPath = Path.Combine(targetFolder, Name);

        IsAlreadyAtDestination = IsSamePath(
            SourcePath, TargetPath);

        // Önceki moda ait hata veya atlama mesajını temizle.
        _operationStatus = null;

        Notify(nameof(Status));
    }

    // Windows dosya yollarını büyük/küçük harf farkını
    // dikkate almadan karşılaştırır.
    private static bool IsSamePath(
        string sourcePath,
        string targetPath)
    {
        if (!Path.IsPathFullyQualified(targetPath))
            return false;

        return string.Equals(
            Path.GetFullPath(sourcePath),
            Path.GetFullPath(targetPath),
            StringComparison.OrdinalIgnoreCase);
    }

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

    private void Notify(
        [CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(
            this,
            new PropertyChangedEventArgs(propertyName)
        );
    }
}