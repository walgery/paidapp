using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace DesktopClient.Services;

public sealed class TokenStore
{
    private readonly string _path = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PaidApp",
        "tokens.bin");

    public void Save(string accessToken, string refreshToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        var payload = $"{accessToken}\n{refreshToken}";

        var encrypted = ProtectedData.Protect(
            Encoding.UTF8.GetBytes(payload),
            optionalEntropy: null,
            scope: DataProtectionScope.CurrentUser);

        File.WriteAllBytes(_path, encrypted);
    }

    public (string AccessToken, string RefreshToken)? Load()
    {
        if (!File.Exists(_path))
            return null;

        try
        {
            var encrypted = File.ReadAllBytes(_path);
            var plain = ProtectedData.Unprotect(encrypted, null, DataProtectionScope.CurrentUser);
            var split = Encoding.UTF8.GetString(plain).Split('\n');
            if (split.Length < 2)
                return null;
            return (split[0], split[1]);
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
