using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using FileSorter.App;
using System.IO.Abstractions;

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory
});

builder.Services.Configure<OrganizerOptions>(builder.Configuration.GetSection(OrganizerOptions.SectionName));

builder.Services.AddSingleton<IFileSystem, FileSystem>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddTransient<FolderCleanupService>();

using var host = builder.Build();
var service = host.Services.GetRequiredService<FolderCleanupService>();
var summary = service.Organize();

Console.WriteLine($"Moved Files: {summary.MovedFiles}");
Console.WriteLine($"Deleted Installers: {summary.DeletedInstallers}");
Console.WriteLine($"Skipped Locked Files: {summary.SkippedLockedFiles}");