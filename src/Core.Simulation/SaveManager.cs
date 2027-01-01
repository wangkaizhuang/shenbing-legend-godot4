using System.Text;
using System.Text.Json;

namespace ShenbingLegend.Core.Simulation;

/// <summary>
/// Atomic multi-slot save persistence:
/// - .tmp -> canonical LF SHA-256 verify -> .bak rolling backup -> atomic rename.
/// - Immutable pre-upgrade version archive (.v{oldSchema}.archive.json) frozen automatically before migrating older saves.
/// - High-version forward guard (SaveLoadStatus.NewerVersion) so older clients never corrupt or overwrite incompatible future saves.
/// </summary>
public enum SaveLoadStatus
{
    Ok,
    RecoveredFromBackup,
    Empty,
    Corrupt,
    NewerVersion
}

public sealed class SaveManager
{
    public const int MaxSlots = 10;

    private readonly string _saveDir;
    private readonly Dictionary<string, long> _verifiedSessionLengths = new();
    public string SaveDir => _saveDir;

    public SaveManager(string saveDir)
    {
        _saveDir = saveDir;
        Directory.CreateDirectory(_saveDir);
    }

    private string GetPath(string mode, int slot, string suffix = "") =>
        Path.Combine(_saveDir, $"{mode}_save_slot_{slot}.json{suffix}");

    public string GetVersionArchivePath(string mode, int slot, int archivedSchemaVersion) =>
        Path.Combine(_saveDir, $"{mode}_save_slot_{slot}.v{archivedSchemaVersion}.archive.json");

    public void SaveAtomic(SaveDataV2 data, int slot)
    {
        SaveMigrator.MigrateAndNormalize(data);

        data.ChecksumSha256 = null;
        string payload = SaveMigrator.NormalizeLineEndings(JsonSerializer.Serialize(data, SaveMigrator.SerializerOptions));
        data.ChecksumSha256 = SaveMigrator.ComputeSha256(payload);
        string finalJson = SaveMigrator.NormalizeLineEndings(JsonSerializer.Serialize(data, SaveMigrator.SerializerOptions));

        string livePath = GetPath(data.Mode, slot);
        string tmpPath = GetPath(data.Mode, slot, ".tmp");
        string bakPath = GetPath(data.Mode, slot, ".bak");

        bool liveExists = File.Exists(livePath);
        bool alreadyVerifiedInSession = liveExists &&
            _verifiedSessionLengths.TryGetValue(livePath, out long vLen) &&
            new FileInfo(livePath).Length == vLen;
        if (!alreadyVerifiedInSession)
        {
            // Freeze pre-upgrade archive if livePath currently holds an older schema save!
            TryFreezePreUpgradeArchiveIfNeeded(livePath, data.Mode, slot);
        }

        using (var fs = new FileStream(tmpPath, FileMode.Create, FileAccess.Write, FileShare.None))
        using (var sw = new StreamWriter(fs, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)))
        {
            sw.Write(finalJson);
            sw.Flush();
            fs.Flush(true);
        }

        if (liveExists)
        {
            bool canPromoteToBackup = alreadyVerifiedInSession ||
                (TryReadVerifiedInternal(livePath, data.Mode, slot, freezeArchive: false, out _, out var prevStatus) &&
                 prevStatus == SaveLoadStatus.Ok);
            if (canPromoteToBackup)
                File.Copy(livePath, bakPath, overwrite: true);
        }

        File.Move(tmpPath, livePath, overwrite: true);
        _verifiedSessionLengths[livePath] = Encoding.UTF8.GetByteCount(finalJson);
    }

    public bool HasSave(string mode, int slot) =>
        File.Exists(GetPath(mode, slot)) || File.Exists(GetPath(mode, slot, ".bak"));

    public bool HasAnySave(string mode)
    {
        for (int s = 1; s <= MaxSlots; s++)
        {
            if (HasSave(mode, s))
                return true;
        }
        return false;
    }

    public void DeleteSave(string mode, int slot)
    {
        _verifiedSessionLengths.Remove(GetPath(mode, slot));
        foreach (string suffix in new[] { "", ".bak", ".tmp" })
        {
            string p = GetPath(mode, slot, suffix);
            if (File.Exists(p))
            {
                try { File.Delete(p); } catch { }
            }
        }
        try
        {
            string pattern = $"{mode}_save_slot_{slot}.v*.archive.json";
            foreach (string arch in Directory.GetFiles(_saveDir, pattern))
            {
                try { File.Delete(arch); } catch { }
            }
        }
        catch { }
    }

    /// <summary>
    /// Restores a frozen pre-upgrade version archive (.v{schema}.archive.json) back to the live slot
    /// and returns the migrated/verified save data.
    /// </summary>
    public bool TryRestoreVersionArchive(string mode, int slot, int archivedSchemaVersion, out SaveDataV2? restored)
    {
        restored = null;
        string archPath = GetVersionArchivePath(mode, slot, archivedSchemaVersion);
        if (!File.Exists(archPath)) return false;
        if (!TryReadVerifiedInternal(archPath, mode, slot, freezeArchive: false, out var parsed, out var st) ||
            st != SaveLoadStatus.Ok || parsed == null)
        {
            return false;
        }
        File.Copy(archPath, GetPath(mode, slot), overwrite: true);
        restored = parsed;
        return true;
    }

    public SaveDataV2? TryPeekData(string mode, int slot)
    {
        var (data, _) = LoadWithRollback(mode, slot);
        return data;
    }

    public static string FormatSaveSummary(SaveDataV2 data)
    {
        int lv = data.Players.Count > 0 ? data.Players[0].Level : 1;
        string pTag = data.Players.Count > 1 ? "2P同屏" : "1P单人";
        string chName = SimulationWorld.GetChapterName(data.CurrentChapter);
        if (chName.Contains('(')) chName = chName[..chName.IndexOf('(')].Trim();
        return $"{chName} · {pTag} · Lv.{lv} · {data.SharedGold}G";
    }

    public string? TryPeekSummary(string mode, int slot)
    {
        var (data, status) = LoadWithStatus(mode, slot);
        if (status == SaveLoadStatus.NewerVersion) return "🔒 高版本存档（受保护，请更新游戏版本）";
        if (status == SaveLoadStatus.Corrupt) return "⚠ 存档已损坏（校验失败）";
        if (data == null) return null;
        return FormatSaveSummary(data);
    }

    public (SaveDataV2? Data, SaveLoadStatus Status) LoadWithStatus(string mode, int slot)
    {
        string livePath = GetPath(mode, slot);
        string bakPath = GetPath(mode, slot, ".bak");

        if (TryReadVerifiedInternal(livePath, mode, slot, freezeArchive: true, out var primary, out var primaryStatus))
        {
            if (primaryStatus == SaveLoadStatus.NewerVersion)
                return (null, SaveLoadStatus.NewerVersion);
            try { _verifiedSessionLengths[livePath] = new FileInfo(livePath).Length; } catch { }
            return (primary, SaveLoadStatus.Ok);
        }

        if (TryReadVerifiedInternal(bakPath, mode, slot, freezeArchive: true, out var backup, out var backupStatus))
        {
            if (backupStatus == SaveLoadStatus.NewerVersion)
                return (null, SaveLoadStatus.NewerVersion);
            return (backup, SaveLoadStatus.RecoveredFromBackup);
        }

        if (!File.Exists(livePath) && !File.Exists(bakPath))
            return (null, SaveLoadStatus.Empty);

        return (null, SaveLoadStatus.Corrupt);
    }

    public (SaveDataV2? Data, bool RecoveredFromBackup) LoadWithRollback(string mode, int slot)
    {
        var (data, status) = LoadWithStatus(mode, slot);
        return (data, status == SaveLoadStatus.RecoveredFromBackup);
    }

    private void TryFreezePreUpgradeArchiveIfNeeded(string sourcePath, string mode, int slot)
    {
        if (!File.Exists(sourcePath)) return;
        try
        {
            string raw = File.ReadAllText(sourcePath, Encoding.UTF8);
            if (SaveMigrator.VerifyRawJsonChecksum(raw, out _, out int diskSchema, out int minCompat) &&
                minCompat <= SaveDataV2.LatestSchemaVersion &&
                diskSchema < SaveDataV2.LatestSchemaVersion)
            {
                string archPath = GetVersionArchivePath(mode, slot, diskSchema);
                if (!File.Exists(archPath))
                    File.Copy(sourcePath, archPath, overwrite: false);
            }
        }
        catch { }
    }

    private bool TryReadVerifiedInternal(string path, string mode, int slot, bool freezeArchive, out SaveDataV2? result, out SaveLoadStatus status)
    {
        result = null;
        status = SaveLoadStatus.Empty;
        if (!File.Exists(path)) return false;

        try
        {
            string raw = File.ReadAllText(path, Encoding.UTF8);
            if (!SaveMigrator.VerifyRawJsonChecksum(raw, out var rootNode, out int diskSchema, out int minCompat) || rootNode == null)
            {
                status = SaveLoadStatus.Corrupt;
                return false;
            }

            if (minCompat > SaveDataV2.LatestSchemaVersion)
            {
                status = SaveLoadStatus.NewerVersion;
                return true;
            }

            // Freeze write-once pre-upgrade version snapshot BEFORE mutating or migrating!
            if (freezeArchive && diskSchema < SaveDataV2.LatestSchemaVersion)
            {
                string archPath = GetVersionArchivePath(mode, slot, diskSchema);
                if (!File.Exists(archPath))
                {
                    try { File.Copy(path, archPath, overwrite: false); } catch { }
                }
            }

            // Stage 1: Raw JSON DOM migration
            SaveMigrator.MigrateRawJsonNode(rootNode);
            string migratedJson = rootNode.ToJsonString(SaveMigrator.SerializerOptions);

            // Stage 2 & 3: Typed deserialization + stepwise migration + invariant self-healing
            var parsed = JsonSerializer.Deserialize<SaveDataV2>(migratedJson, SaveMigrator.SerializerOptions);
            if (parsed == null)
            {
                status = SaveLoadStatus.Corrupt;
                return false;
            }

            string? expectedHash = parsed.ChecksumSha256;
            SaveMigrator.MigrateAndNormalize(parsed);
            parsed.ChecksumSha256 = expectedHash;

            result = parsed;
            status = SaveLoadStatus.Ok;
            return true;
        }
        catch
        {
            status = SaveLoadStatus.Corrupt;
            return false;
        }
    }
}
