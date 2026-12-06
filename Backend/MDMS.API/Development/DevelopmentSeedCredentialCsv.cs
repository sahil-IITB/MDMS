using System.Text;

namespace MDMS.API.Development;

internal static class DevelopmentSeedCredentialCsv
{
    public static async Task WriteAsync(
        string path,
        IReadOnlyList<DevelopmentSeedCredential> credentials)
    {
        var fullPath = Path.GetFullPath(path);
        if (File.Exists(fullPath))
        {
            throw new InvalidOperationException(
                "The credentials CSV already exists. Choose a new path; existing credential files are never overwritten.");
        }

        var options = new FileStreamOptions
        {
            Mode = FileMode.CreateNew,
            Access = FileAccess.Write,
            Share = FileShare.None
        };
        if (!OperatingSystem.IsWindows())
        {
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        }

        await using var stream = new FileStream(fullPath, options);
        await using var writer = new StreamWriter(stream, new UTF8Encoding(false));
        await writer.WriteLineAsync("Email,Password,Role");
        foreach (var credential in credentials)
        {
            var row = string.Join(",", new[]
            {
                Escape(credential.Email),
                Escape(credential.Password),
                Escape(credential.Role)
            });
            await writer.WriteLineAsync(row);
        }
    }

    private static string Escape(string value) =>
        $"\"{value.Replace("\"", "\"\"")}\"";
}
