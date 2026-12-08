# DownloadsOrganizer

A lightweight, configurable, and fully testable .NET console utility that automatically organizes cluttered download folders by sorting files into categorized subdirectories and cleaning up outdated installer packages.

> *Note: This project was created as a hands-on exercise to refresh and practice modern .NET and C# development patterns.*

## Features

- **Rule-Based Categorization:** Automatically sorts files into subfolders (`Images`, `Documents`, `Archives`, `Audio`, `Videos`, and `Others`) based on configurable extension mappings.
- **Automated Installer Cleanup:** Removes outdated installer files (e.g., `.exe`, `.msi`, `.dmg`, `.pkg`) older than a configurable retention threshold.
- **Safe File Handling:**
  - Skips locked or currently open files without crashing.
  - Prevents accidental overwrites by appending UTC timestamps (`yyyyMMdd_HHmmss`) when duplicate filenames exist in the destination folder.
- **Zero-Configuration Fallback:** Defaults automatically to the current user's `Downloads` folder if no explicit target directory is specified.

## Architecture & Design

Built with modern .NET practices to keep business logic decoupled from infrastructure:

- **Dependency Injection & Generic Host:** Configured via `Microsoft.Extensions.Hosting` and `IOptions<OrganizerOptions>`.
- **Testable Abstractions:**
  - Uses `System.IO.Abstractions` (`IFileSystem`) instead of static `System.IO` calls, enabling fast, isolated in-memory testing.
  - Uses .NET's built-in `TimeProvider` abstraction for deterministic time-based retention testing.
- **Structured Logging:** Outputs execution progress and warnings via `Microsoft.Extensions.Logging`.

## Project Structure

```text
DownloadsOrganizer/
├── DownloadsOrganizer.App/          # Main console application
│   ├── FolderCleanupService.cs      # Core sorting, retention, and conflict resolution logic
│   ├── OrganizerOptions.cs          # Strongly-typed configuration model
│   ├── Program.cs                   # Host setup and DI container registration
│   └── appsettings.json             # Extension mappings and retention settings
├── DownloadsOrganizer.Tests/        # xUnit test suite
│   └── FolderCleanupServiceTests.cs # In-memory unit tests using MockFileSystem
└── README.md