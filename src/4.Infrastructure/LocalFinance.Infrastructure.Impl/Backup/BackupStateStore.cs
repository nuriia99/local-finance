using System.Text.Json;

namespace LocalFinance.Infrastructure.Impl.Backup;

internal sealed class BackupStateStore(BackupPaths paths)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    public BackupState? Read()
    {
        if (!File.Exists(paths.StatePath))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<BackupState>(File.ReadAllText(paths.StatePath), JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public void Write(BackupState state)
    {
        Directory.CreateDirectory(paths.DataDirectory);
        var tempPath = paths.StatePath + ".tmp";
        File.WriteAllText(tempPath, JsonSerializer.Serialize(state, JsonOptions));
        File.Move(tempPath, paths.StatePath, overwrite: true);
    }
}
