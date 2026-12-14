using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using FileNest.Models;
using FileNest.Services;
using FileNest.ViewModels;
using Xunit;

namespace FileNest.Tests.ViewModels;

public class MainViewModelTests
{
    [Fact]
    public async Task OrganizeAsync_ShouldCreateExactlyOneRecordPerMovedFile()
    {
        // Arrange
        string testRoot = Path.Combine(
            Path.GetTempPath(),
            $"FileNestTests_{Guid.NewGuid():N}");

        string sourceFolder = Path.Combine(testRoot, "Source");
        string logFolder = Path.Combine(testRoot, "Logs");

        Directory.CreateDirectory(sourceFolder);

        try
        {
            string[] fileNames =
            {
                "belge.pdf",
                "notlar.txt",
                "fotograf.jpg",
                "video.mp4"
            };

            foreach (string fileName in fileNames)
            {
                await File.WriteAllTextAsync(
                    Path.Combine(sourceFolder, fileName),
                    "FileNest test dosyası");
            }

            var logService = new OperationLogService(logFolder);

            var viewModel = new MainViewModel(logService)
            {
                SelectedFolderPath = sourceFolder
            };

            await viewModel.ScanAsync();

            viewModel.SelectAll();

            Assert.Equal(4, viewModel.Files.Count);
            Assert.True(viewModel.CanOrganize);

            // Act
            await viewModel.OrganizeAsync();

            var records = await logService.LoadAsync();

            // Assert
            // Her dosya için yalnızca bir kayıt bulunmalı.
            Assert.Equal(fileNames.Length, records.Count);

            // Bütün kayıtlar aynı oturuma ait olmalı.
            Assert.Single(records.Select(
                record => record.SessionId).Distinct());

            // Her dosyanın işlem kaydını ayrı ayrı doğrula.
            foreach (string fileName in fileNames)
            {
                string originalPath = Path.Combine(
                    sourceFolder,
                    fileName);

                var record = Assert.Single(
                    records,
                    item => item.OriginalPath == originalPath);

                Assert.Equal(
                    FileOperationStatus.Moved,
                    record.Status);

                Assert.Equal(
                    OrganizationMode.SelectedFolder,
                    record.OrganizationMode);

                Assert.False(File.Exists(originalPath));
                Assert.True(File.Exists(record.NewPath));

                Assert.Null(record.UndoTime);
            }
        }
        finally
        {
            // Yalnızca bu testin oluşturduğu geçici alanı temizle.
            if (Directory.Exists(testRoot))
            {
                Directory.Delete(testRoot, recursive: true);
            }
        }
    }
}