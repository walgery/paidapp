using System.IO;

namespace DesktopClient.Services;

public sealed class InstallationIdProvider
{
    private readonly string _path = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PaidApp",
        "installation-id.txt");

    public string GetOrCreate()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);

        if (File.Exists(_path))
        {
            var existing = File.ReadAllText(_path).Trim();
            if (!string.IsNullOrWhiteSpace(existing))
                return existing;
        }

        var value = Guid.NewGuid().ToString("N");
        File.WriteAllText(_path, value);
        return value;
    }
}
