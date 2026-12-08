using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;
using FileSorter.App;
using System.IO.Abstractions.TestingHelpers;
using static FileSorter.App.FolderCleanupService;

namespace FileSorter.Tests
{
    public class FolderCleanupServiceTests
    {
        private readonly MockFileSystem _mockFileSystem = new MockFileSystem();

        private sealed class FixedTimeProvider(DateTimeOffset fixedUtcNow) : TimeProvider
        {
            public override DateTimeOffset GetUtcNow() => fixedUtcNow;
        }
        

        private FolderCleanupService CreateService(DateTimeOffset? currentTime = null)
        {
            var wrappedOptions = Options.Create(new OrganizerOptions
            {
                TargetFolder = "/test",
                DeleteInstallersOlderThanDays = 30,
                InstallerExtensions = new List<string> { ".exe", ".msi", ".dmg" },
                CategoryMappings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    { ".jpg", "Images" },
                    { ".png", "Images" },
                    { ".mp4", "Videos" },
                    { ".mkv", "Videos" },
                    { ".pdf", "Documents" }
                }
            });

            var timeProvider = new FixedTimeProvider(currentTime ?? DateTimeOffset.UtcNow);
            return new FolderCleanupService(wrappedOptions, _mockFileSystem, timeProvider, NullLogger<FolderCleanupService>.Instance);

        }

        [Fact]
        public void Organize_MovesFilesToMappedCategoriesAndOthers()
        {
            var service = CreateService(); 
            _mockFileSystem.AddFile("/test/kuva.jpg", new MockFileData("test"));
            _mockFileSystem.AddFile("/test/lasku.pdf", new MockFileData("test"));
            _mockFileSystem.AddFile("/test/tuntematon.xyz", new MockFileData("test"));    

            var summary = service.Organize();

            Assert.True(_mockFileSystem.File.Exists("/test/Images/kuva.jpg"));
            Assert.True(_mockFileSystem.File.Exists("/test/Documents/lasku.pdf"));
            Assert.True(_mockFileSystem.File.Exists("/test/Others/tuntematon.xyz"));

            Assert.False(_mockFileSystem.File.Exists("/test/kuva.jpg"));
            Assert.False(_mockFileSystem.File.Exists("/test/lasku.pdf"));
            Assert.False(_mockFileSystem.File.Exists("/test/tuntematon.xyz"));

            Assert.Equal(3, summary.MovedFiles);
            
        }
        
        [Fact]
        public void Organize_DeletesOnlyInstallersOlderThanThreshold()
        {
            // 1. ARRANGE
            var fixedNow = new DateTimeOffset(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);
            var service = CreateService(fixedNow);

            // Lisätään 35 päivää vanha asennustiedosto (pitää poistua, koska raja on 30 pv)
            _mockFileSystem.AddFile("/test/vanha_ohjelma.dmg", new MockFileData("installer"));
            _mockFileSystem.File.SetLastWriteTimeUtc(
                "/test/vanha_ohjelma.dmg",
                fixedNow.UtcDateTime.AddDays(-35));

            // Lisätään 5 päivää vanha asennustiedosto (ei saa poistua, siirtyy Others-kansioon)
            _mockFileSystem.AddFile("/test/tuore_ohjelma.dmg", new MockFileData("installer"));
            _mockFileSystem.File.SetLastWriteTimeUtc(
                "/test/tuore_ohjelma.dmg",
                fixedNow.UtcDateTime.AddDays(-5));

            // 2. ACT
            var summary = service.Organize();

            // 3. ASSERT
            Assert.False(_mockFileSystem.File.Exists("/test/vanha_ohjelma.dmg"));
            Assert.False(_mockFileSystem.File.Exists("/test/Others/vanha_ohjelma.dmg"));

            Assert.True(_mockFileSystem.File.Exists("/test/Others/tuore_ohjelma.dmg"));

            Assert.Equal(1, summary.DeletedInstallers);
            Assert.Equal(1, summary.MovedFiles);
        }

        [Fact]
        public void Organize_RenamesFile_WhenDestinationFileAlreadyExists()
        {
            // 1. ARRANGE
            var fixedNow = new DateTimeOffset(2026, 12, 8, 14, 30, 0, TimeSpan.Zero);
            var service = CreateService(fixedNow);

            // Kohdekansiossa on jo valmiiksi samanniminen tiedosto
            _mockFileSystem.AddFile("/test/Documents/lasku.pdf", new MockFileData("alkuperäinen"));
            // Ja pääkansioon tulee uusi samanniminen tiedosto
            _mockFileSystem.AddFile("/test/lasku.pdf", new MockFileData("uusi"));

            // 2. ACT
            var summary = service.Organize();

            // 3. ASSERT
            var filesInDocuments = _mockFileSystem.Directory.GetFiles("/test/Documents");
            Assert.Equal(2, filesInDocuments.Length);
            Assert.Equal(1, summary.MovedFiles);

            // Varmistetaan, ettei alkuperäisen tiedoston sisältö ylikirjoittunut
            Assert.Equal("alkuperäinen", _mockFileSystem.File.ReadAllText("/test/Documents/lasku.pdf"));
        }

        [Fact]
        public void Organize_ReturnsZeroSummary_WhenTargetFolderDoesNotExist()
        {
            // 1. ARRANGE
            // Luodaan palvelu, mutta EI lisätä "/test"-kansiota MockFileSystemiin
            var service = CreateService();

            // 2. ACT
            var summary = service.Organize();

            // 3. ASSERT
            Assert.Equal(new CleanupSummary(0, 0, 0), summary);
        }
    }
}
