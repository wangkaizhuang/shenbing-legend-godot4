using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace ShenbingLegend.Core.Simulation;

/// <summary>
/// Tolerant enum JSON converter factory:
/// - Accepts both numeric and string enum representations.
/// - Falls back safely to default(TEnum) when encountering an unknown future/deprecated enum value
///   instead of throwing JsonException and marking a player's save file as corrupt.
/// </summary>
public sealed class TolerantEnumConverterFactory : JsonConverterFactory
{
    public override bool CanConvert(Type typeToConvert) => typeToConvert.IsEnum;

    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
    {
        Type converterType = typeof(TolerantEnumConverter<>).MakeGenericType(typeToConvert);
        return (JsonConverter)Activator.CreateInstance(converterType)!;
    }

    private sealed class TolerantEnumConverter<TEnum> : JsonConverter<TEnum> where TEnum : struct, Enum
    {
        public override TEnum Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Number)
            {
                if (reader.TryGetInt32(out int intVal))
                {
                    object boxed = Enum.ToObject(typeof(TEnum), intVal);
                    if (Enum.IsDefined(typeof(TEnum), boxed))
                        return (TEnum)boxed;
                }
                return default;
            }
            if (reader.TokenType == JsonTokenType.String)
            {
                string? s = reader.GetString();
                if (!string.IsNullOrWhiteSpace(s))
                {
                    if (Enum.TryParse<TEnum>(s, ignoreCase: true, out var parsed) && Enum.IsDefined(typeof(TEnum), parsed))
                        return parsed;
                    if (int.TryParse(s, out int numVal))
                    {
                        object boxed = Enum.ToObject(typeof(TEnum), numVal);
                        if (Enum.IsDefined(typeof(TEnum), boxed))
                            return (TEnum)boxed;
                    }
                }
                return default;
            }
            reader.Skip();
            return default;
        }

        public override void Write(Utf8JsonWriter writer, TEnum value, JsonSerializerOptions options)
        {
            writer.WriteNumberValue(Convert.ToInt32(value));
        }

        public override TEnum ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            string? s = reader.GetString();
            if (!string.IsNullOrWhiteSpace(s))
            {
                if (Enum.TryParse<TEnum>(s, ignoreCase: true, out var parsed) && Enum.IsDefined(typeof(TEnum), parsed))
                    return parsed;
                if (int.TryParse(s, out int numVal))
                {
                    object boxed = Enum.ToObject(typeof(TEnum), numVal);
                    if (Enum.IsDefined(typeof(TEnum), boxed))
                        return (TEnum)boxed;
                }
            }
            return default;
        }

        public override void WriteAsPropertyName(Utf8JsonWriter writer, TEnum value, JsonSerializerOptions options)
        {
            writer.WritePropertyName(value.ToString());
        }
    }
}

/// <summary>
/// Two-stage (Raw JsonNode DOM + Typed Stepwise) idempotent save migration, canonical checksum verification,
/// and post-migration asset conservation / self-healing invariant pipeline.
/// </summary>
public static class SaveMigrator
{
    public const string CurrentAppVersion = "1.0.0";

    public static readonly JsonSerializerOptions SerializerOptions = CreateOptions();

    private static JsonSerializerOptions CreateOptions()
    {
        var opts = new JsonSerializerOptions
        {
            WriteIndented = true,
            AllowTrailingCommas = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            NumberHandling = JsonNumberHandling.AllowReadingFromString
        };
        opts.Converters.Add(new TolerantEnumConverterFactory());
        return opts;
    }

    public static string NormalizeLineEndings(string text) =>
        text.Replace("\r\n", "\n").Replace("\r", "\n");

    public static string ComputeSha256(string text)
    {
        byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(text));
        return Convert.ToHexString(bytes);
    }

    /// <summary>
    /// Computes canonical SHA-256 over LF-normalized JSON with ChecksumSha256 set to null.
    /// Immune to CRLF/LF platform differences and immune to future versions adding new C# properties.
    /// </summary>
    public static string ComputeCanonicalRawHash(string rawJson)
    {
        string normalized = NormalizeLineEndings(rawJson);
        string stripped = Regex.Replace(
            normalized,
            @"""ChecksumSha256""\s*:\s*(?:""[^""]*""|null)",
            "\"ChecksumSha256\": null",
            RegexOptions.IgnoreCase);
        return ComputeSha256(stripped);
    }

    /// <summary>
    /// Verifies save integrity across both canonical raw-JSON signatures (cross-version safe)
    /// and legacy typed re-serialization signatures (V1/V2 backward compatible).
    /// </summary>
    public static bool VerifyRawJsonChecksum(string rawJson, out JsonObject? rootNode, out int diskSchemaVersion, out int minCompatibleSchema)
    {
        rootNode = null;
        diskSchemaVersion = 1;
        minCompatibleSchema = 1;
        if (string.IsNullOrWhiteSpace(rawJson)) return false;

        try
        {
            var node = JsonNode.Parse(rawJson, documentOptions: new JsonDocumentOptions
            {
                AllowTrailingCommas = true,
                CommentHandling = JsonCommentHandling.Skip
            }) as JsonObject;
            if (node == null) return false;

            string? expected = node["ChecksumSha256"]?.GetValue<string>();
            if (string.IsNullOrWhiteSpace(expected)) return false;

            if (node["SchemaVersion"] != null && node["SchemaVersion"]!.AsValue().TryGetValue<int>(out int sv))
                diskSchemaVersion = Math.Max(1, sv);
            if (node["MinCompatibleSchemaVersion"] != null && node["MinCompatibleSchemaVersion"]!.AsValue().TryGetValue<int>(out int minSv))
                minCompatibleSchema = Math.Max(1, minSv);

            // 1. Canonical LF-normalized raw hash check (succeeds even across unknown future fields!)
            string canonicalHash = ComputeCanonicalRawHash(rawJson);
            if (string.Equals(expected, canonicalHash, StringComparison.OrdinalIgnoreCase))
            {
                rootNode = node;
                return true;
            }

            // 2. Exact raw regex fallback (for pre-LF-normalized Windows CRLF saves)
            string exactStripped = Regex.Replace(
                rawJson,
                @"""ChecksumSha256""\s*:\s*""[^""]*""",
                "\"ChecksumSha256\": null",
                RegexOptions.IgnoreCase);
            if (string.Equals(expected, ComputeSha256(exactStripped), StringComparison.OrdinalIgnoreCase))
            {
                rootNode = node;
                return true;
            }

            // 3. Legacy typed re-serialization fallback
            var legacyOpts = new JsonSerializerOptions { WriteIndented = true };
            var legacyParsed = JsonSerializer.Deserialize<SaveDataV2>(rawJson, SerializerOptions);
            if (legacyParsed != null)
            {
                legacyParsed.ChecksumSha256 = null;
                string legacyHash = ComputeSha256(JsonSerializer.Serialize(legacyParsed, legacyOpts));
                if (string.Equals(expected, legacyHash, StringComparison.OrdinalIgnoreCase))
                {
                    rootNode = node;
                    return true;
                }
            }

            return false;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Stage 1: Raw JSON DOM migration hooks before typed deserialization.
    /// Protects against field renames or property type changes in future versions.
    /// </summary>
    public static void MigrateRawJsonNode(JsonObject root)
    {
        int sv = 1;
        if (root["SchemaVersion"] != null && root["SchemaVersion"]!.AsValue().TryGetValue<int>(out int parsedSv))
            sv = Math.Max(1, parsedSv);

        // Legacy field alias normalization hooks (extensible for v3 -> v4+ type/name migrations)
        if (sv < 3)
        {
            if (root["MinCompatibleSchemaVersion"] == null)
                root["MinCompatibleSchemaVersion"] = 1;
            if (root["AppVersion"] == null)
                root["AppVersion"] = CurrentAppVersion;
        }
    }

    /// <summary>
    /// Stage 2 & Stage 3: Stepwise idempotent typed migration (v1 -> v2 -> v3) + post-migration invariant self-healing.
    /// Returns true if the data was upgraded from an older SchemaVersion.
    /// </summary>
    public static bool MigrateAndNormalize(SaveDataV2 data)
    {
        if (data == null) return false;
        int initialSchema = data.SchemaVersion <= 0 ? 1 : data.SchemaVersion;
        bool upgraded = initialSchema < SaveDataV2.LatestSchemaVersion;

        data.Currencies ??= new Dictionary<string, long>();
        data.StageRecords ??= new Dictionary<string, StageProgressRecord>();
        data.FeatureFlags ??= new List<string>();
        data.Counters ??= new Dictionary<string, long>();
        data.WorldMeta ??= new Dictionary<string, string>();
        data.UnrecognizedPotions ??= new Dictionary<string, int>();
        data.MigrationHistory ??= new List<string>();
        data.SharedOwnedSpirits ??= new List<SpiritInstance>();
        data.SharedInventory ??= new List<ItemInstance>();
        data.Players ??= new List<SavedPlayerState>();

        // Stepwise migration: v1 -> v2
        if (initialSchema < 2)
        {
            if (data.SocketGemBag == null)
            {
                data.SocketGemBag = new Dictionary<string, int>
                {
                    ["atk_1"] = 2, ["mag_1"] = 2, ["crit_1"] = 2, ["critdmg_1"] = 1,
                    ["hp_1"] = 2, ["def_1"] = 1, ["mp_1"] = 1, ["spd_1"] = 1
                };
            }
            AppendMigrationTag(data, "v1->v2");
            initialSchema = 2;
        }
        data.SocketGemBag ??= new Dictionary<string, int>();
        data.SharedPotionBag ??= new Dictionary<string, int>();

        // Stepwise migration: v2 -> v3 (Official Release 1.0 Extensible Container Baseline)
        if (initialSchema < 3)
        {
            SyncCurrenciesContainerFromScalars(data);
            SyncStageRecordsFromLegacyLists(data);
            AppendMigrationTag(data, "v2->v3");
            initialSchema = 3;
        }

        // Always synchronize scalar fields <-> extensible containers bidirectionally so both old & new APIs agree 100%
        ReconcileCurrenciesBidirectional(data);
        ReconcileStageRecordsBidirectional(data);
        EnforceInvariantsAndSelfHeal(data);

        if (data.SchemaVersion < SaveDataV2.LatestSchemaVersion)
            data.SchemaVersion = SaveDataV2.LatestSchemaVersion;
        if (data.MinCompatibleSchemaVersion <= 0)
            data.MinCompatibleSchemaVersion = 1;
        if (string.IsNullOrWhiteSpace(data.AppVersion))
            data.AppVersion = CurrentAppVersion;

        return upgraded;
    }

    private static void AppendMigrationTag(SaveDataV2 data, string stepTag)
    {
        bool alreadyRecorded = data.MigrationHistory.Any(x => x.StartsWith(stepTag, StringComparison.OrdinalIgnoreCase));
        if (!alreadyRecorded)
            data.MigrationHistory.Add($"{stepTag}@{DateTime.UtcNow:yyyy-MM-ddTHH:mm:ssZ}");
    }

    public static void SyncCurrenciesContainerFromScalars(SaveDataV2 data)
    {
        data.Currencies ??= new Dictionary<string, long>();
        data.Currencies["gold"] = Math.Max(0, data.SharedGold);
        data.Currencies["spirit_energy"] = Math.Max(0, data.SpiritEnergy);
        data.Currencies["lucky_gem"] = Math.Max(0, data.LuckyGems);
        data.Currencies["crystal_low"] = Math.Max(0, data.LowCrystals);
        data.Currencies["crystal_mid"] = Math.Max(0, data.MidCrystals);
        data.Currencies["crystal_high"] = Math.Max(0, data.HighCrystals);
    }

    private static void ReconcileCurrenciesBidirectional(SaveDataV2 data)
    {
        data.Currencies ??= new Dictionary<string, long>();
        // If scalar is 0 and container holds a positive balance (e.g. written via extensible currency API), hydrate scalar; otherwise sync container to scalar
        data.SharedGold = ReconcileIntCurrency(data.SharedGold, data.Currencies, "gold");
        data.SpiritEnergy = ReconcileIntCurrency(data.SpiritEnergy, data.Currencies, "spirit_energy");
        data.LuckyGems = ReconcileIntCurrency(data.LuckyGems, data.Currencies, "lucky_gem");
        data.LowCrystals = ReconcileIntCurrency(data.LowCrystals, data.Currencies, "crystal_low");
        data.MidCrystals = ReconcileIntCurrency(data.MidCrystals, data.Currencies, "crystal_mid");
        data.HighCrystals = ReconcileIntCurrency(data.HighCrystals, data.Currencies, "crystal_high");
    }

    private static int ReconcileIntCurrency(int scalarVal, Dictionary<string, long> map, string key)
    {
        int clampedScalar = Math.Max(0, scalarVal);
        if (map.TryGetValue(key, out long mapVal))
        {
            int clampedMap = (int)Math.Clamp(mapVal, 0L, int.MaxValue);
            // When loading a V3+ save, scalar & map match; if scalar was untouched default and map holds explicit value, honor map
            int resolved = clampedScalar > 0 ? clampedScalar : clampedMap;
            if (clampedScalar == 0 && clampedMap > 0) resolved = clampedMap;
            map[key] = resolved;
            return resolved;
        }
        map[key] = clampedScalar;
        return clampedScalar;
    }

    public static string FormatStageKey(int chapter, string difficultyName) => $"{chapter}:{difficultyName}";

    public static void SyncStageRecordsFromLegacyLists(SaveDataV2 data)
    {
        data.StageRecords ??= new Dictionary<string, StageProgressRecord>();
        var bossSet = data.BossFirstClearChapters != null ? new HashSet<int>(data.BossFirstClearChapters) : new HashSet<int>();

        void MergeList(List<int>? chapters, string diffName)
        {
            if (chapters == null) return;
            foreach (int ch in chapters)
            {
                if (ch <= 0) continue;
                string key = FormatStageKey(ch, diffName);
                if (!data.StageRecords.TryGetValue(key, out var rec) || rec == null)
                {
                    rec = new StageProgressRecord { Chapter = ch, Difficulty = diffName };
                    data.StageRecords[key] = rec;
                }
                rec.Chapter = ch;
                rec.Difficulty = diffName;
                rec.Cleared = true;
                rec.ClearCount = Math.Max(1, rec.ClearCount);
                if (bossSet.Contains(ch)) rec.FirstClearedBoss = true;
            }
        }

        MergeList(data.EasyClearedChapters, nameof(StageDifficulty.Easy));
        MergeList(data.ClearedChapters, nameof(StageDifficulty.Normal));
        MergeList(data.HardClearedChapters, nameof(StageDifficulty.Hard));
        MergeList(data.NightmareClearedChapters, nameof(StageDifficulty.Hell));
    }

    private static void ReconcileStageRecordsBidirectional(SaveDataV2 data)
    {
        data.EasyClearedChapters ??= new List<int>();
        data.ClearedChapters ??= new List<int>();
        data.HardClearedChapters ??= new List<int>();
        data.NightmareClearedChapters ??= new List<int>();
        data.BossFirstClearChapters ??= new List<int>();
        SyncStageRecordsFromLegacyLists(data);

        foreach (var kv in data.StageRecords)
        {
            var rec = kv.Value;
            if (rec == null || !rec.Cleared || rec.Chapter <= 0) continue;
            List<int>? targetList = rec.Difficulty switch
            {
                nameof(StageDifficulty.Easy) => data.EasyClearedChapters,
                nameof(StageDifficulty.Normal) => data.ClearedChapters,
                nameof(StageDifficulty.Hard) => data.HardClearedChapters,
                nameof(StageDifficulty.Hell) => data.NightmareClearedChapters,
                _ => null // Future 5th+ difficulties (e.g. "Abyss", "Endless") live cleanly in StageRecords!
            };
            if (targetList != null && !targetList.Contains(rec.Chapter))
                targetList.Add(rec.Chapter);
            if (rec.FirstClearedBoss && !data.BossFirstClearChapters.Contains(rec.Chapter))
                data.BossFirstClearChapters.Add(rec.Chapter);
        }
    }

    /// <summary>
    /// Prefix-preserving skill slot array expansion:
    /// Never wipes a veteran player's upgraded skill levels if future updates add a 5th/6th skill slot!
    /// </summary>
    public static int[] EnsureSkillLevelsCapacity(int[]? existing, int targetLength = 4, int defaultNewSlotLevel = 1)
    {
        var result = new int[targetLength];
        for (int i = 0; i < targetLength; i++)
            result[i] = defaultNewSlotLevel;
        if (existing != null)
        {
            int copyLen = Math.Min(existing.Length, targetLength);
            for (int i = 0; i < copyLen; i++)
                result[i] = Math.Clamp(existing[i], 1, 10);
        }
        return result;
    }

    /// <summary>
    /// Prefix-preserving weapon loadout array expansion:
    /// Preserves all existing loadouts when future versions add a 3rd+ loadout preset.
    /// </summary>
    public static LoadoutPreset[] EnsureLoadoutsCapacity(LoadoutPreset[]? existing, int targetCount = 2)
    {
        var result = new LoadoutPreset[targetCount];
        for (int i = 0; i < targetCount; i++)
        {
            if (existing != null && i < existing.Length && existing[i] != null)
            {
                var src = existing[i];
                result[i] = new LoadoutPreset
                {
                    IsTwoHanded = src.IsTwoHanded,
                    RightHandUuid = src.RightHandUuid,
                    LeftHandUuid = src.LeftHandUuid,
                    TwoHandUuid = src.TwoHandUuid,
                    ExtensionData = src.ExtensionData != null ? new Dictionary<string, JsonElement>(src.ExtensionData) : null
                };
            }
            else
            {
                result[i] = new LoadoutPreset();
            }
        }
        return result;
    }

    /// <summary>
    /// Post-migration invariant check & non-destructive self-healing:
    /// Guarantees zero negative currencies, zero duplicate item UUIDs, zero dangling equipped pointers,
    /// and quarantines unrecognized potion IDs instead of deleting player items.
    /// </summary>
    public static void EnforceInvariantsAndSelfHeal(SaveDataV2 data)
    {
        data.SharedGold = Math.Max(0, data.SharedGold);
        data.SpiritEnergy = Math.Max(0, data.SpiritEnergy);
        data.LuckyGems = Math.Max(0, data.LuckyGems);
        data.LowCrystals = Math.Max(0, data.LowCrystals);
        data.MidCrystals = Math.Max(0, data.MidCrystals);
        data.HighCrystals = Math.Max(0, data.HighCrystals);
        data.HighestUnlockedChapter = Math.Max(1, data.HighestUnlockedChapter);

        // 1. Quarantine unrecognized potion IDs rather than silently deleting them
        data.UnrecognizedPotions ??= new Dictionary<string, int>();
        if (data.SharedPotionBag != null)
        {
            var unknownKeys = new List<string>();
            foreach (var kv in data.SharedPotionBag)
            {
                if (kv.Value <= 0) continue;
                if (PotionCatalog.Get(kv.Key) == null)
                {
                    data.UnrecognizedPotions[kv.Key] = Math.Max(data.UnrecognizedPotions.GetValueOrDefault(kv.Key, 0), kv.Value);
                    unknownKeys.Add(kv.Key);
                }
            }
            foreach (string uk in unknownKeys)
                data.SharedPotionBag.Remove(uk);
        }

        // 2. Ensure every ItemInstance in SharedInventory is non-null, has a unique Uuid, and initialized extension containers
        data.SharedInventory.RemoveAll(it => it == null);
        var validItemUuids = new HashSet<string>();
        foreach (var it in data.SharedInventory)
        {
            if (string.IsNullOrWhiteSpace(it.Uuid) || !validItemUuids.Add(it.Uuid))
            {
                it.Uuid = Guid.NewGuid().ToString("N");
                validItemUuids.Add(it.Uuid);
            }
            it.EnhanceLevel = Math.Clamp(it.EnhanceLevel, 0, 15);
            it.InfuseLevel = Math.Max(1, it.InfuseLevel);
            if (it.Slot == EquipSlot.Weapon && it.Category == WeaponCategory.Arrow && it.ArrowPierce <= 0)
            {
                if (it.BaseArrowPierce <= 0) it.BaseArrowPierce = 1;
                it.ArrowPierce = it.BaseArrowPierce + (it.EnhanceLevel / 3);
            }
            it.Affixes ??= new List<string>();
            it.SocketedGems ??= new List<string>();
            it.CustomStats ??= new Dictionary<string, float>();
            it.MetaTags ??= new Dictionary<string, string>();
        }

        // 3. Ensure every SpiritInstance has initialized extension containers & valid bounds
        data.SharedOwnedSpirits.RemoveAll(sp => sp == null);
        foreach (var sp in data.SharedOwnedSpirits)
        {
            if (string.IsNullOrWhiteSpace(sp.Id)) sp.Id = Guid.NewGuid().ToString("N");
            sp.Traits ??= new List<string>();
            sp.CustomStats ??= new Dictionary<string, float>();
            sp.MetaTags ??= new Dictionary<string, string>();
        }

        // 4. Heal per-player arrays, dangling equipped UUIDs, and cross-player duplicate equips
        var claimedUuids = new HashSet<string>();
        data.Players.RemoveAll(p => p == null);
        for (int pi = 0; pi < data.Players.Count; pi++)
        {
            var sp = data.Players[pi];
            if (!Enum.IsDefined(typeof(PlayerClass), sp.Class)) sp.Class = PlayerClass.Swordsman;
            sp.Level = Math.Max(1, sp.Level);
            sp.Exp = Math.Max(0, sp.Exp);
            sp.SkillPoints = Math.Max(0, sp.SkillPoints);
            sp.SkillLevels = EnsureSkillLevelsCapacity(sp.SkillLevels, 4, 1);
            sp.Loadouts = EnsureLoadoutsCapacity(sp.Loadouts, 2);
            sp.ActiveLoadoutIndex = Math.Clamp(sp.ActiveLoadoutIndex, 0, sp.Loadouts.Length - 1);
            sp.EquippedGear ??= new Dictionary<EquipSlot, string?>();
            sp.ExtraEquippedSlots ??= new Dictionary<string, string?>();
            sp.ExtraSkillLevels ??= new Dictionary<string, int>();
            sp.CustomAttributes ??= new Dictionary<string, float>();
            sp.UnlockedTalents ??= new List<string>();
            sp.ItemBelt ??= new List<PotionBeltSlot>();
            sp.ActiveSpirits ??= new List<SpiritInstance>();
            sp.ActiveSpirits.RemoveAll(pet => pet == null);
            foreach (var pet in sp.ActiveSpirits)
            {
                if (string.IsNullOrWhiteSpace(pet.Id)) pet.Id = Guid.NewGuid().ToString("N");
                pet.Traits ??= new List<string>();
                pet.CustomStats ??= new Dictionary<string, float>();
                pet.MetaTags ??= new Dictionary<string, string>();
            }

            // Heal dangling or cross-player duplicated armor/accessory UUIDs
            var gearSlots = sp.EquippedGear.Keys.ToList();
            foreach (var slot in gearSlots)
            {
                string? uid = sp.EquippedGear[slot];
                if (string.IsNullOrEmpty(uid)) continue;
                if (!validItemUuids.Contains(uid) || (slot != EquipSlot.Weapon && !claimedUuids.Add(uid)))
                    sp.EquippedGear[slot] = null;
            }

            // Heal dangling or cross-loadout/cross-player duplicated weapon UUIDs
            for (int li = 0; li < sp.Loadouts.Length; li++)
            {
                var lo = sp.Loadouts[li];
                if (!string.IsNullOrEmpty(lo.TwoHandUuid) && (!validItemUuids.Contains(lo.TwoHandUuid) || !claimedUuids.Add(lo.TwoHandUuid)))
                {
                    lo.TwoHandUuid = null;
                    lo.IsTwoHanded = false;
                }
                if (!string.IsNullOrEmpty(lo.RightHandUuid) && (!validItemUuids.Contains(lo.RightHandUuid) || !claimedUuids.Add(lo.RightHandUuid)))
                    lo.RightHandUuid = null;
                if (!string.IsNullOrEmpty(lo.LeftHandUuid) && (!validItemUuids.Contains(lo.LeftHandUuid) || !claimedUuids.Add(lo.LeftHandUuid)))
                    lo.LeftHandUuid = null;
                if (lo.IsTwoHanded && string.IsNullOrEmpty(lo.TwoHandUuid))
                    lo.IsTwoHanded = false;
            }

            // Sync active weapon slot display pointer with active loadout
            var activeLo = sp.Loadouts[sp.ActiveLoadoutIndex];
            string? primaryWeaponUuid = activeLo.IsTwoHanded ? activeLo.TwoHandUuid : (activeLo.RightHandUuid ?? activeLo.LeftHandUuid);
            if (!string.IsNullOrEmpty(primaryWeaponUuid))
                sp.EquippedGear[EquipSlot.Weapon] = primaryWeaponUuid;
            else if (sp.EquippedGear.TryGetValue(EquipSlot.Weapon, out string? wUid) && !string.IsNullOrEmpty(wUid) && !validItemUuids.Contains(wUid))
                sp.EquippedGear[EquipSlot.Weapon] = null;
        }
    }
}
