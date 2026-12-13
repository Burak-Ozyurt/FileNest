using System;
using System.IO;
using FileNest.Models;
using Xunit;

namespace FileNest.Tests.Models;

public class FilePreviewItemTests : IDisposable
{
    private readonly string _testFolder;
    private readonly string _sourcePath;
    private readonly string _targetFolder;

    public FilePreviewItemTests()
    {
        _testFolder = Directory.CreateTempSubdirectory(
            "FileNest_PreviewTests_").FullName;

        _sourcePath = Path.Combine(
            _testFolder,
            "belge.txt");

        _targetFolder = Path.Combine(
            _testFolder,
            "Belgeler",
            "Metin");

        File.WriteAllText(_sourcePath, "Test dosyası");
    }

    private FilePreviewItem CreateItem()
    {
        return new FilePreviewItem(
            new FileInfo(_sourcePath),
            "Belgeler",
            _targetFolder);
    }

    // Yeni oluşturulan dosya varsayılan olarak seçili olmalıdır.
    [Fact]
    public void Constructor_ValidFile_InitializesCorrectly()
    {
        var item = CreateItem();

        Assert.Equal("belge.txt", item.Name);

        Assert.Equal("Belgeler", item.Category);

        Assert.Equal(_sourcePath, item.SourcePath);

        Assert.Equal(
            Path.Combine(_targetFolder, "belge.txt"),
            item.TargetPath);

        Assert.Equal(
            new FileInfo(_sourcePath).Length,
            item.Length);

        Assert.True(item.IsSelected);

        Assert.True(item.CanSelect);

        Assert.False(item.IsMoved);

        Assert.False(item.IsAlreadyAtDestination);

        Assert.Equal("Hazır", item.Status);
    }

    // Seçim değiştiğinde durum metni güncellenmelidir.
    [Fact]
    public void IsSelected_SelectionChanges_UpdatesStatus()
    {
        var item = CreateItem();

        item.IsSelected = false;

        Assert.False(item.IsSelected);

        Assert.Equal("Seçilmedi", item.Status);

        item.IsSelected = true;

        Assert.True(item.IsSelected);

        Assert.Equal("Hazır", item.Status);
    }

    // Taşınan dosya tekrar seçilememelidir.
    [Fact]
    public void MarkAsMoved_DisablesSelectionAndUpdatesTarget()
    {
        var item = CreateItem();

        string actualTarget = Path.Combine(
            _targetFolder,
            "belge (1).txt");

        item.MarkAsMoved(actualTarget);

        Assert.True(item.IsMoved);

        Assert.False(item.IsSelected);

        Assert.False(item.CanSelect);

        Assert.Equal("Taşındı", item.Status);

        Assert.Equal(actualTarget, item.TargetPath);

        // Taşınmış dosyayı tekrar seçme girişimi.
        item.IsSelected = true;

        Assert.False(item.IsSelected);
    }

    // Hedefi mevcut konumuyla aynı olan dosya seçilememelidir.
    [Fact]
    public void UpdateDestination_SameLocation_DisablesSelection()
    {
        var item = CreateItem();

        item.UpdateDestination(_testFolder);

        Assert.True(item.IsAlreadyAtDestination);

        Assert.False(item.CanSelect);

        Assert.False(item.IsSelected);

        Assert.Equal("Zaten hedefte", item.Status);

        // Hedef değiştiğinde dosya tekrar seçilebilir olmalıdır.
        item.UpdateDestination(_targetFolder);

        Assert.False(item.IsAlreadyAtDestination);

        Assert.True(item.CanSelect);

        Assert.True(item.IsSelected);

        Assert.Equal("Hazır", item.Status);
    }

    // İşlem durumları doğru metinlerle gösterilmelidir.
    [Fact]
    public void OperationStatus_Changes_ReturnsCorrectMessages()
    {
        var item = CreateItem();

        item.MarkAsMoving();

        Assert.Equal("Taşınıyor...", item.Status);

        item.MarkAsSkipped("Dosya bulunamadı.");

        Assert.Equal(
            "Atlandı: Dosya bulunamadı.",
            item.Status);

        item.MarkAsFailed("Erişim izni yok.");

        Assert.Equal(
            "Hata: Erişim izni yok.",
            item.Status);

        Assert.False(item.IsMoved);

        Assert.True(item.CanSelect);
    }

    // Seçim değiştiğinde WPF arayüzüne bildirim gönderilmelidir.
    [Fact]
    public void IsSelected_Changed_RaisesPropertyChangedEvent()
    {
        var item = CreateItem();

        bool selectionChanged = false;
        bool statusChanged = false;

        item.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(FilePreviewItem.IsSelected))
            {
                selectionChanged = true;
            }

            if (e.PropertyName == nameof(FilePreviewItem.Status))
            {
                statusChanged = true;
            }
        };

        item.IsSelected = false;

        Assert.True(selectionChanged);

        Assert.True(statusChanged);
    }

    public void Dispose()
    {
        if (Directory.Exists(_testFolder))
        {
            Directory.Delete(_testFolder, recursive: true);
        }
    }
}