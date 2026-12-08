using Microsoft.Extensions.Logging;
using System.IO.Abstractions;
using Microsoft.Extensions.Options;

namespace FileSorter.App
{
    public class FolderCleanupService
    {
        private readonly IOptions<OrganizerOptions> _options;
        private readonly IFileSystem _fileSystem;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<FolderCleanupService> _logger;


        public FolderCleanupService(IOptions<OrganizerOptions> options, IFileSystem fileSystem, TimeProvider timeProvider, ILogger<FolderCleanupService> logger)
        {
            _options = options;
            _fileSystem = fileSystem;
            _timeProvider = timeProvider;
            _logger = logger;
        }
        
        public readonly record struct CleanupSummary(int MovedFiles, int DeletedInstallers, int SkippedLockedFiles);

        private string ResolveTargetFolder()
        {
            var targetFolder = _options.Value.TargetFolder;
            if (string.IsNullOrWhiteSpace(targetFolder))
            {
                targetFolder = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                targetFolder = _fileSystem.Path.Combine(targetFolder, "Downloads");
            }
            return targetFolder;
        }

        private bool IsFileLocked(string filePath)
        {
            try
            {
                using (var stream = _fileSystem.File.Open(filePath, FileMode.Open, FileAccess.Read, FileShare.None))
                {
                    // If we can open the file for read/write access, it's not locked.
                    return false;
                }
            }
            catch (UnauthorizedAccessException)
            {
                // If an UnauthorizedAccessException is thrown, the file is locked.
                return true;
            }
            catch (IOException)
            {
                // If an IOException is thrown, the file is locked.
                return true;
            }
        }

        private string GetUniqueDestinationPath(string destinationDir, string fileName)
        {
            var filePath = _fileSystem.Path.Combine(destinationDir, fileName);
            if (!_fileSystem.File.Exists(filePath))
            {
                return filePath;
            }

            var fileNameWithoutExtension = _fileSystem.Path.GetFileNameWithoutExtension(fileName);
            var extension = _fileSystem.Path.GetExtension(fileName);
            
            var new_fileName = $"{fileNameWithoutExtension}_{_timeProvider.GetUtcNow().ToString("yyyyMMdd_HHmmss")}{extension}";

            return _fileSystem.Path.Combine(destinationDir, new_fileName);
        }

        public CleanupSummary Organize()
        {
            var targetFolder = ResolveTargetFolder();

            if (!_fileSystem.Directory.Exists(targetFolder))
            {
                _logger.LogWarning("Target folder does not exist: {TargetFolder}", targetFolder);
                return new CleanupSummary(0, 0, 0);
            }

            var timeThreshold = _timeProvider.GetUtcNow().AddDays(-_options.Value.DeleteInstallersOlderThanDays);

            var movedCount = 0;
            var deletedCount = 0;
            var skippedCount = 0;

            var files = _fileSystem.Directory.GetFiles(targetFolder);

            for (int i = 0; i < files.Length; i++)
            {
                var filePath = files[i];

                if (IsFileLocked(filePath))
                {
                    _logger.LogWarning("File is locked and will be skipped: {FilePath}", filePath);
                    skippedCount++;
                    continue;
                }
                
                if(_options.Value.InstallerExtensions.Contains(_fileSystem.Path.GetExtension(filePath), StringComparer.OrdinalIgnoreCase))
                {
                    var lastWriteTime = _fileSystem.File.GetLastWriteTimeUtc(filePath);

                    if (lastWriteTime < timeThreshold)
                    {
                        _fileSystem.File.Delete(filePath);
                        _logger.LogInformation("Deleted installer: {FilePath}", filePath);
                        deletedCount++;
                        continue;
                    }
                    
                }

                var category = _options.Value.CategoryMappings.TryGetValue(_fileSystem.Path.GetExtension(filePath), out var cat) ? cat : "Others";
                var destinationDir = _fileSystem.Path.Combine(targetFolder, category);

                if (!_fileSystem.Directory.Exists(destinationDir))
                {
                    _fileSystem.Directory.CreateDirectory(destinationDir);
                }

                var destinationPath = GetUniqueDestinationPath(destinationDir, _fileSystem.Path.GetFileName(filePath));
                _fileSystem.File.Move(filePath, destinationPath);
                movedCount++;
            }

            return new CleanupSummary(movedCount, deletedCount, skippedCount);
        }
        
    }
}