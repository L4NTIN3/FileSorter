namespace FileSorter.App
{
    public class OrganizerOptions
    {
        public const string SectionName = "OrganizerOptions";
        public string TargetFolder { get; set; } = string.Empty;
        public int DeleteInstallersOlderThanDays { get; set; } = 30;
        public List<string> InstallerExtensions { get; set; } = new();
        public Dictionary<string, string> CategoryMappings { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }
}