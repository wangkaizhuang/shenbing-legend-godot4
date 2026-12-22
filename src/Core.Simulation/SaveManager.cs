using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ShenbingLegend.Core.Simulation;

/// <summary>
/// Atomic save persistence: .tmp -> SHA-256 verify -> .bak backup -> atomic rename.
/// Supports automatic .bak rollback on primary corruption per SDD Ch9.2.
/// </summary>
public sealed class SaveManager
{
    private readonly string _saveDir;
    public SaveManager(string saveDir)
    {
        _saveDir = saveDir;
        Directory.CreateDirectory(_saveDir);
    }

    private string GetPath(string mode, int slot, string suffix = "") =>
        Path.Combine(_saveDir, $"{mode}_save_slot_{slot}.json{suffix}");

    public void SaveAtomic(SaveDataV2 data, int slot)
    {
        data.ChecksumSha256 = null;
        string payload = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
        data.ChecksumSha256 = ComputeSha256(payload);
        string finalJson = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });

        string livePath = GetPath(data.Mode, slot);
        string tmpPath = GetPath(data.Mode, slot, ".tmp");
        string bakPath = GetPath(data.Mode, slot, ".bak");

        using (var fs = new FileStream(tmpPath, FileMode.Create, FileAccess.Write, FileShare.None))
        using (var sw = new StreamWriter(fs, Encoding.UTF8))
        {
            sw.Write(finalJson);
            sw.Flush();
            fs.Flush(true);
        }

        if (File.Exists(livePath))
            File.Copy(livePath, bakPath, overwrite: true);

        File.Move(tmpPath, livePath, overwrite: true);
    }

    public (SaveDataV2? Data, bool RecoveredFromBackup) LoadWithRollback(string mode, int slot)
    {
        string livePath = GetPath(mode, slot);
        string bakPath = GetPath(mode, slot, ".bak");

        if (TryReadVerified(livePath, out var primary))
            return (primary, false);

        if (TryReadVerified(bakPath, out var backup))
            return (backup, true);

        return (null, false);
    }

    private static bool TryReadVerified(string path, out SaveDataV2? result)
    {
        result = null;
        if (!File.Exists(path)) return false;
        try
        {
            string raw = File.ReadAllText(path, Encoding.UTF8);
            var parsed = JsonSerializer.Deserialize<SaveDataV2>(raw);
            if (parsed == null || string.IsNullOrEmpty(parsed.ChecksumSha256)) return false;

            string expected = parsed.ChecksumSha256;
            parsed.ChecksumSha256 = null;
            string recomputed = ComputeSha256(JsonSerializer.Serialize(parsed, new JsonSerializerOptions { WriteIndented = true }));
            if (!string.Equals(expected, recomputed, StringComparison.OrdinalIgnoreCase))
                return false;

            parsed.ChecksumSha256 = expected;
            result = parsed;
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static string ComputeSha256(string text)
    {
        byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(text));
        return Convert.ToHexString(bytes);
    }
}
