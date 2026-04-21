using System.IO;
using System.Text.Json;
using Contracts;

namespace DesktopClient.Services;

public sealed class EntitlementCache
{
    private readonly string _path = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PaidApp",
        "entitlements.json");

    public void Save(EntitlementSnapshot snapshot)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        File.WriteAllText(_path, JsonSerializer.Serialize(snapshot));
    }

    public EntitlementSnapshot? LoadIfStillValid()
    {
        if (!File.Exists(_path))
            return null;

        try
        {
            var snapshot = JsonSerializer.Deserialize<EntitlementSnapshot>(File.ReadAllText(_path));
            if (snapshot is null || snapshot.OfflineGraceUntil < DateTimeOffset.UtcNow)
                return null;
            return snapshot;
        }
        catch
        {
            return null;
        }
    }

    public void Clear()
    {
        if (File.Exists(_path))
            File.Delete(_path);
    }
}
