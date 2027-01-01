namespace ShenbingLegend.Core.Simulation;

public interface ISimulationWorld
{
    int CurrentTick { get; }
    void StepTick(in InputFrame p1, in InputFrame p2);
}

public sealed class ProjectileEntity
{
    private static int _nextProjectileId;
    public int Id = System.Threading.Interlocked.Increment(ref _nextProjectileId);
    public bool Active;
    public int OwnerPlayerIndex;
    public bool IsEnemy;
    public bool Homing;
    public float HomingSpeed = 5.0f;
    public bool IsMagical;
    public bool IsPiercing;
    public int PierceLeft = 1;
    public Vec2 Pos;
    public Vec2 Vel;
    public float Radius = 10f;
    public float DamageMult = 1.0f;
    public float BaseDamage = 0f;
    public int LifeTicks = 90;
    public string Style = "arcane"; // arcane | staff_orb | slash_wave | spirit_bolt | enemy_shot
    public float TravelledDist;
    public float MaxTravelDist;
    public int VolleyGroupId;
    public bool PiercesPlatforms;
    public int FusionTheme;
    public float KnockbackOnHit;
    public float SkillLvMult = 1f;
    public int MultiHitTick;
    public Dictionary<int, int> PerEnemyHitCd = new();
    public bool IsFullCharge;
    public int StarNovaVolleyId;
    public float StarNovaMult;
    public int SourcePetEvoForm = 1;
    public int SourcePetStarLevel = 0;
    public int WindupHoldTicks;
    public int HomingDelayTicks;
    public int HoldingBossId;
    public HashSet<int> HitIds = new();
}

public sealed class MeteorWarning
{
    public float X;
    public float Y;
    public int DelayTicks = 20;
    public int MaxDelayTicks = 20;
    public int OwnerPlayerIndex;
    public float MagSnapshot;
    public float CritSnapshot;
    public int MeteorStyle; // 0 = hero star meteor, 1 = StoneGolem runic crag boulder, 2 = ElementalLord abyssal arcane comet
    public float ImpactRadius = 86f;
}

public sealed class EarthSpikeHazard
{
    public float X;
    public float Y;
    public int DelayTicks = 6;
    public int OwnerPlayerIndex;
    public float MagSnapshot;
    public float CritSnapshot;
    public int Facing = 1;
    public int FusionTheme; // 0 = base, 1 = Frost-Dragon glacial, 2 = Flame-Tiger magma
    public int FusionEvoForm;
    public int FusionStarLevel;
}

public sealed class GaleVortexHazard
{
    private static int _nextGaleVortexId = 1;
    public int Id = System.Threading.Interlocked.Increment(ref _nextGaleVortexId);
    public float X;
    public float Y;
    public float Radius = 156f;
    public int TicksLeft = 126;
    public int MaxTicks = 126;
    public int OwnerPlayerIndex;
    public float AtkSnapshot;
    public float CritSnapshot;
    public float TickDamageMult = 0.42f;
    public int FusionTheme; // 0=base emerald gale, 1=Frost-Dragon blizzard vortex, 2=Flame-Tiger firestorm vortex
    public int FusionEvoForm;
    public int FusionStarLevel;
}

public sealed class ArrowRainStorm
{
    public int OwnerPlayerIndex;
    public float StartX;
    public float EndX;
    public float SkyY;
    public int Facing = 1;
    public int TotalBolts = 16;
    public int SpawnedBolts = 0;
    public int TickTimer = 0;
    public float BoltDamageMult = 0.56f;
    public int FusionTheme;
    public int FusionEvoForm;
    public int FusionStarLevel;
    public int StormCastId;
}

public sealed class FirePillarHazard
{
    public float X;
    public float Y;
    public float CenterX;
    public int TicksLeft = 27;
    public int OwnerPlayerIndex;
    public float MagSnapshot;
    public float CritSnapshot;
    public int FusionTheme; // 0 = base, 1 = Frost-Dragon blizzard, 2 = Flame-Tiger inferno
    public int FusionEvoForm;
    public int FusionStarLevel;
}

public sealed class SwordQiPillarHazard
{
    public float X;
    public float Y;
    public int DelayTicks;
    public int WaveIndex;
    public int TotalWaves;
    public int CastId;
    public int OwnerPlayerIndex;
    public int Facing = 1;
    public float DamageMult;
    public int FusionTheme; // 0 = base golden, 1 = Frost-Dragon glacial, 2 = Flame-Tiger crimson-inferno
}

public sealed class LootDrop
{
    public int Id;
    public Vec2 Pos;
    public Vec2 Vel;
    public LootKind Kind = LootKind.Equipment;
    public bool IsGold
    {
        get => Kind == LootKind.Gold;
        set { if (value) Kind = LootKind.Gold; }
    }
    public int GoldAmount;
    public string? GemId;
    public string? PotionId;
    public ItemInstance? Item;
    public int LifeTicks = 1200;
    public int PickupDelayTicks = 28;
    public int AbsorbPlayerIndex = -1;
    public float AbsorbProgress = 0f;
    public Vec2 AbsorbStartPos;
}

public sealed class CombatVisualEvent
{
    public string Kind = ""; // dmg | crit | miss | heal | block | slash | nova | meteor | levelup | enhance
    public float X;
    public float Y;
    public float Radius;
    public int Facing = 1;
    public string Text = "";
}

/// <summary>
/// Deterministic 60Hz simulation engine implementing SDD v2.0 10-step tick loop.
/// </summary>
public sealed class SimulationWorld : ISimulationWorld
{
    public const float GroundY = 585f;
    public float WorldWidth => IsSafeTown ? 2200f : (CurrentChapter is >= 9 and <= 11 ? 3760f : 3520f);
    public static int GetDefaultChapterWaves(int chapter) => chapter <= 0 ? 1 : (chapter is >= 9 and <= 11 ? 6 : 5);
    public float GetWaveZoneMaxX(int wave)
    {
        if (IsSafeTown || wave >= TotalWaves) return WorldWidth;
        if (TotalWaves >= 6)
        {
            return wave switch
            {
                1 => 1020f,
                2 => 1540f,
                3 => 2060f,
                4 => 2580f,
                5 => 3100f,
                _ => WorldWidth
            };
        }
        return wave switch
        {
            1 => 1040f,
            2 => 1620f,
            3 => 2200f,
            4 => 2780f,
            _ => WorldWidth
        };
    }
    public float GetWaveAdvanceTriggerX(int clearedWave) => MathF.Max(680f, GetWaveZoneMaxX(clearedWave) - 160f);
    public float CameraX { get; set; } = 0f;
    private bool _externalCameraSync = false;

    private readonly Dictionary<int, int> _manaShieldIcd = new();
    private readonly Dictionary<int, int> _lastPoiseTick = new();
    private bool _lastHitWasCrit;

    public static int GetExpRequiredForLevel(int level)
    {
        int d = Math.Max(0, level - 1);
        int late = Math.Max(0, level - 12);
        int endgame = Math.Max(0, level - 25);
        return (int)MathF.Round(160f + d * 75f + d * d * 18f + late * late * 52f + endgame * endgame * 280f);
    }

    public float MaxCameraX => MathF.Max(0f, MathF.Min(WorldWidth, CurrentZoneMaxX) - 1280f);

    public void SyncCameraX(float camX)
    {
        CameraX = Math.Clamp(camX, 0f, MaxCameraX);
        _externalCameraSync = true;
        PinDownedPlayersToScreen();
    }

    private void PinDownedPlayersToScreen()
    {
        if (Players.Count < 2) return;
        bool anyAlive = false;
        bool anyDead = false;
        for (int i = 0; i < Players.Count; i++)
        {
            if (Players[i].State == HfState.Dead) anyDead = true;
            else anyAlive = true;
        }
        if (!anyAlive || !anyDead) return;

        float zoneLim = MathF.Min(WorldWidth, CurrentZoneMaxX);
        for (int i = 0; i < Players.Count; i++)
        {
            var pl = Players[i];
            if (pl.State != HfState.Dead) continue;
            if (pl.DownedScreenX < 0f)
                pl.DownedScreenX = Math.Clamp(pl.Pos.X - CameraX, 16f, 1280f - pl.Width - 16f);
            float pinnedWorldX = Math.Clamp(CameraX + pl.DownedScreenX, 16f, MathF.Max(16f, zoneLim - pl.Width - 16f));
            float surfY = GetSurfaceYBelow(pinnedWorldX + pl.Width * 0.5f, pl.Pos.Y + pl.Height);
            float targetY = surfY - pl.Height;
            float nextY = pl.Pos.Y < targetY ? MathF.Min(targetY, pl.Pos.Y + 6.0f) : targetY;
            pl.Pos = new Vec2(pinnedWorldX, nextY);
            pl.Vel = new Vec2(0f, 0f);
        }
    }

    private static float EncodePetVfxLineRadius(SpiritInstance sp)
        => sp.LineId == "flame_tiger" ? 5f : (sp.LineId == "frost_dragon" ? 4f : (sp.IsHealer ? 1f : (sp.LineId == "stone_golem" ? 2f : 3f)));

    private float GetPetZoneMaxX(float margin = 24f)
        => MathF.Max(margin + 32f, MathF.Min(WorldWidth, CurrentZoneMaxX) - margin);

    /// <summary>
    /// 赤焰华虎专属 10 秒（600 ticks）虎焰灼烧：每 1.0 秒（60 ticks）跳纯伤害数字，最高叠加 3 层（1.0x / 1.35x / 1.70x），无视目标 50% 防御，
    /// 并标记 TigerOwnerMask 使主人的角色攻击对该灼烧目标享受 -30% 抵抗力与 +3% 额外吸血！
    /// </summary>
    public void ApplyTigerBurnToEnemy(PlayerEntity owner, StatBlock ownerSt, SpiritInstance? tiger, EnemyEntity target, int addStacks = 1, int? overrideEvoForm = null, int? overrideStarLevel = null)
    {
        if (target.Dead) return;
        int evoForm = Math.Clamp(overrideEvoForm ?? tiger?.EvolutionForm ?? 1, 1, 4);
        int starLv = Math.Clamp(overrideStarLevel ?? tiger?.StarLevel ?? 0, 0, 3);
        float starMult = 1f + starLv * 0.12f;
        float bestPow = MathF.Max(ownerSt.Atk, ownerSt.Mag);
        float perSecScale = 0.18f + (evoForm - 1) * 0.065f; // 1阶0.18x / 2阶0.245x / 3阶0.31x / 4阶0.375x
        float defMit = 100f / (100f + MathF.Max(0f, target.Def * 0.50f)); // 半无视护甲
        float baseTickDmg = MathF.Max(4f, bestPow * perSecScale * starMult * defMit);
        int ownerBit = 1 << Math.Clamp(owner.PlayerIndex, 0, 7);

        for (int i = 0; i < target.Statuses.Count; i++)
        {
            var s = target.Statuses[i];
            if (s.Type == StatusType.Burn && s.IsTigerBurn)
            {
                s.RemainingTicks = 600; // 刷新回满 10.0s (600 ticks)
                s.TickInterval = 60;    // 1.0s 1跳，共 10 跳
                s.Stacks = Math.Clamp(s.Stacks + Math.Max(1, addStacks), 1, 3);
                s.TigerOwnerMask |= ownerBit;
                s.SourcePlayerIndex = owner.PlayerIndex;
                float stMult = s.Stacks == 3 ? 1.70f : (s.Stacks == 2 ? 1.35f : 1.00f);
                s.Magnitude = MathF.Max(s.Magnitude, baseTickDmg * stMult);
                return;
            }
        }

        int initStacks = Math.Clamp(addStacks, 1, 3);
        float initMult = initStacks == 3 ? 1.70f : (initStacks == 2 ? 1.35f : 1.00f);
        target.Statuses.Add(new StatusEffectInstance
        {
            Type = StatusType.Burn,
            IsTigerBurn = true,
            RemainingTicks = 600,
            TickInterval = 60,
            TickAccumulator = 0,
            Stacks = initStacks,
            Magnitude = baseTickDmg * initMult,
            SourcePlayerIndex = owner.PlayerIndex,
            TigerOwnerMask = ownerBit
        });
    }

    private void RevivePlayerSpirits(PlayerEntity p)
    {
        float maxZoneX = GetPetZoneMaxX(24f);
        foreach (var sp in p.ActiveSpirits)
        {
            sp.Hp = sp.MaxHp;
            sp.Mp = sp.MaxMp;
            sp.DownedTicks = 0;
            sp.InvulnTicks = 90;
            sp.ReviveFlashTicks = 45;
            sp.PendingSkillTicks = 0;
            sp.PendingSkillKind = 0;
            sp.PendingSkillTargetId = -1;
            sp.PendingSkillMult = 0f;
            sp.ActionAnimTicks = 0;
            sp.ActionAnimKind = 0;
            sp.Vel = default;
            bool canFly = PetCatalog.CanFly(sp.LineId);
            sp.OnGround = !canFly;
            float rx = Math.Clamp(p.Pos.X + p.Width * 0.5f - p.Facing * 42f, 24f, maxZoneX);
            float ry = canFly
                ? Math.Clamp(p.Pos.Y - 22f, 72f, GroundY - 36f)
                : Math.Clamp(GetSurfaceYBelow(rx, p.Pos.Y + p.Height) - 18f, 72f, GroundY - 18f);
            sp.Pos = new Vec2(rx, ry);
            SyncActiveSpiritToBag(p);
            VisualEvents.Add(new CombatVisualEvent
            {
                Kind = "pet_revive",
                X = sp.Pos.X,
                Y = sp.Pos.Y,
                Text = $"{sp.Name} 同步复活!",
                Radius = EncodePetVfxLineRadius(sp)
            });
        }
    }

    public int CurrentTick { get; private set; }
    public bool IsPaused { get; set; }
    public int SharedGold { get; set; } = 1600;
    public int SpiritEnergy { get; set; } = 320;
    private readonly HashSet<int> _bossFirstClearChapters = new();
    public const int BagGridColumns = 6;
    public const int BagGridRowsPerPage = 6;
    public const int BagPageSize = BagGridColumns * BagGridRowsPerPage; // 每页 6×6 = 36 格铺满
    public const int InitialUnlockedBagPages = 6;
    public const int TotalBagPages = 10;
    public const int InitialSharedBagSlots = InitialUnlockedBagPages * BagPageSize; // 前 6 页默认全开 = 216 格
    public const int MaxSharedBagSlots = TotalBagPages * BagPageSize; // 上限 10 页 = 360 格（后 4 页共 144 格逐格金币解锁）
    public int UnlockedBagSlots { get; set; } = InitialSharedBagSlots;

    private static readonly int[] s_lockedBagRowCosts =
    {
        // 第 7 页（70G ~ 120G/格）
        70, 80, 90, 100, 110, 120,
        // 第 8 页（130G ~ 180G/格）
        130, 140, 150, 160, 170, 180,
        // 第 9 页（190G ~ 240G/格）
        190, 200, 210, 220, 230, 240,
        // 第 10 页（250G ~ 300G/格；四页全开共 26,640G）
        250, 260, 270, 280, 290, 300
    };

    public int UnequippedBagCount
    {
        get
        {
            int cnt = 0;
            for (int i = 0; i < SharedInventory.Count; i++)
            {
                if (!IsItemEquippedByAnyPlayer(SharedInventory[i].Uuid))
                    cnt++;
            }
            return cnt;
        }
    }

    public bool IsSharedBagFull => UnequippedBagCount >= UnlockedBagSlots;

    public List<ItemInstance> GetUnequippedBagItems()
    {
        var list = new List<ItemInstance>(SharedInventory.Count);
        for (int i = 0; i < SharedInventory.Count; i++)
        {
            var it = SharedInventory[i];
            if (!IsItemEquippedByAnyPlayer(it.Uuid))
                list.Add(it);
        }
        return list;
    }

    public static int GetBagSlotUnlockCost(int slotIndex)
    {
        if (slotIndex < InitialSharedBagSlots) return 0;
        int lockedRow = Math.Max(0, (slotIndex - InitialSharedBagSlots) / BagGridColumns);
        return lockedRow < s_lockedBagRowCosts.Length
            ? s_lockedBagRowCosts[lockedRow]
            : s_lockedBagRowCosts[^1];
    }

    public (bool Ok, string Message) UnlockNextBagSlot()
    {
        if (UnlockedBagSlots >= MaxSharedBagSlots)
            return (false, $"背包容量已达上限（{MaxSharedBagSlots}/{MaxSharedBagSlots} 格）");
        int nextIdx = UnlockedBagSlots;
        int cost = GetBagSlotUnlockCost(nextIdx);
        if (SharedGold < cost)
            return (false, $"金币不足：解锁第 {nextIdx + 1} 号背包格需要 {cost}G（当前 {SharedGold}G）");
        SharedGold -= cost;
        UnlockedBagSlots++;
        return (true, $"花费 {cost}G 成功解锁【第 {UnlockedBagSlots} 号背包格】！当前容量 {UnlockedBagSlots}/{MaxSharedBagSlots} 格");
    }
    public List<SpiritInstance> SharedOwnedSpirits { get; set; } = new();
    public readonly List<ItemInstance> SharedInventory = new(); // 1P/2P 共用背包
    private int _bagFullWarnTick = -120;
    public int LuckyGems { get; set; } = 3;
    public int LowCrystals { get; set; } = 6;
    public int MidCrystals { get; set; } = 2;
    public int HighCrystals { get; set; } = 0;
    private readonly int[] _godHitCounters = new int[4];
    public Dictionary<string, int> SocketGemBag { get; set; } = new()
    {
        ["atk_1"] = 2,
        ["mag_1"] = 2,
        ["crit_1"] = 2,
        ["critdmg_1"] = 1,
        ["hp_1"] = 2,
        ["def_1"] = 1,
        ["mp_1"] = 1,
        ["spd_1"] = 1
    };

    public (bool Ok, string Message) SocketGemIntoItem(string itemUuid, string gemId)
    {
        var item = FindSharedItemByUuid(itemUuid);
        if (item == null) return (false, "未找到目标装备");
        var spec = GemCatalog.Get(gemId);
        if (spec == null) return (false, "无效的宝石类型");
        int maxS = item.EffectiveMaxSockets;
        if (maxS <= 0) return (false, "副手装备没有宝石孔位，无法镶嵌宝石");
        if (item.SocketedGems.Count >= maxS) return (false, $"该装备宝石孔位已满（{item.SocketedGems.Count}/{maxS}），可右键「重置」无损卸下");
        int stock = SocketGemBag.GetValueOrDefault(gemId);
        if (stock <= 0) return (false, $"背包中【{spec.Name}】数量不足");
        SocketGemBag[gemId] = stock - 1;
        item.SocketedGems.Add(gemId);
        RecalcAllPlayerVitals();
        return (true, $"镶嵌成功！【{item.Name}】获得 {spec.Name}（{spec.StatText}）");
    }

    public (bool Ok, string Message) ResetEquipmentItem(string itemUuid, bool resetEnhance, bool resetGems)
    {
        var item = FindSharedItemByUuid(itemUuid);
        if (item == null) return (false, "未找到目标装备");
        int gold = SharedGold, low = LowCrystals, mid = MidCrystals, high = HighCrystals;
        var res = ForgeAndEconomyService.ExecuteReset(item, resetEnhance, resetGems, ref gold, ref low, ref mid, ref high, SocketGemBag);
        SharedGold = gold; LowCrystals = low; MidCrystals = mid; HighCrystals = high;
        if (res.Ok) RecalcAllPlayerVitals();
        return res;
    }
    public int CurrentChapter { get; set; } = 1;
    public int HighestUnlockedChapter { get; set; } = 1;
    public StageDifficulty CurrentDifficulty { get; set; } = StageDifficulty.Normal;
    public bool AllDifficultiesSandboxUnlocked { get; set; } = false;
    public bool NightmareMode
    {
        get => CurrentDifficulty == StageDifficulty.Hell;
        set => CurrentDifficulty = value ? StageDifficulty.Hell : (CurrentDifficulty == StageDifficulty.Hell ? StageDifficulty.Normal : CurrentDifficulty);
    }
    public HashSet<int> EasyClearedChapters { get; } = new();
    public HashSet<int> ClearedChapters { get; } = new();
    public HashSet<int> HardClearedChapters { get; } = new();
    public HashSet<int> NightmareClearedChapters { get; } = new();
    public HashSet<string> DefeatedCodexIds { get; } = new();
    public HashSet<int> TreasureFragments { get; } = new();
    public HashSet<string> UnlockedBadges { get; } = new();

    public int GetManaShieldTicks(int playerIndex) => _manaShieldTicks.GetValueOrDefault(playerIndex, 0);
    public void ResetManaShieldForShowcase(int playerIdx)
    {
        _manaShieldIcd[playerIdx] = 0;
        _manaShieldTicks[playerIdx] = 0;
        if (playerIdx >= 0 && playerIdx < Players.Count) Players[playerIdx].ManaShieldPool = 0f;
    }

    public static string GetDifficultyLabel(StageDifficulty diff) => diff switch
    {
        StageDifficulty.Easy   => "简单",
        StageDifficulty.Normal => "普通",
        StageDifficulty.Hard   => "困难",
        StageDifficulty.Hell   => "地狱",
        _                      => "普通"
    };

    public static string GetDifficultyShortTag(StageDifficulty diff) => diff switch
    {
        StageDifficulty.Easy   => "易",
        StageDifficulty.Normal => "中",
        StageDifficulty.Hard   => "难",
        StageDifficulty.Hell   => "狱",
        _                      => "中"
    };

    public static float GetDifficultyGoldMult(StageDifficulty diff) => diff switch
    {
        StageDifficulty.Easy   => 0.80f,
        StageDifficulty.Normal => 1.00f,
        StageDifficulty.Hard   => 1.65f,
        StageDifficulty.Hell   => 2.40f,
        _                      => 1.00f
    };

    public static float GetDifficultyExpMult(StageDifficulty diff) => diff switch
    {
        StageDifficulty.Easy   => 0.85f,
        StageDifficulty.Normal => 1.00f,
        StageDifficulty.Hard   => 1.55f,
        StageDifficulty.Hell   => 2.15f,
        _                      => 1.00f
    };

    public static float GetDifficultyDropRateMult(StageDifficulty diff) => diff switch
    {
        StageDifficulty.Easy   => 0.80f,
        StageDifficulty.Normal => 1.00f,
        StageDifficulty.Hard   => 1.25f,
        StageDifficulty.Hell   => 1.50f,
        _                      => 1.00f
    };

    public bool IsDifficultyGloballySelectable(StageDifficulty diff) => diff switch
    {
        StageDifficulty.Easy   => true,
        StageDifficulty.Normal => true,
        StageDifficulty.Hard   => AllDifficultiesSandboxUnlocked || ClearedChapters.Count > 0 || HardClearedChapters.Count > 0 || NightmareClearedChapters.Count > 0,
        StageDifficulty.Hell   => AllDifficultiesSandboxUnlocked || HasClearedChapterAtDifficulty(11, StageDifficulty.Normal) || NightmareClearedChapters.Count > 0,
        _                      => true
    };

    public bool HasClearedChapterAtDifficulty(int ch, StageDifficulty diff)
    {
        if (ch <= 0) return true;
        return diff switch
        {
            StageDifficulty.Easy   => EasyClearedChapters.Contains(ch) || ClearedChapters.Contains(ch) || HardClearedChapters.Contains(ch) || NightmareClearedChapters.Contains(ch),
            StageDifficulty.Normal => ClearedChapters.Contains(ch) || HardClearedChapters.Contains(ch) || NightmareClearedChapters.Contains(ch),
            StageDifficulty.Hard   => HardClearedChapters.Contains(ch) || NightmareClearedChapters.Contains(ch),
            StageDifficulty.Hell   => NightmareClearedChapters.Contains(ch),
            _                      => ClearedChapters.Contains(ch)
        };
    }

    public bool CanEnterChapterAtDifficulty(int ch, StageDifficulty diff, out string reason)
    {
        reason = "";
        if (!IsChapterUnlocked(ch))
        {
            reason = "需先通关前置关卡方可解锁本章节！";
            return false;
        }
        if (ch <= 0) return true;
        if (diff == StageDifficulty.Hard && !AllDifficultiesSandboxUnlocked && !HasClearedChapterAtDifficulty(ch, StageDifficulty.Normal))
        {
            reason = "需先通关本关【普通】难度解锁困难！";
            return false;
        }
        if (diff == StageDifficulty.Hell)
        {
            if (!IsDifficultyGloballySelectable(StageDifficulty.Hell))
            {
                reason = "需先通关第11关【元素城堡】解锁【地狱】难度！";
                return false;
            }
            if (!AllDifficultiesSandboxUnlocked && !HasClearedChapterAtDifficulty(ch, StageDifficulty.Normal))
            {
                reason = "需先通关本关【普通】或【困难】难度方可挑战地狱模式！";
                return false;
            }
        }
        return true;
    }

    public void UnlockAllStagesAndDifficulties()
    {
        HighestUnlockedChapter = TotalChapters;
        AllDifficultiesSandboxUnlocked = true;
    }

    public (bool Ok, string Message) TrySetDifficulty(StageDifficulty target)
    {
        if (!IsSafeTown && !StageCleared)
            return (false, "关卡战斗进行中无法切换难度，请先通关或返回原色村再切换！");
        if (target == StageDifficulty.Hard && !IsDifficultyGloballySelectable(StageDifficulty.Hard))
            return (false, "需至少通关任意 1 关【普通】难度后，方可开启【困难】模式！");
        if (target == StageDifficulty.Hell && !IsDifficultyGloballySelectable(StageDifficulty.Hell))
            return (false, "需先通关第11关【元素城堡】解锁【地狱】难度！");
        CurrentDifficulty = target;
        string lbl = GetDifficultyLabel(target);
        float gm = GetDifficultyGoldMult(target);
        float dm = GetDifficultyDropRateMult(target);
        float em = GetDifficultyExpMult(target);
        string desc = target switch
        {
            StageDifficulty.Easy   => $"已切换至【{lbl}难度】：怪物强度降低，金币×{gm:0.00} · 关卡掉宝率×{dm:0.00} · 经验×{em:0.00}",
            StageDifficulty.Normal => $"已切换至【{lbl}难度】：原版标准强度，金币×{gm:0.00} · 关卡掉宝率×{dm:0.00} · 经验×{em:0.00}",
            StageDifficulty.Hard   => $"已切换至【{lbl}难度】：每波增刷精锐护卫，金币×{gm:0.00} · 关卡掉宝率×{dm:0.00} · 经验×{em:0.00}",
            StageDifficulty.Hell   => $"已切换至【{lbl}难度】：全地图升阶终局狂暴强度，金币×{gm:0.00} · 关卡掉宝率×{dm:0.00} · 经验×{em:0.00}！",
            _                      => $"已切换至【{lbl}难度】"
        };
        return (true, desc);
    }

    public (bool Ok, string Message) TrySetNightmareMode(bool enabled) =>
        TrySetDifficulty(enabled ? StageDifficulty.Hell : StageDifficulty.Normal);

    public const int MaxPlayerLevel = 50;
    public const int PetAutoPickupUnlockLevel = 10;
    public const int PartnerReviveRequiredTicks = 300; // 5.0 秒 (60Hz)，怪物攻击无法打断
    public const int PartnerReviveGraceMaxTicks = 90;  // 1.5 秒击退容错缓冲
    private readonly Dictionary<int, int> _bufferedSkillSlot = new();
    private readonly Dictionary<int, int> _skillBufferTicks = new();
    private readonly Dictionary<string, int> _godProcIcd = new();

    public float EffectiveDropChance(float baseChance) =>
        Math.Clamp(baseChance * GetDifficultyDropRateMult(CurrentDifficulty), 0.005f, 0.98f);

    public void SyncCodexBonusToPlayers()
    {
        int cnt = DefeatedCodexIds.Count;
        foreach (var pl in Players) pl.CodexUnlockedCount = cnt;
    }

    public bool TryUnlockCodexForChapter(int chapter)
    {
        var spec = CodexCatalog.ForChapter(chapter);
        if (spec == null || !DefeatedCodexIds.Add(spec.Id)) return false;
        SyncCodexBonusToPlayers();
        RecalcAllPlayerVitals();
        VisualEvents.Add(new CombatVisualEvent
        {
            Kind = "codex_unlock",
            X = Players.Count > 0 ? Players[0].Pos.X + 16f : 400f,
            Y = Players.Count > 0 ? Players[0].Pos.Y - 36f : 300f,
            Text = $"图鉴激活【{spec.Name}】全队攻/魔+2!"
        });
        return true;
    }

    public bool IsSafeTown => CurrentChapter == 0;
    public List<PoisonCloudHazard> PoisonClouds { get; } = new();

    public const int TotalChapters = 12; // 0 = 原色村, 1..11 = 主线与吧嗒路, 12 = 软云坡(石精灵并行支线)

    public bool IsChapterUnlocked(int ch)
    {
        if (ch <= 1) return true;
        if (ch == 4 || ch == 12) return HighestUnlockedChapter >= 2; // 击败原色广场蘑菇王后，三条宠物路线同时并联开启！
        return ch <= HighestUnlockedChapter;
    }

    public bool HasBoss => _spawnSlots.Any(s => s.IsBoss);

    public static string GetChapterName(int ch) => ch switch
    {
        0 => "原色村 (安全主城)",
        1 => "原色广场 (三宠分叉枢纽)",
        2 => "原色村的树林 (紫月兽路线)",
        3 => "茂密林宇",
        4 => "吧嗒路 (沃特宝支线)",
        5 => "雾霭森林",
        6 => "通天藤林",
        7 => "枯藤沼泽",
        8 => "藤梯沼泽",
        9 => "岩石丘陵",
        10 => "图腾山丘",
        11 => "元素城堡 (终极殿堂)",
        _ => "软云坡 (石像兽支线)"
    };

    public static string GetChapterBossName(int ch) => ch switch
    {
        0 => "安全区 (铁匠/传送门)",
        1 => "BOSS: 蘑菇王",
        2 => "BOSS: 壮壮兔",
        3 => "无BOSS (野怪刷装图)",
        4 => "BOSS: 吧嗒路",
        5 => "BOSS: 树妖王",
        6 => "BOSS: 腹地红眼蛇",
        7 => "BOSS: 猴精壮壮",
        8 => "无BOSS (藤梯刷装图)",
        9 => "BOSS: 石怪",
        10 => "BOSS: 黑暗刺客",
        11 => "终极BOSS: 元素领主",
        _ => "石精灵栖息地 (精英软云石魔)"
    };

    public static string GetChapterSkillHint(int ch) => ch switch
    {
        0 => "安全主城：按[F]铁匠强化 · [B]共享背包 · 右侧传送门/按[G]打开大地图",
        1 => "蘑菇王：拉开距离发孢子球，近身重压跳砸",
        2 => "壮壮兔：高频连跳蹦跶 + 高速萝卜飞弹",
        3 => "茂密林宇：密集野怪出没，无BOSS，适合刷单/双手武器",
        4 => "吧嗒路：举杖引导回血！近战或远程技能/跳跃斜射均可立即打断破防",
        5 => "树妖王：极高攻击力 + 口吐持续追踪黑气团",
        6 => "腹地红眼蛇：连吐大面积滞留毒雾团，近战突刺或登高台远程风筝均可克制",
        7 => "猴精壮壮：暴走高速冲撞 + 狂暴跳砸连击",
        8 => "藤梯沼泽：多层藤梯野怪密集，无BOSS，爆全槽位装备",
        9 => "石怪：高防霸体震地波 + 高空预警落石",
        10 => "黑暗刺客：追踪瞬步背刺 + 追踪暗影飞镖",
        11 => "元素领主：圣光冲击 + 陨石齐射 + 追踪暗影雷球",
        _ => "精英软云石魔：高防霸体震地波 + 高空预警落石（50%概率掉落石像恶魔）"
    };
    public bool StageCleared { get; private set; }
    public int StageClearBannerTicks { get; private set; }
    public int ChapterKills { get; private set; }
    public int CurrentWave { get; private set; } = 1;
    public int TotalWaves { get; private set; } = 1;
    public float CurrentZoneMaxX { get; private set; } = 2200f;
    public int AliveEnemyCount => Enemies.Count(e => !e.Dead);
    public bool IsWaveLocked => !IsSafeTown && !StageCleared && AliveEnemyCount > 0;
    public bool ShowGoPrompt => !IsSafeTown && !StageCleared && CurrentWave < TotalWaves && AliveEnemyCount == 0;

    private sealed class EnemySpawnSlot
    {
        public string Name = "";
        public float X;
        public float Y;
        public float Hp;
        public bool IsBoss;
        public BossKind BossKind;
        public MobVisualKind VisualKind;
        public int WaveIndex = 1;
        public int ActiveEnemyId = -1;
    }
    private readonly List<EnemySpawnSlot> _spawnSlots = new();
    public bool StageFailed { get; private set; }
    public bool InfiniteHeroRevive { get; set; } = false;
    public bool PetSurvivalMode { get; set; } = true;
    public bool InfinitePetRevive { get; set; } = true;

    public void SetInfiniteHeroRevive(bool enabled)
    {
        InfiniteHeroRevive = enabled;
        if (enabled)
        {
            StageFailed = false;
            foreach (var pl in Players)
            {
                if (pl.State == HfState.Dead && pl.SoulReviveTicks < 0)
                    pl.SoulReviveTicks = 60;
            }
        }
    }

    public void SetPetSurvivalMode(bool enabled)
    {
        PetSurvivalMode = enabled;
        if (!enabled)
        {
            foreach (var pl in Players)
            {
                foreach (var sp in pl.ActiveSpirits)
                {
                    if (sp.DownedTicks > 0)
                    {
                        sp.DownedTicks = 0;
                        sp.Hp = sp.MaxHp;
                        sp.Mp = sp.MaxMp;
                        sp.ReviveFlashTicks = 36;
                        VisualEvents.Add(new CombatVisualEvent
                        {
                            Kind = "pet_revive",
                            X = sp.Pos.X,
                            Y = sp.Pos.Y,
                            Text = $"{sp.Name} 苏醒!",
                            Radius = EncodePetVfxLineRadius(sp)
                        });
                    }
                    else
                    {
                        sp.Hp = sp.MaxHp;
                    }
                }
            }
        }
    }

    public void SetInfinitePetRevive(bool enabled)
    {
        InfinitePetRevive = enabled;
        if (enabled)
        {
            foreach (var pl in Players)
                foreach (var sp in pl.ActiveSpirits)
                    if (sp.DownedTicks > 240) sp.DownedTicks = 240;
        }
    }

    public readonly DeterministicRng Rng;
    private readonly DeterministicRng _petTimingRng;
    public readonly CombatResolver Combat;
    public readonly EquipmentService Equipment;
    public readonly HomingOrbSystem Orbs;
    public readonly ForgeAndEconomyService Forge;

    public readonly List<PlayerEntity> Players = new();
    public readonly List<EnemyEntity> Enemies = new();
    public readonly List<ProjectileEntity> Projectiles = new();
    public readonly List<MeteorWarning> Meteors = new();
    public readonly List<EarthSpikeHazard> EarthSpikes = new();
    public readonly List<FirePillarHazard> FirePillars = new();
    public readonly List<GaleVortexHazard> GaleVortices = new();
    public readonly List<ArrowRainStorm> ArrowRainStorms = new();
    public readonly List<SwordQiPillarHazard> SwordQiPillars = new();
    private int _nextSwordQiCastId = 1;
    private readonly Dictionary<int, Dictionary<int, int>> _swordQiCastHitCounts = new();
    public readonly List<LootDrop> Loots = new();
    public readonly List<CombatVisualEvent> VisualEvents = new();

    public const int MaxPetLevel = 30;
    private int _nextStarNovaVolleyId = 1;
    private readonly HashSet<int> _triggeredStarNovaVolleys = new();

    public float GetSurfaceYBelow(float x, float y)
    {
        float bestY = GroundY;
        for (int i = 0; i < OneWayPlatforms.Count; i++)
        {
            var pl = OneWayPlatforms[i];
            if (x >= pl.X && x <= pl.X + pl.W && pl.Y >= y - 24f && pl.Y < bestY)
                bestY = pl.Y;
        }
        return bestY;
    }

    public readonly List<Rect2D> OneWayPlatforms = new()
    {
        new Rect2D(240, 480, 210, 14),
        new Rect2D(560, 395, 220, 14),
        new Rect2D(940, 480, 220, 14),
        new Rect2D(1300, 395, 230, 14),
        new Rect2D(1680, 480, 220, 14)
    };

    // Forward-compatible extensible world persistence state (round-tripped losslessly across Load/Save)
    public Dictionary<string, long> CustomCurrencies = new();
    public Dictionary<string, StageProgressRecord> StageRecords = new();
    public HashSet<string> FeatureFlags = new();
    public Dictionary<string, long> CustomCounters = new();
    public Dictionary<string, string> WorldMeta = new();
    public Dictionary<string, int> UnrecognizedPotions = new();
    public List<string> SaveMigrationHistory = new();
    public Dictionary<string, System.Text.Json.JsonElement>? SaveExtensionData;

    private int _nextEnemyId = 1;
    private int _nextLootId = 1;
    private readonly Dictionary<int, int> _attackCd = new();
    private readonly Dictionary<int, int> _lastAttackMaxCd = new();
    private readonly Dictionary<int, int> _comboStep = new();
    private readonly Dictionary<int, int> _comboIdleTicks = new();
    private readonly List<int> _tmpHitCdKeys = new(16);
    private readonly List<string> _tmpPetLineKeys = new(8);
    private readonly StatBlock _scratchStats = new();
    private readonly StatBlock _scratchPetOwnerStats = new();
    private readonly StatBlock _scratchEnemyAtkStats = new() { CritRate = 0.05f };
    private static readonly float[] s_airAnglesLow = { -18f, 0f, 8.5f };
    private static readonly float[] s_airAnglesHigh = { -7.5f, 0f, 22f };
    private static readonly float[] s_airAnglesMid = { -18f, 0f, 18f };
    private static readonly float[] s_firePillarOffsets = { -110f, -54f, 54f, 110f };
    private static readonly float[] s_partingBackVy = { -2.4f, 0.5f, 3.4f };
    private static readonly float[] s_tigerEmpFangVy = { -1.6f, 1.2f };
    private static readonly float[] s_moonF3Angles = { -0.15f, 0.15f };
    private static readonly float[] s_moonF4Angles = { -0.22f, 0f, 0.22f };

    public int GetAttackCooldown(int playerIndex) => _attackCd.GetValueOrDefault(playerIndex, 0);
    public int GetLastAttackMaxCooldown(int playerIndex) => Math.Max(6, _lastAttackMaxCd.GetValueOrDefault(playerIndex, 16));

    public StatBlock GetPlayerStats(PlayerEntity p)
    {
        if (p.CachedStatsTick != CurrentTick)
        {
            StatAggregator.ComputeInto(p, p.CachedStats);
            p.CachedStatsTick = CurrentTick;
        }
        return p.CachedStats;
    }

    private static void CopyStats(StatBlock srcSt, StatBlock dstSt)
    {
        dstSt.MaxHp = srcSt.MaxHp; dstSt.MaxMp = srcSt.MaxMp;
        dstSt.Atk = srcSt.Atk; dstSt.Mag = srcSt.Mag; dstSt.Def = srcSt.Def;
        dstSt.Acc = srcSt.Acc; dstSt.Eva = srcSt.Eva;
        dstSt.CritRate = srcSt.CritRate; dstSt.CritDmg = srcSt.CritDmg;
        dstSt.AttackSpeed = srcSt.AttackSpeed; dstSt.MoveSpeed = srcSt.MoveSpeed;
        dstSt.Cdr = srcSt.Cdr; dstSt.LifeSteal = srcSt.LifeSteal;
        dstSt.FlatPen = srcSt.FlatPen; dstSt.PctPen = srcSt.PctPen;
        dstSt.BlockChance = srcSt.BlockChance; dstSt.MpRegenPerSec = srcSt.MpRegenPerSec;
        dstSt.BowRangeMult = srcSt.BowRangeMult; dstSt.ArrowPierceCount = srcSt.ArrowPierceCount;
        dstSt.AirTripleBonusSet = srcSt.AirTripleBonusSet; dstSt.PierceRampBonusSet = srcSt.PierceRampBonusSet;
    }
    private readonly Dictionary<int, int> _whirlTicks = new();
    private readonly Dictionary<int, int> _mageCastHoldTicks = new();
    private readonly Dictionary<int, int> _mageCastHoldSlot = new();
    private readonly Dictionary<int, int> _dashTicks = new();
    private readonly Dictionary<int, int> _runAttackTicks = new();
    private readonly Dictionary<int, int> _archerGroundShotStep = new();
    private readonly Dictionary<int, int> _preMoveFacing = new();
    private bool _inStepProjectiles;
    private bool _inStepMeteors;
    private bool _inStepEarthSpikes;

    private void ClearEnemyMeteors()
    {
        if (_inStepMeteors)
        {
            for (int mi = 0; mi < Meteors.Count; mi++)
                if (Meteors[mi].OwnerPlayerIndex < 0) Meteors[mi].DelayTicks = -9999;
        }
        else
        {
            Meteors.RemoveAll(mt => mt.OwnerPlayerIndex < 0);
        }
    }

    private void ClearEnemyEarthSpikes()
    {
        if (_inStepEarthSpikes)
        {
            for (int si = 0; si < EarthSpikes.Count; si++)
                if (EarthSpikes[si].OwnerPlayerIndex < 0) EarthSpikes[si].DelayTicks = -9999;
        }
        else
        {
            EarthSpikes.RemoveAll(sp => sp.OwnerPlayerIndex < 0);
        }
    }

    private void ClearEnemyProjectiles(bool windupOnly)
    {
        if (_inStepProjectiles)
        {
            for (int pi = 0; pi < Projectiles.Count; pi++)
            {
                var epr = Projectiles[pi];
                if (epr.IsEnemy && (!windupOnly || epr.WindupHoldTicks > 0))
                    epr.Active = false;
            }
        }
        else
        {
            if (windupOnly) Projectiles.RemoveAll(pr => pr.IsEnemy && pr.WindupHoldTicks > 0);
            else Projectiles.RemoveAll(pr => pr.IsEnemy);
        }
    }
    private readonly Dictionary<int, int> _archerBowProcCounter = new();
    private readonly HashSet<int> _partingVolleyIds = new();
    private readonly Dictionary<int, int> _fusionHitCdReduceIcd = new();
    public int GetArcherGroundShotStep(int playerIndex) => _archerGroundShotStep.GetValueOrDefault(playerIndex, 0);
    private readonly Dictionary<long, int> _volleyHitCounts = new();
    private readonly Dictionary<long, int> _arrowRainHitCounts = new();
    private int _nextVolleyGroupId = 1;
    private int _nextArrowRainStormId = 1;
    private readonly Dictionary<int, int> _earthShatterPhase = new();
    private readonly Dictionary<int, int> _earthShatterHang = new();
    private readonly Dictionary<int, int> _heavySlashDelay = new();
    private readonly Dictionary<int, int> _manaShieldTicks = new();
    public Dictionary<string, int> SharedPotionBag { get; private set; } = new();
    private readonly Dictionary<int, int> _hpPotions = new();
    private readonly Dictionary<int, int> _mpPotions = new();

    public SimulationWorld(ulong seed = 0x5EED_2026_1222UL)
    {
        Rng = new DeterministicRng(seed);
        _petTimingRng = new DeterministicRng(seed ^ 0x9E37_79B9_5045_5454UL);
        Combat = new CombatResolver(Rng);
        Equipment = new EquipmentService();
        Orbs = new HomingOrbSystem(48);
        Forge = new ForgeAndEconomyService(Rng);
    }

    public int GetSharedPotionCount(string potionId) => SharedPotionBag.GetValueOrDefault(potionId, 0);

    public void AddSharedPotion(string potionId, int amount)
    {
        if (amount <= 0 || PotionCatalog.Get(potionId) == null) return;
        SharedPotionBag[potionId] = GetSharedPotionCount(potionId) + amount;
    }

    public int GetHpPotions(int playerIndex)
    {
        int sum = 0;
        foreach (var kv in SharedPotionBag)
            if (kv.Value > 0 && (PotionCatalog.Get(kv.Key)?.IsHp ?? false)) sum += kv.Value;
        if (playerIndex >= 0 && playerIndex < Players.Count)
            foreach (var sl in Players[playerIndex].ItemBelt)
                if (!sl.IsEmpty && (PotionCatalog.Get(sl.PotionId)?.IsHp ?? false)) sum += sl.Count;
        return sum;
    }

    public int GetMpPotions(int playerIndex)
    {
        int sum = 0;
        foreach (var kv in SharedPotionBag)
            if (kv.Value > 0 && (PotionCatalog.Get(kv.Key)?.IsMp ?? false)) sum += kv.Value;
        if (playerIndex >= 0 && playerIndex < Players.Count)
            foreach (var sl in Players[playerIndex].ItemBelt)
                if (!sl.IsEmpty && (PotionCatalog.Get(sl.PotionId)?.IsMp ?? false)) sum += sl.Count;
        return sum;
    }

    public int FindFirstEmptyBeltSlot(int playerIndex)
    {
        if (playerIndex < 0 || playerIndex >= Players.Count) return -1;
        var belt = Players[playerIndex].ItemBelt;
        for (int i = 0; i < PlayerEntity.MaxItemBeltSlots; i++)
            if (belt[i].IsEmpty) return i;
        return -1;
    }

    public bool IsPlayerItemBeltFull(int playerIndex) => FindFirstEmptyBeltSlot(playerIndex) < 0;

    public int FindBeltSlotWithPotion(int playerIndex, string? potionId)
    {
        if (string.IsNullOrEmpty(potionId) || playerIndex < 0 || playerIndex >= Players.Count) return -1;
        var belt = Players[playerIndex].ItemBelt;
        for (int i = 0; i < PlayerEntity.MaxItemBeltSlots; i++)
            if (!belt[i].IsEmpty && belt[i].PotionId == potionId) return i;
        return -1;
    }

    /// <summary>
    /// Moves `quantity` bottles of `potionId` from SharedPotionBag into the player's 4-slot ItemBelt.
    /// - If explicitTargetSlot is -1: automatically places into the first empty slot (0..3).
    /// - If all 4 slots are full (or explicitTargetSlot holds a different potion) and !confirmReplaceOccupied:
    ///   returns NeedsReplaceConfirm == true with preview of the slot to be replaced (Slot 3 when belt is full), mutating NOTHING!
    /// - When confirmReplaceOccupied == true: returns the replaced slot's potions back into SharedPotionBag first, then assigns the new stack.
    /// </summary>
    public (bool Ok, bool NeedsReplaceConfirm, int TargetSlot, PotionBeltSlot? ReplacedPreview, string Message) AssignPotionToPlayerBelt(
        int playerIndex,
        string potionId,
        int quantity,
        int explicitTargetSlot = -1,
        bool confirmReplaceOccupied = false)
    {
        if (playerIndex < 0 || playerIndex >= Players.Count)
            return (false, false, -1, null, "目标角色不存在");
        var spec = PotionCatalog.Get(potionId);
        if (spec == null)
            return (false, false, -1, null, "未知药水类型");
        int avail = GetSharedPotionCount(potionId);
        if (avail <= 0)
            return (false, false, -1, null, $"共享背包中暂无【{spec.Name}】");

        int qty = Math.Clamp(quantity, 1, avail);
        var belt = Players[playerIndex].ItemBelt;
        string pLabel = $"{playerIndex + 1}P";
        int maxStack = PotionCatalog.GetMaxBeltStack(spec.Category);
        qty = Math.Min(qty, maxStack);

        int targetSlot;
        if (explicitTargetSlot >= 0 && explicitTargetSlot < PlayerEntity.MaxItemBeltSlots)
        {
            targetSlot = explicitTargetSlot;
            var cur = belt[targetSlot];
            if (cur.IsEmpty)
            {
                DeductSharedPotion(potionId, qty);
                belt[targetSlot].PotionId = potionId;
                belt[targetSlot].Count = qty;
                return (true, false, targetSlot, null, $"已将【{spec.Name} ×{qty}】放入 {pLabel} 物品栏第 {targetSlot + 1} 格");
            }
            if (cur.PotionId == potionId)
            {
                int room = maxStack - cur.Count;
                if (room <= 0)
                    return (false, false, targetSlot, null, $"{pLabel} 物品栏第 {targetSlot + 1} 格【{spec.Name}】已达单槽携带上限（{maxStack} 瓶）");
                int addQty = Math.Min(qty, room);
                DeductSharedPotion(potionId, addQty);
                belt[targetSlot].Count += addQty;
                return (true, false, targetSlot, null, $"已向 {pLabel} 物品栏第 {targetSlot + 1} 格补充【{spec.Name} ×{addQty}】");
            }
            // Occupied by a different potion -> requires confirmation!
            if (!confirmReplaceOccupied)
            {
                var oldSpec = PotionCatalog.Get(cur.PotionId);
                return (false, true, targetSlot, cur.Clone(),
                    $"{pLabel} 物品栏第 {targetSlot + 1} 格已有【{oldSpec?.Name ?? cur.PotionId} ×{cur.Count}】，确认后将替换并退回背包");
            }
            var replacedSlot = cur.Clone();
            AddSharedPotion(replacedSlot.PotionId!, replacedSlot.Count);
            DeductSharedPotion(potionId, qty);
            belt[targetSlot].PotionId = potionId;
            belt[targetSlot].Count = qty;
            var repSpec = PotionCatalog.Get(replacedSlot.PotionId);
            return (true, false, targetSlot, replacedSlot,
                $"已替换 {pLabel} 物品栏第 {targetSlot + 1} 格，原【{repSpec?.Name ?? replacedSlot.PotionId} ×{replacedSlot.Count}】已退回共享背包");
        }

        // Auto-arrange mode: first merge into an existing slot holding the exact same potionId if present!
        int existingSame = FindBeltSlotWithPotion(playerIndex, potionId);
        if (existingSame >= 0)
        {
            int room = maxStack - belt[existingSame].Count;
            if (room <= 0)
                return (false, false, existingSame, null, $"{pLabel} 物品栏【{spec.Name}】已达单槽携带上限（{maxStack} 瓶）");
            int addQty = Math.Min(qty, room);
            DeductSharedPotion(potionId, addQty);
            belt[existingSame].Count += addQty;
            return (true, false, existingSame, null, $"已向 {pLabel} 物品栏第 {existingSame + 1} 格补充【{spec.Name} ×{addQty}】");
        }

        // Next, place into FIRST EMPTY slot!
        int firstEmpty = FindFirstEmptyBeltSlot(playerIndex);
        if (firstEmpty >= 0)
        {
            DeductSharedPotion(potionId, qty);
            belt[firstEmpty].PotionId = potionId;
            belt[firstEmpty].Count = qty;
            return (true, false, firstEmpty, null, $"已将【{spec.Name} ×{qty}】放入 {pLabel} 物品栏第 {firstEmpty + 1} 格");
        }

        // All 4 slots are FULL -> target LAST slot (index 3), prompt replacement & return replaced items to bag!
        targetSlot = PlayerEntity.MaxItemBeltSlots - 1;
        var lastCur = belt[targetSlot];
        if (!confirmReplaceOccupied)
        {
            var lastSpec = PotionCatalog.Get(lastCur.PotionId);
            return (false, true, targetSlot, lastCur.Clone(),
                $"{pLabel} 物品栏已满（4/4）！是否替换最后一个位置（第4格）的【{lastSpec?.Name ?? lastCur.PotionId} ×{lastCur.Count}】并将其退回背包？");
        }

        var oldLast = lastCur.Clone();
        AddSharedPotion(oldLast.PotionId!, oldLast.Count);
        int postAvail = GetSharedPotionCount(potionId);
        int finalQty = Math.Clamp(Math.Min(qty, maxStack), 1, postAvail);
        DeductSharedPotion(potionId, finalQty);
        belt[targetSlot].PotionId = potionId;
        belt[targetSlot].Count = finalQty;
        var oldLastSpec = PotionCatalog.Get(oldLast.PotionId);
        return (true, false, targetSlot, oldLast,
            $"已将【{spec.Name} ×{finalQty}】替换至 {pLabel} 物品栏第 4 格，原【{oldLastSpec?.Name ?? oldLast.PotionId} ×{oldLast.Count}】已退回背包");
    }

    private void DeductSharedPotion(string potionId, int qty)
    {
        int rem = GetSharedPotionCount(potionId) - qty;
        if (rem <= 0) SharedPotionBag.Remove(potionId);
        else SharedPotionBag[potionId] = rem;
    }

    public (bool Ok, string Message) ReturnBeltSlotToBag(int playerIndex, int slotIndex)
    {
        if (playerIndex < 0 || playerIndex >= Players.Count) return (false, "角色不存在");
        if (slotIndex < 0 || slotIndex >= PlayerEntity.MaxItemBeltSlots) return (false, "物品格越界");
        var sl = Players[playerIndex].ItemBelt[slotIndex];
        if (sl.IsEmpty) return (false, "该物品格为空");
        var spec = PotionCatalog.Get(sl.PotionId);
        int cnt = sl.Count;
        AddSharedPotion(sl.PotionId!, cnt);
        sl.Clear();
        return (true, $"已将【{spec?.Name ?? "药水"} ×{cnt}】退回共享药水背包");
    }

    /// <summary>
    /// Moves, merges (same PotionId), or swaps (different PotionId) an equipped potion stack between any two HUD ItemBelt slots (including 1P <-> 2P).
    /// </summary>
    public (bool Ok, string Message) MoveOrSwapBeltSlots(int fromPlayer, int fromSlot, int toPlayer, int toSlot)
    {
        if (fromPlayer < 0 || fromPlayer >= Players.Count || toPlayer < 0 || toPlayer >= Players.Count)
            return (false, "目标角色不存在");
        if (fromSlot < 0 || fromSlot >= PlayerEntity.MaxItemBeltSlots || toSlot < 0 || toSlot >= PlayerEntity.MaxItemBeltSlots)
            return (false, "物品格越界");
        if (fromPlayer == toPlayer && fromSlot == toSlot)
            return (false, "物品栏位置未改变");

        var srcSlot = Players[fromPlayer].ItemBelt[fromSlot];
        if (srcSlot.IsEmpty || string.IsNullOrEmpty(srcSlot.PotionId))
            return (false, "源物品格为空");

        var dstSlot = Players[toPlayer].ItemBelt[toSlot];
        var srcSpec = PotionCatalog.Get(srcSlot.PotionId);
        string toLabel = $"{toPlayer + 1}P";

        if (dstSlot.IsEmpty)
        {
            int moved = srcSlot.Count;
            dstSlot.PotionId = srcSlot.PotionId;
            dstSlot.Count = moved;
            srcSlot.Clear();
            string verb = fromPlayer == toPlayer ? "移至" : "转移至";
            return (true, $"已将【{srcSpec?.Name ?? "药水"} ×{moved}】{verb} {toLabel} 物品栏第 {toSlot + 1} 格");
        }

        if (dstSlot.PotionId == srcSlot.PotionId)
        {
            int added = srcSlot.Count;
            dstSlot.Count += added;
            srcSlot.Clear();
            return (true, $"已将【{srcSpec?.Name ?? "药水"} ×{added}】合并至 {toLabel} 物品栏第 {toSlot + 1} 格（共 ×{dstSlot.Count}）");
        }

        string? oldDstId = dstSlot.PotionId;
        int oldDstCnt = dstSlot.Count;
        var dstOldSpec = PotionCatalog.Get(oldDstId);
        dstSlot.PotionId = srcSlot.PotionId;
        dstSlot.Count = srcSlot.Count;
        srcSlot.PotionId = oldDstId;
        srcSlot.Count = oldDstCnt;
        return (true, $"已互换物品栏位置：【{srcSpec?.Name ?? "药水"}】⇄【{dstOldSpec?.Name ?? "药水"}】");
    }

    public (bool Ok, int GoldEarned, string Message) SellSharedPotion(string potionId, int quantity)
    {
        var spec = PotionCatalog.Get(potionId);
        if (spec == null) return (false, 0, "未知药水");
        int avail = GetSharedPotionCount(potionId);
        if (avail <= 0) return (false, 0, $"背包中暂无【{spec.Name}】");
        int qty = Math.Clamp(quantity, 1, avail);
        int gold = qty * spec.SellGold;
        DeductSharedPotion(potionId, qty);
        SharedGold += gold;
        return (true, gold, $"已出售【{spec.Name} ×{qty}】，获得 +{gold}G");
    }

    public string RollPotionIdForChapter(bool isHp, int chapter, bool isBoss = false)
    {
        int effCh = chapter == 12 ? 3 : Math.Max(1, chapter);
        int tier;
        if (effCh <= 3)
            tier = ((effCh == 3 || NightmareMode) && Rng.Chance(isBoss ? 0.35f : 0.15f)) ? 2 : 1;
        else if (effCh <= 6)
            tier = ((effCh == 6 || NightmareMode) && Rng.Chance(isBoss ? 0.40f : 0.18f)) ? 3 : 2;
        else if (effCh <= 9)
            tier = ((effCh == 9 || NightmareMode) && Rng.Chance(isBoss ? 0.40f : 0.18f)) ? 4 : 3;
        else
            tier = (isBoss || NightmareMode || Rng.Chance(0.75f)) ? 4 : 3;
        return PotionCatalog.GetByTier(isHp, tier).Id;
    }
    public int GetWhirlTicks(int playerIndex) => _whirlTicks.GetValueOrDefault(playerIndex, 0);
    public int GetMageCastHoldTicks(int playerIndex) => _mageCastHoldTicks.GetValueOrDefault(playerIndex, 0);
    public int GetMageCastHoldSlot(int playerIndex) => _mageCastHoldSlot.GetValueOrDefault(playerIndex, 0);
    public int GetDashTicks(int playerIndex) => _dashTicks.GetValueOrDefault(playerIndex, 0);
    public int GetRunAttackTicks(int playerIndex) => _runAttackTicks.GetValueOrDefault(playerIndex, 0);
    public int GetEarthShatterPhase(int playerIndex) => _earthShatterPhase.GetValueOrDefault(playerIndex, 0);
    public int GetEarthShatterHang(int playerIndex) => _earthShatterHang.GetValueOrDefault(playerIndex, 0);

    public PlayerEntity AddPlayer(PlayerClass cls, string name)
    {
        var p = new PlayerEntity
        {
            PlayerIndex = Players.Count,
            Class = cls,
            Name = name,
            Width = 26, Height = 42, Pos = new Vec2(160 + Players.Count * 50, GroundY - 42),
            Inventory = SharedInventory
        };
        // 经典开荒体验：1 级仅携带一把初始白色基础武器，无防具与饰品，通过打怪掉落与打造逐步成长
        if (cls == PlayerClass.Mage)
        {
            var wand = new ItemInstance { TemplateId = "wp_starter_wand", Name = "新手木杖", HandType = HandType.OneHand, Category = WeaponCategory.Wand, Rarity = Rarity.Common, ClassReq = ClassRequirement.MageOnly, Mag = 12, AttackSpeed = 1.15f };
            p.Inventory.Add(wand);
            p.Loadouts[0] = new LoadoutPreset { IsTwoHanded = false, RightHandUuid = wand.Uuid };
            p.Loadouts[1] = new LoadoutPreset { IsTwoHanded = true };
        }
        else if (cls == PlayerClass.Archer)
        {
            // 神箭手 1 级仅赠送右手一把基础白色「新手铁箭」，左手无弓（出门持箭当匕首近战开荒，待掉落或商店购入长弓后解锁远程射箭！）
            var arr = new ItemInstance { TemplateId = "wp_starter_arrow", Name = "新手铁箭", HandType = HandType.OneHand, Category = WeaponCategory.Arrow, Rarity = Rarity.Common, ClassReq = ClassRequirement.ArcherOnly, Atk = 13, ArrowPierce = 1, AttackSpeed = 1.22f, WeaponSubKind = 0 };
            p.Inventory.Add(arr);
            p.Loadouts[0] = new LoadoutPreset { IsTwoHanded = false, RightHandUuid = arr.Uuid, LeftHandUuid = null };
            p.Loadouts[1] = new LoadoutPreset { IsTwoHanded = false };
        }
        else
        {
            var s1 = new ItemInstance { TemplateId = "wp_starter_sword", Name = "新手短剑", HandType = HandType.OneHand, Category = WeaponCategory.Sword, Rarity = Rarity.Common, ClassReq = ClassRequirement.SwordsmanOnly, Atk = 12, AttackSpeed = 1.15f };
            p.Inventory.Add(s1);
            p.Loadouts[0] = new LoadoutPreset { IsTwoHanded = false, RightHandUuid = s1.Uuid };
            p.Loadouts[1] = new LoadoutPreset { IsTwoHanded = true };
        }
        p.SkillLevels = new[] { 1, 1, 1, 1 };
        p.SkillPoints = 0;
        // 初始无宠物：需在特定关卡击败 BOSS 概率直接获取并加入「共享宠物背包」
        p.ActiveSpirits.Clear();
        p.ActiveSpiritIndex = 0;
        p.ExpNext = GetExpRequiredForLevel(1);
        if (Players.Count == 0)
        {
            SharedPotionBag["hp_1"] = 8;
            SharedPotionBag["mp_1"] = 8;
        }

        p.CodexUnlockedCount = DefeatedCodexIds.Count;
        var st = StatAggregator.Compute(p);
        p.MaxHp = p.Hp = st.MaxHp;
        p.MaxMp = p.Mp = st.MaxMp;
        Players.Add(p);
        return p;
    }

    public const int MaxSharedPetSlots = 48;

    public const float BossPetDropChance = 0.50f;

    public readonly record struct PetEquipSynergy(float PowerMult, float CdMult, float DamageTakenMult, float MpOnPetHit, bool HasBeast4Pc, bool HasBanner);

    public PetEquipSynergy ComputePetEquipSynergy(PlayerEntity p)
    {
        var setCounts = StatAggregator.GetActiveSetCounts(p);
        int bsv = setCounts.GetValueOrDefault("beast_sovereign");
        float power = 1.0f;
        float cd = 1.0f;
        float dmgTaken = 1.0f;
        float mpOnHit = 0f;
        if (bsv >= 2) { power += 0.18f; dmgTaken -= 0.12f; }
        if (bsv >= 4) { power += 0.17f; cd -= 0.20f; mpOnHit += 4.0f; }

        bool hasBanner = false;
        var lo = p.Loadouts[p.ActiveLoadoutIndex];
        if (!lo.IsTwoHanded && !string.IsNullOrEmpty(lo.LeftHandUuid))
        {
            var lw = p.Inventory.FirstOrDefault(x => x.Uuid == lo.LeftHandUuid);
            if (lw != null && lw.Category == WeaponCategory.Banner)
            {
                hasBanner = true;
                int tier = EquipmentCatalog.GetRarityRank(lw.Rarity);
                power += 0.10f + tier * 0.05f;      // +10% ~ +30%
                cd -= 0.08f + tier * 0.03f;         // -8%  ~ -20%
                dmgTaken -= 0.10f + tier * 0.04f;   // -10% ~ -26%
            }
        }
        return new PetEquipSynergy(power, MathF.Max(0.55f, cd), MathF.Max(0.45f, dmgTaken), mpOnHit, bsv >= 4, hasBanner);
    }

    public void SyncActiveSpiritToBag(PlayerEntity p)
    {
        var sp = p.ActiveSpirit;
        if (sp == null) return;
        var owned = SharedOwnedSpirits.FirstOrDefault(x => x.Id == sp.Id);
        if (owned == null) return;
        owned.Hp = sp.Hp;
        owned.MaxHp = sp.MaxHp;
        owned.Mp = sp.Mp;
        owned.MaxMp = sp.MaxMp;
        owned.DownedTicks = sp.DownedTicks;
        owned.Level = sp.Level;
        owned.Stage = sp.Stage;
        owned.Name = sp.Name;
        owned.SignatureSkill = sp.SignatureSkill;
        owned.StarLevel = sp.StarLevel;
        owned.Exp = sp.Exp;
        owned.AuraCritBonus = sp.AuraCritBonus;
        owned.AuraPowerPct = sp.AuraPowerPct;
        owned.AuraMpRegen = sp.AuraMpRegen;
        owned.ActionCooldownTicks = sp.ActionCooldownTicks;
        owned.BasicAttackCooldownTicks = sp.BasicAttackCooldownTicks;
        owned.SkillWindowOffsetTicks = sp.SkillWindowOffsetTicks;
        owned.BasicWindowOffsetTicks = sp.BasicWindowOffsetTicks;
        owned.NaturalSkillWindowReady = sp.NaturalSkillWindowReady;
        owned.NaturalBasicWindowReady = sp.NaturalBasicWindowReady;
        if (!string.IsNullOrEmpty(sp.LineId))
        {
            p.PetLineSkillCooldownTicks[sp.LineId] = Math.Max(p.PetLineSkillCooldownTicks.GetValueOrDefault(sp.LineId, 0), sp.ActionCooldownTicks);
            p.PetLineBasicCooldownTicks[sp.LineId] = Math.Max(p.PetLineBasicCooldownTicks.GetValueOrDefault(sp.LineId, 0), sp.BasicAttackCooldownTicks);
        }
    }

    public SpiritInstance? SwitchActiveSpirit(int playerIndex)
    {
        if (playerIndex < 0 || playerIndex >= Players.Count) return null;
        if (SharedOwnedSpirits.Count == 0) return null;
        var p = Players[playerIndex];
        if (p.State == HfState.Dead || p.IsPetFusionBusy) return null;
        string? curId = p.ActiveSpirit?.Id;
        int curIdx = SharedOwnedSpirits.FindIndex(x => x.Id == curId);
        int chosenIdx = -1;
        for (int step = 1; step <= SharedOwnedSpirits.Count; step++)
        {
            int idx = (curIdx + step) % SharedOwnedSpirits.Count;
            string candId = SharedOwnedSpirits[idx].Id;
            bool usedByOther = false;
            for (int pi = 0; pi < Players.Count; pi++)
                if (pi != playerIndex && Players[pi].ActiveSpirit?.Id == candId) { usedByOther = true; break; }
            if (!usedByOther) { chosenIdx = idx; break; }
        }
        if (chosenIdx < 0) chosenIdx = (curIdx + 1) % SharedOwnedSpirits.Count;
        return DeploySharedSpirit(playerIndex, SharedOwnedSpirits[chosenIdx].Id).Spirit;
    }

    public (bool Ok, SpiritInstance? Spirit, string Message) DeploySharedSpirit(int playerIndex, string spiritIdOrLineId)
    {
        if (playerIndex < 0 || playerIndex >= Players.Count) return (false, null, "角色不存在");
        var owned = SharedOwnedSpirits.FirstOrDefault(x => x.Id == spiritIdOrLineId);
        if (owned == null && PetCatalog.Get(spiritIdOrLineId) != null)
            owned = SharedOwnedSpirits.FirstOrDefault(x => x.LineId == spiritIdOrLineId);
        if (owned == null) return (false, null, "宠物背包中未找到该宠物");

        var p = Players[playerIndex];
        if (p.State == HfState.Dead) return (false, null, "角色阵亡中，无法切换出战宠物");
        if (p.IsPetFusionBusy) return (false, null, "灵宠化铠合体期间无法切换出战宠物");
        if (Players.Any(pl => pl.PlayerIndex != playerIndex && pl.ActiveSpirit?.Id == owned.Id && pl.IsPetFusionBusy))
            return (false, null, "队友正在与该灵宠化铠合体中，无法调换");
        SyncActiveSpiritToBag(p);

        int recalledFrom = -1;
        for (int pi = 0; pi < Players.Count; pi++)
        {
            if (pi != playerIndex && Players[pi].ActiveSpirit?.Id == owned.Id)
            {
                recalledFrom = pi;
                SyncActiveSpiritToBag(Players[pi]);
                Players[pi].ActiveSpirits.Clear();
                Players[pi].ActiveSpiritIndex = 0;
            }
        }

        float startHp = (IsSafeTown || (!PetSurvivalMode && owned.DownedTicks <= 0))
            ? owned.MaxHp
            : Math.Clamp(owned.Hp, 0f, owned.MaxHp);
        int startDowned = IsSafeTown ? 0 : owned.DownedTicks;
        if (startDowned <= 0 && startHp <= 0f) startHp = owned.MaxHp;

        var inst = new SpiritInstance
        {
            Id = owned.Id,
            LineId = owned.LineId,
            Name = owned.Name,
            Stage = owned.Stage,
            StarLevel = owned.StarLevel,
            Level = owned.Level,
            Exp = owned.Exp,
            Hp = startHp,
            MaxHp = owned.MaxHp,
            Mp = owned.Mp > 0f ? Math.Min(owned.Mp, owned.MaxMp) : owned.MaxMp,
            MaxMp = owned.MaxMp,
            DownedTicks = startDowned,
            IsHealer = owned.IsHealer,
            HasAutoPickup = true,
            SignatureSkill = owned.SignatureSkill,
            AuraCritBonus = owned.AuraCritBonus,
            AuraPowerPct = owned.AuraPowerPct,
            AuraMpRegen = owned.AuraMpRegen,
            ActionCooldownTicks = IsSafeTown ? 0 : Math.Max(0, Math.Max(owned.ActionCooldownTicks, p.PetLineSkillCooldownTicks.GetValueOrDefault(owned.LineId, 0))),
            BasicAttackCooldownTicks = IsSafeTown ? 0 : Math.Max(0, Math.Max(owned.BasicAttackCooldownTicks, p.PetLineBasicCooldownTicks.GetValueOrDefault(owned.LineId, 0))),
            SkillWindowOffsetTicks = IsSafeTown ? 0 : owned.SkillWindowOffsetTicks,
            BasicWindowOffsetTicks = IsSafeTown ? 0 : owned.BasicWindowOffsetTicks,
            NaturalSkillWindowReady = !IsSafeTown && owned.NaturalSkillWindowReady,
            NaturalBasicWindowReady = !IsSafeTown && owned.NaturalBasicWindowReady,
            OnGround = !PetCatalog.CanFly(owned.LineId),
            Pos = ComputePetDeploySpawnPos(p, PetCatalog.CanFly(owned.LineId)),
            Vel = new Vec2(0, 0),
            ReviveFlashTicks = startDowned > 0 ? 0 : 28
        };
        p.ActiveSpirits.Clear();
        p.ActiveSpirits.Add(inst);
        p.ActiveSpiritIndex = 0;
        RecalcAllPlayerVitals();
        string extra = recalledFrom >= 0 ? $"（已自动从 {recalledFrom + 1}P 召回）" : "";
        return (true, inst, $"{p.Name} 已出战【{inst.Name}】{extra}");
    }

    private Vec2 ComputePetDeploySpawnPos(PlayerEntity p, bool canFly)
    {
        float dx = Math.Clamp(p.Pos.X + p.Width * 0.5f - p.Facing * 46f, 28f, GetPetZoneMaxX(28f));
        float dy = canFly
            ? Math.Clamp(p.Pos.Y - 24f, 72f, GroundY - 36f)
            : Math.Clamp(GetSurfaceYBelow(dx, p.Pos.Y + p.Height) - 18f, 72f, GroundY - 18f);
        return new Vec2(dx, dy);
    }

    public (bool Ok, string Message) RecallActiveSpirit(int playerIndex)
    {
        if (playerIndex < 0 || playerIndex >= Players.Count) return (false, "角色不存在");
        var p = Players[playerIndex];
        if (p.ActiveSpirit == null) return (false, "当前未出战宠物");
        if (p.IsPetFusionBusy) return (false, "灵宠化铠合体期间无法召回灵宠");
        SyncActiveSpiritToBag(p);
        string nm = p.ActiveSpirit.Name;
        p.ActiveSpirits.Clear();
        p.ActiveSpiritIndex = 0;
        RecalcAllPlayerVitals();
        return (true, $"{p.Name} 已召回【{nm}】");
    }

    public int CountFeedableDuplicates(string targetSpiritId)
    {
        var target = SharedOwnedSpirits.FirstOrDefault(x => x.Id == targetSpiritId);
        if (target == null) return 0;
        return SharedOwnedSpirits.Count(x => x.Id != target.Id && x.LineId == target.LineId && !Players.Any(pl => pl.ActiveSpirit?.Id == x.Id));
    }

    public (bool Ok, string Message) FeedDuplicateSpirit(string targetSpiritId, string? fodderSpiritId = null)
    {
        var target = SharedOwnedSpirits.FirstOrDefault(x => x.Id == targetSpiritId);
        if (target == null) return (false, "未找到目标宠物");
        if (Players.Any(pl => pl.ActiveSpirit?.Id == target.Id && pl.IsPetFusionBusy))
            return (false, "灵宠化铠合体期间无法喂养升星");
        if (target.StarLevel >= 3) return (false, $"【{target.Name}】已满三星，无法继续喂养升星");

        SpiritInstance? fodder = !string.IsNullOrEmpty(fodderSpiritId)
            ? SharedOwnedSpirits.FirstOrDefault(x => x.Id == fodderSpiritId && x.Id != target.Id && x.LineId == target.LineId)
            : SharedOwnedSpirits
                .Where(x => x.Id != target.Id && x.LineId == target.LineId && !Players.Any(pl => pl.ActiveSpirit?.Id == x.Id))
                .OrderBy(x => x.StarLevel).ThenBy(x => x.Stage).ThenBy(x => x.Level)
                .FirstOrDefault();

        if (fodder == null) return (false, $"背包中没有可消耗的未出战同名宠物【{target.Name}】");
        if (Players.Any(pl => pl.ActiveSpirit?.Id == fodder.Id))
            return (false, "所选材料宠物正在出战中，请先召回");

        int formBefore = target.EvolutionForm;
        int prevStar = Math.Clamp(target.StarLevel, 0, 3);
        int starGain = 1 + Math.Clamp(fodder.StarLevel, 0, 3);
        SharedOwnedSpirits.Remove(fodder);

        // Preserve veteran Level / Exp / Stage / Aura if player feeds a higher-level or already-starred copy into a newer copy!
        float targetBaseHp = target.MaxHp - prevStar * 40f;
        float fodderBaseHp = fodder.MaxHp - Math.Clamp(fodder.StarLevel, 0, 3) * 40f;
        if (fodder.Level > target.Level || (fodder.Level == target.Level && fodder.Exp > target.Exp))
        {
            target.Level = fodder.Level;
            target.Exp = fodder.Exp;
        }
        target.Stage = Math.Max(target.Stage, fodder.Stage);
        target.StarLevel = Math.Min(3, prevStar + starGain);
        target.MaxHp = MathF.Max(targetBaseHp, fodderBaseHp) + target.StarLevel * 40f;
        target.MaxMp = MathF.Max(target.MaxMp, fodder.MaxMp);
        target.Mp = target.MaxMp;
        target.AuraCritBonus = MathF.Max(target.AuraCritBonus, fodder.AuraCritBonus);
        target.AuraPowerPct = MathF.Max(target.AuraPowerPct, fodder.AuraPowerPct);
        target.AuraMpRegen = MathF.Max(target.AuraMpRegen, fodder.AuraMpRegen);
        target.ActionCooldownTicks = Math.Max(target.ActionCooldownTicks, fodder.ActionCooldownTicks);
        target.BasicAttackCooldownTicks = Math.Max(target.BasicAttackCooldownTicks, fodder.BasicAttackCooldownTicks);
        target.Hp = target.MaxHp;
        target.DownedTicks = 0;
        PetCatalog.SyncEvolutionIdentity(target);
        bool awakenedForm4 = formBefore < 4 && target.EvolutionForm == 4;

        foreach (var pl in Players)
        {
            if (pl.ActiveSpirit?.Id == target.Id)
            {
                pl.ActiveSpirit.Level = target.Level;
                pl.ActiveSpirit.Exp = target.Exp;
                pl.ActiveSpirit.Stage = target.Stage;
                pl.ActiveSpirit.StarLevel = target.StarLevel;
                pl.ActiveSpirit.Name = target.Name;
                pl.ActiveSpirit.SignatureSkill = target.SignatureSkill;
                pl.ActiveSpirit.MaxHp = target.MaxHp;
                pl.ActiveSpirit.MaxMp = target.MaxMp;
                pl.ActiveSpirit.Mp = target.Mp;
                pl.ActiveSpirit.AuraCritBonus = target.AuraCritBonus;
                pl.ActiveSpirit.AuraPowerPct = target.AuraPowerPct;
                pl.ActiveSpirit.AuraMpRegen = target.AuraMpRegen;
                pl.ActiveSpirit.ActionCooldownTicks = Math.Max(pl.ActiveSpirit.ActionCooldownTicks, target.ActionCooldownTicks);
                pl.ActiveSpirit.BasicAttackCooldownTicks = Math.Max(pl.ActiveSpirit.BasicAttackCooldownTicks, target.BasicAttackCooldownTicks);
                if (pl.State != HfState.Dead)
                {
                    pl.ActiveSpirit.Hp = target.MaxHp;
                    pl.ActiveSpirit.DownedTicks = 0;
                    pl.ActiveSpirit.ReviveFlashTicks = awakenedForm4 ? 54 : 36;
                }
                else
                {
                    target.Hp = 0f;
                    target.DownedTicks = 999999;
                    pl.ActiveSpirit.Hp = 0f;
                    pl.ActiveSpirit.DownedTicks = 999999;
                }
                VisualEvents.Add(new CombatVisualEvent
                {
                    Kind = "pet_mutate",
                    X = pl.ActiveSpirit.Pos.X,
                    Y = pl.ActiveSpirit.Pos.Y - 24f,
                    Radius = awakenedForm4 ? 128f : (72f + target.StarLevel * 18f),
                    Text = awakenedForm4
                        ? $"★满星觉醒！【{target.Name}】习得【{target.SignatureSkill}】!"
                        : $"【{target.Name}】升星 {new string('★', target.StarLevel)}!"
                });
            }
        }
        RecalcAllPlayerVitals();
        VisualEvents.Add(new CombatVisualEvent { Kind = "sfx_loot" });
        string extraTip = awakenedForm4
            ? $"，觉醒究极形态【{target.Name}】与新技能【{target.SignatureSkill}】！"
            : (target.StarLevel >= 3 && target.Stage < 3 ? "（升至Lv.20完全体即觉醒究极变异形态）" : "");
        return (true, $"喂养升星成功！进阶至 {new string('★', target.StarLevel)}（生命+40，光环/技能+12%）{extraTip}");
    }

    public (bool Ok, string Message) FeedSpiritExp(string targetSpiritId, bool useCrystal = false)
    {
        var target = SharedOwnedSpirits.FirstOrDefault(x => x.Id == targetSpiritId);
        if (target == null) return (false, "未找到目标灵宠");
        if (Players.Any(pl => pl.ActiveSpirit?.Id == target.Id && pl.IsPetFusionBusy))
            return (false, "灵宠化铠合体期间无法喂养升级");
        if (target.Level >= MaxPetLevel)
            return (false, $"【{target.Name}】已达最高等级 Lv.{MaxPetLevel}");

        int expGain;
        string costNote;
        if (useCrystal)
        {
            if (HighCrystals > 0 && target.Level >= 18) { HighCrystals--; expGain = 820; costNote = "消耗 1 颗高级晶石"; }
            else if (MidCrystals > 0 && target.Level >= 9) { MidCrystals--; expGain = 520; costNote = "消耗 1 颗中级晶石"; }
            else if (LowCrystals > 0) { LowCrystals--; expGain = 280; costNote = "消耗 1 颗低级晶石"; }
            else if (MidCrystals > 0) { MidCrystals--; expGain = 520; costNote = "消耗 1 颗中级晶石"; }
            else if (HighCrystals > 0) { HighCrystals--; expGain = 820; costNote = "消耗 1 颗高级晶石"; }
            else return (false, "强化晶石不足，无法晶石喂养");
        }
        else
        {
            int energyCost = target.Level < 10 ? 45 : (target.Level < 20 ? 75 : 110);
            if (SpiritEnergy < energyCost)
                return (false, $"灵能不足（喂养需 {energyCost} 灵能，当前 {SpiritEnergy}）");
            SpiritEnergy -= energyCost;
            expGain = target.Level < 10 ? 320 : (target.Level < 20 ? 540 : 760);
            costNote = $"消耗 {energyCost} 灵能";
        }

        int oldLv = target.Level;
        int formBefore = target.EvolutionForm;
        ApplyExpToSpirit(target, expGain, emitWorldEvents: true);
        bool ownerIsDead = Players.Any(pl => pl.ActiveSpirit?.Id == target.Id && pl.State == HfState.Dead);
        if (!ownerIsDead && target.Hp > 0f && target.DownedTicks > 0)
            target.DownedTicks = 0;
        foreach (var pl in Players)
        {
            if (pl.ActiveSpirit?.Id == target.Id)
            {
                pl.ActiveSpirit.Level = target.Level;
                pl.ActiveSpirit.Exp = target.Exp;
                pl.ActiveSpirit.Stage = target.Stage;
                pl.ActiveSpirit.Name = target.Name;
                pl.ActiveSpirit.SignatureSkill = target.SignatureSkill;
                pl.ActiveSpirit.MaxHp = target.MaxHp;
                pl.ActiveSpirit.Hp = pl.State == HfState.Dead ? 0f : target.MaxHp;
                if (pl.State != HfState.Dead)
                {
                    pl.ActiveSpirit.DownedTicks = 0;
                    target.DownedTicks = 0;
                }
                pl.ActiveSpirit.MaxMp = target.MaxMp;
                pl.ActiveSpirit.Mp = target.MaxMp;
                pl.ActiveSpirit.AuraCritBonus = target.AuraCritBonus;
                pl.ActiveSpirit.AuraPowerPct = target.AuraPowerPct;
                pl.ActiveSpirit.AuraMpRegen = target.AuraMpRegen;
            }
        }
        RecalcAllPlayerVitals();
        bool evolved = target.EvolutionForm > formBefore;
        string lvNote = target.Level > oldLv ? $"升至 Lv.{target.Level}" : $"经验 +{expGain} ({target.Exp}/{target.ExpNext})";
        string evoNote = evolved ? $"，进化为【{target.Name}】习得【{target.SignatureSkill}】！" : "";
        return (true, $"灵宠喂养成功（{costNote}）：{lvNote}{evoNote}");
    }

    private void ApplyExpToSpirit(SpiritInstance pet, int expGain, bool emitWorldEvents)
    {
        if (expGain <= 0 || pet.Level >= MaxPetLevel) return;
        pet.Exp += expGain;
        bool petLeveled = false;
        while (pet.Exp >= pet.ExpNext && pet.Level < MaxPetLevel)
        {
            pet.Exp -= pet.ExpNext;
            pet.Level++;
            pet.MaxHp += 14f;
            pet.Hp = pet.MaxHp;
            pet.MaxMp += 6f;
            pet.Mp = pet.MaxMp;
            if (!pet.IsHealer) pet.AuraPowerPct = MathF.Min(pet.LineId == "flame_tiger" ? 0.26f : 0.24f, pet.AuraPowerPct + 0.005f);
            if (pet.LineId == "flame_tiger") pet.AuraCritBonus = MathF.Min(0.11f, pet.AuraCritBonus + 0.002f);
            if (pet.IsHealer) pet.AuraMpRegen = MathF.Min(8.0f, pet.AuraMpRegen + 0.20f);
            else if (pet.LineId == "frost_dragon") pet.AuraMpRegen = MathF.Min(3.8f, pet.AuraMpRegen + 0.08f);
            if (pet.Level >= MaxPetLevel) pet.Exp = 0;
            int formBefore = pet.EvolutionForm;
            int newStage = pet.Level >= 20 ? 3 : (pet.Level >= 10 ? 2 : 1);
            if (newStage > pet.Stage)
            {
                pet.Stage = newStage;
                PetCatalog.SyncEvolutionIdentity(pet);
                pet.ReviveFlashTicks = 48;
                if (emitWorldEvents)
                {
                    bool awakened4 = formBefore < 4 && pet.EvolutionForm == 4;
                    VisualEvents.Add(new CombatVisualEvent
                    {
                        Kind = "pet_mutate",
                        X = pet.Pos.X,
                        Y = pet.Pos.Y - 26f,
                        Radius = awakened4 ? 128f : 96f,
                        Text = awakened4
                            ? $"★满星觉醒！【{pet.Name}】习得【{pet.SignatureSkill}】!"
                            : $"进化！【{pet.Name}】习得【{pet.SignatureSkill}】!"
                    });
                }
            }
            petLeveled = true;
        }
        if (petLeveled && emitWorldEvents)
            VisualEvents.Add(new CombatVisualEvent { Kind = "levelup", X = pet.Pos.X, Y = pet.Pos.Y - 34f, Text = $"{pet.Name} Lv.{pet.Level}!" });
    }

    public (bool Ok, string Message) ReleaseSharedSpirit(string spiritId)
    {
        var owned = SharedOwnedSpirits.FirstOrDefault(x => x.Id == spiritId);
        if (owned == null) return (false, "未找到该宠物");
        if (Players.Any(pl => pl.ActiveSpirit?.Id == spiritId))
            return (false, $"【{owned.Name}】正在出战中，请先召回后再放生");
        SharedOwnedSpirits.Remove(owned);
        return (true, $"已将【{owned.Name}】放生");
    }

    public (int ReleasedCount, string Message) ReleaseSelectedSpirits(HashSet<string> selectedIds)
    {
        if (selectedIds == null || selectedIds.Count == 0)
            return (0, "请先勾选要放生的宠物");
        int count = 0;
        for (int i = SharedOwnedSpirits.Count - 1; i >= 0; i--)
        {
            var sp = SharedOwnedSpirits[i];
            if (!selectedIds.Contains(sp.Id)) continue;
            if (Players.Any(pl => pl.ActiveSpirit?.Id == sp.Id)) continue;
            SharedOwnedSpirits.RemoveAt(i);
            count++;
        }
        if (count == 0) return (0, "所选宠物均在出战中或不可放生");
        return (count, $"已批量放生 {count} 只宠物");
    }

    public bool TryUnlockSharedSpirit(string lineId, bool emitBanner = true)
    {
        if (SharedOwnedSpirits.Count >= MaxSharedPetSlots)
        {
            if (emitBanner)
                VisualEvents.Add(new CombatVisualEvent { Kind = "toast", Text = $"宠物背包已满（{MaxSharedPetSlots}/{MaxSharedPetSlots}），未能收取新宠物" });
            return false;
        }
        var spec = PetCatalog.Get(lineId);
        if (spec == null) return false;
        var inst = PetCatalog.CreateInstance(spec);
        string newId;
        do { newId = $"{lineId}_{Guid.NewGuid().ToString("N")[..12]}"; }
        while (SharedOwnedSpirits.Any(x => x.Id == newId));
        inst.Id = newId;
        SharedOwnedSpirits.Add(inst);
        if (emitBanner)
        {
            VisualEvents.Add(new CombatVisualEvent
            {
                Kind = "pet_acquire",
                Text = $"恭喜你获取到了【{inst.Name}】！",
                Radius = Array.IndexOf(PetCatalog.All, spec)
            });
            VisualEvents.Add(new CombatVisualEvent { Kind = "sfx_loot" });
        }
        return true;
    }

    public (int SoldCount, int GoldEarned, string Message) SellSelectedItems(HashSet<string> selectedUuids)
    {
        if (selectedUuids == null || selectedUuids.Count == 0)
            return (0, 0, "请先点击选择要出售的装备");
        int sold = 0, gold = 0;
        for (int i = SharedInventory.Count - 1; i >= 0; i--)
        {
            var it = SharedInventory[i];
            if (!selectedUuids.Contains(it.Uuid)) continue;
            if (IsItemEquippedByAnyPlayer(it.Uuid) || it.IsLocked) continue;
            foreach (var gid in it.SocketedGems)
                SocketGemBag[gid] = SocketGemBag.GetValueOrDefault(gid) + 1;
            it.SocketedGems.Clear();
            gold += it.SellValue;
            sold++;
            SharedInventory.RemoveAt(i);
        }
        SharedGold += gold;
        if (sold == 0) return (0, 0, "所选装备均为穿戴中或已锁定，无法出售");
        return (sold, gold, $"已出售 {sold} 件选中装备，获得 +{gold} 共享金币（已镶宝石已自动退回）");
    }

    public (int Count, int Energy, int RefundCrystals, int ReturnedGems, bool HasHighRisk) PreviewDismantleSelected(HashSet<string> selectedUuids)
    {
        int cnt = 0, en = 0, crys = 0, gems = 0;
        bool risk = false;
        foreach (var it in SharedInventory)
        {
            if (!selectedUuids.Contains(it.Uuid) || IsItemEquippedByAnyPlayer(it.Uuid) || it.IsLocked) continue;
            var pv = ForgeAndEconomyService.PreviewDismantle(it);
            cnt++;
            en += pv.Energy;
            crys += pv.RefundLow + pv.RefundMid + pv.RefundHigh;
            gems += pv.GemCount;
            if (it.EnhanceLevel > 0 || EquipmentCatalog.GetRarityRank(it.Rarity) >= 3) risk = true;
        }
        return (cnt, en, crys, gems, risk);
    }

    public (bool Ok, string Message) DismantleItemFromSharedBag(string itemUuid)
    {
        var set = new HashSet<string> { itemUuid };
        var res = DismantleSelectedItems(set);
        return (res.Count > 0, res.Message);
    }

    public (int Count, int EnergyEarned, int CrystalsRefunded, int GemsReturned, string Message) DismantleSelectedItems(HashSet<string> selectedUuids)
    {
        if (selectedUuids == null || selectedUuids.Count == 0)
            return (0, 0, 0, 0, "请先选择要拆解的装备");
        int count = 0, energy = 0, rLow = 0, rMid = 0, rHigh = 0, gems = 0;
        for (int i = SharedInventory.Count - 1; i >= 0; i--)
        {
            var it = SharedInventory[i];
            if (!selectedUuids.Contains(it.Uuid)) continue;
            if (IsItemEquippedByAnyPlayer(it.Uuid) || it.IsLocked) continue;
            var pv = ForgeAndEconomyService.PreviewDismantle(it);
            energy += pv.Energy;
            rLow += pv.RefundLow;
            rMid += pv.RefundMid;
            rHigh += pv.RefundHigh;
            foreach (var gid in it.SocketedGems)
            {
                SocketGemBag[gid] = SocketGemBag.GetValueOrDefault(gid) + 1;
                gems++;
            }
            it.SocketedGems.Clear();
            SharedInventory.RemoveAt(i);
            count++;
        }
        if (count == 0) return (0, 0, 0, 0, "所选装备均为穿戴中或已锁定，请先卸下/解锁再拆解");
        SpiritEnergy += energy;
        LowCrystals += rLow;
        MidCrystals += rMid;
        HighCrystals += rHigh;
        int totalCrys = rLow + rMid + rHigh;
        string extra = (totalCrys > 0 ? $"、返还晶石 +{totalCrys}" : "") + (gems > 0 ? $"、无损退回宝石 {gems} 颗" : "");
        return (count, energy, totalCrys, gems, $"已拆解 {count} 件装备，获得 +{energy} 灵能{extra}");
    }

    public (bool Ok, string Message) BuyShopOffer(ShopOffer offer, int buyerPlayerIndex = 0)
    {
        if (offer.MinChapter > 1 && HighestUnlockedChapter < offer.MinChapter)
            return (false, $"需先解锁第 {offer.MinChapter} 关后方可购买【{offer.DisplayName}】");
        var buyer = Players.Count > 0 ? Players[Math.Clamp(buyerPlayerIndex, 0, Players.Count - 1)] : null;
        bool isSharedConsumable = offer.ItemKind.StartsWith("potion:") || offer.ItemKind is "hp_potion" or "mp_potion";
        int effectiveLv = buyer?.Level ?? 1;
        if (isSharedConsumable && Players.Count > 1)
        {
            for (int pi = 0; pi < Players.Count; pi++)
                if (Players[pi].Level > effectiveLv) effectiveLv = Players[pi].Level;
        }
        if (offer.LevelReq > 1 && buyer != null && effectiveLv < offer.LevelReq)
            return (false, $"角色等级不足：队伍最高 Lv.{effectiveLv}，需达到 Lv.{offer.LevelReq} 方可购买【{offer.DisplayName}】");
        if (SharedGold < offer.GoldCost) return (false, $"金币不足（需 {offer.GoldCost}G）");
        if (SpiritEnergy < offer.EnergyCost) return (false, $"灵能不足（需 {offer.EnergyCost} 灵能）");
        if (offer.ItemKind == "equip" && IsSharedBagFull)
            return (false, $"背包已满（{UnequippedBagCount}/{UnlockedBagSlots}），请先出售、拆解或花费金币解锁背包格");
        if (offer.ItemKind.StartsWith("pet:"))
        {
            string reqPetLine = offer.ItemKind["pet:".Length..].Trim();
            if (PetCatalog.Get(reqPetLine) == null)
                return (false, "未找到对应的灵宠图鉴信息");
            if (SharedOwnedSpirits.Count >= MaxSharedPetSlots)
                return (false, $"共享宠物背包已满（{SharedOwnedSpirits.Count}/{MaxSharedPetSlots}），请先放生或喂养升星后再购买");
        }

        ItemInstance? preCreatedEquip = null;
        if (!offer.ItemKind.StartsWith("potion:") && !offer.ItemKind.StartsWith("pet:") && offer.ItemKind is not ("hp_potion" or "mp_potion" or "low_crystal" or "mid_crystal" or "high_crystal" or "lucky_gem"))
        {
            preCreatedEquip = offer.CreateEquip?.Invoke();
            if (preCreatedEquip == null) return (false, "商品生成失败");
            EquipmentCatalog.ApplyRandomAffixesForItem(preCreatedEquip, Rng);
        }

        SharedGold -= offer.GoldCost;
        SpiritEnergy -= offer.EnergyCost;
        switch (offer.ItemKind)
        {
            case "hp_potion":
                AddSharedPotion("hp_1", 3);
                return (true, $"已购买【{offer.DisplayName}】（已存入共享药水背包）");
            case "mp_potion":
                AddSharedPotion("mp_1", 3);
                return (true, $"已购买【{offer.DisplayName}】（已存入共享药水背包）");
            case string pk when pk.StartsWith("potion:"):
                string body = pk["potion:".Length..];
                int sep = body.IndexOf(':');
                string potId = sep > 0 ? body[..sep] : body;
                int packCnt = (sep > 0 && int.TryParse(body[(sep + 1)..], out int parsedCnt) && parsedCnt > 0) ? parsedCnt : 3;
                AddSharedPotion(potId, packCnt);
                return (true, $"已购买【{offer.DisplayName}】（已存入共享药水背包）");
            case "low_crystal":
                LowCrystals += 2;
                return (true, $"已购买【{offer.DisplayName}】");
            case "mid_crystal":
                MidCrystals += 2;
                return (true, $"已购买【{offer.DisplayName}】");
            case "high_crystal":
                HighCrystals += 2;
                return (true, $"已购买【{offer.DisplayName}】");
            case "lucky_gem":
                LuckyGems += 1;
                return (true, $"已购买【{offer.DisplayName}】");
            case string petK when petK.StartsWith("pet:"):
                string petLine = petK["pet:".Length..].Trim();
                if (!TryUnlockSharedSpirit(petLine, emitBanner: true))
                {
                    SharedGold += offer.GoldCost;
                    SpiritEnergy += offer.EnergyCost;
                    return (false, $"购买失败：未能将【{offer.DisplayName}】存入宠物包，已退还货币");
                }
                return (true, $"已购入皇家灵宠【{offer.DisplayName}】存入宠物包（按 [P] 出战/喂养升星）");
            default:
                SharedInventory.Add(preCreatedEquip!);
                return (true, $"已兑换【{preCreatedEquip!.Name}】并存入共享背包");
        }
    }

    public (bool Ok, string Message) SynthesizeGem(string gemId)
    {
        var spec = GemCatalog.Get(gemId);
        if (spec == null) return (false, "未找到该宝石规格");
        if (spec.Tier >= 3) return (false, $"【{spec.Name}】已是最高 3 阶宝石");
        int owned = SocketGemBag.GetValueOrDefault(gemId, 0);
        if (owned < 3) return (false, $"需要 3 颗【{spec.Name}】方可合成（当前 {owned}/3）");
        int fee = spec.Tier == 1 ? 150 : 450;
        if (SharedGold < fee) return (false, $"合成费用不足（需 {fee}G）");
        int sep = gemId.LastIndexOf('_');
        if (sep <= 0) return (false, "无效的宝石编码");
        string nextId = $"{gemId[..sep]}_{spec.Tier + 1}";
        var nextSpec = GemCatalog.Get(nextId);
        if (nextSpec == null) return (false, "目标高阶宝石不存在");

        SharedGold -= fee;
        SocketGemBag[gemId] = owned - 3;
        if (SocketGemBag[gemId] <= 0) SocketGemBag.Remove(gemId);
        SocketGemBag[nextId] = SocketGemBag.GetValueOrDefault(nextId, 0) + 1;
        return (true, $"合成成功！3×【{spec.Name}】→ 1×【{nextSpec.Name}】（消耗 {fee}G）");
    }

    public (bool Ok, string Message) InfuseGodWeapon(string targetUuid, string? manualDuplicateUuid = null)
    {
        var target = SharedInventory.FirstOrDefault(x => x.Uuid == targetUuid);
        if (target == null) return (false, "未找到目标神兵");
        ItemInstance? dup = null;
        if (!string.IsNullOrEmpty(manualDuplicateUuid))
        {
            if (IsItemEquippedByAnyPlayer(manualDuplicateUuid))
                return (false, "所选同名神兵正在穿戴中，请先卸下");
            dup = SharedInventory.FirstOrDefault(x => x.Uuid == manualDuplicateUuid);
            if (dup == null) return (false, "未找到所选同名神兵");
            if (dup.IsLocked) return (false, "所选同名神兵已锁定保护，请先解除锁定");
        }
        int gold = SharedGold, energy = SpiritEnergy, low = LowCrystals, mid = MidCrystals, high = HighCrystals;
        var res = ForgeAndEconomyService.InfuseGodWeaponWithCrystalRefund(target, dup, ref gold, ref energy, ref low, ref mid, ref high, SocketGemBag);
        if (res.Ok)
        {
            SharedGold = gold;
            SpiritEnergy = energy;
            LowCrystals = low;
            MidCrystals = mid;
            HighCrystals = high;
            if (dup != null) SharedInventory.Remove(dup);
            RecalcAllPlayerVitals();
        }
        return res;
    }


    /// <summary>
    /// Equips an item from the P1/P2 SharedInventory onto targetPlayerIndex.
    /// If the other player currently has that exact weapon equipped, cleanly swaps weapons between P1 and P2.
    /// </summary>
    public (bool Ok, string Message) EquipFromSharedBag(int targetPlayerIndex, string itemUuid, EquipSlot targetSlot, bool toLeftHand = false)
    {
        if (targetPlayerIndex < 0 || targetPlayerIndex >= Players.Count) return (false, "角色不存在");
        var item = SharedInventory.FirstOrDefault(x => x.Uuid == itemUuid);
        if (item == null) return (false, "背包中未找到该装备");
        if (item.Slot != targetSlot) return (false, $"槽位不匹配：需要放入【{GetSlotLabel(item.Slot)}】栏");

        var target = Players[targetPlayerIndex];
        if (!EquipmentCatalog.CanClassWear(item, target.Class))
        {
            string req = EquipmentCatalog.GetClassReqLabel(item.ClassReq);
            return (false, $"职业不符：【{item.Name}】仅限 {req} 穿戴");
        }
        if (target.Level < item.LevelReq)
            return (false, $"等级不足：需要 Lv.{item.LevelReq} 才能穿戴【{item.Name}】");
        if (item.Slot != EquipSlot.Weapon)
        {
            string? oldGearUuid = target.EquippedGear.GetValueOrDefault(targetSlot);
            var oldGearItem = oldGearUuid != null ? SharedInventory.FirstOrDefault(x => x.Uuid == oldGearUuid) : null;
            foreach (var other in Players)
            {
                if (other.PlayerIndex == targetPlayerIndex) continue;
                if (other.EquippedGear.GetValueOrDefault(targetSlot) == itemUuid)
                {
                    bool otherCanWearOld = oldGearItem != null && EquipmentCatalog.CanClassWear(oldGearItem, other.Class) && other.Level >= oldGearItem.LevelReq;
                    other.EquippedGear[targetSlot] = otherCanWearOld ? oldGearUuid : null;
                }
            }
            target.EquippedGear[targetSlot] = itemUuid;
            RecalcVitals(target);
            foreach (var other in Players) if (other.PlayerIndex != targetPlayerIndex) RecalcVitals(other);
            return (true, $"已为 {targetPlayerIndex + 1}P 穿戴【{item.Name}】");
        }

        // 神箭手「左手长弓 + 右手箭矢」双槽规则 vs 剑士/法师主副手规则：
        if (target.Class == PlayerClass.Archer)
        {
            if (item.Category == WeaponCategory.Bow && !toLeftHand)
                return (false, $"【{item.Name}】为左手长弓，请拖入左手长弓槽位");
            if (item.Category == WeaponCategory.Arrow && toLeftHand)
                return (false, $"【{item.Name}】为右手箭矢，请拖入右手箭矢槽位");
        }
        else
        {
            if (item.IsOffHandOnly && !toLeftHand)
                return (false, $"【{item.Name}】为副手专精装备，请拖入副手槽位");
            if (toLeftHand && !item.IsOffHandOnly)
                return (false, $"副手槽位仅可佩戴盾牌、魔典、法珠或战旗，不可放入【{item.Name}】");
        }

        // Weapon slot: enforce authentic 1H vs 2H rules + cross-player swap (across BOTH active & reserve loadouts!)
        var tLo = target.Loadouts[target.ActiveLoadoutIndex];
        if (toLeftHand && tLo.IsTwoHanded)
            return (false, "当前主手装备了双手武器（双手占），请先更换单手武器再装备副手");
        bool itemWasUnequippedInBag = !IsItemEquippedByAnyPlayer(itemUuid);
        bool stashedToAlt = false;
        if (!toLeftHand && item.HandType == HandType.TwoHand && !tLo.IsTwoHanded
            && !string.IsNullOrEmpty(tLo.RightHandUuid) && !string.IsNullOrEmpty(tLo.LeftHandUuid))
        {
            int altIdx = 1 - target.ActiveLoadoutIndex;
            var altLo = (altIdx >= 0 && altIdx < target.Loadouts.Length) ? target.Loadouts[altIdx] : null;
            bool cameFromAlt = altLo != null && (altLo.TwoHandUuid == itemUuid || altLo.RightHandUuid == itemUuid || altLo.LeftHandUuid == itemUuid);
            bool altIsEmpty = altLo != null
                && ((string.IsNullOrEmpty(altLo.TwoHandUuid) && string.IsNullOrEmpty(altLo.RightHandUuid) && string.IsNullOrEmpty(altLo.LeftHandUuid))
                    || (cameFromAlt && altLo.TwoHandUuid == itemUuid && string.IsNullOrEmpty(altLo.RightHandUuid) && string.IsNullOrEmpty(altLo.LeftHandUuid)));

            bool rInReserve = false, lInReserve = false;
            for (int li = 0; li < target.Loadouts.Length; li++)
            {
                if (li == target.ActiveLoadoutIndex) continue;
                var rLo = target.Loadouts[li];
                if (rLo.RightHandUuid == tLo.RightHandUuid || rLo.TwoHandUuid == tLo.RightHandUuid) rInReserve = true;
                if (rLo.LeftHandUuid == tLo.LeftHandUuid) lInReserve = true;
            }
            int returnedToBag = (rInReserve ? 0 : 1) + (lInReserve ? 0 : 1);
            int netBagDelta = returnedToBag - (itemWasUnequippedInBag ? 1 : 0);
            bool equippedOnOtherActive = Players.Any(op =>
                op.PlayerIndex != targetPlayerIndex &&
                (op.Loadouts[op.ActiveLoadoutIndex].TwoHandUuid == itemUuid || op.Loadouts[op.ActiveLoadoutIndex].RightHandUuid == itemUuid));
            if (netBagDelta > 0 && UnequippedBagCount + netBagDelta > UnlockedBagSlots)
            {
                if (cameFromAlt) { /* lines below already swap tLo into rLo with 0 bag delta! */ }
                else if (altIsEmpty && altLo != null)
                {
                    // If pulling from another player's active weapon slot, transfer main-hand 1H directly to teammate and stash ONLY displaced off-hand into [X]!
                    altLo.IsTwoHanded = false;
                    altLo.RightHandUuid = equippedOnOtherActive ? null : tLo.RightHandUuid;
                    altLo.LeftHandUuid = tLo.LeftHandUuid;
                    stashedToAlt = !equippedOnOtherActive;
                }
                else
                {
                    return (false, $"背包与备用武器栏均已满（换装双手武器需同时卸下主副手 2 件装备，当前 {UnequippedBagCount}/{UnlockedBagSlots}），请先腾出 1 格空位");
                }
            }
        }
        string? prevTargetUuid = stashedToAlt
            ? null
            : (toLeftHand ? tLo.LeftHandUuid : (tLo.IsTwoHanded ? tLo.TwoHandUuid : tLo.RightHandUuid));

        // If another player currently equips this weapon (in active OR reserve loadout), cleanly swap/clear it
        foreach (var other in Players)
        {
            if (other.PlayerIndex == targetPlayerIndex) continue;
            for (int li = 0; li < other.Loadouts.Length; li++)
            {
                var oLo = other.Loadouts[li];
                bool isActive = li == other.ActiveLoadoutIndex;
                var rawPrev = (isActive && prevTargetUuid != null) ? SharedInventory.FirstOrDefault(x => x.Uuid == prevTargetUuid) : null;
                var prevItem = (rawPrev != null && EquipmentCatalog.CanClassWear(rawPrev, other.Class) && other.Level >= rawPrev.LevelReq) ? rawPrev : null;
                if (oLo.TwoHandUuid == itemUuid)
                {
                    oLo.TwoHandUuid = null;
                    oLo.IsTwoHanded = false;
                    if (prevItem?.HandType == HandType.TwoHand) { oLo.IsTwoHanded = true; oLo.TwoHandUuid = prevItem.Uuid; }
                    else if (prevItem != null && !prevItem.IsOffHandOnly) { oLo.RightHandUuid = prevItem.Uuid; }
                }
                else if (oLo.RightHandUuid == itemUuid)
                {
                    if (prevItem?.HandType == HandType.TwoHand) { oLo.IsTwoHanded = true; oLo.TwoHandUuid = prevItem.Uuid; oLo.RightHandUuid = null; oLo.LeftHandUuid = null; }
                    else if (prevItem != null && !prevItem.IsOffHandOnly) oLo.RightHandUuid = prevItem.Uuid;
                    else oLo.RightHandUuid = null;
                }
                else if (oLo.LeftHandUuid == itemUuid)
                {
                    if (prevItem != null && prevItem.IsOffHandOnly) oLo.LeftHandUuid = prevItem.Uuid;
                    else oLo.LeftHandUuid = null;
                }
            }
        }



        // Also strip duplicate UUID from target's own inactive reserve loadout; if pulling from reserve loadout, swap active weapons into reserve!
        for (int li = 0; li < target.Loadouts.Length; li++)
        {
            if (li == target.ActiveLoadoutIndex) continue;
            var rLo = target.Loadouts[li];
            bool cameFromThisReserve = rLo.TwoHandUuid == itemUuid || rLo.RightHandUuid == itemUuid || rLo.LeftHandUuid == itemUuid;
            if (rLo.TwoHandUuid == itemUuid) { rLo.TwoHandUuid = null; rLo.IsTwoHanded = false; }
            if (rLo.RightHandUuid == itemUuid) rLo.RightHandUuid = null;
            if (rLo.LeftHandUuid == itemUuid) rLo.LeftHandUuid = null;
            if (cameFromThisReserve && string.IsNullOrEmpty(rLo.TwoHandUuid) && string.IsNullOrEmpty(rLo.RightHandUuid) && string.IsNullOrEmpty(rLo.LeftHandUuid))
            {
                if (tLo.IsTwoHanded && !string.IsNullOrEmpty(tLo.TwoHandUuid))
                {
                    rLo.IsTwoHanded = true;
                    rLo.TwoHandUuid = tLo.TwoHandUuid;
                }
                else
                {
                    rLo.IsTwoHanded = false;
                    rLo.RightHandUuid = tLo.RightHandUuid;
                    rLo.LeftHandUuid = tLo.LeftHandUuid;
                }
            }
        }

        // Delegate 1H/2H equip rules to EquipmentService
        var res = Equipment.EquipWeapon(target, itemUuid, toLeftHand);
        RecalcVitals(target);
        foreach (var other in Players) if (other.PlayerIndex != targetPlayerIndex) RecalcVitals(other);
        string handNote = target.Class == PlayerClass.Archer ? (toLeftHand ? "左手长弓" : "右手箭矢") : (item.HandType == HandType.TwoHand ? "双手(占用双格)" : (toLeftHand ? "副手" : "主手"));
        return res.Ok ? (true, $"已为 {targetPlayerIndex + 1}P 装备{handNote}【{item.Name}】") : res;
    }

    public (bool Ok, string Message) UnequipSlot(int playerIndex, EquipSlot slot, bool isLeftHand = false)
    {
        if (playerIndex < 0 || playerIndex >= Players.Count) return (false, "角色不存在");
        if (IsSharedBagFull)
            return (false, $"背包已满（{UnequippedBagCount}/{UnlockedBagSlots}），无法卸下装备，请先出售、拆解或解锁背包格");
        var p = Players[playerIndex];
        if (slot != EquipSlot.Weapon)
        {
            if (!p.EquippedGear.TryGetValue(slot, out var oldUuid) || string.IsNullOrEmpty(oldUuid))
                return (false, "该槽位为空");
            p.EquippedGear[slot] = null;
            RecalcVitals(p);
            var nm = SharedInventory.FirstOrDefault(x => x.Uuid == oldUuid)?.Name ?? "装备";
            return (true, $"已卸下 {playerIndex + 1}P 的【{nm}】放回共享背包");
        }

        var lo = p.Loadouts[p.ActiveLoadoutIndex];
        string? removedUuid = null;
        if (lo.IsTwoHanded)
        {
            removedUuid = lo.TwoHandUuid;
            lo.TwoHandUuid = null;
            lo.IsTwoHanded = false;
        }
        else if (isLeftHand)
        {
            removedUuid = lo.LeftHandUuid;
            lo.LeftHandUuid = null;
        }
        else
        {
            removedUuid = lo.RightHandUuid;
            lo.RightHandUuid = null;
        }
        if (removedUuid == null) return (false, "该武器槽为空");
        RecalcVitals(p);
        var wName = SharedInventory.FirstOrDefault(x => x.Uuid == removedUuid)?.Name ?? "武器";
        return (true, $"已卸下 {playerIndex + 1}P 的【{wName}】放回共享背包");
    }

    public bool IsItemEquippedByAnyPlayer(string itemUuid)
    {
        foreach (var p in Players)
        {
            foreach (var lo in p.Loadouts)
            {
                if (lo.RightHandUuid == itemUuid || lo.LeftHandUuid == itemUuid || lo.TwoHandUuid == itemUuid)
                    return true;
            }
            if (p.EquippedGear.Values.Contains(itemUuid))
                return true;
        }
        return false;
    }

    public string SortSharedInventory()
    {
        SharedInventory.Sort((a, b) =>
        {
            int eqA = IsItemEquippedByAnyPlayer(a.Uuid) ? 0 : 1;
            int eqB = IsItemEquippedByAnyPlayer(b.Uuid) ? 0 : 1;
            if (eqA != eqB) return eqA.CompareTo(eqB);
            int rar = EquipmentCatalog.GetRarityRank(b.Rarity).CompareTo(EquipmentCatalog.GetRarityRank(a.Rarity));
            if (rar != 0) return rar;
            int sl = ((int)a.Slot).CompareTo((int)b.Slot);
            if (sl != 0) return sl;
            return b.EnhanceLevel.CompareTo(a.EnhanceLevel);
        });
        return $"已按【品质 → 部位 → 强化】整理背包（{UnequippedBagCount}/{UnlockedBagSlots}）";
    }

    public (bool Ok, string Message) ToggleItemLock(string itemUuid)
    {
        var item = SharedInventory.FirstOrDefault(x => x.Uuid == itemUuid);
        if (item == null) return (false, "背包中未找到该装备");
        item.IsLocked = !item.IsLocked;
        return (true, item.IsLocked ? $"已锁定【{item.Name}】（防误卖/防误拆）" : $"已解除【{item.Name}】锁定");
    }

    public (bool Ok, string Message) SellItemFromSharedBag(string itemUuid)
    {
        var item = SharedInventory.FirstOrDefault(x => x.Uuid == itemUuid);
        if (item == null) return (false, "背包中未找到该装备");
        if (IsItemEquippedByAnyPlayer(itemUuid)) return (false, $"【{item.Name}】正在穿戴或备用方案中，请先卸下再出售");
        if (item.IsLocked) return (false, $"【{item.Name}】已锁定保护，请先解除锁定再出售");
        int gemsReturned = item.SocketedGems.Count;
        foreach (var gid in item.SocketedGems)
            SocketGemBag[gid] = SocketGemBag.GetValueOrDefault(gid) + 1;
        item.SocketedGems.Clear();
        int gold = item.SellValue;
        SharedGold += gold;
        SharedInventory.Remove(item);
        string gemNote = gemsReturned > 0 ? $"（已无损退回 {gemsReturned} 颗宝石）" : "";
        return (true, $"已出售【{item.Name}】，获得 +{gold} 共享金币{gemNote}");
    }

    public static bool IsWeaponCompatibleWithClass(WeaponCategory cat, PlayerClass cls) => cls switch
    {
        PlayerClass.Archer => cat is WeaponCategory.Bow or WeaponCategory.Arrow,
        PlayerClass.Swordsman => cat is WeaponCategory.Sword or WeaponCategory.Greatsword or WeaponCategory.DualBlades or WeaponCategory.Shield or WeaponCategory.Dagger or WeaponCategory.Axe or WeaponCategory.Banner,
        PlayerClass.Mage => cat is WeaponCategory.Wand or WeaponCategory.Staff or WeaponCategory.Scythe or WeaponCategory.Tome or WeaponCategory.OrbFocus or WeaponCategory.Banner,
        _ => true
    };

    public (int SoldCount, int GoldEarned, string Message) SellUnequippedByRarities(bool sellCommon, bool sellRare, bool sellEpic)
    {
        int count = 0, gold = 0, gems = 0;
        for (int i = SharedInventory.Count - 1; i >= 0; i--)
        {
            var it = SharedInventory[i];
            if (IsItemEquippedByAnyPlayer(it.Uuid) || it.IsLocked) continue;
            bool match = (sellCommon && (it.Rarity == Rarity.Common || it.Rarity == Rarity.Uncommon))
                || (sellRare && it.Rarity == Rarity.Rare)
                || (sellEpic && it.Rarity == Rarity.Epic);
            if (match)
            {
                foreach (var gid in it.SocketedGems) { SocketGemBag[gid] = SocketGemBag.GetValueOrDefault(gid) + 1; gems++; }
                it.SocketedGems.Clear();
                gold += it.SellValue;
                count++;
                SharedInventory.RemoveAt(i);
            }
        }
        SharedGold += gold;
        string gemNote = gems > 0 ? $"（已自动退回 {gems} 颗宝石）" : "";
        string msg = count > 0 ? $"批量出售 {count} 件未穿戴装备，获得 +{gold} 共享金币{gemNote}" : "没有符合所选品质的可出售装备";
        return (count, gold, msg);
    }

    public (int TotalCount, int TotalGold, Dictionary<Rarity, (int Count, int Gold)> PerRarity) PreviewBatchSellBySet(HashSet<Rarity> selectedRarities)
    {
        var per = new Dictionary<Rarity, (int Count, int Gold)>();
        foreach (Rarity r in Enum.GetValues<Rarity>()) per[r] = (0, 0);
        int totalCount = 0, totalGold = 0;
        foreach (var it in SharedInventory)
        {
            if (IsItemEquippedByAnyPlayer(it.Uuid) || it.IsLocked) continue;
            var cur = per[it.Rarity];
            per[it.Rarity] = (cur.Count + 1, cur.Gold + it.SellValue);
            if (selectedRarities.Contains(it.Rarity))
            {
                totalCount++;
                totalGold += it.SellValue;
            }
        }
        return (totalCount, totalGold, per);
    }

    public (int SoldCount, int GoldEarned, string Message) SellUnequippedByRaritySet(HashSet<Rarity> selectedRarities)
    {
        int count = 0, gold = 0, gems = 0;
        for (int i = SharedInventory.Count - 1; i >= 0; i--)
        {
            var it = SharedInventory[i];
            if (IsItemEquippedByAnyPlayer(it.Uuid) || it.IsLocked) continue;
            if (selectedRarities.Contains(it.Rarity))
            {
                foreach (var gid in it.SocketedGems) { SocketGemBag[gid] = SocketGemBag.GetValueOrDefault(gid) + 1; gems++; }
                it.SocketedGems.Clear();
                gold += it.SellValue;
                count++;
                SharedInventory.RemoveAt(i);
            }
        }
        SharedGold += gold;
        string gemNote = gems > 0 ? $"（已自动退回 {gems} 颗宝石）" : "";
        string msg = count > 0 ? $"批量出售 {count} 件未穿戴装备，获得 +{gold} 共享金币{gemNote}" : "没有符合所选品质的可出售装备";
        return (count, gold, msg);
    }

    public (int Count, int Gold) PreviewBatchSell(bool sellCommon, bool sellRare, bool sellEpic)
    {
        int count = 0, gold = 0;
        foreach (var it in SharedInventory)
        {
            if (IsItemEquippedByAnyPlayer(it.Uuid) || it.IsLocked) continue;
            bool match = (sellCommon && (it.Rarity == Rarity.Common || it.Rarity == Rarity.Uncommon))
                || (sellRare && it.Rarity == Rarity.Rare)
                || (sellEpic && it.Rarity == Rarity.Epic);
            if (match) { count++; gold += it.SellValue; }
        }
        return (count, gold);
    }

    public (int SoldCount, int GoldEarned, string Message) SellAllCommonUnequipped()
    {
        int count = 0, gold = 0, gems = 0;
        for (int i = SharedInventory.Count - 1; i >= 0; i--)
        {
            var it = SharedInventory[i];
            if (it.Rarity == Rarity.Common && !IsItemEquippedByAnyPlayer(it.Uuid) && !it.IsLocked)
            {
                foreach (var gid in it.SocketedGems) { SocketGemBag[gid] = SocketGemBag.GetValueOrDefault(gid) + 1; gems++; }
                it.SocketedGems.Clear();
                gold += it.SellValue;
                count++;
                SharedInventory.RemoveAt(i);
            }
        }
        SharedGold += gold;
        string gemNote = gems > 0 ? $"（已自动退回 {gems} 颗宝石）" : "";
        string msg = count > 0 ? $"一键出售 {count} 件未穿戴白装，获得 +{gold} 共享金币{gemNote}" : "背包中没有可出售的未穿戴白装";
        return (count, gold, msg);
    }

    public bool SwapOrEquipFromSharedBag(int targetPlayerIndex, string itemUuid, bool toLeftHand = false)
    {
        var item = SharedInventory.FirstOrDefault(x => x.Uuid == itemUuid);
        if (item == null) return false;
        if (!toLeftHand && item.Slot == EquipSlot.Weapon && item.IsOffHandOnly)
            toLeftHand = true;
        return EquipFromSharedBag(targetPlayerIndex, itemUuid, item.Slot, toLeftHand).Ok;
    }

    public bool SwapMainWeaponsBetweenPlayers()
    {
        if (Players.Count < 2) return false;
        var p0 = Players[0];
        var p1 = Players[1];
        var lo0 = p0.Loadouts[p0.ActiveLoadoutIndex];
        var lo1 = p1.Loadouts[p1.ActiveLoadoutIndex];
        bool swappedAny = false;
        // 双神箭手联机按 [X] 同时支持互换左手长弓与右手箭矢！
        if (p0.Class == PlayerClass.Archer && p1.Class == PlayerClass.Archer && !lo0.IsTwoHanded && !lo1.IsTwoHanded)
        {
            if (!string.IsNullOrEmpty(lo0.LeftHandUuid) && !string.IsNullOrEmpty(lo1.LeftHandUuid))
            {
                var b0 = SharedInventory.FirstOrDefault(x => x.Uuid == lo0.LeftHandUuid);
                var b1 = SharedInventory.FirstOrDefault(x => x.Uuid == lo1.LeftHandUuid);
                if (b0 != null && b1 != null && b0.Category == WeaponCategory.Bow && b1.Category == WeaponCategory.Bow &&
                    EquipmentCatalog.CanClassWear(b1, p0.Class) && EquipmentCatalog.CanClassWear(b0, p1.Class) &&
                    p0.Level >= b1.LevelReq && p1.Level >= b0.LevelReq)
                {
                    swappedAny |= EquipFromSharedBag(0, b1.Uuid, EquipSlot.Weapon, true).Ok;
                }
            }
        }
        string? w0 = lo0.IsTwoHanded ? lo0.TwoHandUuid : lo0.RightHandUuid;
        string? w1 = lo1.IsTwoHanded ? lo1.TwoHandUuid : lo1.RightHandUuid;
        if (w0 != null && w1 != null)
        {
            var item0 = SharedInventory.FirstOrDefault(x => x.Uuid == w0);
            var item1 = SharedInventory.FirstOrDefault(x => x.Uuid == w1);
            if (item0 != null && item1 != null
                && EquipmentCatalog.CanClassWear(item1, p0.Class) && p0.Level >= item1.LevelReq
                && EquipmentCatalog.CanClassWear(item0, p1.Class) && p1.Level >= item0.LevelReq)
            {
                swappedAny |= EquipFromSharedBag(0, w1, EquipSlot.Weapon, false).Ok;
            }
        }
        return swappedAny;
    }

    public void RecalcAllPlayerVitals()
    {
        for (int i = 0; i < Players.Count; i++) RecalcVitals(Players[i]);
    }

    private static void RecalcVitals(PlayerEntity p)
    {
        StatAggregator.ComputeInto(p, p.CachedStats);
        p.CachedStatsTick = -1;
        var st = p.CachedStats;
        p.MaxHp = st.MaxHp;
        p.MaxMp = st.MaxMp;
        p.Hp = Math.Clamp(p.Hp, p.Hp > 0 ? 1f : 0f, p.MaxHp);
        p.Mp = Math.Clamp(p.Mp, 0f, p.MaxMp);
    }

    public static string GetSlotLabel(EquipSlot slot) => slot switch
    {
        EquipSlot.Weapon => "武器",
        EquipSlot.Helmet => "头盔",
        EquipSlot.Armor => "铠甲",
        EquipSlot.Cape => "披风",
        EquipSlot.Boots => "战靴",
        EquipSlot.Ring => "戒指",
        EquipSlot.Necklace => "项链",
        EquipSlot.Talisman => "护符",
        _ => "装备"
    };

    public void LoadChapter(int chapter)
    {
        CurrentChapter = Math.Clamp(chapter, 0, TotalChapters);
        StageCleared = false;
        StageClearBannerTicks = 0;
        CameraX = 0f;
        _externalCameraSync = false;
        StageFailed = false;
        ChapterKills = 0;
        CurrentWave = 1;
        TotalWaves = GetDefaultChapterWaves(CurrentChapter);
        CurrentZoneMaxX = IsSafeTown ? WorldWidth : GetWaveZoneMaxX(1);
        Enemies.Clear();
        _spawnSlots.Clear();
        Projectiles.Clear();
        Meteors.Clear();
        EarthSpikes.Clear();
        FirePillars.Clear();
        GaleVortices.Clear();
        ArrowRainStorms.Clear();
        _volleyHitCounts.Clear();
        _partingVolleyIds.Clear();
        _arrowRainHitCounts.Clear();
        _archerGroundShotStep.Clear();
        _preMoveFacing.Clear();
        _archerBowProcCounter.Clear();
        SwordQiPillars.Clear();
        _swordQiCastHitCounts.Clear();
        PoisonClouds.Clear();
        _whirlTicks.Clear();
        _mageCastHoldTicks.Clear();
        _mageCastHoldSlot.Clear();
        _dashTicks.Clear();
        _runAttackTicks.Clear();
        _earthShatterPhase.Clear();
        _earthShatterHang.Clear();
        SwordQiPillars.Clear();
        _swordQiCastHitCounts.Clear();
        _heavySlashDelay.Clear();
        _godProcIcd.Clear();
        Array.Clear(_godHitCounters);
        Loots.Clear();
        Orbs.RecycleAll();

        _triggeredStarNovaVolleys.Clear();
        OneWayPlatforms.Clear();
        switch (CurrentChapter)
        {
            case 0:
                OneWayPlatforms.Add(new Rect2D(260, 448, 220, 14));
                OneWayPlatforms.Add(new Rect2D(760, 448, 240, 14));
                break;
            case 1:
                OneWayPlatforms.Add(new Rect2D(360, 450, 240, 14));
                OneWayPlatforms.Add(new Rect2D(780, 388, 260, 14));
                OneWayPlatforms.Add(new Rect2D(1260, 452, 250, 14));
                OneWayPlatforms.Add(new Rect2D(1720, 384, 260, 14));
                OneWayPlatforms.Add(new Rect2D(2180, 448, 240, 14));
                break;
            case 2:
                OneWayPlatforms.Add(new Rect2D(320, 456, 220, 14));
                OneWayPlatforms.Add(new Rect2D(660, 384, 240, 14));
                OneWayPlatforms.Add(new Rect2D(1080, 452, 250, 14));
                OneWayPlatforms.Add(new Rect2D(1520, 378, 240, 14));
                OneWayPlatforms.Add(new Rect2D(1960, 452, 250, 14));
                OneWayPlatforms.Add(new Rect2D(2380, 390, 220, 14));
                break;
            case 3:
                OneWayPlatforms.Add(new Rect2D(300, 452, 260, 14));
                OneWayPlatforms.Add(new Rect2D(680, 388, 270, 14));
                OneWayPlatforms.Add(new Rect2D(1120, 452, 260, 14));
                OneWayPlatforms.Add(new Rect2D(1560, 386, 270, 14));
                OneWayPlatforms.Add(new Rect2D(2020, 452, 260, 14));
                OneWayPlatforms.Add(new Rect2D(2440, 392, 240, 14));
                break;
            case 4:
                OneWayPlatforms.Add(new Rect2D(380, 454, 250, 14));
                OneWayPlatforms.Add(new Rect2D(800, 402, 280, 14));
                OneWayPlatforms.Add(new Rect2D(1280, 454, 260, 14));
                OneWayPlatforms.Add(new Rect2D(1740, 394, 280, 14));
                OneWayPlatforms.Add(new Rect2D(2220, 452, 240, 14));
                break;
            case 5:
                OneWayPlatforms.Add(new Rect2D(340, 456, 240, 14));
                OneWayPlatforms.Add(new Rect2D(740, 382, 250, 14));
                OneWayPlatforms.Add(new Rect2D(1180, 456, 270, 14));
                OneWayPlatforms.Add(new Rect2D(1640, 386, 250, 14));
                OneWayPlatforms.Add(new Rect2D(2100, 456, 260, 14));
                break;
            case 6:
                OneWayPlatforms.Add(new Rect2D(320, 456, 220, 14));
                OneWayPlatforms.Add(new Rect2D(680, 380, 240, 14));
                OneWayPlatforms.Add(new Rect2D(1100, 456, 240, 14));
                OneWayPlatforms.Add(new Rect2D(1520, 380, 260, 14));
                OneWayPlatforms.Add(new Rect2D(1960, 456, 240, 14));
                OneWayPlatforms.Add(new Rect2D(2360, 386, 220, 14));
                break;
            case 7:
                OneWayPlatforms.Add(new Rect2D(360, 450, 240, 14));
                OneWayPlatforms.Add(new Rect2D(820, 396, 260, 14));
                OneWayPlatforms.Add(new Rect2D(1300, 450, 260, 14));
                OneWayPlatforms.Add(new Rect2D(1780, 392, 260, 14));
                OneWayPlatforms.Add(new Rect2D(2240, 450, 240, 14));
                break;
            case 8:
                OneWayPlatforms.Add(new Rect2D(280, 480, 260, 14));
                OneWayPlatforms.Add(new Rect2D(640, 396, 260, 14));
                OneWayPlatforms.Add(new Rect2D(1020, 356, 260, 14));
                OneWayPlatforms.Add(new Rect2D(1400, 404, 260, 14));
                OneWayPlatforms.Add(new Rect2D(1800, 480, 260, 14));
                OneWayPlatforms.Add(new Rect2D(2220, 404, 260, 14));
                break;
            case 9:
                OneWayPlatforms.Add(new Rect2D(350, 454, 250, 14));
                OneWayPlatforms.Add(new Rect2D(800, 392, 270, 14));
                OneWayPlatforms.Add(new Rect2D(1280, 454, 260, 14));
                OneWayPlatforms.Add(new Rect2D(1730, 392, 240, 14));
                OneWayPlatforms.Add(new Rect2D(2220, 454, 240, 14));
                break;
            case 10:
                OneWayPlatforms.Add(new Rect2D(320, 454, 230, 14));
                OneWayPlatforms.Add(new Rect2D(720, 388, 250, 14));
                OneWayPlatforms.Add(new Rect2D(1160, 454, 250, 14));
                OneWayPlatforms.Add(new Rect2D(1620, 388, 250, 14));
                OneWayPlatforms.Add(new Rect2D(2080, 454, 250, 14));
                break;
            case 11:
                OneWayPlatforms.Add(new Rect2D(300, 446, 240, 14));
                OneWayPlatforms.Add(new Rect2D(720, 378, 280, 14));
                OneWayPlatforms.Add(new Rect2D(1200, 446, 260, 14));
                OneWayPlatforms.Add(new Rect2D(1680, 378, 260, 14));
                OneWayPlatforms.Add(new Rect2D(2160, 446, 250, 14));
                break;
            default: // 12: 软云坡 (云雾高台石精灵支线)
                OneWayPlatforms.Add(new Rect2D(340, 472, 240, 14));
                OneWayPlatforms.Add(new Rect2D(740, 396, 260, 14));
                OneWayPlatforms.Add(new Rect2D(1180, 362, 260, 14));
                OneWayPlatforms.Add(new Rect2D(1620, 404, 260, 14));
                OneWayPlatforms.Add(new Rect2D(2080, 470, 260, 14));
                break;
        }
        if (!IsSafeTown)
        {
            OneWayPlatforms.Add(new Rect2D(2620, 448, 250, 14));
            OneWayPlatforms.Add(new Rect2D(3020, 392, 240, 14));
            if (TotalWaves >= 6)
                OneWayPlatforms.Add(new Rect2D(3360, 452, 220, 14));
        }

        foreach (var p in Players)
        {
            p.Pos = new Vec2(160 + p.PlayerIndex * 60, GroundY - p.Height);
            p.Vel = new Vec2(0, 0);
            p.OnGround = true;
            p.State = HfState.Idle;
            p.SoulReviveTicks = 0;
            p.PartnerReviveTicks = 0;
            p.PartnerReviveGraceTicks = 0;
            p.DownedScreenX = -1f;
            p.ReviveFlashTicks = 0;
            p.RemainingRevives = 0;
            p.IsCharging = false;
            p.ChargeHoldTicks = 0;
            p.ChargeProgress = 0f;
            p.ChargeFullFlashTicks = 0;
            p.ChargeInterruptedLock = false;
            p.EquipLifeStealIcdTicks = 0;
            p.Statuses.Clear();
            p.ClearTemporaryPotionBuffs();
            p.ClearPetFusionState(resetCooldown: true);
            StatAggregator.ComputeInto(p, p.CachedStats);
            p.CachedStatsTick = -1;
            p.MaxHp = p.CachedStats.MaxHp;
            p.MaxMp = p.CachedStats.MaxMp;
            p.Hp = p.MaxHp;
            p.Mp = p.MaxMp;
            p.JumpsLeft = 2;
            p.IsSprinting = false;
            p.PotionHpCdTicks = 0; p.PotionMpCdTicks = 0; p.PotionReviveCdTicks = 0;
            p.PotionPowerCdTicks = 0; p.PotionVampCdTicks = 0; p.PotionSpeedCdTicks = 0;
            p.InvulnTicks = 0;
            p.HurtRecoilTicks = 0;
            p.HitstopTicks = 0;
            foreach (var sp in p.ActiveSpirits)
            {
                sp.Hp = sp.MaxHp;
                sp.Mp = sp.MaxMp;
                sp.DownedTicks = 0;
                sp.HitFlashTicks = 0;
                sp.HurtRecoilTicks = 0;
                sp.InvulnTicks = 0;
                sp.ReviveFlashTicks = 0;
                sp.PendingSkillTicks = 0;
                sp.PendingSkillKind = 0;
                sp.PendingSkillTargetId = -1;
                sp.PendingSkillMult = 0f;
                sp.ActionCooldownTicks = 0;
                sp.BasicAttackCooldownTicks = 0;
                sp.SkillWindowOffsetTicks = 0;
                sp.BasicWindowOffsetTicks = 0;
                sp.NaturalSkillWindowReady = false;
                sp.NaturalBasicWindowReady = false;
                sp.ActionAnimTicks = 0;
                sp.ActionAnimKind = 0;
                sp.AbsorbPulseTicks = 0;
                sp.IsAbsorbingLoot = false;
                bool flyPet = PetCatalog.CanFly(sp.LineId);
                sp.OnGround = !flyPet;
                float initY = flyPet ? Math.Clamp(p.Pos.Y - 24f, 72f, GroundY - 40f) : (GroundY - 18f);
                sp.Pos = new Vec2(Math.Clamp(p.Pos.X + p.Width * 0.5f - p.Facing * 42f, 28f, GetPetZoneMaxX(28f)), initY);
                sp.Vel = default;
            }
            SyncActiveSpiritToBag(p);
            p.ManaShieldPool = 0f;
            _manaShieldIcd[p.PlayerIndex] = 0;
            _manaShieldTicks[p.PlayerIndex] = 0;
            _lastPoiseTick[p.PlayerIndex] = -999;
            p.PetShieldTicks = 0;
            p.DragonScaleShieldTicks = 0;
            p.TigerVampTicks = 0;
            p.PetLineSkillCooldownTicks.Clear();
            p.PetLineBasicCooldownTicks.Clear();
            p.PetMistTicks = 0;
            p.PetMistHealAccum = 0f;
            p.PetMistPowerMult = 1f;
            p.Statuses.Clear();
            for (int si = 0; si < p.SkillCooldowns.Length; si++) p.SkillCooldowns[si] = 0;
            _bufferedSkillSlot[p.PlayerIndex] = 0;
            _attackCd[p.PlayerIndex] = 0;
            _comboStep[p.PlayerIndex] = 0;
            p.CoyoteTicks = 0;
            p.JumpBufferTicks = 0;
            p.ComboBufferTicks = 0;
            p.IgnoreOneWayTicks = 0;
            p.IsCharging = false;
            p.ChargeHoldTicks = 0;
            p.ChargeProgress = 0f;
            p.ChargeFullFlashTicks = 0;
            p.ChargeInterruptedLock = false;
            p.SwapBufferFlag = false;
            p.PotionHpBufferFlag = false;
            p.PotionMpBufferFlag = false;
            p.SpiritModeBufferFlag = false;
            p.PendingUseItemSlot = -1;
            p.StateTicks = 0;
            p.LastMoveInputX = 0;
            p.LastCastHintTick = -999;
            _comboIdleTicks[p.PlayerIndex] = 0;
            p.CachedStatsTick = -1;
        }
        foreach (var bagSp in SharedOwnedSpirits)
        {
            bagSp.Hp = bagSp.MaxHp;
            bagSp.Mp = bagSp.MaxMp;
            bagSp.DownedTicks = 0;
            bagSp.ActionCooldownTicks = 0;
            bagSp.BasicAttackCooldownTicks = 0;
            bagSp.SkillWindowOffsetTicks = 0;
            bagSp.BasicWindowOffsetTicks = 0;
            bagSp.NaturalSkillWindowReady = false;
            bagSp.NaturalBasicWindowReady = false;
        }

        // Rich 5-Wave (Ch.1-8,12) & 6-Wave (Ch.9-11) Adventure King Hunting Stages:
        // 6-8 monsters per wave across ground & elevated platforms (32-46 monsters per stage) + Boss vanguard!
        switch (CurrentChapter)
        {
            case 0: break;
            case 1:
                PopulateChapterWaves(
                    ("绿史莱姆", 120f, MobVisualKind.Slime),
                    ("橙蘑菇", 155f, MobVisualKind.Mushroom),
                    ("巨型绿史莱姆", 175f, MobVisualKind.Slime),
                    boss: ("蘑菇王", 780f, BossKind.MushroomKing, MobVisualKind.Mushroom));
                break;
            case 2:
                PopulateChapterWaves(
                    ("森林史莱姆", 170f, MobVisualKind.Slime),
                    ("跳跳兔", 195f, MobVisualKind.Rabbit),
                    ("粉帽蘑菇", 215f, MobVisualKind.Mushroom),
                    boss: ("壮壮兔", 980f, BossKind.StrongRabbit, MobVisualKind.Rabbit));
                break;
            case 3:
                PopulateChapterWaves(
                    ("绿林史莱姆", 205f, MobVisualKind.Slime),
                    ("林间蘑菇", 230f, MobVisualKind.Mushroom),
                    ("暴躁野兔", 255f, MobVisualKind.Rabbit),
                    boss: null,
                    finaleElites: ("精英野兔", 440f, MobVisualKind.Rabbit));
                break;
            case 4:
                PopulateChapterWaves(
                    ("吧嗒小怪", 250f, MobVisualKind.Slime),
                    ("林间蘑菇", 275f, MobVisualKind.Mushroom),
                    ("蓝史莱姆", 285f, MobVisualKind.Slime),
                    boss: ("吧嗒路", 1260f, BossKind.BaDaLu, MobVisualKind.Elemental));
                break;
            case 5:
                PopulateChapterWaves(
                    ("迷雾史莱姆", 295f, MobVisualKind.Slime),
                    ("红帽蘑菇", 330f, MobVisualKind.Mushroom),
                    ("树精卫兵", 385f, MobVisualKind.Treant),
                    boss: ("树妖王", 1820f, BossKind.TreantKing, MobVisualKind.Treant));
                break;
            case 6:
                PopulateChapterWaves(
                    ("毒藤史莱姆", 345f, MobVisualKind.Slime),
                    ("藤蔓花妖", 375f, MobVisualKind.Treant),
                    ("红眼小蛇", 410f, MobVisualKind.Snake),
                    boss: ("腹地红眼蛇", 2120f, BossKind.RedEyeSnake, MobVisualKind.Snake));
                break;
            case 7:
                PopulateChapterWaves(
                    ("沼泽泥怪", 395f, MobVisualKind.Slime),
                    ("毒蘑菇", 425f, MobVisualKind.Mushroom),
                    ("顽皮猴兵", 465f, MobVisualKind.Monkey),
                    boss: ("猴精壮壮", 2380f, BossKind.MonkeyKing, MobVisualKind.Monkey));
                break;
            case 8:
                PopulateChapterWaves(
                    ("沼泽泥怪", 440f, MobVisualKind.Slime),
                    ("藤蔓花妖", 480f, MobVisualKind.Treant),
                    ("顽皮猴兵", 515f, MobVisualKind.Monkey),
                    boss: null,
                    finaleElites: ("沼泽精英猴", 780f, MobVisualKind.Monkey));
                break;
            case 9:
                PopulateChapterWaves(
                    ("岩甲史莱姆", 490f, MobVisualKind.Slime),
                    ("熔岩蘑菇", 530f, MobVisualKind.Mushroom),
                    ("小石怪", 590f, MobVisualKind.Golem),
                    boss: ("石怪", 3150f, BossKind.StoneGolem, MobVisualKind.Golem));
                break;
            case 10:
                PopulateChapterWaves(
                    ("暗影斥候", 555f, MobVisualKind.Shadow),
                    ("图腾守卫", 615f, MobVisualKind.Golem),
                    ("岩石魔像", 655f, MobVisualKind.Golem),
                    boss: ("黑暗刺客", 3500f, BossKind.DarkAssassin, MobVisualKind.Shadow));
                break;
            case 11:
                PopulateChapterWaves(
                    ("冰霜元素", 620f, MobVisualKind.Elemental),
                    ("烈焰元素", 665f, MobVisualKind.Elemental),
                    ("暗影守卫", 705f, MobVisualKind.Shadow),
                    boss: ("元素领主", 4850f, BossKind.ElementalLord, MobVisualKind.Elemental));
                break;
            default: // 12: 软云坡 (石精灵/石像兽并联支线)
                PopulateChapterWaves(
                    ("软云史莱姆", 190f, MobVisualKind.Slime),
                    ("云坡跳跳兔", 215f, MobVisualKind.Rabbit),
                    ("云坡石子怪", 245f, MobVisualKind.Golem),
                    boss: ("精英软云石魔", 1080f, BossKind.StoneGolem, MobVisualKind.Golem));
                break;
        }
        if (!IsSafeTown)
        {
            SpawnWave(1);
        }
    }

    private void PopulateChapterWaves(
        (string Name, float Hp, MobVisualKind Vis) mobA,
        (string Name, float Hp, MobVisualKind Vis) mobB,
        (string Name, float Hp, MobVisualKind Vis) mobC,
        (string Name, float Hp, BossKind Kind, MobVisualKind Vis)? boss,
        (string Name, float Hp, MobVisualKind Vis)? finaleElites = null)
    {
        int waves = TotalWaves;
        bool isCoop = Players.Count >= 2;
        for (int w = 1; w <= waves; w++)
        {
            float zoneRight = GetWaveZoneMaxX(w);
            float prevRight = w == 1 ? 330f : (GetWaveZoneMaxX(w - 1) - 180f);
            float spanStart = Math.Clamp(prevRight, 340f, zoneRight - 560f);
            float spanEnd = zoneRight - (w == waves && boss.HasValue ? 255f : 110f);
            bool isFinale = (w == waves);

            // 1P: 6 mobs in Wave 1, 7 mobs in mid waves, 5 vanguard mobs + Boss (or 8 mobs + 4 elites) in Finale.
            // 2P Co-op: +2 wild mobs in Wave 1, +3 wild mobs in Waves 2+ (and in Boss Finale: +1 vanguard mob + 3 dedicated Boss Escort Guards around the Boss)!
            int baseMobCount = isFinale ? (boss.HasValue ? 5 : 8) : (!boss.HasValue ? 8 : (w == 1 ? 6 : 7));
            int coopExtraWild = isCoop ? (isFinale && boss.HasValue ? 1 : (w == 1 ? 2 : 3)) : 0;
            int mobCount = baseMobCount + coopExtraWild;
            float stepX = mobCount > 1 ? (spanEnd - spanStart) / (mobCount - 1f) : 0f;

            for (int i = 0; i < mobCount; i++)
            {
                float mx = Math.Clamp(spanStart + i * stepX + ((i % 2 == 0) ? 14f : -14f), 320f, zoneRight - 96f);
                float my = GroundY;
                // Place every 2nd or 3rd mob onto an overlapping elevated platform if one spans mx!
                if (i % 2 == 1)
                {
                    for (int pi = 0; pi < OneWayPlatforms.Count; pi++)
                    {
                        var pl = OneWayPlatforms[pi];
                        if (mx >= pl.X + 18f && mx <= pl.X + pl.W - 44f)
                        {
                            my = pl.Y;
                            break;
                        }
                    }
                }
                var pick = ((w + i) % 3) switch
                {
                    0 => mobA,
                    1 => mobB,
                    _ => mobC
                };
                float waveHpScale = 1f + (w - 1) * 0.04f;
                AddSpawnSlot(pick.Name, mx, my, MathF.Round(pick.Hp * waveHpScale), false, BossKind.None, pick.Vis, w);
            }

            if (!isFinale && w >= 3 && finaleElites.HasValue)
            {
                var midEl = finaleElites.Value;
                AddSpawnSlot(midEl.Name, zoneRight - 180f, GroundY, midEl.Hp * 0.94f, false, BossKind.None, midEl.Vis, w);
            }
            if (isFinale)
            {
                if (boss.HasValue)
                {
                    var b = boss.Value;
                    AddSpawnSlot(b.Name, zoneRight - 170f, GroundY, b.Hp, true, b.Kind, b.Vis, w);
                    if (isCoop)
                    {
                        // 双人模式 BOSS 战专属贴身护卫：在 BOSS 前后与决战高台额外配置 3 只护卫小怪协同拱卫 BOSS！
                        float waveHpScale = 1f + (w - 1) * 0.04f;
                        float[] guardXs = { zoneRight - 305f, zoneRight - 235f, zoneRight - 108f };
                        var guardSpecs = new[] { mobC, mobB, mobC };
                        for (int gi = 0; gi < 3; gi++)
                        {
                            float gx = Math.Clamp(guardXs[gi], 360f, zoneRight - 88f);
                            float gy = GroundY;
                            if (gi == 1)
                            {
                                int bestPlatIdx = -1;
                                float bestPlatDist = float.MaxValue;
                                for (int pi = 0; pi < OneWayPlatforms.Count; pi++)
                                {
                                    var pl = OneWayPlatforms[pi];
                                    if (pl.W < 72f || pl.X + pl.W < zoneRight - 560f || pl.X > zoneRight - 44f) continue;
                                    if (gx >= pl.X + 16f && gx <= pl.X + pl.W - 42f)
                                    {
                                        bestPlatIdx = pi;
                                        break;
                                    }
                                    float pCenter = pl.X + pl.W * 0.5f;
                                    float d = MathF.Abs(pCenter - gx);
                                    if (d < bestPlatDist) { bestPlatDist = d; bestPlatIdx = pi; }
                                }
                                if (bestPlatIdx >= 0)
                                {
                                    var bpl = OneWayPlatforms[bestPlatIdx];
                                    float targetPlatX = bpl.X + bpl.W * 0.62f - 16f;
                                    gx = Math.Clamp(targetPlatX, bpl.X + 16f, MathF.Max(bpl.X + 16f, bpl.X + bpl.W - 44f));
                                    gy = bpl.Y;
                                }
                            }
                            var gs = guardSpecs[gi];
                            string guardName = gs.Name.StartsWith("护卫·") ? gs.Name : $"护卫·{gs.Name}";
                            AddSpawnSlot(guardName, gx, gy, MathF.Round(gs.Hp * waveHpScale * 1.12f), false, BossKind.None, gs.Vis, w);
                        }
                    }
                }
                else if (finaleElites.HasValue)
                {
                    var el = finaleElites.Value;
                    AddSpawnSlot(el.Name, zoneRight - 460f, GroundY, el.Hp, false, BossKind.None, el.Vis, w);
                    AddSpawnSlot(el.Name, zoneRight - 330f, GetSurfaceYBelow(zoneRight - 330f, 340f), el.Hp * 1.03f, false, BossKind.None, el.Vis, w);
                    AddSpawnSlot(el.Name, zoneRight - 220f, GroundY, el.Hp * 1.06f, false, BossKind.None, el.Vis, w);
                    AddSpawnSlot(el.Name, zoneRight - 120f, GroundY, el.Hp * 1.10f, false, BossKind.None, el.Vis, w);
                }
            }
        }
    }

    private void AddSpawnSlot(string name, float x, float surfaceY, float hp, bool isBoss, BossKind bossKind, MobVisualKind visualKind, int explicitWave = 0)
    {
        int waveIdx = explicitWave > 0
            ? Math.Clamp(explicitWave, 1, Math.Max(1, TotalWaves))
            : ((isBoss || x >= 1980f) ? TotalWaves : (x >= 1080f ? 2 : 1));
        var slot = new EnemySpawnSlot
        {
            Name = name,
            X = x,
            Y = surfaceY,
            Hp = hp,
            IsBoss = isBoss,
            BossKind = bossKind,
            VisualKind = visualKind,
            WaveIndex = waveIdx
        };
        _spawnSlots.Add(slot);
    }

    private void SpawnWave(int wave)
    {
        CurrentWave = wave;
        CurrentZoneMaxX = GetWaveZoneMaxX(wave);
        if (Projectiles.Count == 0 && ArrowRainStorms.Count == 0)
        {
            _volleyHitCounts.Clear();
            _arrowRainHitCounts.Clear();
        }
        bool hasGuardTemplate = false;
        string gName = "";
        float gX = 0f, gY = GroundY, gHp = 100f;
        MobVisualKind gVis = MobVisualKind.Slime;
        foreach (var slot in _spawnSlots)
        {
            if (slot.WaveIndex != wave) continue;
            var e = SpawnEnemyAtSurface(slot.Name, slot.X, slot.Y, slot.Hp, slot.IsBoss, slot.BossKind, slot.VisualKind);
            slot.ActiveEnemyId = e.Id;
            if (!slot.IsBoss)
            {
                hasGuardTemplate = true;
                gName = slot.Name;
                gX = slot.X;
                gY = slot.Y;
                gHp = slot.Hp;
                gVis = slot.VisualKind;
            }
        }
        // 困难与地狱难度机制升级：困难每波增援 2 只精锐护卫，地狱每波增援 3 只狱炎精英护卫，继承小队所在高台或地面高度！
        if (CurrentChapter >= 1 && hasGuardTemplate && CurrentDifficulty is StageDifficulty.Hard or StageDifficulty.Hell)
        {
            string prefix = CurrentDifficulty == StageDifficulty.Hell ? "狱炎精英·" : "精锐·";
            string baseMobName = gName.Replace("精英", "");
            int extraElites = CurrentDifficulty == StageDifficulty.Hell ? 3 : 2;
            float[] extraOffsets = { 52f, -132f, -228f };
            for (int eg = 0; eg < extraElites; eg++)
            {
                float gx = Math.Clamp(gX + extraOffsets[eg], 180f, MathF.Min(WorldWidth, CurrentZoneMaxX) - 96f);
                float gy = eg == 0 ? gY : GroundY;
                if (gy < GroundY - 4f)
                {
                    for (int pli = 0; pli < OneWayPlatforms.Count; pli++)
                    {
                        var pl = OneWayPlatforms[pli];
                        if (MathF.Abs(pl.Y - gy) <= 6f && gX + 20f >= pl.X && gX <= pl.X + pl.W)
                        {
                            gx = Math.Clamp(gx, pl.X + 10f, MathF.Max(pl.X + 10f, pl.X + pl.W - 48f));
                            gy = pl.Y;
                            break;
                        }
                    }
                }
                SpawnEnemyAtSurface(prefix + baseMobName, gx, gy, gHp * 1.15f, false, BossKind.None, gVis);
            }
        }
    }

    private EnemyEntity SpawnEnemyAtSurface(string name, float x, float surfaceY, float hp, bool isBoss, BossKind bossKind, MobVisualKind visualKind)
    {
        var e = SpawnEnemy(name, x, hp, isBoss, bossKind, visualKind);
        e.Pos = new Vec2(x, surfaceY - e.Height);
        return e;
    }

    public EnemyEntity SpawnEnemy(string name, float x, float hp, bool isBoss = false, BossKind bossKind = BossKind.None, MobVisualKind visualKind = MobVisualKind.Slime)
    {
        if (visualKind == MobVisualKind.Slime && name.Contains("蘑菇")) visualKind = MobVisualKind.Mushroom;
        if (isBoss && bossKind == BossKind.None) bossKind = BossKind.MushroomKing;
        int ch = CurrentChapter == 12 ? 3 : Math.Max(1, CurrentChapter);
        int lateCh = Math.Max(0, ch - 6);
        float combatCh = CurrentDifficulty switch
        {
            StageDifficulty.Hell => ch + 1.6f + ch * 0.24f,
            StageDifficulty.Hard => ch + 0.5f + ch * 0.08f,
            _                    => ch
        };
        float combatLate = MathF.Max(0f, combatCh - 6f);
        float bossHpCurve = 2.65f + (ch - 1) * 0.36f + lateCh * 0.48f;
        float mobHpCurve = 1.68f + Math.Max(0, ch - 2) * 0.16f + lateCh * 0.24f;
        float coopHpMult = Players.Count >= 2 ? (isBoss ? 1.85f : 1.65f) : 1.0f;
        bool isEliteMob = !isBoss && (name.Contains("精英") || name.Contains("精锐"));
        float diffHpMult = CurrentDifficulty switch
        {
            StageDifficulty.Easy => isBoss ? 0.75f : 0.72f,
            StageDifficulty.Hard => (isBoss ? 1.95f : 1.80f) * (1f + Math.Max(0, 4 - ch) * 0.14f),
            StageDifficulty.Hell => (isBoss ? 3.35f : 2.95f) * (1f + Math.Max(0, 5 - ch) * 0.22f),
            _                    => 1.00f
        };
        float diffAtkMult = CurrentDifficulty switch
        {
            StageDifficulty.Easy => 0.68f,
            StageDifficulty.Hard => 1.38f,
            StageDifficulty.Hell => 1.68f,
            _                    => 1.00f
        };
        float diffDefMult = CurrentDifficulty switch
        {
            StageDifficulty.Easy => 0.80f,
            StageDifficulty.Hard => 1.18f,
            StageDifficulty.Hell => 1.34f,
            _                    => 1.00f
        };
        bool isBosslessFinaleLeader = !isBoss && (CurrentChapter == 3 || CurrentChapter == 8) && CurrentWave >= TotalWaves && name.Contains("精英");
        float eliteHpBoost = isBosslessFinaleLeader ? 1.65f : (isEliteMob ? 1.25f : 1.0f);
        float eliteRewardMult = isEliteMob ? (name.Contains("精锐") && !name.Contains("精英") ? 1.55f : 2.55f) : 1.0f;
        float scaledHp = MathF.Max(12f, MathF.Round(hp * (isBoss ? bossHpCurve : mobHpCurve) * eliteHpBoost * coopHpMult * diffHpMult));
        float baseAtk = isBoss
            ? (26f + combatCh * 8.4f + combatCh * combatCh * 0.96f + combatLate * 15.5f)
            : (14f + combatCh * 3.9f + combatCh * combatCh * 0.38f + combatLate * 6.0f);
        float golemDefMult = (!isBoss && visualKind == MobVisualKind.Golem) ? 1.35f : 1.0f;
        float baseDef = (isBoss ? (28f + combatCh * 6.2f) : (15f + combatCh * 3.8f)) * golemDefMult;
        float coopExpFactor = 1.0f;
        float expMult = GetDifficultyExpMult(CurrentDifficulty);
        float goldMult = GetDifficultyGoldMult(CurrentDifficulty);
        var e = new EnemyEntity
        {
            Id = _nextEnemyId++,
            Name = name,
            IsBoss = isBoss,
            BossKind = bossKind,
            VisualKind = visualKind,
            SuperArmor = isBoss,
            Pos = new Vec2(x, GroundY - (isBoss ? 68 : 34)),
            Width = isBoss ? 66 : 32,
            Height = isBoss ? 68 : 34,
            Hp = scaledHp,
            MaxHp = scaledHp,
            Atk = baseAtk * (Players.Count >= 2 ? 1.26f : 1.0f) * diffAtkMult,
            Def = baseDef * diffDefMult,
            ExpReward = Math.Max(1, (int)MathF.Round((isBoss ? (240f + ch * 85f + ch * ch * 11.8f) : ((8.8f + ch * 4.5f + ch * ch * 0.56f) * eliteRewardMult)) * coopExpFactor * expMult)),
            GoldReward = Math.Max(1, (int)MathF.Round((isBoss ? (280f + ch * 112f + ch * ch * 7.5f) : ((26f + ch * 13.5f) * eliteRewardMult)) * (Players.Count >= 2 ? 1.20f : 1.0f) * goldMult))
        };
        Enemies.Add(e);
        return e;
    }

    public void StepTick(in InputFrame p1, in InputFrame p2)
    {
        if (IsPaused) return;
        CurrentTick++;

        for (int i = 0; i < Players.Count; i++)
        {
            if (i == 0) StepPlayer(Players[i], in p1);
            else if (i == 1) StepPlayer(Players[i], in p2);
            else StepPlayer(Players[i], default);
        }

        // 2P co-op viewport tether: keep living players within 1060px, and warp stranded downed soul to living teammate
        if (Players.Count >= 2)
        {
            if (Players[0].State != HfState.Dead && Players[1].State != HfState.Dead)
            {
                float dx = Players[1].Pos.X - Players[0].Pos.X;
                const float softSep = 960f;
                const float maxSep = 1060f;
                float absSep = MathF.Abs(dx);
                if (absSep > softSep)
                {
                    float sign = dx >= 0f ? 1f : -1f;
                    float damp = 1f - Math.Clamp((absSep - softSep) / (maxSep - softSep), 0f, 1f) * 0.65f;
                    if (Players[0].Vel.X * sign < 0f) Players[0].Vel.X *= damp;
                    if (Players[1].Vel.X * sign > 0f) Players[1].Vel.X *= damp;
                }
                if (absSep > maxSep)
                {
                    float sign = dx >= 0f ? 1f : -1f;
                    float zoneLim = MathF.Min(WorldWidth, CurrentZoneMaxX);
                    bool p0Outward = Players[0].Vel.X * sign < -0.25f;
                    bool p1Outward = Players[1].Vel.X * sign > 0.25f;
                    if (p1Outward && !p0Outward)
                    {
                        Players[1].Pos.X = Math.Clamp(Players[0].Pos.X + sign * maxSep, 16f, zoneLim - Players[1].Width - 16f);
                    }
                    else if (p0Outward && !p1Outward)
                    {
                        Players[0].Pos.X = Math.Clamp(Players[1].Pos.X - sign * maxSep, 16f, zoneLim - Players[0].Width - 16f);
                    }
                    else
                    {
                        float mid = (Players[0].Pos.X + Players[1].Pos.X) * 0.5f;
                        Players[0].Pos.X = Math.Clamp(mid - sign * (maxSep * 0.5f), 16f, zoneLim - Players[0].Width - 16f);
                        Players[1].Pos.X = Math.Clamp(mid + sign * (maxSep * 0.5f), 16f, zoneLim - Players[1].Width - 16f);
                    }
                }
            }
            else if (Players[0].State == HfState.Dead ^ Players[1].State == HfState.Dead)
            {
                if (!_externalCameraSync)
                {
                    var alivePl = Players[0].State == HfState.Dead ? Players[1] : Players[0];
                    float targetCam = Math.Clamp(alivePl.Pos.X + alivePl.Width * 0.5f - 640f, 0f, MaxCameraX);
                    CameraX = CameraX + (targetCam - CameraX) * 0.11f;
                }
                PinDownedPlayersToScreen();
            }
        }

        Orbs.Tick(Players, Enemies, OnOrbImpact);
        StepProjectiles();
        StepMeteors();
        StepEarthSpikes();
        StepFirePillars();
        StepGaleVortices();
        StepArrowRainStorms();
        StepSwordQiPillars();
        StepSpirits();
        StepEnemies();
        StepLoots();

        StepPoisonClouds();
        if (StageClearBannerTicks > 0) StageClearBannerTicks--;
        StepRespawns();
    }

    public (bool Ok, string Message) TryActivatePetFusion(PlayerEntity p, bool emitVisualFeedback = true)
    {
        if (IsPaused) return (false, "暂停状态下无法灵宠化铠");
        if (p.State == HfState.Dead) return (false, "角色阵亡中，无法灵宠化铠");
        if (p.IsPetFusionBusy) return (false, "已处于灵宠化铠状态中");
        if (_earthShatterPhase.GetValueOrDefault(p.PlayerIndex, 0) > 0)
            return (false, "技能下砸中，落地后可化铠");

        var sp = p.ActiveSpirit;
        if (sp == null)
            return (false, "请先出战皇家灵宠【天穹冰龙】或【赤焰华虎】");
        if (sp.LineId is not ("frost_dragon" or "flame_tiger"))
            return (false, $"【{sp.Name}】不支持化铠（仅限冰龙/华虎第3、4形态）");
        if (sp.EvolutionForm < 3)
            return (false, $"【{sp.Name}】需进化至第3形态(Lv.20)解锁灵宠化铠");
        if (sp.DownedTicks > 0 || sp.Hp <= 0f)
            return (false, $"【{sp.Name}】重伤充能中，无法灵宠化铠");
        if (p.FusionCooldownTicks > 0)
            return (false, $"化铠冷却 {(p.FusionCooldownTicks / 60f):0.0}s");

        // Cancel incompatible active hero loops cleanly & cleanse CC/DoT debuffs (全程无敌 + 免控霸体)
        _whirlTicks[p.PlayerIndex] = 0;
        _mageCastHoldTicks[p.PlayerIndex] = 0;
        _mageCastHoldSlot[p.PlayerIndex] = 0;
        _dashTicks[p.PlayerIndex] = 0;
        _runAttackTicks[p.PlayerIndex] = 0;
        p.IsCharging = false;
        p.ChargeHoldTicks = 0;
        p.ChargeProgress = 0f;
        p.ChargeFullFlashTicks = 0;
        p.ChargeInterruptedLock = false;
        p.HurtRecoilTicks = 0;
        p.Statuses.RemoveAll(s => s.Type is StatusType.Poison or StatusType.Slow or StatusType.Freeze or StatusType.Stun);

        p.FusionPetLineId = sp.LineId;
        p.FusionEvoForm = Math.Clamp(sp.EvolutionForm, 3, 4);
        p.FusionStarLevel = Math.Clamp(sp.StarLevel, 0, 3);
        p.FusionCastWasGrounded = p.OnGround;
        p.FusionCastAnchorX = p.Pos.X;
        p.FusionCastBaseY = p.Pos.Y;
        p.FusionPetOriginPos = sp.Pos;
        p.FusionPetOriginFacing = sp.Facing != 0 ? sp.Facing : p.Facing;
        p.FusionCastTicks = PlayerEntity.PetFusionCastDurationTicks;       // 90 ticks (1.5s)
        p.FusionActiveTicks = PlayerEntity.PetFusionActiveDurationTicks;   // 1200 ticks (20.0s, paused during cast!)
        p.FusionCooldownTicks = PlayerEntity.PetFusionCooldownDurationTicks; // 5400 ticks (90.0s, paused during cast!)
        p.FusionWingFlapTicks = 0;
        p.FusionRevertShimmerTicks = 0;
        p.Vel = new Vec2(0f, 0f);
        p.OnGround = false;
        p.State = HfState.SkillCast;
        p.InvulnTicks = Math.Max(p.InvulnTicks, PlayerEntity.PetFusionCastDurationTicks + PlayerEntity.PetFusionLandingGraceTicks);

        sp.PendingSkillTicks = 0;
        sp.PendingSkillKind = 0;
        sp.PendingSkillTargetId = -1;
        sp.PendingSkillMult = 0f;
        sp.ActionAnimTicks = 0;
        sp.ActionAnimKind = 0;
        sp.HurtRecoilTicks = 0;
        sp.HitFlashTicks = 0;

        p.CachedStatsTick = -1;
        var st = GetPlayerStats(p);
        p.MaxHp = st.MaxHp;
        p.MaxMp = st.MaxMp;

        string callout = sp.LineId == "frost_dragon"
            ? (p.FusionEvoForm >= 4 ? "天穹龙皇化铠!" : "极冰巨龙化铠!")
            : (p.FusionEvoForm >= 4 ? "焚天炎皇化铠!" : "赤炎虎王化铠!");
        if (emitVisualFeedback)
        {
            VisualEvents.Add(new CombatVisualEvent
            {
                Kind = "fusion_cast_start",
                X = p.Pos.X + p.Width * 0.5f,
                Y = p.Pos.Y + p.Height,
                Radius = sp.LineId == "frost_dragon" ? 1f : 2f,
                Facing = p.Facing,
                Text = callout
            });
        }
        return (true, callout);
    }

    private void RevertPetFusionCleanly(PlayerEntity p, bool emitShimmer)
    {
        string oldLine = p.FusionPetLineId;
        p.FusionCastTicks = 0;
        p.FusionActiveTicks = 0;
        p.FusionPetLineId = "";
        p.FusionEvoForm = 0;
        p.FusionStarLevel = 0;
        p.FusionWingFlapTicks = 0;
        if (p.JumpsLeft > 2) p.JumpsLeft = 2;

        p.CachedStatsTick = -1;
        var st = GetPlayerStats(p);
        p.MaxHp = st.MaxHp;
        p.MaxMp = st.MaxMp;
        p.Hp = MathF.Min(p.Hp, p.MaxHp);
        p.Mp = MathF.Min(p.Mp, p.MaxMp);

        var sp = p.ActiveSpirit;
        if (sp != null && sp.DownedTicks <= 0 && p.State != HfState.Dead)
        {
            bool canFly = PetCatalog.CanFly(sp.LineId);
            sp.Pos = ComputePetDeploySpawnPos(p, canFly);
            sp.Vel = new Vec2(0f, 0f);
            sp.Facing = p.Facing;
            sp.OnGround = !canFly;
            if (emitShimmer)
            {
                sp.ReviveFlashTicks = 24;
                p.FusionRevertShimmerTicks = 22;
                VisualEvents.Add(new CombatVisualEvent
                {
                    Kind = "fusion_revert",
                    X = p.Pos.X + p.Width * 0.5f,
                    Y = p.Pos.Y + p.Height,
                    Radius = oldLine == "frost_dragon" ? 1f : 2f,
                    Facing = p.Facing
                });
            }
        }
    }

    private void StepPlayer(PlayerEntity p, in InputFrame input)
    {
        if (p.SwapDebounceTicks > 0) p.SwapDebounceTicks--;
        if (p.InvulnTicks > 0) p.InvulnTicks--;
        if (p.IgnoreOneWayTicks > 0) p.IgnoreOneWayTicks--;
        if (p.PotionHpCdTicks > 0) p.PotionHpCdTicks--;
        if (p.PotionMpCdTicks > 0) p.PotionMpCdTicks--;
        if (p.PotionReviveCdTicks > 0) p.PotionReviveCdTicks--;
        if (p.PotionPowerCdTicks > 0) p.PotionPowerCdTicks--;
        if (p.PotionVampCdTicks > 0) p.PotionVampCdTicks--;
        if (p.PotionSpeedCdTicks > 0) p.PotionSpeedCdTicks--;
        if (p.BuffVampIcdTicks > 0) p.BuffVampIcdTicks--;
        if (p.BuffVampPulseTicks > 0) p.BuffVampPulseTicks--;
        if (p.PotionDrinkAuraTicks > 0) p.PotionDrinkAuraTicks--;
        if (p.FusionWingFlapTicks > 0) p.FusionWingFlapTicks--;
        if (p.FusionRevertShimmerTicks > 0) p.FusionRevertShimmerTicks--;
        // 20.0s active timer & 90.0s cooldown timer pause strictly during the 90-tick rising cast and tick down only after touchdown!
        if (p.FusionCastTicks <= 0)
        {
            if (p.FusionCooldownTicks > 0) p.FusionCooldownTicks--;
            if (p.FusionActiveTicks > 0)
            {
                p.FusionActiveTicks--;
                if (p.FusionActiveTicks <= 0)
                    RevertPetFusionCleanly(p, emitShimmer: true);
            }
        }
        if (p.BuffPowerTicks > 0 && --p.BuffPowerTicks <= 0) { p.BuffPowerPct = 0f; p.BuffPowerTier = 0; p.CachedStatsTick = -1; }
        if (p.BuffVampTicks > 0 && --p.BuffVampTicks <= 0)   { p.BuffVampPct = 0f;  p.BuffVampTier = 0; }
        if (p.BuffSpeedTicks > 0 && --p.BuffSpeedTicks <= 0) { p.BuffSpeedPct = 0f; p.BuffSpeedTier = 0; p.CachedStatsTick = -1; }
        for (int i = 0; i < 4; i++) if (p.SkillCooldowns[i] > 0) p.SkillCooldowns[i]--;

        int atkCd = _attackCd.GetValueOrDefault(p.PlayerIndex, 0);
        if (atkCd > 0) _attackCd[p.PlayerIndex] = atkCd - 1;
        int runAtkT = _runAttackTicks.GetValueOrDefault(p.PlayerIndex, 0);
        if (runAtkT > 0) _runAttackTicks[p.PlayerIndex] = runAtkT - 1;
        if (p.HitstopTicks > 0)
        {
            if (input.AttackPressed) p.ComboBufferTicks = Math.Max(p.ComboBufferTicks, 8);
            if (input.JumpPressed) p.JumpBufferTicks = Math.Max(p.JumpBufferTicks, 8);
            if (input.SkillSlotPressed > 0) { _bufferedSkillSlot[p.PlayerIndex] = input.SkillSlotPressed; _skillBufferTicks[p.PlayerIndex] = 15; }
            if (input.SwapLoadoutPressed) p.SwapBufferFlag = true;
            if (input.ItemSlotPressed >= 1 && input.ItemSlotPressed <= 4) p.PendingUseItemSlot = input.ItemSlotPressed - 1;
            if (input.PotionHpPressed) p.PotionHpBufferFlag = true;
            if (input.PotionMpPressed) p.PotionMpBufferFlag = true;
            if (input.CycleSpiritModePressed) p.SpiritModeBufferFlag = true;
            if (input.PetFusionPressed) p.PetFusionBufferFlag = true;
            p.HitstopTicks--;
            return;
        }

        for (int i = p.Statuses.Count - 1; i >= 0; i--)
        {
            var stEff = p.Statuses[i];
            if (stEff.Type == StatusType.Poison && p.State != HfState.Dead)
            {
                stEff.TickAccumulator++;
                if (stEff.TickAccumulator >= Math.Max(30, stEff.TickInterval))
                {
                    stEff.TickAccumulator = 0;
                    if (p.IsPetFusionCasting) continue; // Full I-Frame & CC/DoT immunity during 1.5s rising transformation
                    float fDr = (p.IsPetFused && p.FusionPetLineId == "frost_dragon") ? (p.FusionEvoForm >= 4 ? 0.85f : 0.88f) : 1.0f;
                    float pMit = (p.DragonScaleShieldTicks > 0 ? 0.88f : 1.0f) * (p.PetShieldTicks > 0 ? 0.85f : 1.0f) * fDr;
                    int pdmg = Math.Max(1, (int)MathF.Round(stEff.Magnitude * pMit));
                    p.Hp = MathF.Max(1f, p.Hp - pdmg);
                    VisualEvents.Add(new CombatVisualEvent { Kind = "poison_dmg", X = p.Pos.X + p.Width * 0.5f, Y = p.Pos.Y - 14f, Text = $"中毒-{pdmg}" });
                }
            }
            stEff.RemainingTicks--;
            if (stEff.RemainingTicks <= 0) p.Statuses.RemoveAt(i);
        }

        int msTicks = _manaShieldTicks.GetValueOrDefault(p.PlayerIndex, 0);
        if (msTicks > 0)
        {
            _manaShieldTicks[p.PlayerIndex] = msTicks - 1;
            if (msTicks - 1 <= 0) p.ManaShieldPool = 0f;
        }

        if (p.ReviveFlashTicks > 0) p.ReviveFlashTicks--;
        if (p.PetShieldTicks > 0) p.PetShieldTicks--;
        if (p.DragonScaleShieldTicks > 0) p.DragonScaleShieldTicks--;
        if (p.TigerVampTicks > 0) p.TigerVampTicks--;
        if (p.PetMistTicks > 0)
        {
            p.PetMistTicks--;
            if (p.State != HfState.Dead)
            {
                float gain = p.MaxHp * 0.025f * MathF.Max(1f, p.PetMistPowerMult) / 60f;
                float before = p.Hp;
                p.Hp = MathF.Min(p.MaxHp, p.Hp + gain);
                p.PetMistHealAccum += MathF.Max(0f, p.Hp - before);
                if (p.PetMistTicks % 30 == 0 && p.PetMistHealAccum >= 1f)
                {
                    VisualEvents.Add(new CombatVisualEvent
                    {
                        Kind = "heal",
                        X = p.Pos.X + 16f,
                        Y = p.Pos.Y - 12f,
                        Text = $"+{(int)MathF.Round(p.PetMistHealAccum)}"
                    });
                    p.PetMistHealAccum = 0f;
                }
            }
            if (p.PetMistTicks == 0) p.PetMistHealAccum = 0f;
        }
        if (p.HurtRecoilTicks > 0) p.HurtRecoilTicks--;
        if (p.State == HfState.Dead)
        {
            // 2P 队友靠近救援复活：需 5.0 秒 (300 ticks)，怪物攻击/击退不打断
            if (Players.Count >= 2)
            {
                bool rescuerNear = false;
                for (int ai = 0; ai < Players.Count; ai++)
                {
                    var ally = Players[ai];
                    if (ally.PlayerIndex == p.PlayerIndex || ally.State == HfState.Dead) continue;
                    if ((ally.Hurtbox.Center - p.Hurtbox.Center).Length() <= 115f)
                    {
                        rescuerNear = true;
                        break;
                    }
                }
                if (rescuerNear)
                {
                    p.PartnerReviveTicks++;
                    p.PartnerReviveGraceTicks = PartnerReviveGraceMaxTicks;
                    if (p.PartnerReviveTicks >= PartnerReviveRequiredTicks)
                    {
                        p.State = HfState.Idle;
                        p.Hp = p.MaxHp * 0.65f;
                        p.Mp = p.MaxMp * 0.50f;
                        p.InvulnTicks = 120;
                        p.ReviveFlashTicks = 48;
                        p.SoulReviveTicks = 0;
                        p.PartnerReviveTicks = 0;
                        p.PartnerReviveGraceTicks = 0;
                        p.DownedScreenX = -1f;
                        _mageCastHoldTicks[p.PlayerIndex] = 0;
                        _mageCastHoldSlot[p.PlayerIndex] = 0;
                        _runAttackTicks[p.PlayerIndex] = 0;
                        RevivePlayerSpirits(p);
                        VisualEvents.Add(new CombatVisualEvent
                        {
                            Kind = "hero_revive",
                            X = p.Pos.X + p.Width * 0.5f,
                            Y = p.Pos.Y + p.Height,
                            Radius = 120f,
                            Text = "队友救援复活!"
                        });
                        foreach (var e in Enemies)
                        {
                            if (e.Dead) continue;
                            float dx = e.Hurtbox.Center.X - p.Hurtbox.Center.X;
                            if (MathF.Abs(dx) < 150f && MathF.Abs(e.Hurtbox.Center.Y - p.Hurtbox.Center.Y) < 100f)
                            {
                                e.Vel.X = (dx >= 0 ? 1f : -1f) * 7.5f;
                                if (!e.SuperArmor) e.HitstunTicks = Math.Max(e.HitstunTicks, 18);
                            }
                        }
                        return;
                    }
                }
                else if (p.PartnerReviveGraceTicks > 0)
                {
                    p.PartnerReviveGraceTicks--;
                }
                else if (p.PartnerReviveTicks > 0)
                {
                    p.PartnerReviveTicks = Math.Max(0, p.PartnerReviveTicks - 1);
                }
            }

            if (p.SoulReviveTicks > 0)
            {
                p.SoulReviveTicks--;
                if (p.SoulReviveTicks <= 0)
                {
                    p.State = HfState.Idle;
                    p.Hp = p.MaxHp * (InfiniteHeroRevive ? 1.0f : 0.75f);
                    p.Mp = p.MaxMp * (InfiniteHeroRevive ? 1.0f : 0.75f);
                    p.InvulnTicks = 135;
                    p.ReviveFlashTicks = 48;
                    p.DownedScreenX = -1f;
                    _mageCastHoldTicks[p.PlayerIndex] = 0;
                    _mageCastHoldSlot[p.PlayerIndex] = 0;
                    _runAttackTicks[p.PlayerIndex] = 0;
                    RevivePlayerSpirits(p);
                    VisualEvents.Add(new CombatVisualEvent
                    {
                        Kind = "hero_revive",
                        X = p.Pos.X + p.Width * 0.5f,
                        Y = p.Pos.Y + p.Height,
                        Radius = 110f,
                        Text = InfiniteHeroRevive ? "圣光重生!" : $"圣光复活 (余{p.RemainingRevives}次)"
                    });
                    // Protective shockwave gently pushes nearby enemies away on revive
                    foreach (var e in Enemies)
                    {
                        if (e.Dead) continue;
                        float dx = e.Hurtbox.Center.X - p.Hurtbox.Center.X;
                        if (MathF.Abs(dx) < 135f && MathF.Abs(e.Hurtbox.Center.Y - p.Hurtbox.Center.Y) < 95f)
                        {
                            e.Vel.X = (dx >= 0 ? 1f : -1f) * 6.5f;
                            if (!e.SuperArmor) e.HitstunTicks = Math.Max(e.HitstunTicks, 14);
                        }
                    }
                }
            }
            return;
        }

        if (input.PetFusionPressed || p.PetFusionBufferFlag)
        {
            p.PetFusionBufferFlag = false;
            var fuseRes = TryActivatePetFusion(p, emitVisualFeedback: true);
            if (!fuseRes.Ok && CurrentTick - p.LastCastHintTick >= 24)
            {
                p.LastCastHintTick = CurrentTick;
                VisualEvents.Add(new CombatVisualEvent { Kind = "miss", X = p.Pos.X + p.Width * 0.5f, Y = p.Pos.Y - 18f, Text = fuseRes.Message });
            }
        }

        // 1.5s (90 ticks @ 60fps) Invincible Rising-With-Light Transformation (原地并腿升空·全程无敌免控霸体)
        if (p.FusionCastTicks > 0)
        {
            for (int si = p.Statuses.Count - 1; si >= 0; si--)
            {
                if (p.Statuses[si].Type is StatusType.Poison or StatusType.Slow or StatusType.Freeze or StatusType.Stun)
                    p.Statuses.RemoveAt(si);
            }
            p.HurtRecoilTicks = 0;
            p.InvulnTicks = Math.Max(p.InvulnTicks, p.FusionCastTicks + PlayerEntity.PetFusionLandingGraceTicks);
            if (p.FusionCastTicks <= 18)
            {
                if (input.JumpPressed) p.JumpBufferTicks = Math.Max(p.JumpBufferTicks, p.FusionCastTicks + 4);
                if (input.AttackPressed) p.ComboBufferTicks = Math.Max(p.ComboBufferTicks, p.FusionCastTicks + 4);
                if (input.SkillSlotPressed > 0) { _bufferedSkillSlot[p.PlayerIndex] = input.SkillSlotPressed; _skillBufferTicks[p.PlayerIndex] = p.FusionCastTicks + 8; }
                if (input.SwapLoadoutPressed) p.SwapBufferFlag = true;
                if (input.ItemSlotPressed >= 1 && input.ItemSlotPressed <= PlayerEntity.MaxItemBeltSlots) p.PendingUseItemSlot = input.ItemSlotPressed - 1;
                if (input.PotionHpPressed) p.PotionHpBufferFlag = true;
                if (input.PotionMpPressed) p.PotionMpBufferFlag = true;
                if (input.CycleSpiritModePressed) p.SpiritModeBufferFlag = true;
            }

            p.FusionCastTicks--;
            float u = Math.Clamp(1f - p.FusionCastTicks / (float)PlayerEntity.PetFusionCastDurationTicks, 0f, 1f);
            float maxLift = p.FusionCastWasGrounded ? 40f : 24f;
            float liftOffset;
            if (u < 0.35f)
            {
                float ru = u / 0.35f;
                float om = 1f - ru;
                float easeOut = 1f - om * om * om;
                liftOffset = -maxLift * easeOut;
            }
            else if (u < 0.74f)
            {
                float hoverPhase = (u - 0.35f) / 0.39f;
                liftOffset = -maxLift + MathF.Sin(hoverPhase * MathF.Tau) * 2.6f;
            }
            else
            {
                float du = Math.Clamp((u - 0.74f) / 0.26f, 0f, 1f);
                float smoothDescent = du * du * (3f - 2f * du);
                liftOffset = -maxLift * (1f - smoothDescent);
            }

            p.Pos = new Vec2(p.FusionCastAnchorX, MathF.Max(24f, p.FusionCastBaseY + liftOffset));
            p.Vel = new Vec2(0f, 0f);
            p.OnGround = false;
            p.State = HfState.SkillCast;
            if (p.ActiveSpirit != null)
            {
                p.ActiveSpirit.Pos = p.Hurtbox.Center;
                p.ActiveSpirit.Vel = default;
            }

            p.CachedStatsTick = -1;
            var castSt = GetPlayerStats(p);
            p.MaxHp = castSt.MaxHp;
            p.MaxMp = castSt.MaxMp;

            if (p.FusionCastTicks == 0)
            {
                // Touchdown: start full 1200-tick (20.0s) combat duration & 5400-tick (90.0s) cooldown from next tick,
                // grant 15-tick (0.25s) post-landing grace I-frame, and emit localized 130px anti-ambush knockback pulse!
                p.Pos = new Vec2(p.FusionCastAnchorX, p.FusionCastBaseY);
                float footY = p.Pos.Y + p.Height;
                float surfY = GetSurfaceYBelow(p.Pos.X + p.Width * 0.5f, footY + 4f);
                bool landedOnSurface = MathF.Abs(surfY - footY) <= 6f;
                if (landedOnSurface)
                {
                    p.Pos.Y = surfY - p.Height;
                    p.OnGround = true;
                    p.JumpsLeft = p.MaxJumpCount;
                    p.CoyoteTicks = 6;
                    p.State = HfState.Idle;
                }
                else
                {
                    p.OnGround = false;
                    p.JumpsLeft = Math.Max(p.JumpsLeft, p.MaxJumpCount - 1);
                    p.State = HfState.Fall;
                }
                p.InvulnTicks = Math.Max(p.InvulnTicks, PlayerEntity.PetFusionLandingGraceTicks);

                float pulseCx = p.Hurtbox.Center.X;
                float pulseCy = p.Hurtbox.Center.Y;
                for (int ei = 0; ei < Enemies.Count; ei++)
                {
                    var e = Enemies[ei];
                    if (e.Dead) continue;
                    float dx = e.Hurtbox.Center.X - pulseCx;
                    if (MathF.Abs(dx) <= 130f && MathF.Abs(e.Hurtbox.Center.Y - pulseCy) <= 96f)
                    {
                        float pushDir = MathF.Abs(dx) < 6f ? p.Facing : (dx >= 0f ? 1f : -1f);
                        e.Vel.X = pushDir * (e.SuperArmor ? 2.2f : 7.2f);
                        if (!e.SuperArmor)
                        {
                            e.HitstunTicks = Math.Max(e.HitstunTicks, 18);
                            e.MobAttackWindupTicks = 0;
                        }
                    }
                }
                VisualEvents.Add(new CombatVisualEvent
                {
                    Kind = "fusion_touchdown",
                    X = p.Pos.X + p.Width * 0.5f,
                    Y = p.Pos.Y + p.Height,
                    Radius = p.FusionPetLineId == "frost_dragon" ? 1f : 2f,
                    Facing = p.Facing
                });
            }
            return;
        }

        if (p.EquipLifeStealIcdTicks > 0) p.EquipLifeStealIcdTicks--;
        p.CachedStatsTick = -1;
        var st = GetPlayerStats(p);
        p.MaxHp = st.MaxHp;
        p.MaxMp = st.MaxMp;
        p.Mp = Math.Min(p.MaxMp, p.Mp + st.MpRegenPerSec / 60f);

        if (input.SwapLoadoutPressed || p.SwapBufferFlag)
        {
            bool inActiveSkill = _whirlTicks.GetValueOrDefault(p.PlayerIndex, 0) > 0
                || _mageCastHoldTicks.GetValueOrDefault(p.PlayerIndex, 0) > 0
                || _dashTicks.GetValueOrDefault(p.PlayerIndex, 0) > 0
                || _runAttackTicks.GetValueOrDefault(p.PlayerIndex, 0) > 0
                || p.FusionCastTicks > 0
                || _earthShatterPhase.GetValueOrDefault(p.PlayerIndex, 0) > 0;
            if (inActiveSkill)
            {
                p.SwapBufferFlag = true;
            }
            else
            {
                p.SwapBufferFlag = false;
                if (Equipment.TrySwapLoadout(p))
                {
                    p.IsCharging = false;
                    p.ChargeHoldTicks = 0;
                    p.ChargeProgress = 0f;
                    p.ChargeFullFlashTicks = 0;
                    p.ChargeInterruptedLock = false;
                    p.CachedStatsTick = -1;
                    st = GetPlayerStats(p);
                }
            }
        }
        if (input.CycleSpiritModePressed || p.SpiritModeBufferFlag)
        {
            p.SpiritModeBufferFlag = false;
            p.SpiritMode = (SpiritMode)(((int)p.SpiritMode + 1) % 3);
            if (p.SpiritMode == SpiritMode.Follow && p.ActiveSpirit != null)
            {
                p.ActiveSpirit.PendingSkillTicks = 0;
                p.ActiveSpirit.PendingSkillKind = 0;
                p.ActiveSpirit.PendingSkillTargetId = -1;
            }
            string modeLabel = p.SpiritMode switch
            {
                SpiritMode.Attack => "精灵: 主动攻击",
                SpiritMode.Assist => "精灵: 辅助护主",
                _ => "精灵: 跟随休息"
            };
            VisualEvents.Add(new CombatVisualEvent { Kind = "heal", X = p.Pos.X + p.Width * 0.5f, Y = p.Pos.Y - 22f, Text = modeLabel });
        }

        // 4-Slot Per-Player Item Belt consumption (Tiered flat HP / MP recovery)
        int useSlot = -1;
        if (input.ItemSlotPressed >= 1 && input.ItemSlotPressed <= PlayerEntity.MaxItemBeltSlots)
            useSlot = input.ItemSlotPressed - 1;
        else if (p.PendingUseItemSlot >= 0 && p.PendingUseItemSlot < PlayerEntity.MaxItemBeltSlots)
            useSlot = p.PendingUseItemSlot;
        p.PendingUseItemSlot = -1;

        if (useSlot >= 0)
        {
            UsePlayerItemBeltSlot(p, useSlot);
        }
        if (input.PotionHpPressed || p.PotionHpBufferFlag)
        {
            p.PotionHpBufferFlag = false;
            int hpSlot = Array.FindIndex(p.ItemBelt, s => !s.IsEmpty && (PotionCatalog.Get(s.PotionId)?.IsHp ?? false));
            if (hpSlot >= 0) UsePlayerItemBeltSlot(p, hpSlot);
            else VisualEvents.Add(new CombatVisualEvent { Kind = "miss", X = p.Pos.X + p.Width * 0.5f, Y = p.Pos.Y - 16f, Text = "未装备红药" });
        }
        if (input.PotionMpPressed || p.PotionMpBufferFlag)
        {
            p.PotionMpBufferFlag = false;
            int mpSlot = Array.FindIndex(p.ItemBelt, s => !s.IsEmpty && (PotionCatalog.Get(s.PotionId)?.IsMp ?? false));
            if (mpSlot >= 0) UsePlayerItemBeltSlot(p, mpSlot);
            else VisualEvents.Add(new CombatVisualEvent { Kind = "miss", X = p.Pos.X + p.Width * 0.5f, Y = p.Pos.Y - 16f, Text = "未装备蓝药" });
        }

        p.LastMoveInputX = input.MoveX;

        // Piercing Thrust (突刺) active: rapid piercing lance with afterimage trail
        int dashT = _dashTicks.GetValueOrDefault(p.PlayerIndex, 0);
        if (dashT > 0)
        {
            _dashTicks[p.PlayerIndex] = dashT - 1;
            p.Vel.X = p.Facing * 17.4f;
            p.Vel.Y = 0f;
            if (dashT > 10) p.InvulnTicks = Math.Max(p.InvulnTicks, 3);
            if (dashT % 4 == 0)
            {
                float thrustLvMult = 1f + (Math.Clamp(p.SkillLevels[2], 1, 5) - 1) * 0.08f;
                float thrustKb = dashT <= 4 ? 6.2f : 3.4f;
                DealMeleeAoe(p, st, p.Pos.X + p.Width * 0.5f + p.Facing * 52, p.Pos.Y + 26, 96, 1.35f * thrustLvMult, knockbackX: thrustKb, launchY: -2.6f, isSkill: true, directionalPush: true);
                VisualEvents.Add(new CombatVisualEvent { Kind = "thrust_spark", X = p.Pos.X + p.Width * 0.5f + p.Facing * 58, Y = p.Pos.Y + 26, Radius = 104, Facing = p.Facing, Text = p.IsPetFused ? p.FusionPetLineId : "" });
            }
        }

        // Whirlwind Slash (旋风斩) active: rapid 6-tick multi-hit tornado with extended 136px reach around both sides
        int whirlT = _whirlTicks.GetValueOrDefault(p.PlayerIndex, 0);
        if (whirlT > 0)
        {
            _whirlTicks[p.PlayerIndex] = whirlT - 1;
            if (whirlT % 6 == 0)
            {
                float whirlLvMult = 1f + (Math.Clamp(p.SkillLevels[1], 1, 5) - 1) * 0.08f;
                float wRad = p.IsPetFused ? 152f : 136f;
                DealMeleeAoe(p, st, p.Pos.X + p.Width * 0.5f, p.Pos.Y + p.Height * 0.5f, wRad, 0.78f * whirlLvMult, knockbackX: 1.25f, launchY: -2.0f, isSkill: true);
                VisualEvents.Add(new CombatVisualEvent { Kind = "whirl_spark", X = p.Pos.X + p.Width * 0.5f, Y = p.Pos.Y + 28, Radius = wRad, Facing = p.Facing, Text = p.IsPetFused ? p.FusionPetLineId : "" });
            }
        }

        // Mage Skill 2 (豪火柱) & Skill 4 (星轮): stationary ground cast + mid-air hover suspension until pillars finish / star-wheels scatter outward!
        int mageHoldT = _mageCastHoldTicks.GetValueOrDefault(p.PlayerIndex, 0);
        if (mageHoldT > 0)
        {
            if (mageHoldT <= 8)
            {
                if (input.JumpPressed) p.JumpBufferTicks = Math.Max(p.JumpBufferTicks, mageHoldT + 4);
                if (input.AttackPressed) p.ComboBufferTicks = Math.Max(p.ComboBufferTicks, mageHoldT + 4);
                if (input.SkillSlotPressed > 0 && !(p.Class == PlayerClass.Mage && input.SkillSlotPressed == 3))
                {
                    _bufferedSkillSlot[p.PlayerIndex] = input.SkillSlotPressed;
                    _skillBufferTicks[p.PlayerIndex] = mageHoldT + 8;
                }
            }
            _mageCastHoldTicks[p.PlayerIndex] = mageHoldT - 1;
            if (mageHoldT - 1 <= 0) _mageCastHoldSlot[p.PlayerIndex] = 0;
        }
        else
        {
            _mageCastHoldSlot[p.PlayerIndex] = 0;
        }

        // Swordsman Skill 4 (崩山裂地斩): low power-vault / aerial lock -> phantom greatsword condensation -> vertical cleave + cascading molten sword-qi pillars
        int esPhase = _earthShatterPhase.GetValueOrDefault(p.PlayerIndex, 0);
        if (esPhase == 1)
        {
            p.InvulnTicks = Math.Max(p.InvulnTicks, 4);
            if (p.Vel.Y >= -1.0f)
            {
                int hang = _earthShatterHang.GetValueOrDefault(p.PlayerIndex, 6);
                if (hang > 0)
                {
                    if (hang == 6 || (hang == 5 && !p.OnGround && MathF.Abs(p.Vel.X) < 0.01f))
                    {
                        string condTheme = p.IsPetFused ? (p.FusionPetLineId == "frost_dragon" ? "frost" : (p.FusionPetLineId == "flame_tiger" ? "tiger" : "")) : "";
                        VisualEvents.Add(new CombatVisualEvent { Kind = "sw_ult_condense", X = p.Pos.X + p.Width * 0.5f + p.Facing * 16f, Y = p.Pos.Y - 34f, Radius = 72f, Facing = p.Facing, Text = condTheme });
                    }
                    _earthShatterHang[p.PlayerIndex] = hang - 1;
                    p.Vel.Y = 0f;
                    p.Vel.X *= 0.35f;
                }
                else
                {
                    _earthShatterPhase[p.PlayerIndex] = 2;
                    p.Vel.Y = 21.0f;
                    p.Vel.X = 0f;
                }
            }
        }
        else if (esPhase == 2)
        {
            p.InvulnTicks = Math.Max(p.InvulnTicks, 4);
            p.Vel.Y = Math.Max(p.Vel.Y, 21.0f);
            p.Vel.X = 0f;
        }

        // Coyote time, Jump buffer & Attack combo buffer (3-Jump aerial mobility when Frost-Dragon fused!)
        int maxJumps = p.MaxJumpCount;
        if (p.OnGround) p.CoyoteTicks = 6;
        else if (p.CoyoteTicks > 0)
        {
            p.CoyoteTicks--;
            if (p.CoyoteTicks == 0 && p.JumpsLeft == maxJumps) p.JumpsLeft = maxJumps - 1; // walking off ledge consumes ground jump
        }
        if (input.JumpPressed) p.JumpBufferTicks = 8;
        else if (p.JumpBufferTicks > 0) p.JumpBufferTicks--;
        if (input.AttackPressed) p.ComboBufferTicks = 8;
        else if (p.ComboBufferTicks > 0) p.ComboBufferTicks--;

        int pendingCastSlot = input.SkillSlotPressed > 0
            ? input.SkillSlotPressed
            : ((_skillBufferTicks.GetValueOrDefault(p.PlayerIndex, 0) > 0) ? _bufferedSkillSlot.GetValueOrDefault(p.PlayerIndex, 0) : 0);
        bool startingWhirlThisTick = p.Class == PlayerClass.Swordsman
            && pendingCastSlot == 2
            && IsSkillUnlocked(p, 1)
            && p.SkillCooldowns[1] <= 0
            && p.Mp >= GetSkillMpCost(p.Class, 1, p.SkillLevels[1]);
        bool startingMageHoldThisTick = ((p.Class == PlayerClass.Mage && (pendingCastSlot == 2 || pendingCastSlot == 4))
                || (p.Class == PlayerClass.Archer && pendingCastSlot == 4))
            && IsSkillUnlocked(p, pendingCastSlot - 1)
            && p.SkillCooldowns[pendingCastSlot - 1] <= 0
            && p.Mp >= GetSkillMpCost(p.Class, pendingCastSlot - 1, p.SkillLevels[pendingCastSlot - 1]);
        bool inStationaryAirLock = whirlT > 0 || startingWhirlThisTick || mageHoldT > 0 || startingMageHoldThisTick;
        // Horizontal & vertical lock: Swordsman Skill 2 (旋风斩) & Mage Skills 2/4 (豪火柱/星轮) lock movement and suspend hero in mid-air!
        if (inStationaryAirLock)
        {
            p.Vel.X = 0f;
            p.Vel.Y = 0f;
            p.JumpBufferTicks = 0;
            p.IsSprinting = false;
        }
        else if (dashT <= 0 && esPhase == 0)
        {
            if (p.HurtRecoilTicks > 16)
            {
                p.Vel.X *= 0.94f;
                p.IsSprinting = false;
            }
            else
            {
                float walkCap = (p.Class == PlayerClass.Swordsman ? 3.45f : (p.Class == PlayerClass.Archer ? 3.50f : 3.20f)) * st.MoveSpeed;
                float sprintMult = input.SprintHeld ? 1.58f : 1.0f;
                float maxSpeed = walkCap * sprintMult;
                float accel = p.OnGround ? 0.88f : 0.58f;
                int activeRunAtkT = _runAttackTicks.GetValueOrDefault(p.PlayerIndex, 0);
                if (activeRunAtkT > 0 && MathF.Abs(p.Vel.X) > maxSpeed)
                {
                    p.Vel.X *= 0.88f;
                }
                else if (input.MoveX != 0)
                {
                    _preMoveFacing[p.PlayerIndex] = p.Facing >= 0 ? 1 : -1;
                    float effAccel = (p.Vel.X != 0f && input.MoveX * p.Vel.X < 0f) ? accel * 2.1f : accel;
                    p.Facing = input.MoveX;
                    p.Vel.X = Math.Clamp(p.Vel.X + input.MoveX * effAccel, -maxSpeed, maxSpeed);
                }
                else
                {
                    _preMoveFacing[p.PlayerIndex] = p.Facing >= 0 ? 1 : -1;
                    p.Vel.X *= p.OnGround ? 0.72f : 0.92f;
                    if (MathF.Abs(p.Vel.X) < 0.08f) p.Vel.X = 0f;
                }
                p.IsSprinting = input.SprintHeld && p.OnGround && MathF.Abs(p.Vel.X) > walkCap * 1.06f;
            }
        }
        else
        {
            p.IsSprinting = false;
        }

        // One-way platform drop-through (S + Jump, honoring JumpBufferTicks + CoyoteTicks and true single-layer pass; disabled during Whirlwind / Mage S2&S4 suspension!)
        bool jumpedThisTick = false;
        if (!inStationaryAirLock && esPhase == 0 && (p.OnGround || p.CoyoteTicks > 0) && input.MoveY > 0 && (input.JumpPressed || p.JumpBufferTicks > 0) && p.Pos.Y + p.Height < GroundY - 4f)
        {
            p.IgnoreOneWayTicks = 10;
            p.IgnoreOneWayOriginY = p.Pos.Y + p.Height;
            p.Vel.Y = MathF.Max(p.Vel.Y, 3.2f);
            p.OnGround = false;
            p.CoyoteTicks = 0;
            p.JumpBufferTicks = 0;
        }
        else if (!inStationaryAirLock && esPhase == 0 && p.JumpBufferTicks > 0 && (p.CoyoteTicks > 0 || p.JumpsLeft > 0))
        {
            bool groundJump = p.CoyoteTicks > 0;
            p.Vel.Y = groundJump ? (p.Class == PlayerClass.Swordsman ? -11.0f : (p.Class == PlayerClass.Archer ? -11.1f : -10.8f)) : (maxJumps >= 3 ? -9.9f : -9.6f);
            if (groundJump) p.JumpsLeft = maxJumps - 1; else p.JumpsLeft--;
            p.CoyoteTicks = 0;
            p.JumpBufferTicks = 0;
            p.OnGround = false;
            p.IsSprinting = false;
            jumpedThisTick = true;
            if (!groundJump)
            {
                // Classic 2011 Flash Double-Jump (二段跳/踏空跳) concentric 2.5D water-ripple ring beneath boots!
                VisualEvents.Add(new CombatVisualEvent
                {
                    Kind = "double_jump_ripple",
                    X = p.Pos.X + p.Width * 0.5f,
                    Y = p.Pos.Y + p.Height - 2f,
                    Radius = Math.Max(2, maxJumps - p.JumpsLeft),
                    Facing = p.Facing
                });
            }
            if (p.IsPetFused && p.FusionPetLineId == "frost_dragon")
            {
                p.FusionWingFlapTicks = PlayerEntity.PetFusionWingFlapDurationTicks; // Strict 1 jump = 1 downward wing flap!
                VisualEvents.Add(new CombatVisualEvent
                {
                    Kind = "fusion_dragon_jump",
                    X = p.Pos.X + p.Width * 0.5f,
                    Y = p.Pos.Y + p.Height,
                    Radius = groundJump ? 1f : 2f,
                    Facing = p.Facing
                });
            }
        }

        if (!inStationaryAirLock && !jumpedThisTick && !input.JumpHeld && p.Vel.Y < -3.2f && _earthShatterPhase.GetValueOrDefault(p.PlayerIndex, 0) == 0)
            p.Vel.Y *= 0.80f;

        // Gravity & platform collision (Swordsman Whirlwind & Mage Skills 2/4 suspend hero completely stationary in mid-air until channel/dispersion completes!)
        float prevBottom = p.Pos.Y + p.Height;
        if (dashT <= 0 && !inStationaryAirLock)
        {
            float baseGrav = p.Class == PlayerClass.Swordsman ? 0.42f : 0.40f;
            float grav;
            if (MathF.Abs(p.Vel.Y) <= 2.2f) grav = 0.26f; // airy apex hang-time
            else if (p.Vel.Y > 2.2f) grav = (p.JumpsLeft >= 1) ? 0.37f : 0.44f;
            else grav = baseGrav;
            float maxFall = _earthShatterPhase.GetValueOrDefault(p.PlayerIndex, 0) == 2 ? 22.0f : 10.4f;
            p.Vel.Y = Math.Min(maxFall, p.Vel.Y + grav);
        }
        float maxMoveX = MathF.Min(WorldWidth, CurrentZoneMaxX) - p.Width - 16f;
        p.Pos.X = Math.Clamp(p.Pos.X + p.Vel.X, 16f, maxMoveX);
        p.Pos.Y = MathF.Max(24f, p.Pos.Y + p.Vel.Y);
        p.OnGround = false;

        if (p.IgnoreOneWayTicks > 0 && p.IgnoreOneWayOriginY > 0f && p.Pos.Y + p.Height > p.IgnoreOneWayOriginY + 20f)
        {
            p.IgnoreOneWayTicks = 0;
            p.IgnoreOneWayOriginY = 0f;
        }
        if (p.Vel.Y >= 0 && p.IgnoreOneWayTicks <= 0)
        {
            foreach (var pl in OneWayPlatforms)
            {
                if (p.Pos.X + p.Width > pl.X + 2 && p.Pos.X < pl.X + pl.W - 2 &&
                    prevBottom <= pl.Y + 6f && p.Pos.Y + p.Height >= pl.Y)
                {
                    p.Pos.Y = pl.Y - p.Height;
                    p.Vel.Y = 0f;
                    p.OnGround = true;
                    p.JumpsLeft = maxJumps;
                }
            }
        }
        if (p.Pos.Y + p.Height >= GroundY)
        {
            p.Pos.Y = GroundY - p.Height;
            p.Vel.Y = 0f;
            p.OnGround = true;
            p.JumpsLeft = maxJumps;
            p.IgnoreOneWayTicks = 0;
        }

        if (p.OnGround && _earthShatterPhase.GetValueOrDefault(p.PlayerIndex, 0) == 2)
        {
            _earthShatterPhase[p.PlayerIndex] = 0;
            p.Vel.X = 0f;
            p.InvulnTicks = Math.Max(p.InvulnTicks, 6);
            float cx = p.Pos.X + p.Width * 0.5f;
            float cy = p.Pos.Y + p.Height;
            int skLv4 = Math.Clamp(p.SkillLevels[3], 1, 5);
            float esLvMult = 1f + (skLv4 - 1) * 0.14f;
            int fusionTheme = p.IsPetFused ? (p.FusionPetLineId == "frost_dragon" ? 1 : (p.FusionPetLineId == "flame_tiger" ? 2 : 0)) : 0;
            string themeTag = fusionTheme == 1 ? "frost" : (fusionTheme == 2 ? "tiger" : "");
            float fusionDmgScale = fusionTheme == 2 ? 1.14f : (fusionTheme == 1 ? 1.08f : 1.0f);

            int castId = _nextSwordQiCastId++;
            var hitMap = new Dictionary<int, int>();
            _swordQiCastHitCounts[castId] = hitMap;

            float bladeX = cx + p.Facing * 26f;
            int esHits = 0;
            for (int ei = 0; ei < Enemies.Count; ei++)
            {
                var em = Enemies[ei];
                if (em.Dead || em.InvulnTicks > 0) continue;
                if (MathF.Abs(em.Hurtbox.Center.Y - (cy - 24f)) > 118f + em.Height * 0.45f) continue;
                if ((em.Hurtbox.Center - new Vec2(bladeX, cy - 24f)).Length() <= 174f + em.Width * 0.45f)
                {
                    esHits++;
                    hitMap[em.Id] = 1;
                    ApplyDamageToEnemy(p, st, em, false, 3.65f * esLvMult * fusionDmgScale, isSkill: true);
                    if (!em.Dead)
                    {
                        em.HitstopTicks = Math.Max(em.HitstopTicks, 3);
                        if (fusionTheme == 1)
                        {
                            if (!em.IsBoss)
                            {
                                em.FreezeTicks = Math.Max(em.FreezeTicks, 78);
                                ApplyStatus(em.Statuses, StatusType.Freeze, 78);
                            }
                            else
                            {
                                ApplyStatus(em.Statuses, StatusType.Slow, 135);
                            }
                        }
                        else if (fusionTheme == 2)
                        {
                            ApplyTigerBurnToEnemy(p, st, p.ActiveSpirit, em, addStacks: 3, overrideEvoForm: p.FusionEvoForm, overrideStarLevel: p.FusionStarLevel);
                        }
                    }
                    if (!em.SuperArmor)
                    {
                        em.Vel.X = p.Facing * 7.4f;
                        em.Vel.Y = Math.Min(em.Vel.Y, -9.8f);
                        em.HitstunTicks = Math.Max(em.HitstunTicks, 16);
                        if (!em.IsBoss && fusionTheme != 1)
                        {
                            ApplyStatus(em.Statuses, StatusType.Stun, 60);
                            VisualEvents.Add(new CombatVisualEvent { Kind = "miss", X = em.Hurtbox.Center.X, Y = em.Pos.Y - 22f, Text = "眩晕!" });
                        }
                    }
                }
            }
            if (esHits > 0) p.HitstopTicks = Math.Max(p.HitstopTicks, 3);
            VisualEvents.Add(new CombatVisualEvent { Kind = "sw_ult_impact", X = bladeX, Y = cy, Radius = 190f, Facing = p.Facing, Text = themeTag });
            if (fusionTheme == 1)
                VisualEvents.Add(new CombatVisualEvent { Kind = "crit", X = cx, Y = p.Pos.Y - 26f, Text = "凛冬龙皇裂地!" });
            else if (fusionTheme == 2)
                VisualEvents.Add(new CombatVisualEvent { Kind = "crit", X = cx, Y = p.Pos.Y - 26f, Text = "焚天虎皇裂地!" });

            int waveCount = (skLv4 >= 4 ? 5 : 4) + (fusionTheme > 0 ? 1 : 0);
            float zoneLim = MathF.Min(WorldWidth, CurrentZoneMaxX) - 36f;
            for (int wi = 0; wi < waveCount; wi++)
            {
                float px = cx + p.Facing * (96f + wi * 84f);
                if (px < 36f || px > zoneLim) break;
                float pillarSurfY = GetSurfaceYBelow(px, cy - 4f);
                SwordQiPillars.Add(new SwordQiPillarHazard
                {
                    X = px,
                    Y = pillarSurfY,
                    DelayTicks = 4 + wi * 4,
                    WaveIndex = wi,
                    TotalWaves = waveCount,
                    CastId = castId,
                    OwnerPlayerIndex = p.PlayerIndex,
                    Facing = p.Facing,
                    DamageMult = (2.85f + wi * 0.12f) * esLvMult * fusionDmgScale,
                    FusionTheme = fusionTheme
                });
            }
        }

        bool activeSkillState = mageHoldT > 0
            || _whirlTicks.GetValueOrDefault(p.PlayerIndex, 0) > 0
            || _dashTicks.GetValueOrDefault(p.PlayerIndex, 0) > 0
            || _earthShatterPhase.GetValueOrDefault(p.PlayerIndex, 0) > 0;
        p.State = activeSkillState
            ? HfState.SkillCast
            : (!p.OnGround ? (p.Vel.Y < 0 ? HfState.Jump : HfState.Fall) : (MathF.Abs(p.Vel.X) > 0.3f ? HfState.Run : HfState.Idle));

        // Mage Dragon-Charge Staff: Hold Attack (J) to charge overhead bar (flashes when full), release to summon Dragon Head Rush!
        bool hasDragonStaff = HasDragonChargeStaff(p);
        if (hasDragonStaff)
        {
            if (input.AttackPressed && p.ChargeInterruptedLock)
            {
                p.ChargeInterruptedLock = false;
            }
            if (input.AttackHeld)
            {
                if (p.ChargeInterruptedLock)
                {
                    p.IsCharging = false;
                    p.ChargeProgress = 0f;
                    p.ChargeHoldTicks = 0;
                    p.ChargeFullFlashTicks = 0;
                }
                else
                {
                    p.ChargeHoldTicks++;
                    if (p.ChargeHoldTicks >= 6)
                    {
                        p.IsCharging = true;
                        p.ChargeProgress = Math.Clamp((p.ChargeHoldTicks - 6) / 48f, 0.04f, 1.0f);
                        if (p.ChargeProgress >= 0.92f) p.ChargeFullFlashTicks++;
                        p.State = HfState.Attack;
                        p.Vel = new Vec2(p.Vel.X * 0.72f, p.Vel.Y);
                    }
                }
            }
            else if (p.ChargeHoldTicks > 0 || p.ChargeInterruptedLock)
            {
                bool wasLocked = p.ChargeInterruptedLock;
                p.ChargeInterruptedLock = false;
                if (p.IsCharging)
                {
                    SpawnDragonHeadRush(p, st, p.ChargeProgress >= 0.92f);
                    _attackCd[p.PlayerIndex] = 20;
                    _lastAttackMaxCd[p.PlayerIndex] = 20;
                    p.State = HfState.Attack;
                }
                else if (!wasLocked && p.ChargeHoldTicks > 0)
                {
                    p.ComboBufferTicks = Math.Max(p.ComboBufferTicks, 6);
                }
                p.IsCharging = false;
                p.ChargeProgress = 0f;
                p.ChargeHoldTicks = 0;
                p.ChargeFullFlashTicks = 0;
            }
        }
        else if (p.IsCharging || p.ChargeHoldTicks > 0 || p.ChargeInterruptedLock)
        {
            p.IsCharging = false;
            p.ChargeProgress = 0f;
            p.ChargeHoldTicks = 0;
            p.ChargeFullFlashTicks = 0;
            p.ChargeInterruptedLock = false;
        }

        // Basic Attack (J) with 8-tick ComboBufferTicks for crisp combo chaining (blocked while actively spinning/dashing/slamming/channeling)
        bool skillActionActive = _whirlTicks.GetValueOrDefault(p.PlayerIndex, 0) > 0
            || _mageCastHoldTicks.GetValueOrDefault(p.PlayerIndex, 0) > 0
            || _dashTicks.GetValueOrDefault(p.PlayerIndex, 0) > 0
            || _earthShatterPhase.GetValueOrDefault(p.PlayerIndex, 0) > 0;
        int comboIdle = _comboIdleTicks.GetValueOrDefault(p.PlayerIndex, 0) + 1;
        if (comboIdle >= 42) _comboStep[p.PlayerIndex] = 0;
        if (comboIdle >= 120) _archerGroundShotStep[p.PlayerIndex] = 0;
        _comboIdleTicks[p.PlayerIndex] = comboIdle;

        if (!p.IsCharging && !skillActionActive && (input.AttackPressed || (!hasDragonStaff && input.AttackHeld) || p.ComboBufferTicks > 0) && _attackCd.GetValueOrDefault(p.PlayerIndex, 0) <= 0)
        {
            var lo = p.Loadouts[p.ActiveLoadoutIndex];
            string? mwId = lo.IsTwoHanded ? lo.TwoHandUuid : lo.RightHandUuid;
            ItemInstance? mainWeapon = null;
            if (!string.IsNullOrEmpty(mwId))
            {
                for (int wi = 0; wi < p.Inventory.Count; wi++)
                    if (p.Inventory[wi].Uuid == mwId) { mainWeapon = p.Inventory[wi]; break; }
            }
            var offWeapon = (!lo.IsTwoHanded && !string.IsNullOrEmpty(lo.LeftHandUuid))
                ? FindSharedItemByUuid(lo.LeftHandUuid)
                : null;
            bool isArcherBowEquipped = p.Class == PlayerClass.Archer && offWeapon?.Category == WeaponCategory.Bow;
            bool isArcherArrowEquipped = p.Class == PlayerClass.Archer && mainWeapon?.Category == WeaponCategory.Arrow;
            bool isDualBlades = p.Class == PlayerClass.Swordsman && mainWeapon?.Category == WeaponCategory.DualBlades;
            bool isDagger = p.Class == PlayerClass.Swordsman && mainWeapon?.Category == WeaponCategory.Dagger;
            bool isAxe = p.Class == PlayerClass.Swordsman && mainWeapon?.Category == WeaponCategory.Axe;
            bool isGreatsword = p.Class == PlayerClass.Swordsman && lo.IsTwoHanded && !isDualBlades;
            float baseSwingTicks = p.Class == PlayerClass.Archer
                ? (isArcherBowEquipped ? 21f : (isArcherArrowEquipped ? 19f : 18f))
                : (p.Class == PlayerClass.Swordsman
                    ? (isDagger || isDualBlades ? 16f : (isAxe ? 23f : (isGreatsword ? 24f : 19.5f)))
                    : 21f);
            int cd = Math.Max(6, (int)MathF.Round(baseSwingTicks / st.AttackSpeed));
            _attackCd[p.PlayerIndex] = cd;
            _lastAttackMaxCd[p.PlayerIndex] = cd;
            _comboIdleTicks[p.PlayerIndex] = 0;
            p.ComboBufferTicks = 0;
            int step = _comboStep.GetValueOrDefault(p.PlayerIndex, 0);
            int comboLen = (p.Class == PlayerClass.Archer && isArcherBowEquipped && isArcherArrowEquipped)
                ? 4
                : (isDualBlades ? 4 : (lo.IsTwoHanded ? 2 : 3));
            _comboStep[p.PlayerIndex] = (step + 1) % comboLen;
            p.State = HfState.Attack;

            bool isRunAttack = (input.SprintHeld || p.IsSprinting) && p.OnGround && MathF.Abs(p.Vel.X) >= 2.6f;
            bool dragonFused = p.IsPetFused && p.FusionPetLineId == "frost_dragon";
            bool tigerFused = p.IsPetFused && p.FusionPetLineId == "flame_tiger";
            float reachScale = dragonFused ? 1.14f : 1.0f;
            string normalSlashKind = dragonFused ? "fusion_frost_slash" : (tigerFused ? "fusion_tiger_slash" : "slash");
            if (p.Class == PlayerClass.Archer)
            {
                int pierceBonus = (dragonFused || tigerFused) ? 1 : 0;
                if (isRunAttack)
                {
                    // 神箭手奔跑攻击（无论有弓还是无弓）：冲刺双手握拳高举，狠狠砸在地面上将敌人震退击飞拉开安全射距！（不附加回蓝或额外吸血）
                    float smashCx = p.Pos.X + p.Width * 0.5f + p.Facing * 38f;
                    float smashReach = 82f * reachScale;
                    float smashHitRad = smashReach * 0.78f;
                    bool blockedBySuperArmor = false;
                    float heroMidX = p.Pos.X + p.Width * 0.5f;
                    for (int ei = 0; ei < Enemies.Count; ei++)
                    {
                        var em = Enemies[ei];
                        if (!em.Dead && em.SuperArmor &&
                            (em.Hurtbox.Center.X - heroMidX) * p.Facing > -8f &&
                            MathF.Abs(em.Hurtbox.Center.X - smashCx) <= smashHitRad + em.Width * 0.5f &&
                            MathF.Abs(em.Hurtbox.Center.Y - (p.Pos.Y + 28f)) <= smashHitRad + em.Height * 0.5f)
                        {
                            blockedBySuperArmor = true;
                            break;
                        }
                    }
                    p.Vel.X = p.Facing * (blockedBySuperArmor ? 1.4f : ((dragonFused || tigerFused) ? 6.4f : 5.8f));
                    _runAttackTicks[p.PlayerIndex] = (dragonFused || tigerFused) ? 16 : 14;
                    int runCd = Math.Max(14, cd + 1);
                    _attackCd[p.PlayerIndex] = runCd;
                    _lastAttackMaxCd[p.PlayerIndex] = runCd;
                    float baseSmashMult = (isArcherBowEquipped || isArcherArrowEquipped) ? 1.24f : 0.78f;
                    if (offWeapon?.Category == WeaponCategory.Bow && offWeapon.WeaponSubKind == 2)
                        baseSmashMult *= 1.10f; // 龙骨战弓重型力量加成
                    float smashMult = baseSmashMult * ((dragonFused || tigerFused) ? 1.15f : 1.0f);
                    int hits = DealMeleeAoe(p, st, smashCx, p.Pos.Y + 28f, smashHitRad, smashMult, knockbackX: 13.6f, launchY: -5.8f, directionalPush: true, hitstopTicks: 2);
                    if (hits > 0) p.HitstopTicks = Math.Max(p.HitstopTicks, 2);
                    string smashTheme = dragonFused ? "frost_dragon" : (tigerFused ? "flame_tiger" : "base");
                    VisualEvents.Add(new CombatVisualEvent
                    {
                        Kind = "archer_fist_smash",
                        X = smashCx,
                        Y = p.Pos.Y + p.Height,
                        Radius = smashHitRad,
                        Facing = p.Facing,
                        Text = smashTheme
                    });
                }
                else if (!isArcherBowEquipped && !isArcherArrowEquipped)
                {
                    // 神箭手完全无武器（无弓也无箭）：贴身游侠体术拳脚三连
                    float reach = 52f * reachScale;
                    float mult = (step == 2 ? 0.78f : (step == 1 ? 0.62f : 0.56f)) * ((dragonFused || tigerFused) ? 1.10f : 1.0f);
                    float kb = step == 2 ? 4.2f : 1.5f;
                    int hits = DealMeleeAoe(p, st, p.Pos.X + p.Width * 0.5f + p.Facing * 24f, p.Pos.Y + 26f, reach * 0.66f, mult, knockbackX: kb, directionalPush: true, hitstopTicks: step == 2 ? 1 : 0);
                    if (hits > 0 && step == 2) p.HitstopTicks = Math.Max(p.HitstopTicks, 1);
                    VisualEvents.Add(new CombatVisualEvent { Kind = "unarmed_strike", X = p.Pos.X + p.Width * 0.5f + p.Facing * 24f, Y = p.Pos.Y + 24f, Radius = 36f, Facing = p.Facing, Text = "ar_kick" });
                }
                else if (!isArcherBowEquipped && isArcherArrowEquipped)
                {
                    // 神箭手无弓仅持箭（1 级新手开局状态）：反手拿箭当匕首近战连刺！
                    float reach = 78f * reachScale;
                    bool isSerratedArrow = mainWeapon!.WeaponSubKind == 1;
                    float stabSubBoost = isSerratedArrow ? 1.12f : 1.0f;
                    float mult = (step == 2 ? 1.10f : (step == 1 ? 0.88f : 0.80f)) * stabSubBoost * ((dragonFused || tigerFused) ? 1.12f : 1.0f);
                    float kb = step == 2 ? 4.4f : 1.8f;
                    int hits = DealMeleeAoe(p, st, p.Pos.X + p.Width * 0.5f + p.Facing * (reach * 0.55f), p.Pos.Y + 25f, reach * 0.66f, mult, knockbackX: kb, directionalPush: true, hitstopTicks: step == 2 ? 2 : 1);
                    if (hits > 0)
                    {
                        p.HitstopTicks = Math.Max(p.HitstopTicks, step == 2 ? 2 : 1);
                        p.Mp = MathF.Min(p.MaxMp, p.Mp + 1.6f);
                    }
                    string stabTheme = dragonFused ? "frost_dragon" : (tigerFused ? "flame_tiger" : (step == 2 ? "finisher" : "stab"));
                    VisualEvents.Add(new CombatVisualEvent { Kind = "arrow_dagger_stab", X = p.Pos.X + p.Width * 0.5f + p.Facing * 28f, Y = p.Pos.Y + 24f, Radius = reach * 0.68f, Facing = p.Facing, Text = stabTheme });
                }
                else
                {
                    // 神箭手有弓状态（有弓+有箭 = 实体强化箭；有弓+无箭 = 低伤 0 穿透空气箭！）
                    float rangeMult = Math.Clamp(st.BowRangeMult, 0.85f, 1.95f);
                    float baseArrowSpd = (isArcherArrowEquipped ? 17.2f : 15.0f) * (1f + (rangeMult - 1f) * 0.90f);
                    float maxDist = (isArcherArrowEquipped ? 430f : 320f) * rangeMult;
                    float spawnX = p.Pos.X + p.Width * 0.5f + p.Facing * 14f;
                    float spawnY = p.Pos.Y + 23f;
                    bool isGaleBroadArrow = isArcherArrowEquipped && mainWeapon!.WeaponSubKind == 2;
                    float baseRad = isArcherArrowEquipped ? (isGaleBroadArrow ? 19f : 13f) : 11f;
                    int fusionThemeCode = dragonFused ? 1 : (tigerFused ? 2 : 0);

                    if (!p.OnGround)
                    {
                        // 跳跃/空中射箭：按离地高度自适应扇角射出中上/正中/中下 3 支箭，避免低空下箭早早扎地与高空上箭飞出交战层，并在下落段赋予微滞空托举！
                        if (p.Vel.Y > 0.6f) p.Vel.Y = MathF.Min(p.Vel.Y, 1.8f);
                        float offGround = MathF.Max(0f, GroundY - (p.Pos.Y + p.Height));
                        int vId = _nextVolleyGroupId++;
                        float[] anglesDeg = offGround < 58f
                            ? s_airAnglesLow
                            : (offGround > 175f ? s_airAnglesHigh : s_airAnglesMid);
                        string airStyle = !isArcherArrowEquipped
                            ? "archer_air_arrow"
                            : (dragonFused ? "archer_frost_arrow" : (tigerFused ? "archer_tiger_arrow" : (isGaleBroadArrow ? "archer_gale_arrow" : "archer_arrow")));
                        float airMult = !isArcherArrowEquipped
                            ? 0.36f
                            : ((st.AirTripleBonusSet ? 0.90f : 0.80f) * ((dragonFused || tigerFused) ? 1.12f : 1.0f));
                        int airPierce = !isArcherArrowEquipped ? 1 : (Math.Max(1, st.ArrowPierceCount) + pierceBonus);
                        for (int ai = 0; ai < 3; ai++)
                        {
                            float rad = anglesDeg[ai] * (MathF.PI / 180f);
                            float vx = p.Facing * MathF.Cos(rad) * baseArrowSpd;
                            float vy = MathF.Sin(rad) * baseArrowSpd;
                            Projectiles.Add(new ProjectileEntity
                            {
                                Active = true,
                                OwnerPlayerIndex = p.PlayerIndex,
                                IsMagical = false,
                                IsPiercing = airPierce > 1,
                                PierceLeft = airPierce,
                                PiercesPlatforms = true,
                                VolleyGroupId = vId,
                                FusionTheme = fusionThemeCode,
                                Pos = new Vec2(spawnX, spawnY + (ai - 1) * 2f),
                                Vel = new Vec2(vx, vy),
                                Radius = baseRad,
                                DamageMult = airMult,
                                MaxTravelDist = maxDist * 1.05f,
                                LifeTicks = 95,
                                Style = airStyle
                            });
                        }
                        VisualEvents.Add(new CombatVisualEvent { Kind = "archer_triple_muzzle", X = spawnX + p.Facing * 6f, Y = spawnY, Radius = 36f, Facing = p.Facing, Text = airStyle });
                    }
                    else if (!isArcherArrowEquipped)
                    {
                        // 平地有弓无箭：自动射出低伤 0 额外穿透的空气箭（伤害显著低于无弓持箭近战与有箭射击！）
                        _archerGroundShotStep[p.PlayerIndex] = 0;
                        Projectiles.Add(new ProjectileEntity
                        {
                            Active = true,
                            OwnerPlayerIndex = p.PlayerIndex,
                            IsMagical = false,
                            IsPiercing = false,
                            PierceLeft = 1,
                            FusionTheme = fusionThemeCode,
                            Pos = new Vec2(spawnX, spawnY),
                            Vel = new Vec2(p.Facing * baseArrowSpd, 0f),
                            Radius = 11f,
                            DamageMult = 0.44f,
                            MaxTravelDist = maxDist,
                            LifeTicks = 70,
                            Style = "archer_air_arrow"
                        });
                        VisualEvents.Add(new CombatVisualEvent { Kind = "archer_shot_muzzle", X = spawnX + p.Facing * 6f, Y = spawnY, Radius = 24f, Facing = p.Facing, Text = "air" });
                    }
                    else
                    {
                        // 平地有弓带箭：射击 3 下之后，第 4 下触发「贯风强矢」额外 +3 穿透！
                        int shotIdx = _archerGroundShotStep.GetValueOrDefault(p.PlayerIndex, 0);
                        bool isFourthEmpower = shotIdx >= 3;
                        _archerGroundShotStep[p.PlayerIndex] = (shotIdx + 1) % 4;

                        int effPierce = Math.Max(1, st.ArrowPierceCount) + pierceBonus + (isFourthEmpower ? 3 : 0);
                        float effMult = (isFourthEmpower ? 1.32f : 1.04f) * ((dragonFused || tigerFused) ? 1.12f : 1.0f);
                        string shotStyle = isFourthEmpower
                            ? (dragonFused ? "archer_frost_spiral" : (tigerFused ? "archer_tiger_spiral" : "archer_spiral_arrow"))
                            : (dragonFused ? "archer_frost_arrow" : (tigerFused ? "archer_tiger_arrow" : (isGaleBroadArrow ? "archer_gale_arrow" : "archer_arrow")));

                        Projectiles.Add(new ProjectileEntity
                        {
                            Active = true,
                            OwnerPlayerIndex = p.PlayerIndex,
                            IsMagical = false,
                            IsPiercing = effPierce > 1,
                            PierceLeft = effPierce,
                            FusionTheme = fusionThemeCode,
                            KnockbackOnHit = isFourthEmpower ? 4.8f : 0f,
                            Pos = new Vec2(spawnX, spawnY),
                            Vel = new Vec2(p.Facing * (isFourthEmpower ? baseArrowSpd * 1.10f : baseArrowSpd), 0f),
                            Radius = isFourthEmpower ? baseRad + 4f : baseRad,
                            DamageMult = effMult,
                            MaxTravelDist = isFourthEmpower ? maxDist * 1.18f : maxDist,
                            LifeTicks = 95,
                            Style = shotStyle
                        });
                        if (isFourthEmpower)
                            VisualEvents.Add(new CombatVisualEvent { Kind = "archer_fourth_shot", X = spawnX + p.Facing * 10f, Y = spawnY, Radius = 44f, Facing = p.Facing, Text = shotStyle });
                        else
                            VisualEvents.Add(new CombatVisualEvent { Kind = "archer_shot_muzzle", X = spawnX + p.Facing * 6f, Y = spawnY, Radius = 26f, Facing = p.Facing, Text = shotIdx.ToString() });
                    }

                    // 神兵左弓被动「追风连珠」(gale_volley)：累计3次射击且冷却就绪即刻激发追风灵矢并归零计数，杜绝攻速提升后的相位倒挂！
                    if (offWeapon?.GodPassiveId == "gale_volley")
                    {
                        int bCnt = _archerBowProcCounter.GetValueOrDefault(p.PlayerIndex, 0) + 1;
                        _archerBowProcCounter[p.PlayerIndex] = bCnt;
                        string icdKey = $"{p.PlayerIndex}_gale_volley";
                        if (bCnt >= 3 && CurrentTick >= _godProcIcd.GetValueOrDefault(icdKey, 0))
                        {
                            _archerBowProcCounter[p.PlayerIndex] = 0;
                            _godProcIcd[icdKey] = CurrentTick + 108;
                            float infScale = 1f + Math.Clamp(offWeapon.InfuseLevel - 1, 0, 4) * 0.08f;
                            Projectiles.Add(new ProjectileEntity
                            {
                                Active = true,
                                OwnerPlayerIndex = p.PlayerIndex,
                                IsMagical = false,
                                IsPiercing = true,
                                PierceLeft = 2 + pierceBonus,
                                PiercesPlatforms = true,
                                Pos = new Vec2(spawnX - p.Facing * 6f, spawnY - 5f),
                                Vel = new Vec2(p.Facing * baseArrowSpd * 1.12f, 0f),
                                Radius = 13f,
                                DamageMult = (isArcherArrowEquipped ? 0.70f : 0.35f) * infScale,
                                MaxTravelDist = maxDist * 1.05f,
                                LifeTicks = 85,
                                Style = "archer_gale_arrow"
                            });
                            VisualEvents.Add(new CombatVisualEvent { Kind = "crit", X = p.Pos.X + p.Width * 0.5f, Y = p.Pos.Y - 24f, Text = "追风连珠!" });
                        }
                    }
                }
            }
            else if (p.Class == PlayerClass.Swordsman)
            {
                if (mainWeapon == null)
                {
                    // 剑士无主手武器：空手铁拳三连（若副手持盾则为持盾猛击；奔跑为铁山肩撞）
                    bool hasShieldOff = offWeapon?.Category == WeaponCategory.Shield;
                    if (isRunAttack)
                    {
                        p.Vel.X = p.Facing * 10.2f;
                        _runAttackTicks[p.PlayerIndex] = 12;
                        int runCd = Math.Max(14, cd + 3);
                        _attackCd[p.PlayerIndex] = runCd;
                        _lastAttackMaxCd[p.PlayerIndex] = runCd;
                        int hits = DealMeleeAoe(p, st, p.Pos.X + p.Width * 0.5f + p.Facing * 30f, p.Pos.Y + 25f, 44f, hasShieldOff ? 0.92f : 0.72f, knockbackX: 6.8f, launchY: -3.2f, directionalPush: true, hitstopTicks: 2);
                        if (hits > 0) p.HitstopTicks = Math.Max(p.HitstopTicks, 2);
                        VisualEvents.Add(new CombatVisualEvent { Kind = "unarmed_strike", X = p.Pos.X + p.Width * 0.5f + p.Facing * 28f, Y = p.Pos.Y + 24f, Radius = 44f, Facing = p.Facing, Text = hasShieldOff ? "sw_shield" : "sw_run" });
                    }
                    else
                    {
                        float mult = hasShieldOff ? (step == 2 ? 0.95f : 0.76f) : (step == 2 ? 0.80f : (step == 1 ? 0.64f : 0.58f));
                        int hits = DealMeleeAoe(p, st, p.Pos.X + p.Width * 0.5f + p.Facing * 26f, p.Pos.Y + 25f, 38f, mult, knockbackX: step == 2 ? 4.2f : 1.6f, directionalPush: true, hitstopTicks: step == 2 ? 1 : 0);
                        if (hits > 0 && step == 2) p.HitstopTicks = Math.Max(p.HitstopTicks, 1);
                        VisualEvents.Add(new CombatVisualEvent { Kind = "unarmed_strike", X = p.Pos.X + p.Width * 0.5f + p.Facing * 26f, Y = p.Pos.Y + 24f, Radius = 38f, Facing = p.Facing, Text = hasShieldOff ? "sw_shield" : "sw_fist" });
                    }
                }
                else
                if (isRunAttack)
                {
                    // 剑士奔跑攻击：纯粹强化前冲攻击威力与击飞打击感（不附加命中回蓝或额外吸血）
                    p.Vel.X = p.Facing * ((dragonFused || tigerFused) ? 12.6f : 11.8f);
                    _runAttackTicks[p.PlayerIndex] = (dragonFused || tigerFused) ? 16 : 14;
                    int runCd = Math.Max(14, cd + 4);
                    _attackCd[p.PlayerIndex] = runCd;
                    _lastAttackMaxCd[p.PlayerIndex] = runCd;
                    float reach = (isGreatsword ? 118f : (isDualBlades ? 94f : 90f)) * reachScale;
                    float fusionAtkBoost = (dragonFused || tigerFused) ? 1.15f : 1.0f;
                    float runMult = (isGreatsword ? 1.45f : 1.28f) * fusionAtkBoost;
                    int hits = DealMeleeAoe(p, st, p.Pos.X + p.Width * 0.5f + p.Facing * (reach * 0.60f), p.Pos.Y + 24, reach * 0.76f, runMult, knockbackX: 8.8f, launchY: -5.2f, directionalPush: true, hitstopTicks: 2);
                    if (hits > 0) p.HitstopTicks = Math.Max(p.HitstopTicks, 2);
                    string runTag = dragonFused ? "sw_frost" : (tigerFused ? "sw_tiger" : "sw_base");
                    VisualEvents.Add(new CombatVisualEvent { Kind = "run_attack", X = p.Pos.X + p.Width * 0.5f + p.Facing * 34, Y = p.Pos.Y + 24, Radius = reach * 0.78f, Facing = p.Facing, Text = runTag });
                }
                else if (isDualBlades)
                {
                    float reach = (82f + (tigerFused ? 6f : 0f)) * reachScale;
                    float fusionMult = (dragonFused || tigerFused) ? 1.12f : 1.0f;
                    float mult = (step switch { 0 => 0.78f, 1 => 0.82f, 2 => 0.90f, _ => 1.28f }) * fusionMult;
                    float kb = step == 3 ? 5.2f : 1.8f;
                    CopyStats(st, _scratchStats);
                    _scratchStats.LifeSteal = Math.Min(0.30f, _scratchStats.LifeSteal + 0.025f);
                    int hits = DealMeleeAoe(p, _scratchStats, p.Pos.X + p.Width * 0.5f + p.Facing * (reach * 0.56f), p.Pos.Y + 26, reach * 0.70f, mult, knockbackX: kb, directionalPush: true, hitstopTicks: step == 3 ? 2 : 0);
                    if (hits > 0)
                    {
                        if (step == 3) p.HitstopTicks = Math.Max(p.HitstopTicks, 2);
                        p.Mp = MathF.Min(p.MaxMp, p.Mp + 1.0f);
                    }
                    string dualTag = step == 3 ? "dual_finisher" : (step % 2 == 0 ? "dual_a" : "dual_b");
                    VisualEvents.Add(new CombatVisualEvent { Kind = normalSlashKind, X = p.Pos.X + p.Width * 0.5f + p.Facing * 30, Y = p.Pos.Y + 24, Radius = reach * 0.70f, Facing = p.Facing, Text = dualTag });
                }
                else if (isGreatsword)
                {
                    float reach = ((isAxe ? 110f : 106f) + ((dragonFused || tigerFused) ? 10f : 0f)) * reachScale;
                    float fusionMult = (dragonFused || tigerFused) ? 1.14f : 1.0f;
                    float mult = (step == 1 ? (isAxe ? 1.50f : 1.42f) : (isAxe ? 1.18f : 1.12f)) * fusionMult;
                    int hits = DealMeleeAoe(p, st, p.Pos.X + p.Width * 0.5f + p.Facing * (reach * 0.58f), p.Pos.Y + 26, reach * 0.72f, mult, knockbackX: step == 1 ? (isAxe ? 8.2f : 7.2f) : 3.8f, launchY: (step == 1 && (dragonFused || tigerFused)) ? -3.8f : 0f, directionalPush: true, hitstopTicks: 2);
                    if (hits > 0) { p.HitstopTicks = Math.Max(p.HitstopTicks, 2); p.Mp = MathF.Min(p.MaxMp, p.Mp + 1.4f); }
                    string heavyTag = isAxe ? (step == 1 ? "axe_finisher" : "axe") : (step == 1 ? "gs_finisher" : "gs");
                    if (dragonFused || tigerFused)
                    {
                        VisualEvents.Add(new CombatVisualEvent { Kind = normalSlashKind, X = p.Pos.X + p.Width * 0.5f + p.Facing * 36, Y = p.Pos.Y + 24, Radius = reach * 0.78f, Facing = p.Facing, Text = heavyTag });
                    }
                    else
                    {
                        VisualEvents.Add(new CombatVisualEvent { Kind = step == 1 ? "heavy_slash" : normalSlashKind, X = p.Pos.X + p.Width * 0.5f + p.Facing * 32, Y = p.Pos.Y + 24, Radius = reach * 0.74f, Facing = p.Facing });
                    }
                }
                else
                {
                    float reach = ((isDagger ? 72f : 80f) + ((dragonFused || tigerFused) ? 6f : 0f)) * reachScale;
                    float fusionMult = (dragonFused || tigerFused) ? 1.12f : 1.0f;
                    float mult = (step == 2 ? (isDagger ? 1.28f : 1.24f) : (step == 1 ? 0.94f : 0.88f)) * fusionMult;
                    float kb = step == 2 ? (isDagger ? 4.2f : 5.4f) : (isDagger ? 1.6f : 2.2f);
                    CopyStats(st, _scratchStats);
                    if (isDagger && step == 2) _scratchStats.CritRate = Math.Min(0.85f, _scratchStats.CritRate + 0.08f);
                    int hits = DealMeleeAoe(p, _scratchStats, p.Pos.X + p.Width * 0.5f + p.Facing * (reach * 0.56f), p.Pos.Y + 26, reach * 0.66f, mult, knockbackX: kb, directionalPush: true, hitstopTicks: step == 2 ? 2 : 1);
                    if (hits > 0) { p.HitstopTicks = Math.Max(p.HitstopTicks, step == 2 ? 2 : 1); p.Mp = MathF.Min(p.MaxMp, p.Mp + 1.1f); }
                    string oneHandTag = isDagger ? (step == 2 ? "dagger_finisher" : "dagger") : (step == 2 ? "sword_finisher" : "sword");
                    VisualEvents.Add(new CombatVisualEvent { Kind = normalSlashKind, X = p.Pos.X + p.Width * 0.5f + p.Facing * 30, Y = p.Pos.Y + 24, Radius = reach * 0.68f, Facing = p.Facing, Text = oneHandTag });
                }
            }
            else
            {
                if (mainWeapon == null)
                {
                    // 法师无主手武器：空手短距掌心微火花 / 奔跑双掌奥术推浪（不再凭空挥杖或发射远距法杖法球）
                    if (isRunAttack)
                    {
                        p.Vel.X = p.Facing * 8.4f;
                        _runAttackTicks[p.PlayerIndex] = 11;
                        int runCd = Math.Max(14, cd + 3);
                        _attackCd[p.PlayerIndex] = runCd;
                        _lastAttackMaxCd[p.PlayerIndex] = runCd;
                        int hits = DealMeleeAoe(p, st, p.Pos.X + p.Width * 0.5f + p.Facing * 28f, p.Pos.Y + 24f, 44f, 0.74f, knockbackX: 5.8f, launchY: -2.8f, directionalPush: true, hitstopTicks: 1, isMagical: true);
                        if (hits > 0) p.HitstopTicks = Math.Max(p.HitstopTicks, 1);
                        VisualEvents.Add(new CombatVisualEvent { Kind = "unarmed_strike", X = p.Pos.X + p.Width * 0.5f + p.Facing * 26f, Y = p.Pos.Y + 24f, Radius = 42f, Facing = p.Facing, Text = "mg_palm_run" });
                    }
                    else
                    {
                        Projectiles.Add(new ProjectileEntity
                        {
                            Active = true,
                            OwnerPlayerIndex = p.PlayerIndex,
                            IsMagical = true,
                            IsPiercing = false,
                            PierceLeft = 1,
                            Pos = new Vec2(p.Pos.X + p.Width * 0.5f + p.Facing * 12f, p.Pos.Y + 24f),
                            Vel = new Vec2(p.Facing * 11.5f, 0f),
                            Radius = 9f,
                            DamageMult = 0.54f,
                            MaxTravelDist = 135f,
                            LifeTicks = 14,
                            Style = "unarmed_spark"
                        });
                        VisualEvents.Add(new CombatVisualEvent { Kind = "unarmed_strike", X = p.Pos.X + p.Width * 0.5f + p.Facing * 20f, Y = p.Pos.Y + 24f, Radius = 28f, Facing = p.Facing, Text = "mg_palm" });
                    }
                }
                else
                {
                bool isScythe = mainWeapon?.Category == WeaponCategory.Scythe;
                string? fusionProjStyle = dragonFused ? "fusion_frost_wheel" : (tigerFused ? "fusion_tiger_wheel" : null);
                int pierceBonus = (dragonFused || tigerFused) ? 1 : 0;
                if (isRunAttack)
                {
                    // 法师奔跑攻击：纯粹持械近战挥击强化攻击与击飞（按短杖/大法杖/魔镰区分，不附加命中回蓝或额外吸血）
                    bool isStaff = mainWeapon?.Category == WeaponCategory.Staff || (lo.IsTwoHanded && !isScythe);
                    float lungeVel = (isScythe ? 11.4f : (isStaff ? 10.2f : 9.8f)) + ((dragonFused || tigerFused) ? 0.8f : 0f);
                    p.Vel.X = p.Facing * lungeVel;
                    _runAttackTicks[p.PlayerIndex] = (dragonFused || tigerFused) ? 16 : ((isStaff || isScythe) ? 14 : 12);
                    int runCd = Math.Max(14, cd + (isStaff ? 4 : 3));
                    _attackCd[p.PlayerIndex] = runCd;
                    _lastAttackMaxCd[p.PlayerIndex] = runCd;
                    float reach = (isStaff ? 112f : (isScythe ? 108f : 82f)) * reachScale;
                    float fusionAtkBoost = (dragonFused || tigerFused) ? 1.15f : 1.0f;
                    float mult = (isStaff ? 1.42f : (isScythe ? 1.38f : 1.22f)) * fusionAtkBoost;
                    float kbX = isStaff ? 9.4f : (isScythe ? 6.6f : 7.2f);
                    float launchY = isStaff ? -5.6f : (isScythe ? -4.8f : -4.2f);
                    int hits = DealMeleeAoe(p, st, p.Pos.X + p.Width * 0.5f + p.Facing * (reach * 0.58f), p.Pos.Y + 24, reach * 0.74f, mult, knockbackX: kbX, launchY: launchY, directionalPush: true, hitstopTicks: 2, isMagical: true);
                    if (hits > 0) p.HitstopTicks = Math.Max(p.HitstopTicks, 2);
                    string wpKind = isScythe ? "scythe" : (isStaff ? "staff" : "wand");
                    string themeSuffix = dragonFused ? "frost" : (tigerFused ? "tiger" : "base");
                    string runTag = $"mg_{wpKind}_{themeSuffix}";
                    VisualEvents.Add(new CombatVisualEvent { Kind = "run_attack", X = p.Pos.X + p.Width * 0.5f + p.Facing * (isStaff || isScythe ? 34f : 26f), Y = p.Pos.Y + 24, Radius = reach * 0.76f, Facing = p.Facing, Text = runTag });
                }
                else
                {
                    bool isStaff = mainWeapon?.Category == WeaponCategory.Staff || (lo.IsTwoHanded && !isScythe);
                    string resolvedProjStyle;
                    if (dragonFused)
                        resolvedProjStyle = isScythe ? "fusion_frost_scythe" : (isStaff ? "fusion_frost_wheel" : "fusion_frost_spear");
                    else if (tigerFused)
                        resolvedProjStyle = isScythe ? "fusion_tiger_scythe" : (isStaff ? "fusion_tiger_wheel" : "fusion_tiger_fang");
                    else
                        resolvedProjStyle = isScythe ? "scythe_wave" : (isStaff ? "staff_orb" : "arcane");

                    float projSpd = (dragonFused || tigerFused)
                        ? (isScythe ? 15.6f : (isStaff ? 14.0f : 18.2f))
                        : (lo.IsTwoHanded ? (isScythe ? 14.5f : 13.5f) : 16.0f);
                    float projRad = (dragonFused || tigerFused)
                        ? (isScythe ? 24f : (isStaff ? 22f : 15f))
                        : (lo.IsTwoHanded ? (isScythe ? 19f : 20f) : 13f);
                    float projMult = (lo.IsTwoHanded ? (isScythe ? 1.18f : 1.24f) : 0.86f) * ((dragonFused || tigerFused) ? 1.12f : 1.0f);
                    float spawnX = p.Pos.X + p.Width * 0.5f + p.Facing * 12f;
                    float spawnY = p.Pos.Y + 24f;
                    int basePierce = isScythe ? ((dragonFused || tigerFused) ? 3 : 2) : (isStaff ? 3 : 1);
                    Projectiles.Add(new ProjectileEntity
                    {
                        Active = true,
                        OwnerPlayerIndex = p.PlayerIndex,
                        IsMagical = true,
                        IsPiercing = lo.IsTwoHanded || pierceBonus > 0,
                        PierceLeft = basePierce + pierceBonus,
                        Pos = new Vec2(spawnX, spawnY),
                        Vel = new Vec2(p.Facing * projSpd, 0f),
                        Radius = projRad,
                        DamageMult = projMult,
                        Style = resolvedProjStyle
                    });
                }
                }
            }
        }

        // Skills 1..4 (with Hitstop input buffer — always clear stale buffer if live input fires!)
        int skillSlot = input.SkillSlotPressed;
        if (skillSlot > 0)
        {
            _bufferedSkillSlot[p.PlayerIndex] = 0;
        }
        else if (_bufferedSkillSlot.TryGetValue(p.PlayerIndex, out int bufSlot) && bufSlot > 0)
        {
            bool channeling = _earthShatterPhase.GetValueOrDefault(p.PlayerIndex, 0) > 0
                || (_mageCastHoldTicks.GetValueOrDefault(p.PlayerIndex, 0) > 0 && !(p.Class == PlayerClass.Mage && bufSlot == 3));
            if (!channeling)
            {
                int remBuf = _skillBufferTicks.GetValueOrDefault(p.PlayerIndex, 1) - 1;
                if (remBuf >= 0) skillSlot = bufSlot;
                _bufferedSkillSlot[p.PlayerIndex] = 0;
                _skillBufferTicks[p.PlayerIndex] = 0;
            }
        }
        if (skillSlot > 0)
            CastSkill(p, st, skillSlot);

        // Pickup loot or auto-pickup within crisp 60px walk-over radius
        for (int i = Loots.Count - 1; i >= 0; i--)
        {
            var l = Loots[i];
            float dist = (l.Pos - p.Hurtbox.Center).Length();
            if (l.PickupDelayTicks > 0 || l.AbsorbPlayerIndex >= 0) continue;
            if (dist < 60f)
            {
                if (TryCollectLoot(p, l, byPet: false))
                    Loots.RemoveAt(i);
            }
        }
    }

    public bool UsePlayerItemBeltSlot(PlayerEntity p, int slotIndex)
    {
        if (p.State == HfState.Dead || slotIndex < 0 || slotIndex >= PlayerEntity.MaxItemBeltSlots) return false;
        var sl = p.ItemBelt[slotIndex];
        if (sl.IsEmpty)
        {
            VisualEvents.Add(new CombatVisualEvent { Kind = "miss", X = p.Pos.X + p.Width * 0.5f, Y = p.Pos.Y - 16f, Text = "物品格为空(按B拖入药水)" });
            return false;
        }
        var spec = PotionCatalog.Get(sl.PotionId);
        if (spec == null) { sl.Clear(); return false; }

        int curCd = p.GetPotionCooldownTicks(spec.Category);
        bool isHigherTierUpgrade = spec.Category switch
        {
            PotionCategory.DualPowerBuff => p.BuffPowerTicks > 0 && spec.Tier > p.BuffPowerTier,
            PotionCategory.OmnivampBuff  => p.BuffVampTicks > 0  && spec.Tier > p.BuffVampTier,
            PotionCategory.MoveSpeedBuff => p.BuffSpeedTicks > 0 && spec.Tier > p.BuffSpeedTier,
            _ => false
        };
        if (curCd > 0 && !isHigherTierUpgrade)
        {
            VisualEvents.Add(new CombatVisualEvent { Kind = "miss", X = p.Pos.X + p.Width * 0.5f, Y = p.Pos.Y - 16f, Text = $"冷却 {(curCd / 60f):0.0}s" });
            return false;
        }

        switch (spec.Category)
        {
            case PotionCategory.HpRecovery:
            {
                if (p.Hp >= p.MaxHp - 0.5f)
                {
                    VisualEvents.Add(new CombatVisualEvent { Kind = "miss", X = p.Pos.X + p.Width * 0.5f, Y = p.Pos.Y - 16f, Text = "生命已满" });
                    return false;
                }
                float targetHeal = spec.Tier >= 4 ? MathF.Max(spec.FlatAmount, p.MaxHp * 0.45f) : (spec.Tier == 3 ? MathF.Max(spec.FlatAmount, p.MaxHp * 0.30f) : spec.FlatAmount);
                float actualHeal = MathF.Min(p.MaxHp - p.Hp, targetHeal);
                p.Hp += actualHeal;
                p.SetPotionCooldownTicks(spec.Category, spec.CooldownTicks);
                sl.Count--;
                if (sl.Count <= 0) sl.Clear();
                VisualEvents.Add(new CombatVisualEvent { Kind = "heal", X = p.Pos.X + p.Width * 0.5f, Y = p.Pos.Y, Text = $"+{(int)MathF.Round(actualHeal)} HP" });
                return true;
            }
            case PotionCategory.MpRecovery:
            {
                if (p.Mp >= p.MaxMp - 0.5f)
                {
                    VisualEvents.Add(new CombatVisualEvent { Kind = "miss", X = p.Pos.X + p.Width * 0.5f, Y = p.Pos.Y - 16f, Text = "法力已满" });
                    return false;
                }
                float targetMp = spec.Tier >= 4 ? MathF.Max(spec.FlatAmount, p.MaxMp * 0.45f) : (spec.Tier == 3 ? MathF.Max(spec.FlatAmount, p.MaxMp * 0.30f) : spec.FlatAmount);
                float actualMp = MathF.Min(p.MaxMp - p.Mp, targetMp);
                p.Mp += actualMp;
                p.SetPotionCooldownTicks(spec.Category, spec.CooldownTicks);
                sl.Count--;
                if (sl.Count <= 0) sl.Clear();
                VisualEvents.Add(new CombatVisualEvent { Kind = "heal", X = p.Pos.X + p.Width * 0.5f, Y = p.Pos.Y - 12f, Text = $"+{(int)MathF.Round(actualMp)} MP" });
                return true;
            }
            case PotionCategory.Revive:
            {
                // Active button press: instantly revives a downed 2P teammate! If nobody is dead, never waste the potion.
                PlayerEntity? downedAlly = null;
                for (int pi = 0; pi < Players.Count; pi++)
                {
                    if (Players[pi].PlayerIndex != p.PlayerIndex && Players[pi].State == HfState.Dead)
                    {
                        downedAlly = Players[pi];
                        break;
                    }
                }
                if (downedAlly == null)
                {
                    VisualEvents.Add(new CombatVisualEvent { Kind = "miss", X = p.Pos.X + p.Width * 0.5f, Y = p.Pos.Y - 16f, Text = "当前无需使用复活药水" });
                    return false;
                }
                p.SetPotionCooldownTicks(spec.Category, spec.CooldownTicks);
                sl.Count--;
                if (sl.Count <= 0) sl.Clear();
                ExecutePotionReviveOnPlayer(downedAlly, spec.PercentValue, isPartnerInstantRescue: true);
                return true;
            }
            case PotionCategory.DualPowerBuff:
            {
                if (p.BuffPowerTicks > 0 && p.BuffPowerTier > spec.Tier)
                {
                    VisualEvents.Add(new CombatVisualEvent { Kind = "miss", X = p.Pos.X + p.Width * 0.5f, Y = p.Pos.Y - 16f, Text = "已有更高阶神力药效" });
                    return false;
                }
                p.BuffPowerPct = spec.PercentValue;
                p.BuffPowerTier = spec.Tier;
                p.BuffPowerTicks = spec.DurationTicks;
                p.PotionDrinkAuraTicks = 24;
                p.PotionDrinkAuraKind = (int)spec.Category;
                p.SetPotionCooldownTicks(spec.Category, spec.CooldownTicks);
                sl.Count--;
                if (sl.Count <= 0) sl.Clear();
                p.CachedStatsTick = -1;
                RecalcAllPlayerVitals();
                VisualEvents.Add(new CombatVisualEvent { Kind = "crit", X = p.Pos.X + p.Width * 0.5f, Y = p.Pos.Y - 18f, Text = $"双攻 +{(int)MathF.Round(spec.PercentValue * 100f)}% (30s)" });
                return true;
            }
            case PotionCategory.OmnivampBuff:
            {
                if (p.BuffVampTicks > 0 && p.BuffVampTier > spec.Tier)
                {
                    VisualEvents.Add(new CombatVisualEvent { Kind = "miss", X = p.Pos.X + p.Width * 0.5f, Y = p.Pos.Y - 16f, Text = "已有更高阶嗜血药效" });
                    return false;
                }
                p.BuffVampPct = spec.PercentValue;
                p.BuffVampTier = spec.Tier;
                p.BuffVampTicks = spec.DurationTicks;
                p.PotionDrinkAuraTicks = 24;
                p.PotionDrinkAuraKind = (int)spec.Category;
                p.SetPotionCooldownTicks(spec.Category, spec.CooldownTicks);
                sl.Count--;
                if (sl.Count <= 0) sl.Clear();
                VisualEvents.Add(new CombatVisualEvent { Kind = "heal", X = p.Pos.X + p.Width * 0.5f, Y = p.Pos.Y - 18f, Text = $"嗜血 {(int)MathF.Round(spec.PercentValue * 100f)}% (30s)" });
                return true;
            }
            case PotionCategory.MoveSpeedBuff:
            {
                if (p.BuffSpeedTicks > 0 && p.BuffSpeedTier > spec.Tier)
                {
                    VisualEvents.Add(new CombatVisualEvent { Kind = "miss", X = p.Pos.X + p.Width * 0.5f, Y = p.Pos.Y - 16f, Text = "已有更高阶疾风药效" });
                    return false;
                }
                p.BuffSpeedPct = spec.PercentValue;
                p.BuffSpeedTier = spec.Tier;
                p.BuffSpeedTicks = spec.DurationTicks;
                p.PotionDrinkAuraTicks = 24;
                p.PotionDrinkAuraKind = (int)spec.Category;
                p.SetPotionCooldownTicks(spec.Category, spec.CooldownTicks);
                sl.Count--;
                if (sl.Count <= 0) sl.Clear();
                p.CachedStatsTick = -1;
                RecalcAllPlayerVitals();
                VisualEvents.Add(new CombatVisualEvent { Kind = "heal", X = p.Pos.X + p.Width * 0.5f, Y = p.Pos.Y - 18f, Text = $"疾风 +{(int)MathF.Round(spec.PercentValue * 100f)}% (30s)" });
                return true;
            }
            default:
                return false;
        }
    }

    private void ExecutePotionReviveOnPlayer(PlayerEntity target, float restoreRatio, bool isPartnerInstantRescue)
    {
        target.CachedStatsTick = -1;
        var st = GetPlayerStats(target);
        target.MaxHp = st.MaxHp;
        target.MaxMp = st.MaxMp;
        target.State = HfState.Idle;
        target.Hp = MathF.Max(1f, target.MaxHp * Math.Clamp(restoreRatio, 0.10f, 1.0f));
        target.Mp = MathF.Max(target.Mp, target.MaxMp * Math.Clamp(restoreRatio, 0.10f, 1.0f));
        target.SoulReviveTicks = 0;
        target.PartnerReviveTicks = 0;
        target.PartnerReviveGraceTicks = 0;
        target.DownedScreenX = -1f;
        target.InvulnTicks = 135; // 2.25s protective invulnerability
        target.ReviveFlashTicks = 48;
        _whirlTicks[target.PlayerIndex] = 0;
        _mageCastHoldTicks[target.PlayerIndex] = 0;
        _mageCastHoldSlot[target.PlayerIndex] = 0;
        _dashTicks[target.PlayerIndex] = 0;
        _runAttackTicks[target.PlayerIndex] = 0;
        _earthShatterPhase[target.PlayerIndex] = 0;
        _earthShatterHang[target.PlayerIndex] = 0;
        for (int si = target.Statuses.Count - 1; si >= 0; si--)
        {
            if (target.Statuses[si].Type is StatusType.Poison or StatusType.Slow or StatusType.Freeze or StatusType.Stun)
                target.Statuses.RemoveAt(si);
        }
        RevivePlayerSpirits(target);

        int pct = (int)MathF.Round(restoreRatio * 100f);
        VisualEvents.Add(new CombatVisualEvent
        {
            Kind = "hero_revive",
            X = target.Pos.X + target.Width * 0.5f,
            Y = target.Pos.Y + target.Height,
            Radius = 120f,
            Text = isPartnerInstantRescue ? $"复活药水救起! ({pct}%)" : $"复活药水复苏! ({pct}%)"
        });
        for (int ei = 0; ei < Enemies.Count; ei++)
        {
            var e = Enemies[ei];
            if (e.Dead) continue;
            float dx = e.Hurtbox.Center.X - target.Hurtbox.Center.X;
            if (MathF.Abs(dx) < 140f && MathF.Abs(e.Hurtbox.Center.Y - target.Hurtbox.Center.Y) < 96f)
            {
                e.Vel.X = (dx >= 0 ? 1f : -1f) * 7.0f;
                if (!e.SuperArmor) e.HitstunTicks = Math.Max(e.HitstunTicks, 16);
            }
        }
    }

    private bool TryAutoTriggerSelfRevivePotion(PlayerEntity pl)
    {
        if (InfiniteHeroRevive || pl.PotionReviveCdTicks > 0) return false;
        for (int si = 0; si < PlayerEntity.MaxItemBeltSlots; si++)
        {
            var sl = pl.ItemBelt[si];
            if (sl.IsEmpty) continue;
            var spec = PotionCatalog.Get(sl.PotionId);
            if (spec?.Category != PotionCategory.Revive) continue;

            pl.PotionReviveCdTicks = spec.CooldownTicks;
            sl.Count--;
            if (sl.Count <= 0) sl.Clear();
            ExecutePotionReviveOnPlayer(pl, spec.PercentValue, isPartnerInstantRescue: false);
            return true;
        }
        return false;
    }

    private bool TryCollectLoot(PlayerEntity p, LootDrop l, bool byPet)
    {
        string prefix = byPet ? "灵宠拾取 · " : "";
        switch (l.Kind)
        {
            case LootKind.Gold:
                SharedGold += l.GoldAmount;
                VisualEvents.Add(new CombatVisualEvent { Kind = "loot_feed", X = 0, Y = 0, Text = $"{prefix}金币 +{l.GoldAmount}G" });
                VisualEvents.Add(new CombatVisualEvent { Kind = "sfx_coin" });
                return true;
            case LootKind.HpPotion:
            {
                string pid = !string.IsNullOrEmpty(l.PotionId) && PotionCatalog.Get(l.PotionId) != null ? l.PotionId! : RollPotionIdForChapter(true, CurrentChapter);
                AddSharedPotion(pid, 1);
                string pName = PotionCatalog.Get(pid)?.Name ?? "生命药水";
                VisualEvents.Add(new CombatVisualEvent { Kind = "loot_feed", X = 0, Y = 0, Text = $"{pName} +1 (已入药水背包)" });
                return true;
            }
            case LootKind.MpPotion:
            {
                string pid = !string.IsNullOrEmpty(l.PotionId) && PotionCatalog.Get(l.PotionId) != null ? l.PotionId! : RollPotionIdForChapter(false, CurrentChapter);
                AddSharedPotion(pid, 1);
                string pName = PotionCatalog.Get(pid)?.Name ?? "魔法药水";
                VisualEvents.Add(new CombatVisualEvent { Kind = "loot_feed", X = 0, Y = 0, Text = $"{pName} +1 (已入药水背包)" });
                return true;
            }
            case LootKind.LuckyGem:
                LuckyGems++;
                VisualEvents.Add(new CombatVisualEvent { Kind = "loot_feed", X = 0, Y = 0, Text = "幸运宝石 +1" });
                VisualEvents.Add(new CombatVisualEvent { Kind = "sfx_loot" });
                return true;
            case LootKind.LowCrystal:
                LowCrystals++;
                VisualEvents.Add(new CombatVisualEvent { Kind = "loot_feed", X = 0, Y = 0, Text = "低级强化晶石 +1" });
                VisualEvents.Add(new CombatVisualEvent { Kind = "sfx_loot" });
                return true;
            case LootKind.MidCrystal:
                MidCrystals++;
                VisualEvents.Add(new CombatVisualEvent { Kind = "loot_feed", X = 0, Y = 0, Text = "中级强化晶石 +1" });
                VisualEvents.Add(new CombatVisualEvent { Kind = "sfx_loot" });
                return true;
            case LootKind.HighCrystal:
                HighCrystals++;
                VisualEvents.Add(new CombatVisualEvent { Kind = "loot_feed", X = 0, Y = 0, Text = "高级强化晶石 +1" });
                VisualEvents.Add(new CombatVisualEvent { Kind = "sfx_loot" });
                return true;
            case LootKind.SocketGem:
                if (!string.IsNullOrEmpty(l.GemId))
                {
                    SocketGemBag[l.GemId] = SocketGemBag.GetValueOrDefault(l.GemId) + 1;
                    var gs = GemCatalog.Get(l.GemId);
                    VisualEvents.Add(new CombatVisualEvent { Kind = "loot_feed", X = 0, Y = 0, Text = $"{gs?.Name ?? "属性宝石"} +1" });
                    VisualEvents.Add(new CombatVisualEvent { Kind = "sfx_loot" });
                }
                return true;
            case LootKind.Equipment:
                if (l.Item == null) return true;
                if (IsSharedBagFull)
                {
                    if (CurrentTick - _bagFullWarnTick >= 90)
                    {
                        _bagFullWarnTick = CurrentTick;
                        VisualEvents.Add(new CombatVisualEvent { Kind = "miss", X = p.Pos.X + 12, Y = p.Pos.Y - 22, Text = $"背包已满({UnequippedBagCount}/{UnlockedBagSlots})! 按B清理或解锁" });
                    }
                    return false; // 保留在地上，绝不销毁！
                }
                SharedInventory.Add(l.Item);
                VisualEvents.Add(new CombatVisualEvent { Kind = "loot_feed", X = 0, Y = 0, Text = $"获得 {l.Item.Name}" });
                VisualEvents.Add(new CombatVisualEvent { Kind = "sfx_loot" });
                if (l.Item.Slot == EquipSlot.Weapon && l.Item.Category == WeaponCategory.Bow)
                {
                    PlayerEntity? bowlessAr = p.Class == PlayerClass.Archer && string.IsNullOrEmpty(p.Loadouts[p.ActiveLoadoutIndex].LeftHandUuid)
                        ? p
                        : Players.FirstOrDefault(pl => pl.Class == PlayerClass.Archer && string.IsNullOrEmpty(pl.Loadouts[pl.ActiveLoadoutIndex].LeftHandUuid));
                    if (bowlessAr != null && bowlessAr.Level >= l.Item.LevelReq)
                    {
                        var autoEq = EquipFromSharedBag(bowlessAr.PlayerIndex, l.Item.Uuid, EquipSlot.Weapon, true);
                        if (autoEq.Ok)
                        {
                            VisualEvents.Add(new CombatVisualEvent
                            {
                                Kind = "toast",
                                X = bowlessAr.Pos.X,
                                Y = bowlessAr.Pos.Y - 32f,
                                Text = $"★ 已自动装备首把长弓【{l.Item.Name}】！远程四连射与穿云贯日箭已解锁"
                            });
                        }
                    }
                }
                return true;
            default:
                return true;
        }
    }

    public static int GetBaseSkillCooldown(PlayerClass cls, int idx)
    {
        int[] cds = cls == PlayerClass.Mage
            ? new[] { 135, 210, 180, 180 }
            : (cls == PlayerClass.Archer ? new[] { 125, 200, 175, 235 } : new[] { 150, 240, 190, 330 });
        return cds[Math.Clamp(idx, 0, 3)];
    }

    public static int GetSkillUnlockLevel(int idx)
    {
        return Math.Clamp(idx, 0, 3) switch
        {
            0 => 1,
            1 => 3,
            2 => 5,
            _ => 8
        };
    }

    public static bool IsSkillUnlocked(PlayerEntity p, int idx) => p.Level >= GetSkillUnlockLevel(idx);

    public static string GetSkillDisplayName(PlayerClass cls, int idx)
    {
        string[] names = cls == PlayerClass.Mage
            ? new[] { "地突", "豪火柱", "闪现·法盾", "星轮" }
            : (cls == PlayerClass.Archer
                ? new[] { "穿云贯日箭", "聚风猎鹰矢", "幻羽瞬步", "万箭天穹落" }
                : new[] { "重斩", "旋风斩·狂暴", "突刺", "崩山裂地斩" });
        return names[Math.Clamp(idx, 0, 3)];
    }

    public string GetActiveSkillDisplayName(PlayerEntity p, int idx)
    {
        int clamped = Math.Clamp(idx, 0, 3);
        if (p.Class == PlayerClass.Archer)
        {
            var lo = p.Loadouts[Math.Clamp(p.ActiveLoadoutIndex, 0, p.Loadouts.Length - 1)];
            bool hasBow = FindSharedItemByUuid(lo.LeftHandUuid)?.Category == WeaponCategory.Bow;
            bool hasArrow = FindSharedItemByUuid(lo.RightHandUuid)?.Category == WeaponCategory.Arrow;
            if (clamped == 0 && !hasBow)
                return hasArrow ? "执箭穿云刺" : "游侠穿云闪";
            string baseName;
            if (p.IsPetFused && p.FusionPetLineId == "frost_dragon")
                baseName = new[] { "冰龙贯日矢", "凛冬龙卷矢", "寒羽瞬影闪", "极寒万箭落" }[clamped];
            else if (p.IsPetFused && p.FusionPetLineId == "flame_tiger")
                baseName = new[] { "炎虎穿云矢", "焚天烈风矢", "赤羽瞬影闪", "焚天万箭落" }[clamped];
            else
                baseName = GetSkillDisplayName(p.Class, clamped);
            if (hasBow && !hasArrow)
                return $"{baseName}(缺箭)";
            return baseName;
        }
        return GetSkillDisplayName(p.Class, clamped);
    }

    public static float GetSkillMpCost(PlayerClass cls, int idx) => GetSkillMpCost(cls, idx, 1);

    public static float GetSkillMpCost(PlayerClass cls, int idx, int skillLevel)
    {
        int i = Math.Clamp(idx, 0, 3);
        int extraLv = Math.Max(0, Math.Clamp(skillLevel, 1, 5) - 1);
        float[] baseCosts = cls == PlayerClass.Mage
            ? new[] { 22f, 32f, 18f, 42f }
            : (cls == PlayerClass.Archer ? new[] { 20f, 26f, 18f, 40f } : new[] { 24f, 34f, 26f, 48f });
        float[] perLv = cls == PlayerClass.Mage
            ? new[] { 3f, 4f, 2f, 5f }
            : (cls == PlayerClass.Archer ? new[] { 2f, 3.5f, 2f, 4.5f } : new[] { 3f, 4f, 3f, 5f });
        return baseCosts[i] + extraLv * perLv[i];
    }

    public (bool Ok, string Message) UpgradeSkill(int playerIndex, int skillIdx)
    {
        if (playerIndex < 0 || playerIndex >= Players.Count) return (false, "角色不存在");
        if (skillIdx < 0 || skillIdx >= 4) return (false, "无效技能槽位");
        var p = Players[playerIndex];
        string skName = GetSkillDisplayName(p.Class, skillIdx);
        int reqLv = GetSkillUnlockLevel(skillIdx);
        if (!IsSkillUnlocked(p, skillIdx)) return (false, $"【{skName}】需角色达到 Lv.{reqLv} 解锁后才可升级");
        if (p.SkillPoints <= 0) return (false, "技能点不足（角色升级可获得技能点）");
        if (p.SkillLevels[skillIdx] >= 5) return (false, "该技能已达满级 Lv.5");
        p.SkillPoints--;
        p.SkillLevels[skillIdx]++;
        VisualEvents.Add(new CombatVisualEvent { Kind = "levelup", X = p.Pos.X + 16, Y = p.Pos.Y - 26, Text = $"{skName} Lv.{p.SkillLevels[skillIdx]}" });
        return (true, $"{playerIndex + 1}P【{skName}】升至 Lv.{p.SkillLevels[skillIdx]}（余 {p.SkillPoints} 技能点）");
    }

    private static bool HasChillStatus(List<StatusEffectInstance> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            var st = list[i];
            if (st.RemainingTicks > 0 && st.Type is StatusType.Slow or StatusType.Freeze) return true;
        }
        return false;
    }

    private static void ApplyStatus(List<StatusEffectInstance> list, StatusType type, int ticks, float magnitude = 0f, int interval = 30, int sourcePlayerIndex = 0)
    {
        StatusEffectInstance? existing = null;
        for (int i = 0; i < list.Count; i++)
        {
            var s = list[i];
            if (s.Type == type && (type != StatusType.Burn || !s.IsTigerBurn)) { existing = s; break; }
        }
        if (existing != null)
        {
            existing.RemainingTicks = Math.Max(existing.RemainingTicks, ticks);
            if (magnitude >= existing.Magnitude)
            {
                existing.Magnitude = magnitude;
                existing.SourcePlayerIndex = sourcePlayerIndex;
            }
            return;
        }
        list.Add(new StatusEffectInstance { Type = type, RemainingTicks = ticks, Magnitude = magnitude, TickInterval = interval, SourcePlayerIndex = sourcePlayerIndex });
    }

    private void CastSkill(PlayerEntity p, StatBlock st, int slot)
    {
        int idx = slot - 1;
        if (idx < 0 || idx >= 4) return;
        if (!IsSkillUnlocked(p, idx))
        {
            if (CurrentTick - p.LastCastHintTick >= 24)
            {
                p.LastCastHintTick = CurrentTick;
                VisualEvents.Add(new CombatVisualEvent { Kind = "miss", X = p.Pos.X + p.Width * 0.5f, Y = p.Pos.Y - 18f, Text = $"Lv.{GetSkillUnlockLevel(idx)} 解锁" });
            }
            return;
        }
        if (p.SkillCooldowns[idx] > 0)
        {
            if (CurrentTick - p.LastCastHintTick >= 24)
            {
                p.LastCastHintTick = CurrentTick;
                VisualEvents.Add(new CombatVisualEvent { Kind = "miss", X = p.Pos.X + p.Width * 0.5f, Y = p.Pos.Y - 18f, Text = $"技能冷却 {(p.SkillCooldowns[idx] / 60f):0.0}s" });
            }
            return;
        }
        if (_earthShatterPhase.GetValueOrDefault(p.PlayerIndex, 0) > 0)
        {
            _bufferedSkillSlot[p.PlayerIndex] = slot;
            _skillBufferTicks[p.PlayerIndex] = 15;
            return;
        }
        float mpCost = GetSkillMpCost(p.Class, idx, p.SkillLevels[idx]);
        int baseCd = GetBaseSkillCooldown(p.Class, idx);
        if (p.Mp < mpCost)
        {
            if (CurrentTick - p.LastCastHintTick >= 24)
            {
                p.LastCastHintTick = CurrentTick;
                VisualEvents.Add(new CombatVisualEvent { Kind = "miss", X = p.Pos.X + p.Width * 0.5f, Y = p.Pos.Y - 18f, Text = "法力不足" });
            }
            return;
        }

        if (p.Class == PlayerClass.Mage && slot == 3)
        {
            int preBlinkDir = p.LastMoveInputX != 0 ? (p.LastMoveInputX > 0 ? 1 : -1) : (p.Facing >= 0 ? 1 : -1);
            float preBlinkMaxX = MathF.Min(WorldWidth, CurrentZoneMaxX) - p.Width - 16f;
            float preDestX = Math.Clamp(p.Pos.X + preBlinkDir * 230f, 16f, MathF.Max(16f, preBlinkMaxX));
            if (MathF.Abs(preDestX - p.Pos.X) < 16f)
            {
                if (CurrentTick - p.LastCastHintTick >= 24)
                {
                    p.LastCastHintTick = CurrentTick;
                    VisualEvents.Add(new CombatVisualEvent { Kind = "miss", X = p.Pos.X + p.Width * 0.5f, Y = p.Pos.Y - 18f, Text = "前方边界受阻" });
                }
                return;
            }
        }

        if (p.IsCharging || p.ChargeHoldTicks > 0)
        {
            p.IsCharging = false;
            p.ChargeProgress = 0f;
            p.ChargeHoldTicks = 0;
            p.ChargeFullFlashTicks = 0;
            p.ChargeInterruptedLock = true;
        }

        int skLv = Math.Clamp(p.SkillLevels[idx], 1, 5);
        float lvMult = 1f + (skLv - 1) * 0.14f;

        p.Mp -= mpCost;
        p.SkillCooldowns[idx] = (int)(baseCd * (1f - st.Cdr));
        p.State = HfState.SkillCast;
        var lo = p.Loadouts[p.ActiveLoadoutIndex];
        if (p.Class == PlayerClass.Mage && !lo.IsTwoHanded && !string.IsNullOrEmpty(lo.LeftHandUuid))
        {
            var offIt = FindSharedItemByUuid(lo.LeftHandUuid);
            if (offIt?.GodPassiveId == "eternal_codex" && slot != 3)
            {
                string icdKey = $"{p.PlayerIndex}_eternal_codex";
                if (CurrentTick >= _godProcIcd.GetValueOrDefault(icdKey, 0))
                {
                    _godProcIcd[icdKey] = CurrentTick + 150;
                    float codexScale = 1f + Math.Clamp(offIt.InfuseLevel - 1, 0, 4) * 0.10f;
                    p.Mp = MathF.Min(p.MaxMp, p.Mp + mpCost * 0.25f * codexScale);
                    for (int ci = 0; ci < 4; ci++)
                        if (ci != idx && ci != 2 && p.SkillCooldowns[ci] > 0) p.SkillCooldowns[ci] = Math.Max(0, p.SkillCooldowns[ci] - 27);
                    VisualEvents.Add(new CombatVisualEvent { Kind = "god_codex", X = p.Pos.X + p.Width * 0.5f, Y = p.Pos.Y + p.Height * 0.5f, Radius = 58f, Facing = p.Facing });
                    VisualEvents.Add(new CombatVisualEvent { Kind = "heal", X = p.Pos.X + p.Width * 0.5f, Y = p.Pos.Y - 26f, Text = "永恒回响!" });
                }
            }
            else if (offIt?.GodPassiveId == "astral_orb" && slot != 3)
            {
                string icdKey = $"{p.PlayerIndex}_astral_orb";
                if (CurrentTick >= _godProcIcd.GetValueOrDefault(icdKey, 0))
                {
                    _godProcIcd[icdKey] = CurrentTick + 150;
                    float orbScale = 1f + Math.Clamp(offIt.InfuseLevel - 1, 0, 4) * 0.10f;
                    int spawnedCnt = 0;
                    for (int oi = 0; oi < 2; oi++)
                        if (Orbs.SpawnSingleStarOrb(p, st.Mag * orbScale, st.CritRate)) spawnedCnt++;
                    p.Mp = MathF.Min(p.MaxMp, p.Mp + st.MaxMp * 0.08f * orbScale);
                    if (spawnedCnt > 0)
                    {
                        VisualEvents.Add(new CombatVisualEvent { Kind = "god_star_burst", X = p.Pos.X + p.Width * 0.5f, Y = p.Pos.Y + p.Height * 0.45f, Radius = 62f, Facing = p.Facing });
                        VisualEvents.Add(new CombatVisualEvent { Kind = "crit", X = p.Pos.X + p.Width * 0.5f, Y = p.Pos.Y - 26f, Text = "天穹星核!" });
                    }
                }
            }
        }

        if (p.Class == PlayerClass.Mage)
        {
            float castFootY = p.Pos.Y + p.Height;
            int fusionTheme = p.IsPetFused ? (p.FusionPetLineId == "frost_dragon" ? 1 : (p.FusionPetLineId == "flame_tiger" ? 2 : 0)) : 0;
            string fusionTag = fusionTheme == 1 ? "frost_dragon" : (fusionTheme == 2 ? "flame_tiger" : "");
            if (!p.OnGround && slot == 1) p.Vel.Y = MathF.Min(p.Vel.Y, -1.2f);
            if (slot == 1) // 地突 (空中跳跃释放时以当前跳跃高度为基准释放；冰龙/华虎化铠觉醒为5连冰晶龙牙突/赤焰虎牙熔岩突！)
            {
                _mageCastHoldTicks[p.PlayerIndex] = 0;
                _mageCastHoldSlot[p.PlayerIndex] = 0;
                int spikeCount = fusionTheme > 0 ? 5 : 4;
                for (int k = 0; k < spikeCount; k++)
                {
                    float sx = Math.Clamp(p.Pos.X + p.Width * 0.5f + p.Facing * (52f + k * 48f), 40f, MathF.Min(WorldWidth, CurrentZoneMaxX) - 40f);
                    float spikeY = GetSurfaceYBelow(sx, castFootY);
                    EarthSpikes.Add(new EarthSpikeHazard
                    {
                        X = sx,
                        Y = spikeY,
                        DelayTicks = 2 + k * 3,
                        OwnerPlayerIndex = p.PlayerIndex,
                        MagSnapshot = st.Mag * lvMult,
                        CritSnapshot = st.CritRate,
                        Facing = p.Facing,
                        FusionTheme = fusionTheme,
                        FusionEvoForm = p.FusionEvoForm,
                        FusionStarLevel = p.FusionStarLevel
                    });
                }
            }
            else if (slot == 2) // 豪火柱 (释放期间原地定身、空中悬停滞空；宽幅喷涌火柱/冰龙柱/炎虎柱 V翼渐次喷薄！)
            {
                _mageCastHoldTicks[p.PlayerIndex] = 27;
                _mageCastHoldSlot[p.PlayerIndex] = 2;
                p.Vel = new Vec2(0f, 0f);
                p.JumpBufferTicks = 0;
                p.ComboBufferTicks = 0;

                float cx = p.Pos.X + p.Width * 0.5f;
                float centerSurfY = GetSurfaceYBelow(cx, castFootY);
                VisualEvents.Add(new CombatVisualEvent
                {
                    Kind = "fire_pillar_core",
                    X = cx,
                    Y = centerSurfY,
                    Radius = 92f,
                    Facing = p.Facing,
                    Text = fusionTag
                });
                foreach (var off in s_firePillarOffsets)
                {
                    float px = Math.Clamp(cx + off, 40f, MathF.Min(WorldWidth, CurrentZoneMaxX) - 40f);
                    float pillarY = GetSurfaceYBelow(px, castFootY);
                    bool isOuterWing = MathF.Abs(off) > 80f;
                    VisualEvents.Add(new CombatVisualEvent
                    {
                        Kind = "fire_pillar",
                        X = px,
                        Y = pillarY,
                        Radius = isOuterWing ? 84f : 62f,
                        Facing = off >= 0 ? 1 : -1,
                        Text = fusionTag
                    });
                    FirePillars.Add(new FirePillarHazard
                    {
                        X = px,
                        Y = pillarY,
                        CenterX = cx,
                        TicksLeft = 27,
                        OwnerPlayerIndex = p.PlayerIndex,
                        MagSnapshot = st.Mag * lvMult,
                        CritSnapshot = st.CritRate,
                        FusionTheme = fusionTheme,
                        FusionEvoForm = p.FusionEvoForm,
                        FusionStarLevel = p.FusionStarLevel
                    });
                }
                float blastRangeX = fusionTheme > 0 ? 184f : 172f;
                float initMult = (fusionTheme == 2 ? 1.12f : (fusionTheme == 1 ? 1.06f : 0.98f)) * lvMult;
                foreach (var e in Enemies)
                {
                    if (e.Dead || e.InvulnTicks > 0) continue;
                    float dx = e.Hurtbox.Center.X - cx;
                    if (MathF.Abs(dx) <= blastRangeX && MathF.Abs(e.Hurtbox.Center.Y - p.Hurtbox.Center.Y) <= 148f)
                    {
                        ApplyDamageToEnemy(p, st, e, true, initMult, isSkill: true);
                        if (!e.Dead)
                        {
                            if (fusionTheme == 1)
                            {
                                if (!e.IsBoss)
                                {
                                    e.FreezeTicks = Math.Max(e.FreezeTicks, 60);
                                    ApplyStatus(e.Statuses, StatusType.Freeze, 60);
                                }
                                else
                                {
                                    ApplyStatus(e.Statuses, StatusType.Slow, 135);
                                }
                            }
                            else
                            {
                                ApplyStatus(e.Statuses, StatusType.Burn, 180, MathF.Max(6f, st.Mag * 0.22f * lvMult), 30, p.PlayerIndex);
                                if (fusionTheme == 2)
                                    ApplyTigerBurnToEnemy(p, st, p.ActiveSpirit, e, addStacks: 2, overrideEvoForm: p.FusionEvoForm, overrideStarLevel: p.FusionStarLevel);
                            }
                        }
                        if (!e.SuperArmor && (fusionTheme != 1 || e.IsBoss))
                        {
                            e.Vel.X = (dx >= 0 ? 1f : -1f) * 7.2f;
                            e.Vel.Y = -4.2f;
                        }
                    }
                }
            }
            else if (slot == 3) // 闪现 (Instant warp blink + streak + invuln; cleanly cancels any active S2/S4 cast hold!)
            {
                _mageCastHoldTicks[p.PlayerIndex] = 0;
                _mageCastHoldSlot[p.PlayerIndex] = 0;
                int blinkDir = p.LastMoveInputX != 0 ? (p.LastMoveInputX > 0 ? 1 : -1) : (p.Facing >= 0 ? 1 : -1);
                float blinkMaxX = MathF.Min(WorldWidth, CurrentZoneMaxX) - p.Width - 16f;
                float destX = Math.Clamp(p.Pos.X + blinkDir * 230f, 16f, MathF.Max(16f, blinkMaxX));
                if (MathF.Abs(destX - p.Pos.X) < 16f)
                {
                    p.Mp = MathF.Min(p.MaxMp, p.Mp + mpCost);
                    p.SkillCooldowns[idx] = 0;
                    p.State = p.OnGround ? HfState.Idle : HfState.Fall;
                    if (CurrentTick - p.LastCastHintTick >= 24)
                    {
                        p.LastCastHintTick = CurrentTick;
                        VisualEvents.Add(new CombatVisualEvent { Kind = "miss", X = p.Pos.X + p.Width * 0.5f, Y = p.Pos.Y - 18f, Text = "前方边界受阻" });
                    }
                    return;
                }
                if (p.IsCharging || p.ChargeHoldTicks > 0)
                {
                    p.IsCharging = false;
                    p.ChargeProgress = 0f;
                    p.ChargeHoldTicks = 0;
                    p.ChargeFullFlashTicks = 0;
                    p.ChargeInterruptedLock = true;
                }
                p.Facing = blinkDir;
                float oldX = p.Pos.X + p.Width * 0.5f;
                float cy = p.Pos.Y + p.Height * 0.5f;
                bool wasGroundedBeforeBlink = p.OnGround;
                p.Pos.X = destX;
                p.Vel.Y = 0f;
                float destSurfY = GetSurfaceYBelow(p.Pos.X + p.Width * 0.5f, p.Pos.Y + p.Height);
                p.OnGround = wasGroundedBeforeBlink && MathF.Abs(destSurfY - (p.Pos.Y + p.Height)) <= 4f;
                p.InvulnTicks = Math.Max(p.InvulnTicks, 18);
                // 闪现同时激活法力护盾（持续2.5秒，内置3.5秒刷新间隔防止高CDR下100%无缝无敌）
                float newX = p.Pos.X + p.Width * 0.5f;
                if (CurrentTick >= _manaShieldIcd.GetValueOrDefault(p.PlayerIndex, 0))
                {
                    _manaShieldIcd[p.PlayerIndex] = CurrentTick + 210;
                    float shieldAmt = MathF.Min(st.MaxHp * 0.35f, st.MaxMp * (0.20f + 0.035f * skLv));
                    p.ManaShieldPool = MathF.Max(p.ManaShieldPool, shieldAmt);
                    _manaShieldTicks[p.PlayerIndex] = 150;
                    VisualEvents.Add(new CombatVisualEvent { Kind = "heal", X = newX, Y = p.Pos.Y - 18f, Text = $"法力护盾+{(int)shieldAmt}" });
                }
                VisualEvents.Add(new CombatVisualEvent { Kind = "blink", X = oldX, Y = cy, Radius = 50f, Facing = p.Facing, Text = fusionTag });
                VisualEvents.Add(new CombatVisualEvent { Kind = "blink", X = newX, Y = cy, Radius = 60f, Facing = p.Facing, Text = fusionTag });
                if (fusionTheme == 1)
                {
                    foreach (var e in Enemies)
                    {
                        if (e.Dead || e.InvulnTicks > 0) continue;
                        if (MathF.Abs(e.Hurtbox.Center.X - oldX) <= 98f && MathF.Abs(e.Hurtbox.Center.Y - cy) <= 105f)
                        {
                            ApplyDamageToEnemy(p, st, e, true, 0.58f * lvMult, isSkill: true);
                            if (!e.Dead)
                            {
                                if (!e.IsBoss)
                                {
                                    e.FreezeTicks = Math.Max(e.FreezeTicks, 48);
                                    ApplyStatus(e.Statuses, StatusType.Freeze, 48);
                                }
                                else
                                {
                                    ApplyStatus(e.Statuses, StatusType.Slow, 105);
                                }
                            }
                        }
                    }
                }
                else if (fusionTheme == 2)
                {
                    foreach (var e in Enemies)
                    {
                        if (e.Dead || e.InvulnTicks > 0) continue;
                        if (MathF.Abs(e.Hurtbox.Center.X - newX) <= 104f && MathF.Abs(e.Hurtbox.Center.Y - cy) <= 105f)
                        {
                            ApplyDamageToEnemy(p, st, e, true, 0.68f * lvMult, isSkill: true);
                            if (!e.Dead)
                                ApplyTigerBurnToEnemy(p, st, p.ActiveSpirit, e, addStacks: 2, overrideEvoForm: p.FusionEvoForm, overrideStarLevel: p.FusionStarLevel);
                            if (!e.SuperArmor)
                            {
                                float pushDir = e.Hurtbox.Center.X >= newX ? 1f : -1f;
                                e.Vel.X = pushDir * 5.6f;
                                e.Vel.Y = Math.Min(e.Vel.Y, -3.2f);
                            }
                        }
                    }
                }
            }
            else if (slot == 4) // 星轮 (原地定身/半空悬停凝聚星轮，待星轮法球向外散发完毕后解除悬停！)
            {
                _mageCastHoldTicks[p.PlayerIndex] = 22;
                _mageCastHoldSlot[p.PlayerIndex] = 4;
                p.Vel = new Vec2(0f, 0f);
                p.JumpBufferTicks = 0;
                p.ComboBufferTicks = 0;
                VisualEvents.Add(new CombatVisualEvent
                {
                    Kind = "star_summon",
                    X = p.Pos.X + p.Width * 0.5f,
                    Y = p.Pos.Y + p.Height * 0.5f,
                    Radius = 82f,
                    Facing = p.Facing,
                    Text = fusionTag
                });
                Orbs.SpawnOrbs(p, Math.Clamp(p.SkillLevels[3], 1, 5), lo.IsTwoHanded, st.Mag, st.CritRate);
            }
        }
        else if (p.Class == PlayerClass.Archer)
        {
            var rawBow = FindSharedItemByUuid(lo.LeftHandUuid);
            var bowIt = rawBow?.Category == WeaponCategory.Bow ? rawBow : null;
            var rawArr = FindSharedItemByUuid(lo.RightHandUuid);
            var arrIt = rawArr?.Category == WeaponCategory.Arrow ? rawArr : null;
            bool hasBow = bowIt != null;
            bool hasArrow = arrIt != null;
            int fusionTheme = p.IsPetFused ? (p.FusionPetLineId == "frost_dragon" ? 1 : (p.FusionPetLineId == "flame_tiger" ? 2 : 0)) : 0;
            string fusionTag = fusionTheme == 1 ? "frost_dragon" : (fusionTheme == 2 ? "flame_tiger" : "");
            float setSkillMult = st.AirTripleBonusSet ? 1.18f : 1.0f;

            if (slot == 1) // 穿云贯日箭 (有弓射出巨型螺旋破风重箭+额外穿透强击退；无弓持箭自动变为「执箭穿云刺」双段突进！)
            {
                _mageCastHoldTicks[p.PlayerIndex] = 0;
                _mageCastHoldSlot[p.PlayerIndex] = 0;
                if (!p.OnGround) p.Vel.Y = MathF.Min(p.Vel.Y, -1.2f);
                float s1LvMult = 1f + (skLv - 1) * 0.16f;
                if (skLv >= 3) p.SkillCooldowns[idx] = Math.Max(60, p.SkillCooldowns[idx] - (skLv >= 5 ? 14 : 7));
                if (hasBow)
                {
                    float rangeMult = Math.Clamp(st.BowRangeMult, 0.85f, 2.05f);
                    float spd = 19.5f * (1f + (rangeMult - 1f) * 0.45f);
                    int lvPierceBonus = (skLv >= 3 ? 1 : 0) + (skLv >= 5 ? 1 : 0);
                    int pCnt = (hasArrow ? Math.Max(1, st.ArrowPierceCount) + 4 + lvPierceBonus : 2) + (fusionTheme > 0 ? 1 : 0);
                    float dmgMult = (hasArrow ? 2.86f : 1.18f) * s1LvMult * setSkillMult;
                    string pStyle = !hasArrow
                        ? "archer_air_arrow"
                        : (fusionTheme == 1 ? "archer_frost_spiral" : (fusionTheme == 2 ? "archer_tiger_spiral" : "archer_spiral_arrow"));
                    float spawnX = p.Pos.X + p.Width * 0.5f + p.Facing * 16f;
                    float spawnY = p.Pos.Y + 23f;
                    float offGround = GroundY - (p.Pos.Y + p.Height);
                    bool hasSameElevTarget = false;
                    for (int ei = 0; ei < Enemies.Count; ei++)
                    {
                        var em = Enemies[ei];
                        if (!em.Dead && (em.Hurtbox.Center.X - spawnX) * p.Facing > 0f && MathF.Abs(em.Hurtbox.Center.Y - spawnY) <= 56f)
                        {
                            hasSameElevTarget = true;
                            break;
                        }
                    }
                    float s1Vy = 0f;
                    if (!hasSameElevTarget)
                    {
                        EnemyEntity? aimEm = null;
                        float bestScore = float.MaxValue;
                        float maxAimX = 560f * rangeMult;
                        for (int ei = 0; ei < Enemies.Count; ei++)
                        {
                            var em = Enemies[ei];
                            if (em.Dead) continue;
                            float fdx = (em.Hurtbox.Center.X - spawnX) * p.Facing;
                            if (fdx < 24f || fdx > maxAimX) continue;
                            float score = em.BossChannelTicks > 0 ? fdx * 0.15f : fdx;
                            if (score < bestScore) { bestScore = score; aimEm = em; }
                        }
                        if (aimEm != null)
                        {
                            float fdx = MathF.Max(36f, MathF.Abs(aimEm.Hurtbox.Center.X - spawnX));
                            float tTicks = fdx / MathF.Max(10f, spd);
                            s1Vy = Math.Clamp((aimEm.Hurtbox.Center.Y - spawnY) / tTicks, -3.2f, 4.6f);
                        }
                        else if (!p.OnGround && offGround > 50f)
                        {
                            s1Vy = 2.4f;
                        }
                    }
                    Projectiles.Add(new ProjectileEntity
                    {
                        Active = true,
                        OwnerPlayerIndex = p.PlayerIndex,
                        IsMagical = false,
                        IsPiercing = true,
                        PierceLeft = pCnt,
                        PiercesPlatforms = true,
                        FusionTheme = fusionTheme,
                        KnockbackOnHit = 7.6f,
                        Pos = new Vec2(p.Pos.X + p.Width * 0.5f + p.Facing * 16f, spawnY),
                        Vel = new Vec2(p.Facing * spd, s1Vy),
                        Radius = hasArrow ? 22f : 15f,
                        DamageMult = dmgMult,
                        MaxTravelDist = 560f * rangeMult,
                        LifeTicks = 95,
                        Style = pStyle
                    });
                    VisualEvents.Add(new CombatVisualEvent { Kind = hasArrow ? "archer_pierce_skill" : "archer_shot_muzzle", X = p.Pos.X + p.Width * 0.5f + p.Facing * 24f, Y = spawnY, Radius = hasArrow ? 58f : 32f, Facing = p.Facing, Text = pStyle });
                }
                else
                {
                    // 1 级无弓持箭(或空手)保底：「执箭穿云刺」向前突进双段穿刺（纯空手走体术踢击特效）！
                    p.Vel.X = p.Facing * 11.4f;
                    _runAttackTicks[p.PlayerIndex] = 14;
                    float lungeMult = (hasArrow ? 2.08f : 1.22f) * s1LvMult * setSkillMult;
                    float hxNear = p.Pos.X + p.Width * 0.5f + p.Facing * 42f;
                    float hxFar  = p.Pos.X + p.Width * 0.5f + p.Facing * 78f;
                    float hy = p.Pos.Y + 25f;
                    int h1 = DealMeleeAoe(p, st, hxNear, hy, 56f, lungeMult * 0.42f, knockbackX: 3.5f, isSkill: true, directionalPush: true, hitstopTicks: 1);
                    int h2 = DealMeleeAoe(p, st, hxFar,  hy, 86f, lungeMult * 0.62f, knockbackX: 7.2f, launchY: -3.6f, stunTicks: 32, isSkill: true, directionalPush: true, hitstopTicks: 2);
                    if (h1 + h2 > 0) p.HitstopTicks = Math.Max(p.HitstopTicks, 2);
                    if (hasArrow)
                        VisualEvents.Add(new CombatVisualEvent { Kind = "arrow_dagger_stab", X = hxFar, Y = hy, Radius = 88f, Facing = p.Facing, Text = string.IsNullOrEmpty(fusionTag) ? "pierce_skill" : fusionTag });
                    else
                        VisualEvents.Add(new CombatVisualEvent { Kind = "unarmed_strike", X = hxFar, Y = hy, Radius = 52f, Facing = p.Facing, Text = "ar_kick" });
                }
            }
            else if (slot == 2) // 聚风猎鹰矢 (射出金色猎鹰灵矢，穿透首排怪深入怪群核心掀起竖向狂风龙卷柱吸附聚怪并减速！)
            {
                _mageCastHoldTicks[p.PlayerIndex] = 0;
                _mageCastHoldSlot[p.PlayerIndex] = 0;
                if (!p.OnGround) p.Vel.Y = MathF.Min(p.Vel.Y, -1.0f);
                float rangeMult = Math.Clamp(st.BowRangeMult, 0.9f, 1.70f);
                float boltMult = (hasBow && hasArrow ? 1.34f : (hasArrow ? 0.72f : (hasBow ? 0.58f : 0.46f))) * lvMult * setSkillMult;
                float boltSpd = hasBow ? (15.2f * (1f + (rangeMult - 1f) * 0.28f)) : 12.6f;
                float fSpawnX = p.Pos.X + p.Width * 0.5f + p.Facing * 16f;
                float fSpawnY = p.Pos.Y + 22f;
                float maxFalconDist = hasBow ? (225f * rangeMult) : 145f;
                bool falconSameElev = false;
                for (int ei = 0; ei < Enemies.Count; ei++)
                {
                    var em = Enemies[ei];
                    if (!em.Dead && (em.Hurtbox.Center.X - fSpawnX) * p.Facing > 0f && MathF.Abs(em.Hurtbox.Center.X - fSpawnX) <= maxFalconDist + 65f && MathF.Abs(em.Hurtbox.Center.Y - fSpawnY) <= 58f)
                    {
                        falconSameElev = true;
                        break;
                    }
                }
                float falconVy = 0f;
                if (!falconSameElev)
                {
                    EnemyEntity? fTarget = null;
                    float bestF = float.MaxValue;
                    for (int ei = 0; ei < Enemies.Count; ei++)
                    {
                        var em = Enemies[ei];
                        if (em.Dead) continue;
                        float fdx = (em.Hurtbox.Center.X - fSpawnX) * p.Facing;
                        if (fdx < 20f || fdx > maxFalconDist + 115f) continue;
                        float score = em.BossChannelTicks > 0 ? fdx * 0.15f : fdx;
                        if (score < bestF) { bestF = score; fTarget = em; }
                    }
                    if (fTarget != null)
                    {
                        float fdx = MathF.Max(32f, MathF.Abs(fTarget.Hurtbox.Center.X - fSpawnX));
                        falconVy = Math.Clamp((fTarget.Hurtbox.Center.Y - fSpawnY) / MathF.Max(6f, fdx / boltSpd), -3.2f, 4.5f);
                    }
                }
                Projectiles.Add(new ProjectileEntity
                {
                    Active = true,
                    OwnerPlayerIndex = p.PlayerIndex,
                    IsMagical = false,
                    IsPiercing = true,
                    PierceLeft = 2,
                    PiercesPlatforms = true,
                    FusionTheme = fusionTheme,
                    SkillLvMult = lvMult * setSkillMult,
                    Pos = new Vec2(fSpawnX, fSpawnY),
                    Vel = new Vec2(p.Facing * boltSpd, falconVy),
                    Radius = 18f,
                    DamageMult = boltMult,
                    MaxTravelDist = hasBow ? (225f * rangeMult) : 145f,
                    LifeTicks = 60,
                    Style = "archer_falcon_bolt"
                });
                VisualEvents.Add(new CombatVisualEvent { Kind = "archer_falcon_cast", X = p.Pos.X + p.Width * 0.5f + p.Facing * 18f, Y = p.Pos.Y + 22f, Radius = 36f, Facing = p.Facing, Text = fusionTag });
            }
            else if (slot == 3) // 幻羽瞬步 (高速瞬闪穿怪/后撤拉扯+原地留下风羽残影+向身后回射3支减速封路羽箭！)
            {
                _mageCastHoldTicks[p.PlayerIndex] = 0;
                _mageCastHoldSlot[p.PlayerIndex] = 0;
                int oldFacing = _preMoveFacing.TryGetValue(p.PlayerIndex, out int pmf) ? pmf : (p.Facing >= 0 ? 1 : -1);
                int blinkDir = p.LastMoveInputX != 0 ? (p.LastMoveInputX > 0 ? 1 : -1) : (p.Facing >= 0 ? 1 : -1);
                float oldX = p.Pos.X + p.Width * 0.5f;
                float oldFootY = p.Pos.Y + p.Height;
                float cy = p.Pos.Y + p.Height * 0.5f;
                float blinkMaxX = MathF.Min(WorldWidth, CurrentZoneMaxX) - p.Width - 16f;
                float destX = Math.Clamp(p.Pos.X + blinkDir * 225f, 16f, MathF.Max(16f, blinkMaxX));
                bool cornerAutoReversed = false;
                if (MathF.Abs(destX - p.Pos.X) < 56f)
                {
                    bool cornerThreatNearby = false;
                    for (int ei = 0; ei < Enemies.Count; ei++)
                    {
                        if (!Enemies[ei].Dead && MathF.Abs(Enemies[ei].Hurtbox.Center.X - oldX) <= 220f)
                        {
                            cornerThreatNearby = true;
                            break;
                        }
                    }
                    if (cornerThreatNearby)
                    {
                        int escapeDir = -blinkDir;
                        float escapeDestX = Math.Clamp(p.Pos.X + escapeDir * 225f, 16f, MathF.Max(16f, blinkMaxX));
                        if (MathF.Abs(escapeDestX - p.Pos.X) >= 56f)
                        {
                            blinkDir = escapeDir;
                            destX = escapeDestX;
                            cornerAutoReversed = true;
                        }
                    }
                    if (MathF.Abs(destX - p.Pos.X) < 56f)
                    {
                        p.Mp = MathF.Min(p.MaxMp, p.Mp + mpCost);
                        p.SkillCooldowns[idx] = 0;
                        p.Facing = oldFacing;
                        p.State = p.OnGround ? HfState.Idle : HfState.Fall;
                        VisualEvents.Add(new CombatVisualEvent { Kind = "miss", X = p.Pos.X + p.Width * 0.5f, Y = p.Pos.Y - 18f, Text = "前方边界受阻" });
                        return;
                    }
                }
                // 反向风筝/墙角反跃朝向保护：若玩家原本面朝近处追兵后撤拉扯，或墙角受困自动反向翻出重围，落地后保持面对追兵以便无缝连射！
                bool kitingBackwardFromThreat = cornerAutoReversed;
                if (!kitingBackwardFromThreat && blinkDir == -oldFacing)
                {
                    for (int ei = 0; ei < Enemies.Count; ei++)
                    {
                        var em = Enemies[ei];
                        if (!em.Dead && (em.Hurtbox.Center.X - oldX) * oldFacing > -24f && MathF.Abs(em.Hurtbox.Center.X - oldX) <= 260f)
                        {
                            kitingBackwardFromThreat = true;
                            break;
                        }
                    }
                }
                p.Facing = cornerAutoReversed ? -blinkDir : (kitingBackwardFromThreat ? oldFacing : blinkDir);

                bool wasGroundedBeforeBlink = p.OnGround;
                p.Pos.X = destX;
                p.Vel.Y = 0f;
                float destSurfY = GetSurfaceYBelow(p.Pos.X + p.Width * 0.5f, p.Pos.Y + p.Height);
                p.OnGround = wasGroundedBeforeBlink && MathF.Abs(destSurfY - (p.Pos.Y + p.Height)) <= 4f;
                p.InvulnTicks = Math.Max(p.InvulnTicks, 20);
                float newX = p.Pos.X + p.Width * 0.5f;

                string mirTag = string.IsNullOrEmpty(fusionTag) ? "" : (p.FusionEvoForm >= 4 ? $"{fusionTag}_f4" : $"{fusionTag}_f3");
                VisualEvents.Add(new CombatVisualEvent { Kind = "archer_feather_mirage", X = oldX, Y = oldFootY, Radius = 58f, Facing = p.Facing, Text = mirTag });
                VisualEvents.Add(new CombatVisualEvent { Kind = "blink_streak", X = (oldX + newX) * 0.5f, Y = cy, Radius = MathF.Abs(newX - oldX), Facing = blinkDir, Text = string.IsNullOrEmpty(fusionTag) ? "archer" : fusionTag });

                // 回马封路三羽箭：从新身位朝身后原位斜向回射 3 支减速追猎羽箭阻截追兵！
                int vId = _nextVolleyGroupId++;
                _partingVolleyIds.Add(vId);
                float rangeScale = 1f + (Math.Clamp(st.BowRangeMult, 0.9f, 1.85f) - 1f) * 0.45f;
                float partMult = (hasBow && hasArrow ? 0.64f : (hasArrow ? 0.46f : (hasBow ? 0.34f : 0.26f))) * lvMult * setSkillMult;
                string partStyle = !hasArrow
                    ? "archer_air_arrow"
                    : (fusionTheme == 1 ? "archer_frost_arrow" : (fusionTheme == 2 ? "archer_tiger_arrow" : "archer_gale_arrow"));
                for (int bi = 0; bi < 3; bi++)
                {
                    Projectiles.Add(new ProjectileEntity
                    {
                        Active = true,
                        OwnerPlayerIndex = p.PlayerIndex,
                        IsMagical = false,
                        IsPiercing = true,
                        PierceLeft = 3 + (fusionTheme > 0 ? 1 : 0),
                        PiercesPlatforms = true,
                        VolleyGroupId = vId,
                        FusionTheme = fusionTheme,
                        KnockbackOnHit = 3.6f,
                        Pos = new Vec2(newX - blinkDir * 10f, cy - 4f + bi * 3f),
                        Vel = new Vec2(-blinkDir * 14.8f, s_partingBackVy[bi]),
                        Radius = 12f,
                        DamageMult = partMult,
                        MaxTravelDist = 270f * rangeScale,
                        LifeTicks = 48,
                        Style = partStyle
                    });
                }
            }
            else if (slot == 4) // 万箭天穹落 (半空悬停赋予16帧大招演出无敌，朝天满弦一射，100%穿透单向浮台直达底层地面！)
            {
                _mageCastHoldTicks[p.PlayerIndex] = 20;
                _mageCastHoldSlot[p.PlayerIndex] = 4;
                p.InvulnTicks = Math.Max(p.InvulnTicks, 24);
                p.Vel = new Vec2(0f, 0f);
                p.JumpBufferTicks = 0;
                p.ComboBufferTicks = 0;

                float heroCx = p.Pos.X + p.Width * 0.5f;
                float rainWidthBonus = 1f + (Math.Clamp(st.BowRangeMult, 1.0f, 1.85f) - 1f) * 0.25f;
                float zLimit = MathF.Max(180f, MathF.Min(WorldWidth, CurrentZoneMaxX) - 36f);
                float sStart = Math.Clamp(heroCx + p.Facing * 45f, 36f, zLimit);
                float sEnd   = Math.Clamp(heroCx + p.Facing * (335f * rainWidthBonus), 36f, zLimit);
                float rainMinX = MathF.Min(sStart, sEnd);
                float rainMaxX = MathF.Max(sStart, sEnd);
                if (rainMaxX - rainMinX < 210f)
                {
                    if (p.Facing > 0) rainMinX = MathF.Max(36f, rainMaxX - 250f);
                    else rainMaxX = MathF.Min(zLimit, rainMinX + 250f);
                }
                sStart = rainMinX;
                sEnd = rainMaxX;
                int totalBolts = 15 + skLv + (fusionTheme > 0 ? 3 : 0);
                float boltMult = (hasBow && hasArrow ? 0.86f : (hasArrow ? 0.50f : (hasBow ? 0.40f : 0.30f))) * lvMult * setSkillMult;

                ArrowRainStorms.Add(new ArrowRainStorm
                {
                    OwnerPlayerIndex = p.PlayerIndex,
                    StartX = MathF.Min(sStart, sEnd),
                    EndX = MathF.Max(sStart, sEnd),
                    SkyY = MathF.Max(16f, p.Pos.Y - 265f),
                    Facing = p.Facing,
                    TotalBolts = totalBolts,
                    SpawnedBolts = 0,
                    TickTimer = 0,
                    BoltDamageMult = boltMult,
                    FusionTheme = fusionTheme,
                    FusionEvoForm = p.FusionEvoForm,
                    FusionStarLevel = p.FusionStarLevel,
                    StormCastId = _nextArrowRainStormId++
                });

                VisualEvents.Add(new CombatVisualEvent
                {
                    Kind = "archer_sky_volley",
                    X = heroCx + p.Facing * 12f,
                    Y = p.Pos.Y + 14f,
                    Radius = 78f,
                    Facing = p.Facing,
                    Text = fusionTag
                });
            }
        }
        else
        {
            float castFootY = p.Pos.Y + p.Height;
            if (!p.OnGround && slot != 4) p.Vel.Y = MathF.Min(p.Vel.Y, -1.2f);
            if (slot == 1) // 重斩 (更远前方剑气斩击距离 220px + 空中保持跳跃高度斩击 + 眩晕非霸体敌人)
            {
                _whirlTicks[p.PlayerIndex] = 0;
                _dashTicks[p.PlayerIndex] = 0;
                _earthShatterPhase[p.PlayerIndex] = 0;
                _earthShatterHang[p.PlayerIndex] = 0;
                float hx = p.Pos.X + p.Width * 0.5f + p.Facing * 86f;
                float hy = p.Pos.Y + 26f;
                int hits = DealMeleeAoe(p, st, hx, hy, 134f, 2.25f * lvMult, knockbackX: 7.5f, launchY: -7.2f, stunTicks: 48, isSkill: true, directionalPush: true, hitstopTicks: 2);
                if (hits > 0) p.HitstopTicks = Math.Max(p.HitstopTicks, 2);
                VisualEvents.Add(new CombatVisualEvent { Kind = "heavy_slash", X = hx, Y = hy, Radius = 134f, Facing = p.Facing, Text = p.IsPetFused ? p.FusionPetLineId : "" });
            }
            else if (slot == 2) // 旋风斩 (释放期间原地定身旋转，空中释放时悬停滞空，结束后自然降落 + 霸体25%减伤 + 狂暴战意)
            {
                _dashTicks[p.PlayerIndex] = 0;
                _earthShatterPhase[p.PlayerIndex] = 0;
                _earthShatterHang[p.PlayerIndex] = 0;
                _whirlTicks[p.PlayerIndex] = 42 + skLv * 6;
                p.Vel = new Vec2(0f, 0f);
                p.JumpBufferTicks = 0;
                p.IsSprinting = false;
                ApplyStatus(p.Statuses, StatusType.Berserk, 150 + skLv * 12);
                VisualEvents.Add(new CombatVisualEvent { Kind = "crit", X = p.Pos.X + p.Width * 0.5f, Y = p.Pos.Y - 22f, Text = "狂暴战意!" });
            }
            else if (slot == 3) // 突刺 (每级稳定+1段穿透冲刺)
            {
                _whirlTicks[p.PlayerIndex] = 0;
                _earthShatterPhase[p.PlayerIndex] = 0;
                _earthShatterHang[p.PlayerIndex] = 0;
                _dashTicks[p.PlayerIndex] = 12 + skLv * 4;
                if (!p.OnGround) p.Vel.Y = 0f;
            }
            else if (slot == 4) // 崩山裂地斩 (幻影神兵巨剑劈地 + 4~5道推进熔金剑气裂地柱 + 眩晕 + 狂暴战意)
            {
                _whirlTicks[p.PlayerIndex] = 0;
                _dashTicks[p.PlayerIndex] = 0;
                if (p.LastMoveInputX != 0) p.Facing = p.LastMoveInputX;
                p.JumpBufferTicks = 0;
                ApplyStatus(p.Statuses, StatusType.Berserk, 165 + skLv * 15);
                if (!p.OnGround)
                {
                    // 空中释放：短暂凝结幻影巨剑后垂直重劈（保留单向浮台落点判定，可直接劈在浮台上并沿台面向前推进剑柱！）
                    p.IgnoreOneWayTicks = 0;
                    p.Vel = new Vec2(0f, 0f);
                    p.InvulnTicks = Math.Max(p.InvulnTicks, 12);
                    _earthShatterPhase[p.PlayerIndex] = 1;
                    _earthShatterHang[p.PlayerIndex] = 5;
                }
                else
                {
                    // 地面释放：紧凑利落的低空垫步跃劈（峰值仅约55px，绝不误跳上高处浮台），凝结巨剑重劈地面！
                    p.Vel.Y = -7.0f;
                    p.Vel.X = p.Facing * 4.1f;
                    p.OnGround = false;
                    p.CoyoteTicks = 0;
                    p.InvulnTicks = Math.Max(p.InvulnTicks, 14);
                    _earthShatterPhase[p.PlayerIndex] = 1;
                    _earthShatterHang[p.PlayerIndex] = 6;
                }
            }
        }
    }

    private int DealMeleeAoe(PlayerEntity p, StatBlock st, float cx, float cy, float radius, float mult, float knockbackX = 4.5f, float launchY = 0f, int stunTicks = 0, bool isSkill = false, bool directionalPush = false, int hitstopTicks = 0, bool isMagical = false)
    {
        int hitCount = 0;
        float maxVert = radius >= 220f ? 118f : (radius * 0.85f + 22f);
        for (int i = 0; i < Enemies.Count; i++)
        {
            var e = Enemies[i];
            if (e.Dead || e.InvulnTicks > 0) continue;
            if (MathF.Abs(e.Hurtbox.Center.Y - cy) > maxVert + e.Height * 0.45f) continue;
            if ((e.Hurtbox.Center - new Vec2(cx, cy)).Length() <= radius + e.Width * 0.45f)
            {
                hitCount++;
                ApplyDamageToEnemy(p, st, e, isMagical, mult, isSkill: isSkill);
                if (hitstopTicks > 0)
                {
                    p.HitstopTicks = Math.Max(p.HitstopTicks, hitstopTicks);
                    if (!e.Dead) e.HitstopTicks = Math.Max(e.HitstopTicks, p.HitstopTicks);
                }
                if (!e.SuperArmor)
                {
                    float dir = directionalPush ? p.Facing : (e.Hurtbox.Center.X >= cx ? 1f : -1f);
                    e.Vel.X = (directionalPush ? dir : (MathF.Abs(e.Hurtbox.Center.X - cx) < 12f ? p.Facing : dir)) * knockbackX;
                    if (launchY < 0f) e.Vel.Y = Math.Min(e.Vel.Y, launchY);
                    e.HitstunTicks = Math.Max(e.HitstunTicks, 14);
                    if (stunTicks > 0 && !e.IsBoss)
                    {
                        ApplyStatus(e.Statuses, StatusType.Stun, stunTicks);
                        VisualEvents.Add(new CombatVisualEvent { Kind = "miss", X = e.Hurtbox.Center.X, Y = e.Pos.Y - 22f, Text = "眩晕!" });
                    }
                }
            }
        }
        return hitCount;
    }

    private readonly StatBlock _enemyDefScratch = new() { Eva = 0f };

    public void ApplyDamageToEnemy(PlayerEntity caster, StatBlock atkStats, EnemyEntity target, bool isMagical, float mult, bool isSkill = false, bool isProc = false, bool isProjectile = false)
    {
        _enemyDefScratch.Def = target.Def;
        _enemyDefScratch.Eva = 0f;
        var defStats = _enemyDefScratch;
        float dummyShield = 0f;
        float casterHpRef = caster.State == HfState.Dead ? 0f : caster.Hp;
        float effectiveMult = target.ArmorBreakTicks > 0 ? mult * 1.35f : mult;
        bool isDirectBasic = !isSkill && !isProc;
        if (isSkill)
        {
            target.BasicHitStreak = 0;
            target.MobGritTicks = 0;
            target.BossBasicHitCounter = 0;
        }
        else if (isDirectBasic)
        {
            target.BasicHitStreak = target.BasicHitWindowTicks > 0 ? (target.BasicHitStreak + 1) : 1;
            target.BasicHitWindowTicks = 88;
            if (!target.IsBoss && target.BasicHitStreak >= 3)
                target.MobGritTicks = Math.Max(target.MobGritTicks, 68);
            if (target.IsBoss && target.SuperArmor && target.ArmorBreakTicks <= 0)
                target.BossBasicHitCounter++;

            bool frontalHit = (caster.Hurtbox.Center.X - target.Hurtbox.Center.X) * target.Facing >= -8f;
            if (!target.IsBoss && frontalHit && target.BasicHitStreak >= 2 && target.VisualKind is MobVisualKind.Golem or MobVisualKind.Treant)
                effectiveMult *= 0.68f;
            else if (target.IsBoss && target.SuperArmor && target.ArmorBreakTicks <= 0 && target.BossBasicHitCounter >= 4 &&
                     (frontalHit || target.BossKind != BossKind.StoneGolem))
                effectiveMult *= 0.58f;
        }
        // 赤焰华虎专属灼烧减抗：处于虎焰灼烧中的敌人受到老虎主人的角色本体攻击（普攻/技能/法球）时，抵抗力 -30%（即承受 1.30x 伤害）！
        bool isHeroAttack = !isProc || isSkill;
        bool hasOwnerTigerBurn = target.HasTigerBurnFrom(caster.PlayerIndex);
        bool targetChilled = HasChillStatus(target.Statuses);
        bool fusedFrostShatter = isHeroAttack && targetChilled && caster.IsPetFused && caster.FusionPetLineId == "frost_dragon";
        bool companionFrostShatter = isHeroAttack && targetChilled && !fusedFrostShatter &&
            caster.ActiveSpirit != null && caster.ActiveSpirit.DownedTicks <= 0 &&
            caster.ActiveSpirit.LineId == "frost_dragon" && caster.ActiveSpirit.EvolutionForm >= 3;
        float elementResistMult = (isHeroAttack && hasOwnerTigerBurn) ? 1.30f : (fusedFrostShatter ? 1.20f : (companionFrostShatter ? 1.12f : 1.0f));
        var effAtkStats = atkStats;
        if (atkStats.LifeSteal > 0f && caster.EquipLifeStealIcdTicks > 0)
        {
            CopyStats(atkStats, _scratchStats);
            _scratchStats.LifeSteal = 0f;
            effAtkStats = _scratchStats;
        }
        var res = Combat.ResolveHit(effAtkStats, defStats, isMagical, effectiveMult, elementResistMult, false, ref dummyShield, ref target.Hp, ref casterHpRef, caster.MaxHp);
        _lastHitWasCrit = !res.Missed && res.IsCrit;
        if (res.LifestealHealed > 0)
            caster.EquipLifeStealIcdTicks = 10;
        // Active Pet Fusion Elemental On-Hit Empowerment (Frost-Dragon chill Slow / Flame-Tiger 3-stack 10s IsTigerBurn -30% resist)
        if (!isProc && !res.Missed && caster.IsPetFused && !target.Dead)
        {
            if (caster.FusionPetLineId == "frost_dragon")
            {
                ApplyStatus(target.Statuses, StatusType.Slow, caster.FusionEvoForm >= 4 ? 105 : 90);
            }
            else if (caster.FusionPetLineId == "flame_tiger")
            {
                ApplyTigerBurnToEnemy(caster, atkStats, caster.ActiveSpirit, target,
                    addStacks: caster.FusionEvoForm >= 4 ? 2 : 1,
                    overrideEvoForm: caster.FusionEvoForm,
                    overrideStarLevel: caster.FusionStarLevel);
                hasOwnerTigerBurn = true;
            }
        }
        if (caster.State != HfState.Dead)
        {
            caster.Hp = casterHpRef;
            // 嗜血药水 + 华虎化铠(8%/12%全能吸血) + 4阶焚天炎皇虎 8秒【虎魄嗜血】(12%，配嗜血药水触发+6%共鸣) + 攻击灼烧敌人额外 +3% 吸血！
            bool hasBurnOnTarget = target.HasAnyBurn;
            bool tigerFusedVamp = caster.IsPetFused && caster.FusionPetLineId == "flame_tiger";
            bool tigerEligible = hasOwnerTigerBurn || tigerFusedVamp || caster.TigerVampTicks > 0 ||
                (caster.ActiveSpirit != null && caster.ActiveSpirit.DownedTicks <= 0 && caster.ActiveSpirit.LineId == "flame_tiger");
            float effVampPct = caster.GetActiveOmnivampPct(hasBurnOnTarget, tigerEligible);
            bool sameTickUpgrade = caster.BuffVampIcdTicks > 0 && caster.LastVampHealTick == CurrentTick;
            if (!isProc && !res.Missed && res.FinalHpDamage > 0 && effVampPct > 0.001f
                && (caster.BuffVampIcdTicks <= 0 || sameTickUpgrade) && caster.Hp < caster.MaxHp - 0.5f)
            {
                var liveCasterSt = GetPlayerStats(caster);
                float offStat = isMagical ? liveCasterSt.Mag : liveCasterSt.Atk;
                float maxHpCapPct = (caster.TigerVampTicks > 0 || (hasBurnOnTarget && tigerEligible))
                    ? Math.Clamp(0.08f + MathF.Max(0f, effVampPct - 0.12f) * 0.60f, 0.08f, 0.18f)
                    : 0.08f;
                float rawVamp = MathF.Min(caster.MaxHp * maxHpCapPct, offStat * effVampPct);
                int vampHeal = Math.Max(1, (int)MathF.Round(rawVamp));
                int deltaTarget = sameTickUpgrade ? Math.Max(0, vampHeal - caster.LastVampHealTargetValue) : vampHeal;
                float gained = MathF.Min(caster.MaxHp - caster.Hp, deltaTarget);
                if (gained >= 0.5f)
                {
                    caster.Hp += gained;
                    caster.BuffVampIcdTicks = 15; // 0.25s ICD prevents multi-hit AoE instant full heal
                    caster.BuffVampPulseTicks = 16; // Subtle crimson eye glint boost
                    caster.LastVampHealTick = CurrentTick;
                    caster.LastVampHealTargetValue = sameTickUpgrade ? Math.Max(caster.LastVampHealTargetValue, vampHeal) : vampHeal;
                    VisualEvents.Add(new CombatVisualEvent
                    {
                        Kind = "heal",
                        X = caster.Pos.X + caster.Width * 0.5f,
                        Y = caster.Pos.Y - 10f,
                        Text = $"嗜血+{(int)MathF.Round(gained)}"
                    });
                }
            }
        }
        if (!res.Missed)
        {
            target.HitFlashTicks = 10;
            if (!target.IsBoss)
            {
                target.MobProvokedTicks = 360;
                target.AggroTargetPlayerIndex = caster.PlayerIndex;
            }
            float atkOriginX = (isProc && !isSkill && caster.ActiveSpirit != null && caster.ActiveSpirit.DownedTicks <= 0)
                ? caster.ActiveSpirit.Pos.X
                : caster.Hurtbox.Center.X;
            float hitDir = target.Hurtbox.Center.X >= atkOriginX ? 1f : -1f;
            target.HurtDir = hitDir >= 0f ? 1 : -1;
            int recoilDur = target.IsBoss ? (target.ArmorBreakTicks > 0 ? 22 : 14) : (mult >= 1.35f ? 20 : 16);
            target.HurtRecoilTicks = Math.Max(target.HurtRecoilTicks, recoilDur);
            bool resistBasicStun = !target.IsBoss && !isSkill && (target.MobGritTicks > 0 ||
                (target.MobAttackWindupTicks > 0 && mult < 1.15f && target.VisualKind is MobVisualKind.Golem or MobVisualKind.Treant));
            if (!target.SuperArmor && !resistBasicStun)
            {
                float kb = mult >= 1.35f ? 5.8f : 3.2f;
                target.Vel.X = hitDir * kb;
                float surfY = GetSurfaceYBelow(target.Hurtbox.Center.X, target.Pos.Y + target.Height);
                if (target.Pos.Y + target.Height >= surfY - 3f) target.Vel.Y = MathF.Min(target.Vel.Y, mult >= 1.35f ? -3.8f : -2.4f);
                target.HitstunTicks = Math.Max(target.HitstunTicks, mult >= 1.35f ? 18 : 13);
                target.MobAttackWindupTicks = 0;
            }
            else if (target.IsBoss && !target.Dead && target.SuperArmor && target.ArmorBreakTicks <= 0 &&
                     isDirectBasic && target.BossBasicHitCounter >= 4 && target.BossCounterCdTicks <= 0 &&
                     target.BossSlamWarnTicks <= 0 && target.BossCastWindupTicks <= 0 && target.BossBlinkWarnTicks <= 0 && target.BossChannelTicks <= 0)
            {
                TriggerBossAntiBasicCounter(target, caster);
            }
            // 霸体状态下不可打断；非霸体引导被打断时附加 3 秒破防虚弱 (+35% 易伤，破防期间维持无霸体受击硬直)
            if (target.BossChannelTicks > 0 && !target.SuperArmor)
            {
                target.BossChannelTicks = 0;
                target.HitstunTicks = 28;
                target.BossSkillCdTicks = 135;
                target.BossHealChannelCdTicks = Math.Max(target.BossHealChannelCdTicks, 420);
                target.ArmorBreakTicks = 180;
                target.ArmorBreakMaxTicks = 180;
                VisualEvents.Add(new CombatVisualEvent { Kind = "crit", X = target.Hurtbox.Center.X, Y = target.Pos.Y - 30f, Text = "打断破防!" });
            }
            VisualEvents.Add(new CombatVisualEvent
            {
                Kind = "hit_spark",
                X = target.Hurtbox.Center.X + Rng.Range(-8, 8),
                Y = target.Hurtbox.Center.Y + Rng.Range(-10, 6),
                Radius = res.IsCrit ? 54f : 36f,
                Facing = hitDir >= 0 ? 1 : -1
            });
        }
        if (res.Missed)
        {
            VisualEvents.Add(new CombatVisualEvent { Kind = "miss", X = target.Hurtbox.Center.X, Y = target.Pos.Y - 6, Text = "MISS" });
        }
        else
        {
            VisualEvents.Add(new CombatVisualEvent
            {
                Kind = res.IsCrit ? "crit" : "dmg",
                X = target.Hurtbox.Center.X + Rng.Range(-10, 10),
                Y = target.Pos.Y - 12,
                Text = $"{res.FinalHpDamage}"
            });
            bool qualifiesForPoise = mult >= 0.60f || (isProjectile && caster.Class == PlayerClass.Archer && mult >= 0.52f);
            if (target.IsBoss && target.SuperArmor && target.ArmorBreakTicks <= 0 && target.BossPoiseImmunityTicks <= 0 && isSkill && qualifiesForPoise && !target.Dead)
            {
                int lastPT = _lastPoiseTick.GetValueOrDefault(caster.PlayerIndex, -999);
                if (CurrentTick - lastPT >= 12)
                {
                    _lastPoiseTick[caster.PlayerIndex] = CurrentTick;
                    float poiseAdd = (mult >= 1.85f ? 52f : (mult >= 1.25f ? 35f : 26f)) * (Players.Count >= 2 ? 0.78f : 1.0f);
                    target.BossPoiseIdleTicks = 0;
                    target.BossPoise = MathF.Min(100f, target.BossPoise + poiseAdd);
                    if (target.BossPoise >= 100f)
                    {
                        target.BossPoise = 0f;
                        target.SuperArmor = false;
                        if (target.BossBlinkWarnTicks > 0 || target.BossSlamWarnTicks > 0 || target.BossCastWindupTicks > 0)
                        {
                            target.BossBlinkWarnTicks = 0;
                            target.BossBlinkTargetY = 0f;
                            target.BossSlamWarnTicks = 0;
                            target.BossCastWindupTicks = 0;
                            target.BossPendingSkillCode = 0;
                            target.BossSkillCdTicks = Math.Max(target.BossSkillCdTicks, 90);
                            ClearEnemyProjectiles(windupOnly: true);
                        }
                        target.BossPostCastHoldTicks = 0;
                        if (target.BossChannelTicks > 0)
                        {
                            target.BossChannelTicks = 0;
                            target.BossSkillCdTicks = Math.Max(target.BossSkillCdTicks, 135);
                            target.BossHealChannelCdTicks = Math.Max(target.BossHealChannelCdTicks, 420);
                        }
                        target.ArmorBreakMaxTicks = 150;
                        target.ArmorBreakTicks = Math.Max(target.ArmorBreakTicks, 150);
                        target.HitstunTicks = Math.Max(target.HitstunTicks, 26);
                        VisualEvents.Add(new CombatVisualEvent { Kind = "poise_break", X = target.Hurtbox.Center.X, Y = target.Hurtbox.Center.Y, Radius = 96f, Facing = caster.Facing });
                        VisualEvents.Add(new CombatVisualEvent { Kind = "crit", X = target.Hurtbox.Center.X, Y = target.Pos.Y - 34f, Text = "霸体击破!" });
                    }
                }
            }
            bool inMultiHit = _whirlTicks.GetValueOrDefault(caster.PlayerIndex, 0) > 0 || _dashTicks.GetValueOrDefault(caster.PlayerIndex, 0) > 0;
            if (!isMagical && !inMultiHit && (res.IsCrit || mult >= 1.4f))
            {
                int hs = mult >= 2.6f ? 3 : 2;
                if (!isProjectile)
                    caster.HitstopTicks = Math.Max(caster.HitstopTicks, hs);
                if (!target.Dead && target.HitstopIcdTicks <= 0)
                {
                    target.HitstopTicks = Math.Max(target.HitstopTicks, hs);
                    if (isProjectile || target.IsBoss)
                        target.HitstopIcdTicks = target.IsBoss ? 14 : 8;
                }
            }
            // 活跃战斗化铠周转反馈：本体有效命中缩减 22 帧化铠冷却（内置 20 帧 ICD 防多段箭雨瞬间刷满）
            if (!isProc && !caster.IsPetFusionBusy && caster.FusionCooldownTicks > 0 &&
                CurrentTick >= _fusionHitCdReduceIcd.GetValueOrDefault(caster.PlayerIndex, 0))
            {
                _fusionHitCdReduceIcd[caster.PlayerIndex] = CurrentTick + 20;
                caster.FusionCooldownTicks = Math.Max(0, caster.FusionCooldownTicks - 22);
            }
            if (!isProc) TriggerGearCombatProcs(caster, atkStats, target, isMagical, mult, res.FinalHpDamage, res.IsCrit, isSkill);
        }
        if (target.Hp <= 0f && !target.Dead)
        {
            OnEnemyKilled(caster, target);
        }
    }

    private bool CheckAndArmProcIcd(int playerIndex, string tag, int icdTicks)
    {
        string key = $"{playerIndex}_{tag}";
        if (CurrentTick < _godProcIcd.GetValueOrDefault(key, 0)) return false;
        _godProcIcd[key] = CurrentTick + icdTicks;
        return true;
    }

    private ItemInstance? FindSharedItemByUuid(string? uuid)
    {
        if (string.IsNullOrEmpty(uuid)) return null;
        for (int i = 0; i < SharedInventory.Count; i++)
            if (SharedInventory[i].Uuid == uuid) return SharedInventory[i];
        return null;
    }

    private void TriggerGearCombatProcs(PlayerEntity caster, StatBlock atkStats, EnemyEntity target, bool isMagical, float mult, int dmgDealt, bool isCrit, bool isSkill = false)
    {
        if (dmgDealt <= 0) return;
        int skCnt = 0, bsCnt = 0, bmCnt = 0, fmCnt = 0, bsvCnt = 0;
        void AddSet(string? sid)
        {
            if (string.IsNullOrEmpty(sid)) return;
            switch (sid)
            {
                case "sky_knight": skCnt++; break;
                case "blood_shadow": bsCnt++; break;
                case "blazing_mage": bmCnt++; break;
                case "frost_mystic": fmCnt++; break;
                case "beast_sovereign": bsvCnt++; break;
            }
        }

        var activeLo = caster.Loadouts[Math.Clamp(caster.ActiveLoadoutIndex, 0, caster.Loadouts.Length - 1)];
        string? mainWpUuid = activeLo.IsTwoHanded ? activeLo.TwoHandUuid : activeLo.RightHandUuid;
        ItemInstance? mainWeapon = FindSharedItemByUuid(mainWpUuid);
        ItemInstance? offWeapon = (!activeLo.IsTwoHanded && !string.IsNullOrEmpty(activeLo.LeftHandUuid)) ? FindSharedItemByUuid(activeLo.LeftHandUuid) : null;
        AddSet(mainWeapon?.SetId);
        AddSet(offWeapon?.SetId);

        foreach (var kv in caster.EquippedGear)
        {
            if (kv.Key == EquipSlot.Weapon || string.IsNullOrEmpty(kv.Value)) continue;
            var it = FindSharedItemByUuid(kv.Value);
            if (it != null) AddSet(it.SetId);
        }

        // 4pc blood_shadow: crit rend +18% bonus damage & lifesteal (12t ICD)
        if (isCrit && bsCnt >= 4 && !target.Dead && CheckAndArmProcIcd(caster.PlayerIndex, "set_blood_shadow", 12))
        {
            int rend = Math.Max(4, (int)MathF.Round(dmgDealt * 0.18f));
            target.Hp -= rend;
            caster.Hp = MathF.Min(caster.MaxHp, caster.Hp + Math.Max(2f, rend * 0.25f));
            VisualEvents.Add(new CombatVisualEvent { Kind = "crit", X = target.Hurtbox.Center.X, Y = target.Pos.Y - 26, Text = $"血影撕裂+{rend}" });
        }

        // 4pc blazing_mage: magical skill hit burns target & splashes 25% burn AoE (18t ICD prevents quadratic multi-hit cascade!)
        if (isMagical && isSkill && bmCnt >= 4 && CheckAndArmProcIcd(caster.PlayerIndex, "set_blazing_mage", 18))
        {
            int burn = Math.Max(5, (int)MathF.Round(dmgDealt * 0.25f));
            if (!target.Dead) ApplyStatus(target.Statuses, StatusType.Burn, 150, MathF.Max(5f, burn * 0.45f), 30, caster.PlayerIndex);
            for (int ei = 0; ei < Enemies.Count; ei++)
            {
                var other = Enemies[ei];
                if (other == target || other.Dead) continue;
                if (MathF.Abs(other.Hurtbox.Center.X - target.Hurtbox.Center.X) <= 130f && MathF.Abs(other.Hurtbox.Center.Y - target.Hurtbox.Center.Y) <= 96f)
                {
                    other.Hp -= burn;
                    other.HitFlashTicks = 6;
                    ApplyStatus(other.Statuses, StatusType.Burn, 150, MathF.Max(5f, burn * 0.45f), 30, caster.PlayerIndex);
                    VisualEvents.Add(new CombatVisualEvent { Kind = "dmg", X = other.Hurtbox.Center.X, Y = other.Pos.Y - 14, Text = $"炽焰灼烧{burn}" });
                    if (other.Hp <= 0f && !other.Dead) OnEnemyKilled(caster, other);
                }
            }
        }

        // 4pc frost_mystic: apply actual Slow status & deal +18% shatter bonus on chilled/hitstunned targets (15t ICD)
        if (fmCnt >= 4 && !target.Dead)
        {
            bool wasChilled = target.HitstunTicks > 0 || target.FreezeTicks > 0;
            if (!wasChilled)
            {
                for (int si = 0; si < target.Statuses.Count; si++)
                {
                    if (target.Statuses[si].Type is StatusType.Slow or StatusType.Freeze) { wasChilled = true; break; }
                }
            }
            ApplyStatus(target.Statuses, StatusType.Slow, 90);
            target.Vel.X *= 0.68f;
            if (wasChilled && CheckAndArmProcIcd(caster.PlayerIndex, "set_frost_mystic", 15))
            {
                int bonus = Math.Max(4, (int)MathF.Round(dmgDealt * 0.18f));
                target.Hp -= bonus;
                VisualEvents.Add(new CombatVisualEvent { Kind = "crit", X = target.Hurtbox.Center.X, Y = target.Pos.Y - 24, Text = $"寒霜碎冰+{bonus}" });
            }
        }

        // 4pc sky_knight: heavy hit shockwave shield bolster (24t ICD)
        if (mult >= 1.20f && skCnt >= 4 && CheckAndArmProcIcd(caster.PlayerIndex, "set_sky_knight", 24))
        {
            float shieldHeal = Math.Max(6f, caster.MaxHp * 0.03f + atkStats.Def * 0.14f);
            caster.Hp = MathF.Min(caster.MaxHp, caster.Hp + shieldHeal);
            VisualEvents.Add(new CombatVisualEvent { Kind = "heal", X = caster.Pos.X + caster.Width * 0.5f, Y = caster.Pos.Y - 14, Text = $"苍穹护盾+{(int)shieldHeal}" });
        }

        // Legend Off-hand Banner passive (imperial_banner)
        if (offWeapon?.GodPassiveId == "imperial_banner" && !target.Dead && CheckAndArmProcIcd(caster.PlayerIndex, "imperial_banner", 180))
        {
            float bannerInfMult = 1f + Math.Clamp(offWeapon.InfuseLevel - 1, 0, 4) * 0.10f;
            int bDmg = Math.Max(6, (int)MathF.Round(dmgDealt * 0.15f * bannerInfMult));
            target.Hp -= bDmg;
            target.HitFlashTicks = Math.Max(target.HitFlashTicks, 5);
            for (int ai = 0; ai < Players.Count; ai++)
            {
                var ally = Players[ai];
                if (ally.State == HfState.Dead) continue;
                if (ally.PlayerIndex != caster.PlayerIndex)
                    ally.Hp = MathF.Min(ally.MaxHp, ally.Hp + ally.MaxHp * 0.025f);
                if (ally.ActiveSpirit != null && ally.ActiveSpirit.DownedTicks <= 0)
                    ally.ActiveSpirit.Hp = MathF.Min(ally.ActiveSpirit.MaxHp, ally.ActiveSpirit.Hp + ally.ActiveSpirit.MaxHp * 0.05f);
            }
            VisualEvents.Add(new CombatVisualEvent { Kind = "god_banner", X = caster.Hurtbox.Center.X, Y = caster.Pos.Y + caster.Height, Radius = 88f, Facing = caster.Facing });
            VisualEvents.Add(new CombatVisualEvent { Kind = "crit", X = target.Hurtbox.Center.X, Y = target.Pos.Y - 28f, Text = $"帝王鼓舞+{bDmg}" });
        }

        // 4pc beast_sovereign: coordinated pet spirit strike bonus (15t ICD)
        if (bsvCnt >= 4 && !target.Dead && caster.ActiveSpirit != null && caster.ActiveSpirit.DownedTicks <= 0 &&
            CheckAndArmProcIcd(caster.PlayerIndex, "set_beast_sovereign", 24))
        {
            int petBonus = Math.Max(4, (int)MathF.Round(dmgDealt * 0.15f));
            target.Hp -= petBonus;
            VisualEvents.Add(new CombatVisualEvent { Kind = "crit", X = target.Hurtbox.Center.X, Y = target.Pos.Y - 22, Text = $"灵兽共鸣+{petBonus}" });
        }

        // God-Weapon Signature Passive Triggers (evaluates both main-hand and off-hand independently without shadowing)
        int pi = Math.Clamp(caster.PlayerIndex, 0, _godHitCounters.Length - 1);
        if ((mainWeapon != null && mainWeapon.IsGodWeapon && !string.IsNullOrEmpty(mainWeapon.GodPassiveId)) ||
            (offWeapon != null && offWeapon.IsGodWeapon && !string.IsNullOrEmpty(offWeapon.GodPassiveId)))
        {
            _godHitCounters[pi]++;
        }
        int hc = _godHitCounters[pi];
        for (int gSlot = 0; gSlot < 2; gSlot++)
        {
            var godSource = gSlot == 0 ? mainWeapon : offWeapon;
            if (godSource == null || !godSource.IsGodWeapon || string.IsNullOrEmpty(godSource.GodPassiveId)) continue;
            if (gSlot == 1 && mainWeapon != null && godSource.Uuid == mainWeapon.Uuid) continue;
            float cx = caster.Pos.X + caster.Width * 0.5f;
            float cy = caster.Pos.Y + caster.Height * 0.45f;
            float tx = target.Hurtbox.Center.X;
            float ty = target.Hurtbox.Center.Y;
            float infMult = 1f + Math.Clamp(godSource.InfuseLevel - 1, 0, 4) * 0.10f;

            switch (godSource.GodPassiveId)
            {
                case "holy_wave":
                case "excalibur_holy":
                    if (hc % 3 == 0 && CheckAndArmProcIcd(caster.PlayerIndex, "holy_wave", 16))
                    {
                        int waveDmg = Math.Max(10, (int)MathF.Round(MathF.Max(dmgDealt, atkStats.Atk) * 0.38f * infMult));
                        VisualEvents.Add(new CombatVisualEvent { Kind = "god_holy_wave", X = cx + caster.Facing * 28f, Y = cy, Radius = 190f, Facing = caster.Facing });
                        for (int ei = 0; ei < Enemies.Count; ei++)
                        {
                            var foe = Enemies[ei];
                            if (foe.Dead) continue;
                            float dx = (foe.Hurtbox.Center.X - cx) * caster.Facing;
                            if (dx >= -20f && dx <= 210f && MathF.Abs(foe.Hurtbox.Center.Y - cy) <= 72f)
                            {
                                foe.Hp -= waveDmg;
                                foe.HitFlashTicks = 6;
                                VisualEvents.Add(new CombatVisualEvent { Kind = "crit", X = foe.Hurtbox.Center.X, Y = foe.Pos.Y - 36, Text = $"圣光剑气+{waveDmg}" });
                                if (foe.Hp <= 0f && !foe.Dead) OnEnemyKilled(caster, foe);
                            }
                        }
                    }
                    break;

                case "dragon_flame":
                case "phoenix_flame":
                    if ((mult >= 1.15f || hc % 3 == 0) && CheckAndArmProcIcd(caster.PlayerIndex, "dragon_flame", 20))
                    {
                        int flameDmg = Math.Max(12, (int)MathF.Round(MathF.Max(dmgDealt, atkStats.Atk) * 0.30f * infMult));
                        VisualEvents.Add(new CombatVisualEvent { Kind = "god_dragon_flame", X = tx, Y = ty, Radius = 135f, Facing = caster.Facing });
                        for (int ei = 0; ei < Enemies.Count; ei++)
                        {
                            var foe = Enemies[ei];
                            if (foe.Dead) continue;
                            if (MathF.Abs(foe.Hurtbox.Center.X - tx) <= 135f && MathF.Abs(foe.Hurtbox.Center.Y - ty) <= 96f)
                            {
                                foe.Hp -= flameDmg;
                                foe.HitFlashTicks = 6;
                                VisualEvents.Add(new CombatVisualEvent { Kind = "crit", X = foe.Hurtbox.Center.X, Y = foe.Pos.Y - 36, Text = $"龙炎冲击+{flameDmg}" });
                                if (foe.Hp <= 0f && !foe.Dead) OnEnemyKilled(caster, foe);
                            }
                        }
                    }
                    break;

                case "shadow_rend":
                case "sun_dual":
                    if ((isCrit || hc % 3 == 0) && CheckAndArmProcIcd(caster.PlayerIndex, "shadow_rend", 10))
                    {
                        int rendDmg = Math.Max(8, (int)MathF.Round(dmgDealt * 0.26f * infMult));
                        if (!target.Dead) target.Hp -= rendDmg;
                        float healAmt = Math.Max(4f, caster.MaxHp * 0.03f);
                        caster.Hp = MathF.Min(caster.MaxHp, caster.Hp + healAmt);
                        VisualEvents.Add(new CombatVisualEvent { Kind = "god_shadow_rend", X = tx, Y = ty, Radius = 54f, Facing = caster.Facing });
                        VisualEvents.Add(new CombatVisualEvent { Kind = "crit", X = tx, Y = target.Pos.Y - 36, Text = $"血影撕裂+{rendDmg}" });
                        VisualEvents.Add(new CombatVisualEvent { Kind = "heal", X = cx, Y = caster.Pos.Y - 12, Text = $"+{(int)healAmt}" });
                    }
                    break;

                case "star_burst":
                case "star_wand":
                    {
                        string icdKey = $"{caster.PlayerIndex}_star_burst";
                        int nextReady = _godProcIcd.GetValueOrDefault(icdKey, 0);
                        if (isMagical && CurrentTick >= nextReady && (hc % 2 == 0 || Rng.Chance(0.45f)))
                        {
                            bool spawned = Orbs.SpawnSingleStarOrb(caster, atkStats.Mag * infMult, atkStats.CritRate);
                            if (spawned)
                            {
                                _godProcIcd[icdKey] = CurrentTick + 20;
                                VisualEvents.Add(new CombatVisualEvent { Kind = "god_star_burst", X = cx, Y = cy, Radius = 58f, Facing = caster.Facing });
                                VisualEvents.Add(new CombatVisualEvent { Kind = "crit", X = cx, Y = caster.Pos.Y - 26, Text = "星辉追弹!" });
                            }
                        }
                    }
                    break;

                case "phoenix_nova":
                case "phoenix_staff":
                    if (isMagical && isSkill && CheckAndArmProcIcd(caster.PlayerIndex, "phoenix_nova", 30))
                    {
                        int novaDmg = Math.Max(10, (int)MathF.Round(MathF.Max(dmgDealt, atkStats.Mag) * 0.26f * infMult));
                        VisualEvents.Add(new CombatVisualEvent { Kind = "god_phoenix_nova", X = tx, Y = ty, Radius = 132f, Facing = caster.Facing });
                        for (int ei = 0; ei < Enemies.Count; ei++)
                        {
                            var foe = Enemies[ei];
                            if (foe.Dead) continue;
                            if (MathF.Abs(foe.Hurtbox.Center.X - tx) <= 132f && MathF.Abs(foe.Hurtbox.Center.Y - ty) <= 96f)
                            {
                                foe.Hp -= novaDmg;
                                foe.HitFlashTicks = 6;
                                ApplyStatus(foe.Statuses, StatusType.Burn, 180, MathF.Max(6f, atkStats.Mag * 0.20f * infMult), 30, caster.PlayerIndex);
                                VisualEvents.Add(new CombatVisualEvent { Kind = "crit", X = foe.Hurtbox.Center.X, Y = foe.Pos.Y - 36, Text = $"炽阳火环+{novaDmg}" });
                                if (foe.Hp <= 0f && !foe.Dead) OnEnemyKilled(caster, foe);
                            }
                        }
                    }
                    break;

                case "eclipse_siph":
                case "eclipse_scythe":
                    if (CheckAndArmProcIcd(caster.PlayerIndex, "eclipse_siph", 40))
                    {
                        bool lowHp = target.Hp < target.MaxHp * 0.40f;
                        int reapDmg = Math.Max(10, (int)MathF.Round(dmgDealt * (lowHp ? 0.36f : 0.22f) * infMult));
                        if (!target.Dead) target.Hp -= reapDmg;
                        float hpRec = Math.Max(5f, caster.MaxHp * 0.05f);
                        float mpRec = Math.Max(4f, caster.MaxMp * 0.05f);
                        caster.Hp = MathF.Min(caster.MaxHp, caster.Hp + hpRec);
                        caster.Mp = MathF.Min(caster.MaxMp, caster.Mp + mpRec);
                        VisualEvents.Add(new CombatVisualEvent { Kind = "god_eclipse_siph", X = tx, Y = ty, Radius = 68f, Facing = caster.Facing });
                        VisualEvents.Add(new CombatVisualEvent { Kind = "crit", X = tx, Y = target.Pos.Y - 36, Text = lowHp ? $"蚀月斩杀+{reapDmg}" : $"蚀月收割+{reapDmg}" });
                        VisualEvents.Add(new CombatVisualEvent { Kind = "heal", X = cx, Y = caster.Pos.Y - 12, Text = $"+{(int)hpRec}血/{(int)mpRec}蓝" });
                    }
                    break;

                case "nightfall_fang":
                    if ((isCrit || hc % 3 == 0) && !target.Dead && CheckAndArmProcIcd(caster.PlayerIndex, "nightfall_fang", 14))
                    {
                        int fangDmg = Math.Max(9, (int)MathF.Round(MathF.Max(dmgDealt, atkStats.Atk) * 0.26f * infMult));
                        target.Hp -= fangDmg;
                        target.HitFlashTicks = Math.Max(target.HitFlashTicks, 6);
                        float fangHeal = Math.Max(3f, caster.MaxHp * 0.02f);
                        caster.Hp = MathF.Min(caster.MaxHp, caster.Hp + fangHeal);
                        VisualEvents.Add(new CombatVisualEvent { Kind = "god_nightfall_fang", X = tx, Y = ty, Radius = 58f, Facing = caster.Facing });
                        VisualEvents.Add(new CombatVisualEvent { Kind = "crit", X = tx, Y = target.Pos.Y - 36f, Text = $"星陨影袭+{fangDmg}" });
                    }
                    break;

                case "dragon_cleave":
                    if ((isSkill || mult >= 1.15f || hc % 2 == 0) && CheckAndArmProcIcd(caster.PlayerIndex, "dragon_cleave", 18))
                    {
                        int cleaveDmg = Math.Max(12, (int)MathF.Round(MathF.Max(dmgDealt, atkStats.Atk) * 0.34f * infMult));
                        float cleaveSurfY = GetSurfaceYBelow(tx, target.Pos.Y + target.Height);
                        VisualEvents.Add(new CombatVisualEvent { Kind = "god_dragon_cleave", X = tx, Y = cleaveSurfY, Radius = 145f, Facing = caster.Facing });
                        for (int ei = 0; ei < Enemies.Count; ei++)
                        {
                            var foe = Enemies[ei];
                            if (foe.Dead) continue;
                            if (MathF.Abs(foe.Hurtbox.Center.X - tx) <= 145f && MathF.Abs(foe.Hurtbox.Center.Y - ty) <= 92f)
                            {
                                foe.Hp -= cleaveDmg;
                                foe.HitFlashTicks = 6;
                                if (!foe.IsBoss) foe.ArmorBreakTicks = Math.Max(foe.ArmorBreakTicks, 90);
                                VisualEvents.Add(new CombatVisualEvent { Kind = "crit", X = foe.Hurtbox.Center.X, Y = foe.Pos.Y - 36f, Text = $"裂空震击+{cleaveDmg}" });
                                if (foe.Hp <= 0f && !foe.Dead) OnEnemyKilled(caster, foe);
                            }
                        }
                    }
                    break;

                case "god_aura":
                    if (hc % 3 == 0 && !target.Dead && CheckAndArmProcIcd(caster.PlayerIndex, "god_aura", 12))
                    {
                        int auraDmg = Math.Max(8, (int)MathF.Round(dmgDealt * 0.18f * infMult));
                        target.Hp -= auraDmg;
                        VisualEvents.Add(new CombatVisualEvent { Kind = "god_star_burst", X = tx, Y = ty, Radius = 56f, Facing = caster.Facing });
                        VisualEvents.Add(new CombatVisualEvent { Kind = "crit", X = tx, Y = target.Pos.Y - 34, Text = $"神兵圣辉+{auraDmg}" });
                    }
                    break;
            }
        }
        if (target.Hp <= 0f && !target.Dead) OnEnemyKilled(caster, target);
    }

    private void GrantPlayerExp(PlayerEntity pl, int amount)
    {
        if (pl.Level >= MaxPlayerLevel) return;
        pl.Exp += amount;
        while (pl.Exp >= pl.ExpNext && pl.Level < MaxPlayerLevel)
        {
            pl.Exp -= pl.ExpNext;
            pl.Level++;
            int curSkSum = 0;
            for (int si = 0; si < pl.SkillLevels.Length; si++) curSkSum += Math.Clamp(pl.SkillLevels[si], 1, 5);
            bool needsSkillPoint = curSkSum + pl.SkillPoints < 20;
            if (needsSkillPoint)
            {
                pl.SkillPoints++;
            }
            else
            {
                SpiritEnergy += 35;
            }
            pl.ExpNext = GetExpRequiredForLevel(pl.Level);
            StatAggregator.ComputeInto(pl, pl.CachedStats);
            pl.CachedStatsTick = -1;
            pl.MaxHp = pl.Hp = pl.CachedStats.MaxHp;
            pl.MaxMp = pl.Mp = pl.CachedStats.MaxMp;
            string lvBonusText = needsSkillPoint ? "+1技能点·状态全满" : "巅峰精通·攻魔防血提升+35灵能";
            VisualEvents.Add(new CombatVisualEvent { Kind = "levelup", X = pl.Pos.X + 16, Y = pl.Pos.Y - 24, Text = $"LEVEL UP! Lv.{pl.Level} ({lvBonusText})" });
            for (int ui = 1; ui < 4; ui++)
            {
                if (pl.Level == GetSkillUnlockLevel(ui))
                {
                    VisualEvents.Add(new CombatVisualEvent { Kind = "levelup", X = pl.Pos.X + 16, Y = pl.Pos.Y - 46, Text = $"解锁新技能【{GetSkillDisplayName(pl.Class, ui)}】!" });
                }
            }
        }
        if (pl.Level >= MaxPlayerLevel) pl.Exp = 0;
    }

    private void OnEnemyKilled(PlayerEntity caster, EnemyEntity target)
    {
        target.Dead = true;
        ChapterKills++;
        // Once the stage Boss is defeated, immediately clear all remaining minions so no stray mobs remain or respawn
        int bonusMinionExp = 0;
        int bonusMinionGold = 0;
        if (target.IsBoss)
        {
            if (CurrentChapter >= 1) TryUnlockCodexForChapter(CurrentChapter);
            bool anyOtherBossAlive = Enemies.Any(x => !x.Dead && x.IsBoss && x.Id != target.Id);
            if (!anyOtherBossAlive)
            {
                ClearEnemyProjectiles(windupOnly: false);
                ClearEnemyMeteors();
                ClearEnemyEarthSpikes();
                PoisonClouds.Clear();
            }
            foreach (var m in Enemies)
            {
                if (!m.Dead && !m.IsBoss)
                {
                    m.Dead = true;
                    m.Hp = 0f;
                    bonusMinionExp += Math.Max(1, m.ExpReward / 2);
                    bonusMinionGold += Math.Max(4, m.GoldReward / 2);
                    VisualEvents.Add(new CombatVisualEvent { Kind = "nova", X = m.Hurtbox.Center.X, Y = m.Hurtbox.Center.Y, Radius = 28f });
                    VisualEvents.Add(new CombatVisualEvent
                    {
                        Kind = "enemy_death",
                        X = m.Pos.X,
                        Y = m.Pos.Y,
                        Radius = (float)m.VisualKind,
                        Facing = m.Facing,
                        Text = m.Name
                    });
                }
            }
            if (bonusMinionGold > 0) SharedGold += bonusMinionGold;
        }
        VisualEvents.Add(new CombatVisualEvent
        {
            Kind = "enemy_death",
            X = target.Pos.X,
            Y = target.Pos.Y,
            Radius = target.IsBoss ? (1000f + (int)target.BossKind) : (float)target.VisualKind,
            Facing = target.Facing,
            Text = target.Name
        });
        int totalKillExp = Math.Max(1, target.ExpReward + bonusMinionExp);
        for (int pi = 0; pi < Players.Count; pi++)
        {
            var pl = Players[pi];
            GrantPlayerExp(pl, totalKillExp);
            var pet = pl.ActiveSpirit;
            if (pet != null && pet.DownedTicks <= 0)
            {
                float catchUpMult = pet.Level < pl.Level - 2
                    ? Math.Clamp(1.0f + (pl.Level - pet.Level) * 0.12f, 1.15f, 2.50f)
                    : 1.0f;
                int petGain = Math.Max(10, (int)MathF.Round((totalKillExp * 0.52f) * catchUpMult));
                ApplyExpToSpirit(pet, petGain, emitWorldEvents: true);
                SyncActiveSpiritToBag(pl);
            }
        }
        // 原版锁定规则：未出战（留存于精灵背包中）的后备精灵不获取战斗经验（0 EXP）

        // 1. Gold coin fountain (1 pile for mobs, 5 piles for Boss, preserving remainder)
        int goldPiles = target.IsBoss ? 5 : 1;
        int perPile = Math.Max(8, target.GoldReward / goldPiles);
        int remainder = Math.Max(0, target.GoldReward - perPile * goldPiles);
        for (int g = 0; g < goldPiles; g++)
        {
            Loots.Add(new LootDrop
            {
                Id = _nextLootId++,
                Pos = target.Hurtbox.Center,
                Vel = new Vec2(Rng.Range(-2.7f, 2.7f), Rng.Range(-7.6f, -5.4f)),
                Kind = LootKind.Gold,
                GoldAmount = perPile + (g == 0 ? remainder : 0)
            });
        }

        // 2a. Enhancement Crystal drop by chapter tier (Ch1-4 低级, Ch5-8 中级, Ch9-11 高级; 噩梦模式整体升阶至中/高级晶石并额外+1掉落)
        int effLootCh = CurrentChapter == 12 ? 3 : CurrentChapter;
        int matLootCh = NightmareMode ? Math.Max(effLootCh + 5, 8) : effLootCh;
        LootKind crystalKind = matLootCh <= 4 ? LootKind.LowCrystal : (matLootCh <= 8 ? LootKind.MidCrystal : LootKind.HighCrystal);
        if (target.IsBoss)
        {
            int bossCrystalCount = NightmareMode ? 3 : 2;
            for (int ci = 0; ci < bossCrystalCount; ci++)
            {
                Loots.Add(new LootDrop
                {
                    Id = _nextLootId++,
                    Pos = target.Hurtbox.Center,
                    Vel = new Vec2(Rng.Range(-3.4f, 3.4f), Rng.Range(-8.6f, -6.4f)),
                    Kind = crystalKind
                });
            }
            if (NightmareMode)
            {
                Loots.Add(new LootDrop
                {
                    Id = _nextLootId++,
                    Pos = target.Hurtbox.Center,
                    Vel = new Vec2(Rng.Range(-2.6f, 2.6f), Rng.Range(-8.0f, -6.2f)),
                    Kind = LootKind.LowCrystal
                });
            }
        }
        else if (Rng.Chance(EffectiveDropChance(0.20f)))
        {
            LootKind mobCrys = (NightmareMode && Rng.Chance(0.24f)) ? LootKind.LowCrystal : crystalKind;
            Loots.Add(new LootDrop
            {
                Id = _nextLootId++,
                Pos = target.Hurtbox.Center,
                Vel = new Vec2(Rng.Range(-3.0f, 3.0f), Rng.Range(-8.2f, -6.0f)),
                Kind = mobCrys
            });
        }

        // 2b. Physical Lucky Gem drop on ground (Boss 50% chance; normal mob 5%; Nightmare x1.5)
        if ((target.IsBoss && Rng.Chance(EffectiveDropChance(0.50f))) || (!target.IsBoss && Rng.Chance(EffectiveDropChance(0.05f))))
        {
            Loots.Add(new LootDrop
            {
                Id = _nextLootId++,
                Pos = target.Hurtbox.Center,
                Vel = new Vec2(Rng.Range(-3.2f, 3.2f), Rng.Range(-8.8f, -6.6f)),
                Kind = LootKind.LuckyGem
            });
        }

        // 2c. Physical Socket Gem drop by chapter tier (Ch1-4 1阶, Ch5-8 2阶, Ch9-12 3阶; Boss 65%, mob 8%; Nightmare x1.5)
        if ((target.IsBoss && Rng.Chance(EffectiveDropChance(0.65f))) || (!target.IsBoss && Rng.Chance(EffectiveDropChance(0.08f))))
        {
            int gTier = matLootCh <= 4 ? 1 : (matLootCh <= 8 ? 2 : 3);
            string[] gPrefixes = GemCatalog.KindPrefixes;
            string pickedGem = $"{gPrefixes[Rng.RangeInt(0, gPrefixes.Length)]}_{gTier}";
            Loots.Add(new LootDrop
            {
                Id = _nextLootId++,
                Pos = target.Hurtbox.Center,
                Vel = new Vec2(Rng.Range(-3.2f, 3.2f), Rng.Range(-8.6f, -6.2f)),
                Kind = LootKind.SocketGem,
                GemId = pickedGem
            });
        }

        // 3. Tiered HP / MP Potion drops scaling with chapter progression (Boss guarantees 1 HP + 1 MP; normal mob 22% chance)
        if (target.IsBoss)
        {
            Loots.Add(new LootDrop { Id = _nextLootId++, Pos = target.Hurtbox.Center, Vel = new Vec2(-2.6f, -7.8f), Kind = LootKind.HpPotion, PotionId = RollPotionIdForChapter(true, CurrentChapter, isBoss: true) });
            Loots.Add(new LootDrop { Id = _nextLootId++, Pos = target.Hurtbox.Center, Vel = new Vec2(2.6f, -7.8f), Kind = LootKind.MpPotion, PotionId = RollPotionIdForChapter(false, CurrentChapter, isBoss: true) });
        }
        else if (Rng.Chance(CurrentDifficulty == StageDifficulty.Easy ? 0.24f : EffectiveDropChance(0.22f)))
        {
            bool dropHp = Rng.Chance(0.55f);
            Loots.Add(new LootDrop
            {
                Id = _nextLootId++,
                Pos = target.Hurtbox.Center,
                Vel = new Vec2(Rng.Range(-2.8f, 2.8f), Rng.Range(-7.6f, -5.8f)),
                Kind = dropHp ? LootKind.HpPotion : LootKind.MpPotion,
                PotionId = RollPotionIdForChapter(dropHp, CurrentChapter, isBoss: false)
            });
        }

        // 3b. Authentic Designated-Chapter Boss Pet Acquisition (Ch.2=紫月兽, Ch.4=沃特宝, Ch.12=石像恶魔; pure 50% * DropRateMult per original 2011 rule):
        if (target.IsBoss && CurrentChapter >= 1)
        {
            var petSpec = PetCatalog.ForChapterBoss(CurrentChapter);
            if (petSpec != null && Rng.Chance(EffectiveDropChance(BossPetDropChance)))
            {
                if (!TryUnlockSharedSpirit(petSpec.LineId, emitBanner: true) && SharedOwnedSpirits.Count >= MaxSharedPetSlots)
                {
                    VisualEvents.Add(new CombatVisualEvent
                    {
                        Kind = "toast",
                        X = target.Hurtbox.Center.X,
                        Y = target.Hurtbox.Center.Y,
                        Text = $"宠物背包已满({MaxSharedPetSlots}/{MaxSharedPetSlots})，请按[P]升星或放生腾出空位！"
                    });
                }
            }
        }

        // 4. Equipment drop table scaled directly by stage difficulty drop-rate multiplier (Mobs 15% * DropRateMult; Elite guards 24% * DropRateMult; Boss 1 + bonus roll * DropRateMult!)
        bool isEliteTarget = !target.IsBoss && (target.Name.Contains("精英") || target.Name.Contains("精锐"));
        float mobEquipBaseChance = isEliteTarget ? 0.24f : 0.15f;
        float bossBonusEquipBase = CurrentDifficulty switch
        {
            StageDifficulty.Hell => effLootCh >= 6 ? 0.44f : 0.30f,
            StageDifficulty.Hard => effLootCh >= 6 ? 0.36f : 0.20f,
            _                    => effLootCh >= 6 ? 0.30f : 0.00f
        };
        int dropRolls = target.IsBoss
            ? (bossBonusEquipBase > 0f && Rng.Chance(EffectiveDropChance(bossBonusEquipBase)) ? 2 : 1)
            : (Rng.Chance(EffectiveDropChance(mobEquipBaseChance)) ? 1 : 0);
        // 新手神箭手第 3 只怪硬保底掉落首把长弓（确保开局 20 秒内 100% 完成首弓远程蜕变！）
        if (dropRolls == 0 && ChapterKills >= 2 && Players.Any(pl => pl.Class == PlayerClass.Archer)
            && !SharedInventory.Any(it => it.Slot == EquipSlot.Weapon && it.Category == WeaponCategory.Bow)
            && !Loots.Any(l => l.Kind == LootKind.Equipment && l.Item?.Slot == EquipSlot.Weapon && l.Item.Category == WeaponCategory.Bow))
        {
            dropRolls = 1;
        }
        for (int r = 0; r < dropRolls; r++)
        {
            var dropped = RollLootEquipment(target.IsBoss, CurrentChapter, caster.Level);
            Loots.Add(new LootDrop
            {
                Id = _nextLootId++,
                Pos = target.Hurtbox.Center,
                Vel = new Vec2(Rng.Range(-2.8f, 2.8f), Rng.Range(-5.8f, -4.4f)),
                Kind = LootKind.Equipment,
                Item = dropped
            });
        }
    }

    public ItemInstance RollLootEquipment(bool isBoss, int chapter, int playerLevel)
    {
        // 5 阶品质梯度：普通(白) -> 精良(绿) -> 稀有(蓝) -> 史诗(紫) -> 神兵(橙金)；二周目噩梦模式保底蓝/紫装并提升章节词条等级
        float roll = Rng.NextFloat();
        int rawCh = chapter == 12 ? 3 : Math.Clamp(chapter, 1, 11);
        int effCh = CurrentDifficulty switch
        {
            StageDifficulty.Hell => Math.Clamp(rawCh + 3, 5, 11),
            StageDifficulty.Hard => Math.Clamp(rawCh + 1, 2, 11),
            _                    => rawCh
        };
        Rarity rarity;
        if (CurrentDifficulty == StageDifficulty.Hell)
        {
            if (rawCh <= 4)
            {
                rarity = isBoss
                    ? (roll < 0.12f ? Rarity.Legend : Rarity.Epic)
                    : (roll < 0.012f ? Rarity.Legend : (roll < 0.32f ? Rarity.Epic : Rarity.Rare));
            }
            else if (rawCh <= 8)
            {
                rarity = isBoss
                    ? (roll < 0.22f ? Rarity.Legend : Rarity.Epic)
                    : (roll < 0.022f ? Rarity.Legend : (roll < 0.44f ? Rarity.Epic : Rarity.Rare));
            }
            else
            {
                rarity = isBoss
                    ? (roll < 0.34f ? Rarity.Legend : Rarity.Epic)
                    : (roll < 0.036f ? Rarity.Legend : (roll < 0.52f ? Rarity.Epic : Rarity.Rare));
            }
        }
        else if (CurrentDifficulty == StageDifficulty.Hard)
        {
            if (rawCh <= 2)
            {
                rarity = isBoss
                    ? (roll < 0.12f ? Rarity.Epic : (roll < 0.70f ? Rarity.Rare : Rarity.Uncommon))
                    : (roll < 0.18f ? Rarity.Rare : (roll < 0.68f ? Rarity.Uncommon : Rarity.Common));
            }
            else if (rawCh <= 5)
            {
                rarity = isBoss
                    ? (roll < 0.46f ? Rarity.Epic : Rarity.Rare)
                    : (roll < 0.10f ? Rarity.Epic : (roll < 0.48f ? Rarity.Rare : (roll < 0.86f ? Rarity.Uncommon : Rarity.Common)));
            }
            else if (rawCh <= 8)
            {
                rarity = isBoss
                    ? (roll < 0.10f ? Rarity.Legend : (roll < 0.72f ? Rarity.Epic : Rarity.Rare))
                    : (roll < 0.012f ? Rarity.Legend : (roll < 0.22f ? Rarity.Epic : (roll < 0.66f ? Rarity.Rare : Rarity.Uncommon)));
            }
            else
            {
                rarity = isBoss
                    ? (roll < 0.22f ? Rarity.Legend : Rarity.Epic)
                    : (roll < 0.024f ? Rarity.Legend : (roll < 0.38f ? Rarity.Epic : (roll < 0.84f ? Rarity.Rare : Rarity.Uncommon)));
            }
        }
        else
        {
            if (CurrentDifficulty == StageDifficulty.Easy) roll = MathF.Min(0.999f, roll + 0.06f);
            if (rawCh <= 2)
            {
                rarity = isBoss
                    ? (roll < 0.20f ? Rarity.Rare : Rarity.Uncommon)
                    : (roll < 0.10f ? Rarity.Rare : (roll < 0.46f ? Rarity.Uncommon : Rarity.Common));
            }
            else if (rawCh <= 5)
            {
                rarity = isBoss
                    ? (roll < 0.28f ? Rarity.Epic : Rarity.Rare)
                    : (roll < 0.05f ? Rarity.Epic : (roll < 0.34f ? Rarity.Rare : (roll < 0.76f ? Rarity.Uncommon : Rarity.Common)));
            }
            else if (rawCh <= 8)
            {
                rarity = isBoss
                    ? (roll < 0.06f ? Rarity.Legend : (roll < 0.62f ? Rarity.Epic : Rarity.Rare))
                    : (roll < 0.006f ? Rarity.Legend : (roll < 0.15f ? Rarity.Epic : (roll < 0.58f ? Rarity.Rare : Rarity.Uncommon)));
            }
            else
            {
                rarity = isBoss
                    ? (roll < 0.14f ? Rarity.Legend : (roll < 0.82f ? Rarity.Epic : Rarity.Rare))
                    : (roll < 0.014f ? Rarity.Legend : (roll < 0.28f ? Rarity.Epic : (roll < 0.76f ? Rarity.Rare : Rarity.Uncommon)));
            }
        }

        // 智能掉落 (Smart Loot)：
        // - Boss 首通 100% 匹配 1P 当前职业
        // - 1P 单人模式：80% 当前职业 / 20% 另一职业
        // - 2P 双人同屏且双职业不同：50/50 均分
        PlayerClass p1Class = Players.Count > 0 ? Players[0].Class : PlayerClass.Swordsman;
        bool isFirstBossClear = isBoss && _bossFirstClearChapters.Add(chapter);
        PlayerClass dropClass;
        if (isFirstBossClear)
        {
            dropClass = (Players.Count >= 2 && Players[0].Class != Players[1].Class && chapter % 2 == 0) ? Players[1].Class : p1Class;
        }
        else if (Players.Count >= 2 && Players[0].Class == Players[1].Class)
        {
            dropClass = Players[0].Class; // 双同职业联机 100% 匹配全队职业，杜绝全队不可穿废件！
        }
        else if (Players.Count >= 2 && Players[0].Class != Players[1].Class)
        {
            dropClass = Rng.Chance(0.50f) ? Players[0].Class : Players[1].Class;
        }
        else if (Rng.Chance(0.80f))
        {
            dropClass = p1Class;
        }
        else
        {
            PlayerClass altA = p1Class == PlayerClass.Swordsman ? PlayerClass.Mage : PlayerClass.Swordsman;
            PlayerClass altB = p1Class == PlayerClass.Archer ? PlayerClass.Mage : PlayerClass.Archer;
            dropClass = Rng.Chance(0.50f) ? altA : altB;
        }

        bool partyHasArcher = Players.Any(pl => pl.Class == PlayerClass.Archer);
        if (!partyHasArcher && dropClass == PlayerClass.Archer)
            dropClass = p1Class == PlayerClass.Swordsman ? PlayerClass.Mage : PlayerClass.Swordsman;

        // 神箭手 1 级出门仅带铁箭无长弓：若队伍中存在神箭手且背包与地面均无任何长弓，首次装备掉落保底产出长弓，避免未拾取时连掉多把重样长弓！
        bool anyArcherNeedsFirstBow = partyHasArcher
            && dropClass == PlayerClass.Archer
            && !SharedInventory.Any(it => it.Slot == EquipSlot.Weapon && it.Category == WeaponCategory.Bow)
            && !Loots.Any(l => l.Kind == LootKind.Equipment && l.Item?.Slot == EquipSlot.Weapon && l.Item.Category == WeaponCategory.Bow);
        if (anyArcherNeedsFirstBow)
            return EquipmentCatalog.CreateWeapon(WeaponCategory.Bow, rarity, effCh, Rng, explicitSubKind: 0);

        float slotRoll = Rng.NextFloat();
        if (slotRoll < 0.44f)
        {
            WeaponCategory cat;
            if (dropClass == PlayerClass.Archer)
            {
                cat = Rng.Chance(0.54f) ? WeaponCategory.Bow : WeaponCategory.Arrow;
                return EquipmentCatalog.CreateWeapon(cat, rarity, effCh, Rng);
            }
            if (Rng.Chance(0.24f))
            {
                if (Rng.Chance(0.30f))
                    cat = WeaponCategory.Banner;
                else if (dropClass == PlayerClass.Swordsman)
                    cat = WeaponCategory.Shield;
                else
                    cat = Rng.Chance(0.50f) ? WeaponCategory.Tome : WeaponCategory.OrbFocus;
            }
            else if (dropClass == PlayerClass.Swordsman)
            {
                int k = Rng.RangeInt(0, 5);
                cat = k switch
                {
                    0 => WeaponCategory.Sword,
                    1 => WeaponCategory.Greatsword,
                    2 => WeaponCategory.DualBlades,
                    3 => WeaponCategory.Dagger,
                    _ => WeaponCategory.Axe
                };
            }
            else
            {
                int k = Rng.RangeInt(0, 3);
                cat = k == 0 ? WeaponCategory.Wand : (k == 1 ? WeaponCategory.Staff : WeaponCategory.Scythe);
            }
            if (cat == WeaponCategory.Staff && rarity == Rarity.Legend && Rng.Chance(0.50f))
                return EquipmentCatalog.CreateDragonChargeStaff(effCh, Rng);
            return EquipmentCatalog.CreateWeapon(cat, rarity, effCh, Rng);
        }
        else if (slotRoll < 0.82f)
        {
            EquipSlot[] slots = { EquipSlot.Helmet, EquipSlot.Armor, EquipSlot.Cape, EquipSlot.Boots };
            var slot = slots[Rng.RangeInt(0, slots.Length)];
            ArmorClass ac = dropClass == PlayerClass.Archer
                ? ArmorClass.Light
                : (dropClass == PlayerClass.Swordsman
                    ? (Rng.Chance(0.40f) ? ArmorClass.Heavy : ArmorClass.Light)
                    : (Rng.Chance(0.30f) ? ArmorClass.Light : ArmorClass.Cloth));
            string? setId = null;
            if (EquipmentCatalog.GetRarityRank(rarity) >= 3 && Rng.Chance(isBoss ? 0.72f : 0.46f))
            {
                // 中后期首领专属套装倾向（Ch.4~10 首领 65% 概率定向掉落专属流派套装；Ch.11 终极领主全流派均衡产出；Ch.12 与 Ch.3 完全一致）
                if (isBoss && rawCh >= 4 && rawCh <= 10 && Rng.Chance(0.65f))
                {
                    bool favorOffenseSet = rawCh is 6 or 7 or 10;
                    bool favorBeastSet = rawCh == 4;
                    if (favorBeastSet)
                    {
                        ac = ArmorClass.Light;
                        setId = "beast_sovereign";
                    }
                    else if (dropClass == PlayerClass.Swordsman)
                    {
                        ac = favorOffenseSet ? ArmorClass.Light : ArmorClass.Heavy;
                        setId = favorOffenseSet ? "blood_shadow" : "sky_knight";
                    }
                    else if (dropClass == PlayerClass.Mage)
                    {
                        ac = ArmorClass.Cloth;
                        setId = favorOffenseSet ? "blazing_mage" : "frost_mystic";
                    }
                    else
                    {
                        ac = ArmorClass.Light;
                        setId = favorOffenseSet ? "wind_hunter" : "sky_hawkeye";
                    }
                }
                if (setId == null)
                {
                    if (ac == ArmorClass.Heavy) setId = "sky_knight";
                    else if (ac == ArmorClass.Light)
                    {
                        if (dropClass == PlayerClass.Archer)
                        {
                            float sr = Rng.NextFloat();
                            setId = sr < 0.38f ? "wind_hunter" : (sr < 0.76f ? "sky_hawkeye" : "beast_sovereign");
                        }
                        else if (dropClass == PlayerClass.Swordsman)
                        {
                            setId = Rng.Chance(0.55f) ? "blood_shadow" : "beast_sovereign";
                        }
                        else
                        {
                            setId = "beast_sovereign";
                        }
                    }
                    else setId = Rng.Chance(0.5f) ? "blazing_mage" : "frost_mystic";
                }

                // 套装部位防重复偏置：优先补齐背包/身上尚未拥有的该套装部位
                if (setId != null)
                {
                    var missingSlots = slots.Where(sl => !SharedInventory.Any(it => it.SetId == setId && it.Slot == sl)).ToArray();
                    if (missingSlots.Length > 0 && Rng.Chance(0.75f))
                        slot = missingSlots[Rng.RangeInt(0, missingSlots.Length)];
                }
            }
            return EquipmentCatalog.CreateArmor(slot, ac, rarity, effCh, Rng, setId);
        }
        else
        {
            // 3 大饰品槽：戒指 / 项链 / 护符（神箭手既可戴通用勋章护符，也有概率掉落专属「箭囊护符」！）
            EquipSlot accSlot = (isBoss && Rng.Chance(0.55f)) || (dropClass == PlayerClass.Archer && Rng.Chance(0.36f))
                ? EquipSlot.Talisman
                : (Rng.Chance(0.50f) ? EquipSlot.Ring : EquipSlot.Necklace);
            if (accSlot == EquipSlot.Talisman && partyHasArcher && dropClass == PlayerClass.Archer && Rng.Chance(0.68f))
                return EquipmentCatalog.CreateQuiverTalisman(rarity, effCh, Rng);
            string? bossTitle = isBoss ? GetChapterName(chapter) : null;
            if (bossTitle != null && bossTitle.Contains('(')) bossTitle = bossTitle[..bossTitle.IndexOf('(')].Trim();
            return EquipmentCatalog.CreateAccessory(accSlot, rarity, effCh, Rng, bossTitle);
        }
    }

    private void OnOrbImpact(HomingOrbEntity orb, EnemyEntity target)
    {
        PlayerEntity? caster = (orb.OwnerPlayerIndex >= 0 && orb.OwnerPlayerIndex < Players.Count) ? Players[orb.OwnerPlayerIndex] : null;
        if (caster == null) return;
        CopyStats(GetPlayerStats(caster), _scratchStats);
        _scratchStats.Mag = orb.MagSnapshot;
        _scratchStats.CritRate = orb.CritSnapshot;
        ApplyDamageToEnemy(caster, _scratchStats, target, true, orb.DamageMult, isSkill: true, isProc: !orb.AllowGearProc, isProjectile: true);
        if (!target.Dead)
        {
            if (orb.FusionTheme == 1)
                ApplyStatus(target.Statuses, StatusType.Slow, orb.FusionEvoForm >= 4 ? 105 : 90);
            else if (orb.FusionTheme == 2)
                ApplyTigerBurnToEnemy(caster, _scratchStats, caster.ActiveSpirit, target,
                    addStacks: orb.FusionEvoForm >= 4 ? 2 : 1,
                    overrideEvoForm: Math.Max(3, orb.FusionEvoForm),
                    overrideStarLevel: orb.FusionStarLevel);
        }
        string hitTheme = orb.FusionTheme == 1 ? "frost_dragon" : (orb.FusionTheme == 2 ? "flame_tiger" : "");
        VisualEvents.Add(new CombatVisualEvent { Kind = "star_hit", X = target.Hurtbox.Center.X, Y = target.Hurtbox.Center.Y, Radius = 44f, Facing = 1, Text = hitTheme });
    }

    private void RemoveProjectileSafe(int idx, ProjectileEntity pr)
    {
        pr.Active = false;
        if (idx >= 0 && idx < Projectiles.Count && ReferenceEquals(Projectiles[idx], pr))
            Projectiles.RemoveAt(idx);
    }

    private void StepProjectiles()
    {
        _inStepProjectiles = true;
        try
        {
        for (int i = Projectiles.Count - 1; i >= 0; i--)
        {
            if (i >= Projectiles.Count) continue;
            var pr = Projectiles[i];
            if (!pr.Active) { RemoveProjectileSafe(i, pr); continue; }
            if (pr.WindupHoldTicks > 0)
            {
                if (pr.HoldingBossId > 0)
                {
                    bool bossAlive = false;
                    for (int bi = 0; bi < Enemies.Count; bi++)
                    {
                        var hb = Enemies[bi];
                        if (!hb.Dead && hb.Id == pr.HoldingBossId)
                        {
                            pr.Pos = new Vec2(hb.Hurtbox.Center.X + hb.Facing * 18f, hb.Pos.Y + hb.Height - 86f);
                            bossAlive = true;
                            break;
                        }
                    }
                    if (!bossAlive)
                    {
                        RemoveProjectileSafe(i, pr);
                        continue;
                    }
                }
                pr.WindupHoldTicks--;
                continue;
            }
            pr.LifeTicks--;
            if (pr.HomingDelayTicks > 0) pr.HomingDelayTicks--;
            if (pr.Style == "boss_spore") pr.Vel.Y += 0.048f;
            else if (pr.Style == "boss_boulder") pr.Vel.Y += 0.068f;
            if (pr.IsEnemy && pr.Homing && pr.HomingDelayTicks <= 0)
            {
                PlayerEntity? targetPl = null;
                float bestD = float.MaxValue;
                for (int pi = 0; pi < Players.Count; pi++)
                {
                    var pl = Players[pi];
                    if (pl.State == HfState.Dead) continue;
                    float d = (pl.Hurtbox.Center - pr.Pos).Length();
                    if (d < bestD) { bestD = d; targetPl = pl; }
                }
                if (targetPl != null)
                {
                    float eSpd = MathF.Max(2.0f, pr.HomingSpeed);
                    var desired = (targetPl.Hurtbox.Center - pr.Pos).Normalized() * eSpd;
                    pr.Vel = new Vec2(pr.Vel.X + (desired.X - pr.Vel.X) * 0.08f, pr.Vel.Y + (desired.Y - pr.Vel.Y) * 0.08f);
                    float vLen = pr.Vel.Length();
                    float minSpd = eSpd * 0.78f;
                    if (vLen > 1e-4f && vLen < minSpd) pr.Vel = pr.Vel * (minSpd / vLen);
                    else if (vLen <= 1e-4f) pr.Vel = desired;
                }
            }
            else if (!pr.IsEnemy && pr.Homing)
            {
                EnemyEntity? targetEm = null;
                float bestD = float.MaxValue;
                for (int ei = 0; ei < Enemies.Count; ei++)
                {
                    var em = Enemies[ei];
                    if (em.Dead || pr.HitIds.Contains(em.Id)) continue;
                    float d = (em.Hurtbox.Center - pr.Pos).Length();
                    if (d < bestD) { bestD = d; targetEm = em; }
                }
                if (targetEm != null)
                {
                    float spd = pr.HomingSpeed > 0.1f ? pr.HomingSpeed : MathF.Max(8.5f, pr.Vel.Length());
                    var desired = (targetEm.Hurtbox.Center - pr.Pos).Normalized() * spd;
                    pr.Vel = new Vec2(pr.Vel.X + (desired.X - pr.Vel.X) * 0.14f, pr.Vel.Y + (desired.Y - pr.Vel.Y) * 0.14f);
                    float vLen = pr.Vel.Length();
                    float minSpd = spd * 0.78f;
                    if (vLen > 1e-4f && vLen < minSpd) pr.Vel = pr.Vel * (minSpd / vLen);
                    else if (vLen <= 1e-4f) pr.Vel = desired;
                }
            }
            float prevProjX = pr.Pos.X;
            float prevProjY = pr.Pos.Y;
            pr.Pos += pr.Vel;
            pr.TravelledDist += pr.Vel.Length();
            if (pr.IsEnemy && pr.Homing && pr.Pos.Y > GroundY - pr.Radius - 6f)
            {
                pr.Pos.Y = GroundY - pr.Radius - 6f;
                if (pr.Vel.Y > 0f) pr.Vel.Y = 0f;
            }
            if (pr.Style == "dragon_head_rush")
            {
                pr.MultiHitTick++;
                float minEdge = 36f;
                float maxEdge = MathF.Min(WorldWidth, CurrentZoneMaxX) - 40f;
                float dir = pr.Vel.X >= 0 ? 1f : -1f;
                if (pr.PerEnemyHitCd.Count > 0)
                {
                    _tmpHitCdKeys.Clear();
                    foreach (var kv in pr.PerEnemyHitCd) _tmpHitCdKeys.Add(kv.Key);
                    for (int ki = 0; ki < _tmpHitCdKeys.Count; ki++)
                    {
                        int k = _tmpHitCdKeys[ki];
                        if (pr.PerEnemyHitCd[k] <= 1) pr.PerEnemyHitCd.Remove(k);
                        else pr.PerEnemyHitCd[k]--;
                    }
                }
                if (pr.OwnerPlayerIndex >= 0 && pr.OwnerPlayerIndex < Players.Count)
                {
                    var caster = Players[pr.OwnerPlayerIndex];
                    var st = GetPlayerStats(caster);
                    for (int ei = 0; ei < Enemies.Count; ei++)
                    {
                        var e = Enemies[ei];
                        if (e.Dead) continue;
                        if (MathF.Abs(e.Hurtbox.Center.X - pr.Pos.X) <= pr.Radius + e.Width * 0.55f &&
                            MathF.Abs(e.Hurtbox.Center.Y - pr.Pos.Y) <= pr.Radius + e.Height * 0.65f)
                        {
                            if (!e.SuperArmor)
                            {
                                // Carry & push non-SuperArmor enemies ahead of the Dragon Head up to the zone edge
                                float carriedX = Math.Clamp(pr.Pos.X + dir * 26f - e.Width * 0.5f, 40f, MathF.Max(40f, maxEdge - e.Width));
                                if ((dir > 0 && carriedX > e.Pos.X) || (dir < 0 && carriedX < e.Pos.X))
                                    e.Pos = new Vec2(carriedX, e.Pos.Y);
                                e.Vel = new Vec2(dir * 9.5f, MathF.Min(e.Vel.Y, -1.0f));
                                e.HitstunTicks = Math.Max(e.HitstunTicks, 12);
                            }
                            if (e.InvulnTicks <= 0 && !pr.PerEnemyHitCd.ContainsKey(e.Id))
                            {
                                ApplyDamageToEnemy(caster, st, e, true, pr.DamageMult, isSkill: pr.IsFullCharge);
                                pr.PerEnemyHitCd[e.Id] = e.SuperArmor ? 6 : 8;
                            }
                        }
                    }
                }
                if (pr.LifeTicks <= 0 || (pr.MaxTravelDist > 0f && pr.TravelledDist >= pr.MaxTravelDist) || pr.Pos.X <= minEdge || pr.Pos.X >= maxEdge)
                {
                    VisualEvents.Add(new CombatVisualEvent { Kind = "god_star_burst", X = pr.Pos.X, Y = pr.Pos.Y, Radius = 64f, Facing = dir >= 0 ? 1 : -1 });
                    RemoveProjectileSafe(i, pr);
                }
                continue;
            }
            float projSurfY = GroundY;
            bool enemyHitGround = false;
            bool playerArrowHitFloor = false;
            bool playerReachedMaxRange = !pr.IsEnemy && pr.MaxTravelDist > 0f && pr.TravelledDist >= pr.MaxTravelDist;
            if (pr.IsEnemy && !pr.Homing && pr.Vel.Y > 0.02f)
            {
                projSurfY = GetSurfaceYBelow(pr.Pos.X, prevProjY);
                if (pr.Pos.Y + pr.Radius >= projSurfY)
                    enemyHitGround = true;
            }
            else if (!pr.IsEnemy && pr.Style.StartsWith("archer_") && pr.Vel.Y > 0.05f)
            {
                // 神箭手跳跃三向箭与四技能「万箭天穹落」：PiercesPlatforms == true 时 100% 穿透单向浮台，一直落到底层地面 GroundY 才钉地爆裂！
                float stopY = pr.PiercesPlatforms ? GroundY : GetSurfaceYBelow(pr.Pos.X, prevProjY);
                if (pr.Pos.Y >= stopY - 1f)
                    playerArrowHitFloor = true;
            }
            bool isSkyRainArrow = !pr.IsEnemy && pr.Style.StartsWith("archer_rain") && pr.Pos.Y < GroundY;
            bool falconHitZoneEdge = !pr.IsEnemy && pr.Style == "archer_falcon_bolt" && (pr.Pos.X <= 44f || pr.Pos.X >= MathF.Min(WorldWidth, CurrentZoneMaxX) - 44f);
            bool outOfHorizontalBounds = isSkyRainArrow
                ? (pr.Pos.X < -180f || pr.Pos.X > WorldWidth + 180f || pr.Pos.Y < -520f)
                : (pr.Pos.X < 0 || pr.Pos.X > WorldWidth || pr.Pos.Y < -420f);
            if (enemyHitGround || playerReachedMaxRange || falconHitZoneEdge || pr.LifeTicks <= 0 || outOfHorizontalBounds)
            {
                if (pr.IsEnemy)
                {
                    VisualEvents.Add(new CombatVisualEvent
                    {
                        Kind = "enemy_proj_hit",
                        X = Math.Clamp(pr.Pos.X, 8f, WorldWidth - 8f),
                        Y = enemyHitGround ? MathF.Min(projSurfY, GroundY) - 2f : MathF.Min(pr.Pos.Y, GroundY - 6f),
                        Radius = MathF.Max(14f, pr.Radius * 1.6f),
                        Text = pr.Style,
                        Facing = pr.Vel.X >= 0f ? 1 : -1
                    });
                }
                if (!pr.IsEnemy && pr.Style == "archer_falcon_bolt")
                {
                    SpawnArcherGaleVortex(pr, Math.Clamp(pr.Pos.X, 44f, MathF.Min(WorldWidth, CurrentZoneMaxX) - 44f));
                }
                RemoveProjectileSafe(i, pr);
                continue;
            }
            if (!pr.IsEnemy)
            {
                if (pr.OwnerPlayerIndex < 0 || pr.OwnerPlayerIndex >= Players.Count) continue;
                var caster = Players[pr.OwnerPlayerIndex];
                CopyStats(GetPlayerStats(caster), _scratchStats);
                var st = _scratchStats;
                bool isPetProj = pr.Style is "ice_bead" or "ice_freeze" or "ice_prism" or "ice_star" or "golem_shard" or "water_drop" or "dragon_fang" or "dragon_tornado" or "tiger_fang" or "tiger_wheel";
                if (isPetProj)
                {
                    float bestPow = MathF.Max(st.Atk, st.Mag);
                    st.Atk = bestPow;
                    st.Mag = bestPow;
                }
                else if (pr.Style is "scythe_wave" or "fusion_frost_scythe" or "fusion_tiger_scythe") st.Mag += st.Atk * 0.5f;
                float segMinX = MathF.Min(prevProjX, pr.Pos.X);
                float segMaxX = MathF.Max(prevProjX, pr.Pos.X);
                for (int ei = 0; ei < Enemies.Count; ei++)
                {
                    var e = Enemies[ei];
                    if (e.Dead || e.InvulnTicks > 0 || pr.HitIds.Contains(e.Id)) continue;
                    float ecx = e.Hurtbox.Center.X;
                    float clampedX = Math.Clamp(ecx, segMinX, segMaxX);
                    float hdx = MathF.Abs(ecx - clampedX);
                    float hdy = MathF.Abs(e.Hurtbox.Center.Y - pr.Pos.Y);
                    if (hdx <= pr.Radius + e.Width * 0.50f && hdy <= pr.Radius + e.Height * 0.65f + 22f)
                    {
                        pr.HitIds.Add(e.Id);
                        bool isArcherBasicArrow = pr.Style is "archer_arrow" or "archer_gale_arrow" or "archer_spiral_arrow" or "archer_frost_arrow" or "archer_tiger_arrow" or "archer_frost_spiral" or "archer_tiger_spiral" or "archer_air_arrow";
                        bool isArcherRainArrow = pr.Style.StartsWith("archer_rain");
                        bool isArcherSkillProj = pr.Style == "archer_falcon_bolt" || isArcherRainArrow || pr.KnockbackOnHit >= 7.0f;
                        float effProjMult = pr.DamageMult;
                        // 苍鹰羽翼长弓 (WeaponSubKind == 1) 专属远距狙击特性：对距射手 >280px 的目标伤害 +8%
                        if (!isPetProj && caster.Class == PlayerClass.Archer && (isArcherBasicArrow || isArcherSkillProj))
                        {
                            var bLo = caster.Loadouts[caster.ActiveLoadoutIndex];
                            if (!string.IsNullOrEmpty(bLo.LeftHandUuid) &&
                                FindSharedItemByUuid(bLo.LeftHandUuid)?.WeaponSubKind == 1 &&
                                MathF.Abs(e.Hurtbox.Center.X - caster.Hurtbox.Center.X) > 280f)
                            {
                                effProjMult *= 1.08f;
                            }
                        }
                        // 穿云鹰眼4件套：每穿透1名敌人后续伤害递增 +8%
                        if (isArcherBasicArrow && st.PierceRampBonusSet && pr.HitIds.Count > 1)
                            effProjMult *= 1f + Math.Min(4, pr.HitIds.Count - 1) * 0.08f;
                        // 跳跃三向箭 / 幻羽回马三箭：异目标100%全额伤害；同目标副箭跳跃按 0.14x 防贴脸散弹刷伤，幻羽回马箭按 0.35x 结算！
                        bool isPartingVolley = pr.VolleyGroupId > 0 && _partingVolleyIds.Contains(pr.VolleyGroupId);
                        if (pr.VolleyGroupId > 0)
                        {
                            long vKey = ((long)pr.VolleyGroupId << 32) | (uint)e.Id;
                            int prevHits = _volleyHitCounts.GetValueOrDefault(vKey, 0);
                            _volleyHitCounts[vKey] = prevHits + 1;
                            if (prevHits > 0) effProjMult *= isPartingVolley ? 0.35f : 0.14f;
                        }
                        // 万箭天穹落：同一场箭雨对同一目标前4发全额，第5发以后按 0.64x 递减防止大体积BOSS吃满十余发超模！
                        if (isArcherRainArrow && pr.MultiHitTick > 0)
                        {
                            long rKey = ((long)pr.MultiHitTick << 32) | (uint)e.Id;
                            int prevRain = _arrowRainHitCounts.GetValueOrDefault(rKey, 0);
                            _arrowRainHitCounts[rKey] = prevRain + 1;
                            if (prevRain >= 4) effProjMult *= 0.64f;
                        }
                        ApplyDamageToEnemy(caster, st, e, pr.IsMagical, effProjMult, isSkill: isArcherSkillProj, isProc: isPetProj, isProjectile: true);
                        if (!e.Dead && e.HitstopIcdTicks <= 0 && pr.Style is "archer_spiral_arrow" or "archer_frost_spiral" or "archer_tiger_spiral")
                        {
                            e.HitstopTicks = Math.Max(e.HitstopTicks, 2);
                            e.HitstopIcdTicks = e.IsBoss ? 14 : 8;
                        }
                        if (!e.Dead && isPartingVolley)
                            ApplyStatus(e.Statuses, StatusType.Slow, 48);
                        if (!isPetProj && isArcherBasicArrow && !isArcherSkillProj)
                        {
                            if (pr.VolleyGroupId <= 0 || pr.HitIds.Count == 1)
                            {
                                bool isFourthSpiral = pr.Style is "archer_spiral_arrow" or "archer_frost_spiral" or "archer_tiger_spiral";
                                float mpGain = pr.Style == "archer_air_arrow"
                                    ? (pr.VolleyGroupId > 0 ? 0.3f : 0.5f)
                                    : (pr.HitIds.Count == 1 ? (pr.VolleyGroupId > 0 ? 0.9f : (isFourthSpiral ? 3.2f : 1.6f)) : 0.7f);
                                caster.Mp = MathF.Min(caster.MaxMp, caster.Mp + mpGain);
                            }
                        }
                        else if (!isPetProj && pr.Style is "arcane" or "staff_orb" or "scythe_wave" or "fusion_frost_wheel" or "fusion_tiger_wheel" or "fusion_frost_spear" or "fusion_frost_scythe" or "fusion_tiger_fang" or "fusion_tiger_scythe")
                        {
                            caster.Mp = MathF.Min(caster.MaxMp, caster.Mp + (pr.HitIds.Count == 1 ? 1.8f : 0.9f));
                        }
                        if (pr.KnockbackOnHit > 0f && !e.SuperArmor && !e.Dead)
                        {
                            float kDir = pr.Vel.X >= 0f ? 1f : -1f;
                            e.Vel.X = kDir * pr.KnockbackOnHit;
                            e.Vel.Y = MathF.Min(e.Vel.Y, -2.6f);
                            e.HitstunTicks = Math.Max(e.HitstunTicks, 14);
                        }
                        if (!e.Dead && pr.FusionTheme == 1 && (isArcherBasicArrow || isArcherSkillProj))
                            ApplyStatus(e.Statuses, StatusType.Slow, 85);
                        else if (!e.Dead && pr.FusionTheme == 2 && (isArcherBasicArrow || isArcherSkillProj) && !caster.IsPetFused)
                            ApplyTigerBurnToEnemy(caster, st, caster.ActiveSpirit, e, addStacks: 1,
                                overrideEvoForm: Math.Max(3, pr.SourcePetEvoForm > 1 ? pr.SourcePetEvoForm : caster.FusionEvoForm),
                                overrideStarLevel: pr.SourcePetEvoForm > 1 ? pr.SourcePetStarLevel : caster.FusionStarLevel);

                        // 神兵右箭被动「贯星裂甲」(star_piercer)：穿透第2名敌人或本次真实暴击时触发破甲裂击(内置2.4s冷却)
                        if (isArcherBasicArrow && caster.Class == PlayerClass.Archer)
                        {
                            var aLo = caster.Loadouts[caster.ActiveLoadoutIndex];
                            var eqArr = FindSharedItemByUuid(aLo.RightHandUuid);
                            if (eqArr?.GodPassiveId == "star_piercer" && (pr.HitIds.Count >= 2 || _lastHitWasCrit))
                            {
                                string icdKey = $"{caster.PlayerIndex}_star_piercer";
                                if (CurrentTick >= _godProcIcd.GetValueOrDefault(icdKey, 0))
                                {
                                    _godProcIcd[icdKey] = CurrentTick + 144;
                                    float infScale = 1f + Math.Clamp(eqArr.InfuseLevel - 1, 0, 4) * 0.08f;
                                    if (!e.Dead)
                                    {
                                        int abDur = e.IsBoss ? 66 : 165;
                                        e.ArmorBreakTicks = Math.Max(e.ArmorBreakTicks, abDur);
                                        ApplyDamageToEnemy(caster, st, e, false, 0.22f * infScale, isProc: true);
                                    }
                                    VisualEvents.Add(new CombatVisualEvent { Kind = "crit", X = e.Hurtbox.Center.X, Y = e.Pos.Y - 22f, Text = "贯星裂甲!" });
                                }
                            }
                        }
                        if (pr.Style == "archer_falcon_bolt")
                        {
                            if (pr.HitIds.Count == 1 && pr.PierceLeft > 1)
                            {
                                pr.LifeTicks = Math.Min(pr.LifeTicks, 5);
                            }
                            else
                            {
                                SpawnArcherGaleVortex(pr, e.Hurtbox.Center.X);
                                RemoveProjectileSafe(i, pr);
                                break;
                            }
                        }
                        // Fusion Grand Staff (fusion_frost_wheel / fusion_tiger_wheel): triggers a 68px elemental splash burst on its first hit!
                        if (!isPetProj && pr.HitIds.Count == 1 && (pr.Style == "fusion_frost_wheel" || pr.Style == "fusion_tiger_wheel"))
                        {
                            bool isFrostWheel = pr.Style == "fusion_frost_wheel";
                            Vec2 splashC = e.Hurtbox.Center;
                            for (int si = 0; si < Enemies.Count; si++)
                            {
                                var se = Enemies[si];
                                if (se.Dead || se.Id == e.Id || se.InvulnTicks > 0) continue;
                                if ((se.Hurtbox.Center - splashC).Length() <= 68f)
                                    ApplyDamageToEnemy(caster, st, se, isMagical: true, pr.DamageMult * 0.45f, isProc: true);
                            }
                            VisualEvents.Add(new CombatVisualEvent
                            {
                                Kind = "star_hit",
                                X = splashC.X,
                                Y = splashC.Y,
                                Radius = 48f,
                                Facing = pr.Vel.X >= 0f ? 1 : -1,
                                Text = isFrostWheel ? "frost_dragon" : "flame_tiger"
                            });
                        }
                        if (isPetProj)
                        {
                            var syn = ComputePetEquipSynergy(caster);
                            if (syn.MpOnPetHit > 0f && caster.ActiveSpirit != null && caster.ActiveSpirit.DownedTicks <= 0)
                                caster.Mp = MathF.Min(caster.MaxMp, caster.Mp + syn.MpOnPetHit);
                        }
                        if (pr.Style == "ice_freeze" || pr.Style == "ice_prism" || pr.Style == "ice_star" || pr.Style == "dragon_tornado")
                        {
                            int dur = pr.Style == "dragon_tornado" ? (e.IsBoss ? 60 : 72) : (e.IsBoss ? 45 : 75);
                            e.FreezeTicks = Math.Max(e.FreezeTicks, dur);
                            var sType = e.IsBoss ? StatusType.Slow : StatusType.Freeze;
                            ApplyStatus(e.Statuses, sType, dur);
                        }
                        else if (pr.Style == "dragon_fang")
                        {
                            ApplyStatus(e.Statuses, StatusType.Slow, 75);
                        }
                        else if (pr.Style is "tiger_fang" or "tiger_wheel")
                        {
                            var tigerSp = caster.ActiveSpirit;
                            int addSt = pr.Style == "tiger_wheel" ? 2 : 1;
                            int? snapForm = pr.SourcePetEvoForm > 0 ? pr.SourcePetEvoForm : null;
                            int? snapStar = pr.SourcePetEvoForm > 0 ? pr.SourcePetStarLevel : null;
                            ApplyTigerBurnToEnemy(caster, st, tigerSp, e, addSt, snapForm, snapStar);
                        }
                        // Purple Moon Form 4 star_nova triggers on first ice_star impact (once per volley, anchored to supporting surface)
                        if (pr.Style == "ice_star" && pr.StarNovaVolleyId > 0 && _triggeredStarNovaVolleys.Add(pr.StarNovaVolleyId))
                        {
                            Vec2 ringCenter = e.Hurtbox.Center;
                            float surfY = GetSurfaceYBelow(ringCenter.X, e.Pos.Y + e.Height);
                            for (int ni = 0; ni < Enemies.Count; ni++)
                            {
                                var em = Enemies[ni];
                                if (em.Dead || em.InvulnTicks > 0) continue;
                                if ((em.Hurtbox.Center - ringCenter).Length() <= 82f)
                                {
                                    ApplyDamageToEnemy(caster, st, em, isMagical: true, pr.StarNovaMult, isProc: true);
                                    ApplyStatus(em.Statuses, StatusType.Slow, 120);
                                }
                            }
                            VisualEvents.Add(new CombatVisualEvent { Kind = "star_nova", X = ringCenter.X, Y = surfY, Radius = 82f });
                            if (_triggeredStarNovaVolleys.Count > 64)
                            {
                                var activeVolleys = new HashSet<int>();
                                for (int pi = 0; pi < Projectiles.Count; pi++)
                                    if (Projectiles[pi].StarNovaVolleyId > 0) activeVolleys.Add(Projectiles[pi].StarNovaVolleyId);
                                _triggeredStarNovaVolleys.IntersectWith(activeVolleys);
                            }
                        }
                        pr.PierceLeft--;
                        if (pr.PierceLeft <= 0) { RemoveProjectileSafe(i, pr); break; }
                    }
                }
                if (playerArrowHitFloor && pr.Active)
                {
                    if (pr.Style.StartsWith("archer_rain"))
                    {
                        string rTheme = pr.FusionTheme == 1 ? "frost_dragon" : (pr.FusionTheme == 2 ? "flame_tiger" : "base");
                        VisualEvents.Add(new CombatVisualEvent { Kind = "archer_rain_impact", X = Math.Clamp(pr.Pos.X, 16f, WorldWidth - 16f), Y = GroundY - 2f, Radius = 28f, Facing = pr.Vel.X >= 0f ? 1 : -1, Text = rTheme });
                    }
                    RemoveProjectileSafe(i, pr);
                }
            }
            else if (pr.Active)
            {
                for (int pi = 0; pi < Players.Count; pi++)
                {
                    var pl = Players[pi];
                    if (pl.State == HfState.Dead || pl.InvulnTicks > 0) continue;
                    if ((pl.Hurtbox.Center - pr.Pos).Length() <= pr.Radius + pl.Width * 0.5f)
                    {
                        float projDmg = pr.BaseDamage > 0f ? pr.BaseDamage * pr.DamageMult : pr.DamageMult * 22f;
                        bool isMagProj = pr.IsMagical || pr.Style is "boss_dark_orb" or "boss_light" or "boss_ice_orb" or "boss_shadow_star" or "boss_venom";
                        DealEnemyDamageToPlayer(pl, projDmg, pr.Pos.X, knockbackX: 5f, isMagical: isMagProj);
                        if (pr.Style == "boss_ice_orb")
                            ApplyStatus(pl.Statuses, StatusType.Slow, 120);
                        VisualEvents.Add(new CombatVisualEvent
                        {
                            Kind = "enemy_proj_hit",
                            X = pr.Pos.X,
                            Y = pr.Pos.Y,
                            Radius = MathF.Max(14f, pr.Radius * 1.8f),
                            Text = pr.Style,
                            Facing = pr.Vel.X >= 0f ? 1 : -1
                        });
                        RemoveProjectileSafe(i, pr);
                        break;
                    }
                }
            }
        }
        }
        finally
        {
            _inStepProjectiles = false;
            for (int pi = Projectiles.Count - 1; pi >= 0; pi--)
                if (!Projectiles[pi].Active) Projectiles.RemoveAt(pi);
            if (Projectiles.Count == 0)
            {
                if (_partingVolleyIds.Count > 0) _partingVolleyIds.Clear();
                if (_volleyHitCounts.Count > 0) _volleyHitCounts.Clear();
                if (ArrowRainStorms.Count == 0 && _arrowRainHitCounts.Count > 0) _arrowRainHitCounts.Clear();
            }
            else if (_partingVolleyIds.Count > 64)
            {
                var activeVIds = new HashSet<int>();
                for (int pi = 0; pi < Projectiles.Count; pi++)
                    if (Projectiles[pi].VolleyGroupId > 0) activeVIds.Add(Projectiles[pi].VolleyGroupId);
                _partingVolleyIds.IntersectWith(activeVIds);
            }
        }
    }

    private ItemInstance? FindPlayerOrSharedItemByUuid(PlayerEntity p, string? uuid)
    {
        if (string.IsNullOrEmpty(uuid)) return null;
        var shared = FindSharedItemByUuid(uuid);
        if (shared != null) return shared;
        for (int i = 0; i < p.Inventory.Count; i++)
            if (p.Inventory[i].Uuid == uuid) return p.Inventory[i];
        return null;
    }

    private bool HasDragonChargeStaff(PlayerEntity p)
    {
        if (p.Class != PlayerClass.Mage) return false;
        var lo = p.Loadouts[Math.Clamp(p.ActiveLoadoutIndex, 0, p.Loadouts.Length - 1)];
        string? wUuid = lo.IsTwoHanded ? lo.TwoHandUuid : lo.RightHandUuid;
        var w = FindPlayerOrSharedItemByUuid(p, wUuid);
        return w != null && (w.GodPassiveId == "dragon_charge_rush" || w.Name.Contains("苍龙"));
    }

    private void SpawnDragonHeadRush(PlayerEntity p, StatBlock st, bool isFullCharge)
    {
        float dir = p.Facing >= 0 ? 1f : -1f;
        float cx = p.Pos.X + p.Width * 0.5f + dir * 48f;
        float cy = p.Pos.Y + p.Height * 0.44f;
        var lo = p.Loadouts[Math.Clamp(p.ActiveLoadoutIndex, 0, p.Loadouts.Length - 1)];
        string? wUuid = lo.IsTwoHanded ? lo.TwoHandUuid : lo.RightHandUuid;
        var w = FindPlayerOrSharedItemByUuid(p, wUuid);
        float chargeScale = isFullCharge ? 1.38f : (0.52f + 0.52f * Math.Clamp(p.ChargeProgress, 0f, 1f));
        float maxDist = 1280f * 0.75f;
        p.Mp = MathF.Min(p.MaxMp, p.Mp + (isFullCharge ? 4.5f : 2.0f));
        Projectiles.Add(new ProjectileEntity
        {
            Active = true,
            OwnerPlayerIndex = p.PlayerIndex,
            IsEnemy = false,
            IsMagical = true,
            IsPiercing = true,
            PierceLeft = 999,
            Pos = new Vec2(cx, cy),
            Vel = new Vec2(dir * 13.5f, 0f),
            Radius = (isFullCharge ? 68f : 52f) + Math.Clamp((w?.InfuseLevel ?? 1) - 1, 0, 4) * 2.0f,
            DamageMult = chargeScale,
            LifeTicks = 120,
            MaxTravelDist = maxDist,
            TravelledDist = 0f,
            MultiHitTick = 0,
            IsFullCharge = isFullCharge,
            Style = "dragon_head_rush"
        });
        VisualEvents.Add(new CombatVisualEvent { Kind = "crit", X = p.Pos.X + p.Width * 0.5f, Y = p.Pos.Y - 26f, Text = isFullCharge ? "玄冰龙波!" : "冰龙冲击!" });
        VisualEvents.Add(new CombatVisualEvent { Kind = "god_star_burst", X = cx, Y = cy, Radius = 58f, Facing = p.Facing });
    }

    private void StepMeteors()
    {
        _inStepMeteors = true;
        try
        {
            for (int i = Meteors.Count - 1; i >= 0; i--)
            {
                if (i >= Meteors.Count) continue;
                var m = Meteors[i];
                if (m.DelayTicks <= -9000)
                {
                    if (i < Meteors.Count && ReferenceEquals(Meteors[i], m)) Meteors.RemoveAt(i);
                    continue;
                }
                m.DelayTicks--;
                if (m.DelayTicks <= 0)
                {
                    if (m.OwnerPlayerIndex < 0)
                    {
                        float hitR = MathF.Max(82f, m.ImpactRadius);
                        string impKind = m.MeteorStyle == 1 ? "boss_crag_impact" : (m.MeteorStyle == 2 ? "boss_arcane_impact" : (m.MeteorStyle == 3 ? "boss_totem_impact" : "meteor"));
                        VisualEvents.Add(new CombatVisualEvent { Kind = impKind, X = m.X, Y = m.Y, Radius = hitR, Facing = 1 });
                        if (impKind != "meteor")
                            VisualEvents.Add(new CombatVisualEvent { Kind = "meteor", X = m.X, Y = m.Y, Radius = hitR, Facing = 1 });
                        for (int pi = 0; pi < Players.Count; pi++)
                        {
                            var pl = Players[pi];
                            if (pl.State == HfState.Dead || pl.InvulnTicks > 0) continue;
                            if (MathF.Abs(pl.Hurtbox.Center.X - m.X) <= hitR && pl.Pos.Y + pl.Height >= m.Y - 78f && pl.Pos.Y + pl.Height <= m.Y + 38f)
                                DealEnemyDamageToPlayer(pl, m.MagSnapshot, m.X, knockbackX: 8.2f, isMagical: m.MeteorStyle != 1);
                        }
                        m.DelayTicks = -9999;
                        if (i < Meteors.Count && ReferenceEquals(Meteors[i], m)) Meteors.RemoveAt(i);
                        continue;
                    }
                    PlayerEntity? caster = null;
                    for (int pi = 0; pi < Players.Count; pi++)
                        if (Players[pi].PlayerIndex == m.OwnerPlayerIndex) { caster = Players[pi]; break; }
                    VisualEvents.Add(new CombatVisualEvent { Kind = "meteor", X = m.X, Y = m.Y - 20, Radius = 95 });
                    if (caster != null)
                    {
                        CopyStats(GetPlayerStats(caster), _scratchStats);
                        var st = _scratchStats;
                        st.Mag = m.MagSnapshot;
                        st.CritRate = m.CritSnapshot;
                        for (int ei = 0; ei < Enemies.Count; ei++)
                        {
                            var e = Enemies[ei];
                            if (e.Dead || e.InvulnTicks > 0) continue;
                            if (MathF.Abs(e.Hurtbox.Center.X - m.X) <= 95f && MathF.Abs((e.Pos.Y + e.Height) - m.Y) <= 135f)
                                ApplyDamageToEnemy(caster, st, e, true, 1.45f, isSkill: true);
                        }
                    }
                    m.DelayTicks = -9999;
                    if (i < Meteors.Count && ReferenceEquals(Meteors[i], m)) Meteors.RemoveAt(i);
                }
            }
        }
        finally
        {
            _inStepMeteors = false;
            for (int mi = Meteors.Count - 1; mi >= 0; mi--)
                if (Meteors[mi].DelayTicks <= -9000) Meteors.RemoveAt(mi);
        }
    }

    private void StepEarthSpikes()
    {
        _inStepEarthSpikes = true;
        try
        {
        for (int i = EarthSpikes.Count - 1; i >= 0; i--)
        {
            if (i >= EarthSpikes.Count) continue;
            var sp = EarthSpikes[i];
            if (sp.DelayTicks <= -9000)
            {
                if (i < EarthSpikes.Count && ReferenceEquals(EarthSpikes[i], sp)) EarthSpikes.RemoveAt(i);
                continue;
            }
            sp.DelayTicks--;
            if (sp.DelayTicks <= 0)
            {
                if (sp.OwnerPlayerIndex < 0)
                {
                    VisualEvents.Add(new CombatVisualEvent { Kind = "boss_earth_spike", X = sp.X, Y = sp.Y, Radius = 72f, Facing = sp.Facing });
                    for (int pi = 0; pi < Players.Count; pi++)
                    {
                        var pl = Players[pi];
                        if (pl.State == HfState.Dead || pl.InvulnTicks > 0) continue;
                        if (MathF.Abs(pl.Hurtbox.Center.X - sp.X) <= 52f && pl.Pos.Y + pl.Height >= sp.Y - 72f && pl.Pos.Y + pl.Height <= sp.Y + 28f)
                            DealEnemyDamageToPlayer(pl, sp.MagSnapshot, sp.X, knockbackX: 7.0f, isMagical: false);
                    }
                    sp.DelayTicks = -9999;
                    if (i < EarthSpikes.Count && ReferenceEquals(EarthSpikes[i], sp)) EarthSpikes.RemoveAt(i);
                    continue;
                }
                PlayerEntity? caster = null;
                for (int pi = 0; pi < Players.Count; pi++)
                    if (Players[pi].PlayerIndex == sp.OwnerPlayerIndex) { caster = Players[pi]; break; }
                string spTag = sp.FusionTheme == 1 ? "frost_dragon" : (sp.FusionTheme == 2 ? "flame_tiger" : "");
                VisualEvents.Add(new CombatVisualEvent
                {
                    Kind = "earth_spike",
                    X = sp.X,
                    Y = sp.Y,
                    Radius = sp.FusionTheme > 0 ? 68f : 58f,
                    Facing = sp.Facing,
                    Text = spTag
                });
                if (caster != null)
                {
                    CopyStats(GetPlayerStats(caster), _scratchStats);
                    var st = _scratchStats;
                    st.Mag = sp.MagSnapshot;
                    st.CritRate = sp.CritSnapshot;
                    float hitHalfW = sp.FusionTheme > 0 ? 68f : 62f;
                    float dmgMult = sp.FusionTheme == 2 ? 1.38f : (sp.FusionTheme == 1 ? 1.32f : 1.25f);
                    foreach (var e in Enemies)
                    {
                        if (e.Dead || e.InvulnTicks > 0) continue;
                        if (MathF.Abs(e.Hurtbox.Center.X - sp.X) <= hitHalfW + e.Width * 0.45f && MathF.Abs((e.Pos.Y + e.Height) - sp.Y) <= 128f)
                        {
                            ApplyDamageToEnemy(caster, st, e, true, dmgMult, isSkill: true);
                            if (!e.Dead)
                            {
                                if (sp.FusionTheme == 1)
                                {
                                    if (!e.IsBoss)
                                    {
                                        e.FreezeTicks = Math.Max(e.FreezeTicks, 66);
                                        ApplyStatus(e.Statuses, StatusType.Freeze, 66);
                                    }
                                    else
                                    {
                                        ApplyStatus(e.Statuses, StatusType.Slow, 120);
                                    }
                                }
                                else if (sp.FusionTheme == 2)
                                {
                                    ApplyTigerBurnToEnemy(caster, st, caster.ActiveSpirit, e, addStacks: 2,
                                        overrideEvoForm: Math.Max(1, sp.FusionEvoForm), overrideStarLevel: sp.FusionStarLevel);
                                }
                            }
                            if (!e.SuperArmor && (sp.FusionTheme != 1 || e.IsBoss))
                                e.Vel.Y = Math.Min(e.Vel.Y, -7.2f);
                        }
                    }
                }
                sp.DelayTicks = -9999;
                if (i < EarthSpikes.Count && ReferenceEquals(EarthSpikes[i], sp)) EarthSpikes.RemoveAt(i);
            }
        }
        }
        finally
        {
            _inStepEarthSpikes = false;
            for (int si = EarthSpikes.Count - 1; si >= 0; si--)
                if (EarthSpikes[si].DelayTicks <= -9000) EarthSpikes.RemoveAt(si);
        }
    }

    private readonly HashSet<long> _firePillarHitDedupe = new();
    private void StepFirePillars()
    {
        _firePillarHitDedupe.Clear();
        for (int i = FirePillars.Count - 1; i >= 0; i--)
        {
            var fp = FirePillars[i];
            fp.TicksLeft--;
            if (fp.TicksLeft > 0 && fp.TicksLeft < 27 && fp.TicksLeft % 9 == 0)
            {
                PlayerEntity? caster = (fp.OwnerPlayerIndex >= 0 && fp.OwnerPlayerIndex < Players.Count) ? Players[fp.OwnerPlayerIndex] : null;
                if (caster != null)
                {
                    CopyStats(GetPlayerStats(caster), _scratchStats);
                    var st = _scratchStats;
                    st.Mag = fp.MagSnapshot;
                    st.CritRate = fp.CritSnapshot;
                    float hitHalfW = fp.FusionTheme > 0 ? 66f : 58f;
                    float tickMult = fp.FusionTheme == 2 ? 0.66f : (fp.FusionTheme == 1 ? 0.62f : 0.58f);
                    foreach (var e in Enemies)
                    {
                        if (e.Dead || e.InvulnTicks > 0) continue;
                        if (MathF.Abs(e.Hurtbox.Center.X - fp.X) <= hitHalfW && MathF.Abs((e.Pos.Y + e.Height) - fp.Y) <= 170f)
                        {
                            long hitKey = ((long)fp.OwnerPlayerIndex << 32) | (uint)e.Id;
                            if (!_firePillarHitDedupe.Add(hitKey)) continue;
                            ApplyDamageToEnemy(caster, st, e, true, tickMult, isSkill: true);
                            if (!e.Dead)
                            {
                                if (fp.FusionTheme == 1)
                                    ApplyStatus(e.Statuses, StatusType.Slow, 105);
                                else if (fp.FusionTheme == 2)
                                    ApplyTigerBurnToEnemy(caster, st, caster.ActiveSpirit, e, addStacks: 1,
                                        overrideEvoForm: Math.Max(1, fp.FusionEvoForm), overrideStarLevel: fp.FusionStarLevel);
                            }
                            if (!e.SuperArmor && (fp.FusionTheme != 1 || e.IsBoss))
                            {
                                float pushDir = e.Hurtbox.Center.X >= fp.CenterX ? 1f : -1f;
                                e.Vel.X = pushDir * 6.5f;
                                e.Vel.Y = Math.Min(e.Vel.Y, -3.5f);
                            }
                        }
                    }
                }
            }
            if (fp.TicksLeft <= 0) FirePillars.RemoveAt(i);
        }
    }

    private void SpawnArcherGaleVortex(ProjectileEntity pr, float worldX)
    {
        if (pr.OwnerPlayerIndex < 0 || pr.OwnerPlayerIndex >= Players.Count) return;
        var caster = Players[pr.OwnerPlayerIndex];
        var st = GetPlayerStats(caster);
        float vx = Math.Clamp(worldX, 46f, MathF.Min(WorldWidth, CurrentZoneMaxX) - 46f);
        float surfY = GetSurfaceYBelow(vx, pr.Pos.Y - 8f);
        if (surfY < GroundY - 12f)
        {
            bool anyMobOnUpperPlat = false;
            bool anyMobOnGroundBelow = false;
            for (int ei = 0; ei < Enemies.Count; ei++)
            {
                var em = Enemies[ei];
                if (em.Dead) continue;
                float emFootY = em.Pos.Y + em.Height;
                float adx = MathF.Abs(em.Hurtbox.Center.X - vx);
                if (!anyMobOnUpperPlat && adx <= 195f && MathF.Abs(emFootY - surfY) <= 58f) anyMobOnUpperPlat = true;
                if (!anyMobOnGroundBelow && adx <= 215f && MathF.Abs(emFootY - GroundY) <= 65f) anyMobOnGroundBelow = true;
            }
            if (!anyMobOnUpperPlat && anyMobOnGroundBelow)
                surfY = GroundY;
        }
        GaleVortices.Add(new GaleVortexHazard
        {
            X = vx,
            Y = surfY,
            Radius = pr.FusionTheme > 0 ? 172f : 156f,
            TicksLeft = 126,
            MaxTicks = 126,
            OwnerPlayerIndex = pr.OwnerPlayerIndex,
            AtkSnapshot = st.Atk,
            CritSnapshot = st.CritRate,
            TickDamageMult = (pr.FusionTheme > 0 ? 0.48f : 0.42f) * MathF.Max(1f, pr.SkillLvMult),
            FusionTheme = pr.FusionTheme,
            FusionEvoForm = caster.FusionEvoForm,
            FusionStarLevel = caster.FusionStarLevel
        });
        string vTheme = pr.FusionTheme == 1 ? "frost_dragon" : (pr.FusionTheme == 2 ? "flame_tiger" : "base");
        VisualEvents.Add(new CombatVisualEvent { Kind = "archer_vortex_spawn", X = vx, Y = surfY, Radius = 74f, Facing = pr.Vel.X >= 0f ? 1 : -1, Text = vTheme });
    }

    private void StepGaleVortices()
    {
        if (GaleVortices.Count == 0) return;
        for (int i = GaleVortices.Count - 1; i >= 0; i--)
        {
            var gv = GaleVortices[i];
            gv.TicksLeft--;
            PlayerEntity? caster = (gv.OwnerPlayerIndex >= 0 && gv.OwnerPlayerIndex < Players.Count) ? Players[gv.OwnerPlayerIndex] : null;
            bool doDamageTick = (gv.MaxTicks - gv.TicksLeft) % 18 == 1;
            if (caster != null && caster.State != HfState.Dead)
            {
                var st = _scratchStats;
                if (doDamageTick)
                {
                    CopyStats(GetPlayerStats(caster), st);
                    st.Atk = gv.AtkSnapshot;
                    st.CritRate = gv.CritSnapshot;
                }
                float zoneEdgeX = MathF.Min(WorldWidth, CurrentZoneMaxX) - 20f;
                for (int ei = 0; ei < Enemies.Count; ei++)
                {
                    var e = Enemies[ei];
                    if (e.Dead) continue;
                    float dx = gv.X - e.Hurtbox.Center.X;
                    float absDx = MathF.Abs(dx);
                    float dy = gv.Y - (e.Pos.Y + e.Height);
                    if (absDx <= gv.Radius && MathF.Abs(dy) <= 195f)
                    {
                        // 持续聚风柔化吸附：在核心 [8..36px] 区间平滑衰减牵引力并阻尼横向惯性，彻底消除 ±14px 左右乒乓抖动！
                        if (!e.SuperArmor && absDx > 8f && MathF.Abs(dy) <= 78f)
                        {
                            float pullRamp = Math.Clamp((absDx - 8f) / 28f, 0f, 1f);
                            float pullStep = Math.Clamp(dx * 0.11f, -3.4f, 3.4f) * pullRamp;
                            e.Pos = new Vec2(Math.Clamp(e.Pos.X + pullStep, 20f, MathF.Max(20f, zoneEdgeX - e.Width)), e.Pos.Y);
                            e.Vel.X *= (0.55f + 0.30f * pullRamp);
                        }
                        if (doDamageTick && e.InvulnTicks <= 0)
                        {
                            ApplyDamageToEnemy(caster, st, e, false, gv.TickDamageMult, isSkill: true);
                            if (!e.Dead)
                            {
                                ApplyStatus(e.Statuses, StatusType.Slow, 75);
                                if (gv.FusionTheme == 1 && !e.IsBoss && gv.TicksLeft <= 36)
                                {
                                    e.FreezeTicks = Math.Max(e.FreezeTicks, 45);
                                    ApplyStatus(e.Statuses, StatusType.Freeze, 45);
                                }
                                else if (gv.FusionTheme == 2)
                                {
                                    ApplyTigerBurnToEnemy(caster, st, caster.ActiveSpirit, e, addStacks: 1,
                                        overrideEvoForm: Math.Max(3, gv.FusionEvoForm), overrideStarLevel: gv.FusionStarLevel);
                                }
                            }
                        }
                    }
                }
            }
            if (gv.TicksLeft <= 0) GaleVortices.RemoveAt(i);
        }
    }

    private void StepArrowRainStorms()
    {
        if (ArrowRainStorms.Count == 0)
        {
            if (_volleyHitCounts.Count > 256) _volleyHitCounts.Clear();
            if (_arrowRainHitCounts.Count > 256) _arrowRainHitCounts.Clear();
            return;
        }
        for (int i = ArrowRainStorms.Count - 1; i >= 0; i--)
        {
            var strm = ArrowRainStorms[i];
            PlayerEntity? rainCaster = (strm.OwnerPlayerIndex >= 0 && strm.OwnerPlayerIndex < Players.Count) ? Players[strm.OwnerPlayerIndex] : null;
            if (rainCaster == null || (rainCaster.State == HfState.Dead && strm.SpawnedBolts == 0))
            {
                ArrowRainStorms.RemoveAt(i);
                continue;
            }
            strm.TickTimer++;
            if (strm.TickTimer % 2 == 1 && strm.SpawnedBolts < strm.TotalBolts)
            {
                int idx = strm.SpawnedBolts++;
                // Deterministic golden-ratio sweep across [StartX .. EndX] so every lane (floating platforms & ground) gets hit evenly!
                float t01 = strm.TotalBolts > 1 ? ((idx * 0.618034f) % 1.0f) : 0.5f;
                float targetGroundX = strm.StartX + (strm.EndX - strm.StartX) * t01;
                float vy = 15.6f;
                float vx = strm.Facing * 4.6f;
                float fallTicks = MathF.Max(8f, (GroundY - strm.SkyY) / vy);
                float spawnX = targetGroundX - vx * fallTicks * 0.72f;
                string rainStyle = strm.FusionTheme == 1 ? "archer_rain_frost" : (strm.FusionTheme == 2 ? "archer_rain_tiger" : "archer_rain_arrow");

                Projectiles.Add(new ProjectileEntity
                {
                    Active = true,
                    OwnerPlayerIndex = strm.OwnerPlayerIndex,
                    IsMagical = false,
                    IsPiercing = true,
                    PierceLeft = 6,
                    PiercesPlatforms = true, // 核心空间机制：箭雨100%无视单向浮台阻挡，打中浮台怪后继续穿透浮台直落底层地面！
                    FusionTheme = strm.FusionTheme,
                    SourcePetEvoForm = Math.Max(3, strm.FusionEvoForm),
                    SourcePetStarLevel = strm.FusionStarLevel,
                    MultiHitTick = strm.StormCastId,
                    Pos = new Vec2(spawnX, strm.SkyY),
                    Vel = new Vec2(vx, vy),
                    Radius = 15f,
                    DamageMult = strm.BoltDamageMult,
                    LifeTicks = 80,
                    Style = rainStyle
                });
            }
            if (strm.SpawnedBolts >= strm.TotalBolts)
                ArrowRainStorms.RemoveAt(i);
        }
    }

    private void StepSwordQiPillars()
    {
        if (SwordQiPillars.Count == 0)
        {
            if (_swordQiCastHitCounts.Count > 0) _swordQiCastHitCounts.Clear();
            return;
        }
        for (int i = SwordQiPillars.Count - 1; i >= 0; i--)
        {
            var sp = SwordQiPillars[i];
            sp.DelayTicks--;
            if (sp.DelayTicks <= 0)
            {
                VisualEvents.Add(new CombatVisualEvent
                {
                    Kind = "sw_ult_pillar",
                    X = sp.X,
                    Y = sp.Y,
                    Radius = 114f + sp.WaveIndex * 11f,
                    Facing = sp.Facing,
                    Text = sp.FusionTheme == 1 ? "frost" : (sp.FusionTheme == 2 ? "tiger" : "")
                });
                PlayerEntity? caster = (sp.OwnerPlayerIndex >= 0 && sp.OwnerPlayerIndex < Players.Count) ? Players[sp.OwnerPlayerIndex] : null;
                if (caster != null && caster.State != HfState.Dead)
                {
                    var st = GetPlayerStats(caster);
                    _swordQiCastHitCounts.TryGetValue(sp.CastId, out var hitMap);
                    for (int ei = 0; ei < Enemies.Count; ei++)
                    {
                        var e = Enemies[ei];
                        if (e.Dead || e.InvulnTicks > 0) continue;
                        if (MathF.Abs(e.Hurtbox.Center.X - sp.X) <= 74f + e.Width * 0.45f &&
                            MathF.Abs((e.Pos.Y + e.Height) - sp.Y) <= 136f)
                        {
                            int prevHits = hitMap != null ? hitMap.GetValueOrDefault(e.Id, 0) : 0;
                            if (prevHits >= 3) continue; // Cap at 3 total hits per cast on a single boss/target
                            if (hitMap != null) hitMap[e.Id] = prevHits + 1;

                            float effMult = prevHits == 0 ? sp.DamageMult : (sp.DamageMult * 0.24f);
                            ApplyDamageToEnemy(caster, st, e, isMagical: false, effMult, isSkill: true);
                            if (!e.Dead)
                            {
                                if (sp.FusionTheme == 1 && prevHits == 0)
                                {
                                    if (!e.IsBoss)
                                    {
                                        e.FreezeTicks = Math.Max(e.FreezeTicks, 78);
                                        ApplyStatus(e.Statuses, StatusType.Freeze, 78);
                                    }
                                    else
                                    {
                                        ApplyStatus(e.Statuses, StatusType.Slow, 135);
                                    }
                                }
                                else if (sp.FusionTheme == 2 && prevHits == 0)
                                {
                                    ApplyTigerBurnToEnemy(caster, st, caster.ActiveSpirit, e, addStacks: 3, overrideEvoForm: caster.FusionEvoForm, overrideStarLevel: caster.FusionStarLevel);
                                }
                            }
                            if (!e.SuperArmor)
                            {
                                e.Vel.X = sp.Facing * 6.4f;
                                e.Vel.Y = Math.Min(e.Vel.Y, -9.0f);
                                e.HitstunTicks = Math.Max(e.HitstunTicks, 15);
                                if (prevHits == 0 && !e.IsBoss && sp.FusionTheme != 1)
                                {
                                    ApplyStatus(e.Statuses, StatusType.Stun, 54);
                                    VisualEvents.Add(new CombatVisualEvent { Kind = "miss", X = e.Hurtbox.Center.X, Y = e.Pos.Y - 22f, Text = "眩晕!" });
                                }
                            }
                        }
                    }
                }
                SwordQiPillars.RemoveAt(i);
            }
        }
        if (SwordQiPillars.Count == 0)
            _swordQiCastHitCounts.Clear();
    }

    private EnemyEntity? FindNearestEnemy(Vec2 fromPos, float maxDist, bool requireVulnerable)
    {
        EnemyEntity? best = null;
        float bestSq = maxDist * maxDist;
        for (int i = 0; i < Enemies.Count; i++)
        {
            var e = Enemies[i];
            if (e.Dead || (requireVulnerable && e.InvulnTicks > 0)) continue;
            float dx = e.Hurtbox.Center.X - fromPos.X;
            float dy = e.Hurtbox.Center.Y - fromPos.Y;
            float d2 = dx * dx + dy * dy;
            if (d2 < bestSq) { bestSq = d2; best = e; }
        }
        return best;
    }

    private void StepSpirits()
    {
        foreach (var p in Players)
        {
            var activeSp = p.ActiveSpirit;
            if (p.State != HfState.Dead && activeSp != null && activeSp.DownedTicks <= 0)
            {
                if (p.SpiritMode == SpiritMode.Assist)
                {
                    p.Hp = Math.Min(p.MaxHp, p.Hp + 2.0f / 60f);
                    p.Mp = Math.Min(p.MaxMp, p.Mp + 2.2f / 60f);
                }
                else if (p.SpiritMode == SpiritMode.Follow)
                {
                    p.Mp = Math.Min(p.MaxMp, p.Mp + 1.8f / 60f);
                }
            }

            if (activeSp != null)
            {
                var petSyn = ComputePetEquipSynergy(p);
                int k = 0;
                var sp = activeSp;
                if (sp.HitFlashTicks > 0) sp.HitFlashTicks--;
                if (sp.HurtRecoilTicks > 0) sp.HurtRecoilTicks--;
                if (sp.InvulnTicks > 0) sp.InvulnTicks--;
                if (sp.ReviveFlashTicks > 0) sp.ReviveFlashTicks--;
                if (sp.ActionAnimTicks > 0) { sp.ActionAnimTicks--; if (sp.ActionAnimTicks == 0) sp.ActionAnimKind = 0; }
                if (sp.AbsorbPulseTicks > 0) sp.AbsorbPulseTicks--;
                sp.IsAbsorbingLoot = false;

                // Royal Pet Armor Fusion active/casting: pet merges into hero's armor (immune to damage, no separate field body, preserves 480px/440px auto-pickup centered on fused hero!)
                if (p.IsPetFusionBusy && p.State != HfState.Dead)
                {
                    sp.Pos = p.Hurtbox.Center;
                    sp.Vel = default;
                    sp.Facing = p.Facing;
                    sp.PendingSkillTicks = 0;
                    sp.PendingSkillKind = 0;
                    sp.PendingSkillTargetId = -1;
                    sp.PendingSkillMult = 0f;
                    sp.ActionAnimTicks = 0;
                    sp.ActionAnimKind = 0;
                    sp.HurtRecoilTicks = 0;
                    sp.HitFlashTicks = 0;

                    if (p.IsPetFused && sp.HasAutoPickup && sp.Level >= PetAutoPickupUnlockLevel && p.SpiritMode != SpiritMode.Follow)
                    {
                        float fusedCoinRange = PetCatalog.GetCoinRadius(sp.LineId) + (p.Class == PlayerClass.Archer ? 135f : 0f);
                        for (int li = Loots.Count - 1; li >= 0; li--)
                        {
                            var l = Loots[li];
                            if (l.PickupDelayTicks > 0 || l.AbsorbPlayerIndex >= 0) continue;
                            if ((l.Pos - p.Hurtbox.Center).Length() <= fusedCoinRange)
                            {
                                if (l.Kind == LootKind.Equipment && IsSharedBagFull) continue;
                                l.AbsorbPlayerIndex = p.PlayerIndex;
                                l.AbsorbProgress = 0f;
                                l.AbsorbStartPos = l.Pos;
                            }
                        }
                    }
                    continue;
                }

                // Owner dead -> pet stays dead alongside owner until owner revives
                if (p.State == HfState.Dead)
                {
                    sp.Hp = 0f;
                    sp.DownedTicks = Math.Max(sp.DownedTicks, 999999);
                    sp.PendingSkillTicks = 0;
                    sp.PendingSkillKind = 0;
                    sp.PendingSkillTargetId = -1;
                    sp.Pos = new Vec2(
                        Math.Clamp(p.Pos.X + p.Width * 0.5f - p.Facing * 28f, 24f, GetPetZoneMaxX(24f)),
                        Math.Clamp(p.Pos.Y + p.Height - 16f, 72f, GroundY - 14f));
                    sp.Vel = new Vec2(0f, 0f);
                    continue;
                }

                // Downed Spirit Cocoon / Infinite Pet Revive recharge phase
                if (sp.DownedTicks > 0)
                {
                    float orbitAng = CurrentTick * 0.09f + k * MathF.PI;
                    float cocoTx = p.Pos.X + p.Width * 0.5f - p.Facing * 30f + MathF.Cos(orbitAng) * 14f;
                    float cocoTy = p.Pos.Y - 18f + MathF.Sin(orbitAng) * 8f;
                    sp.Vel.X = (sp.Vel.X + (cocoTx - sp.Pos.X) * 0.18f) * 0.72f;
                    sp.Vel.Y = (sp.Vel.Y + (cocoTy - sp.Pos.Y) * 0.18f) * 0.72f;
                    sp.Pos += sp.Vel;
                    sp.Pos.X = Math.Clamp(sp.Pos.X, 24f, GetPetZoneMaxX(24f));
                    sp.Pos.Y = Math.Clamp(sp.Pos.Y, 72f, GroundY - 14f);

                    if (InfinitePetRevive)
                    {
                        if (sp.DownedTicks > 540) sp.DownedTicks = 540;
                        sp.DownedTicks--;
                        if (sp.DownedTicks <= 0)
                        {
                            sp.DownedTicks = 0;
                            sp.Hp = sp.MaxHp;
                            sp.Mp = sp.MaxMp;
                            sp.InvulnTicks = 90;
                            sp.ReviveFlashTicks = 45;
                            VisualEvents.Add(new CombatVisualEvent
                            {
                                Kind = "pet_revive",
                                X = sp.Pos.X,
                                Y = sp.Pos.Y,
                                Text = $"{sp.Name} 重生!",
                                Radius = EncodePetVfxLineRadius(sp)
                            });
                        }
                    }
                    continue;
                }

                const float PetFootOffset = 18f;
                bool canFly = PetCatalog.CanFly(sp.LineId);
                float archerPetBonus = p.Class == PlayerClass.Archer ? 135f : 0f;
                float coinRange = PetCatalog.GetCoinRadius(sp.LineId) + archerPetBonus;
                float leashDist = PetCatalog.GetLeashDistance(sp.LineId) + archerPetBonus + (sp.LineId == "flame_tiger" ? 70f : 0f);

                float tx = p.Pos.X + p.Width * 0.5f - p.Facing * (56f + p.PlayerIndex * 26f);
                float ty = canFly ? (p.Pos.Y - 30f + MathF.Sin(CurrentTick * 0.022f) * 1.8f) : (p.Pos.Y + p.Height - PetFootOffset);
                float chaseGain = canFly ? 0.038f : 0.036f;

                // Passive Auto-Pickup target search within pet's coin range (380px ground pets / 480px Ice Dragon)
                LootDrop? passiveLoot = null;
                if (p.State != HfState.Dead && p.SpiritMode != SpiritMode.Follow && sp.HasAutoPickup && sp.Level >= PetAutoPickupUnlockLevel && Loots.Count > 0)
                {
                    bool bagFull = IsSharedBagFull;
                    float bestD = coinRange;
                    for (int li = 0; li < Loots.Count; li++)
                    {
                        var l = Loots[li];
                        if (l.PickupDelayTicks > 0 || l.AbsorbPlayerIndex >= 0) continue;
                        if (bagFull && l.Kind == LootKind.Equipment) continue;
                        if (!canFly && sp.Pos.Y - l.Pos.Y > 265f) continue; // Skip unreachable high-ledge loot above ground pet magnetic grab height
                        float d = MathF.Min((l.Pos - p.Hurtbox.Center).Length(), (l.Pos - sp.Pos).Length());
                        if (d < bestD) { bestD = d; passiveLoot = l; }
                    }
                }

                // Target selection inside coinRange: Flying Ice Dragon freely engages elevated platform enemies; non-flying pets chase reachable same-band enemies!
                EnemyEntity? attackTarget = null;
                if (p.State != HfState.Dead && p.SpiritMode == SpiritMode.Attack && !sp.IsHealer)
                {
                    float bestScore = float.MaxValue;
                    for (int ei = 0; ei < Enemies.Count; ei++)
                    {
                        var cand = Enemies[ei];
                        if (cand.Dead) continue;
                        float dOwner = (cand.Hurtbox.Center - p.Hurtbox.Center).Length();
                        float dPet = (cand.Hurtbox.Center - sp.Pos).Length();
                        if (MathF.Min(dOwner, dPet) > coinRange) continue;
                        float dy = MathF.Abs(cand.Hurtbox.Center.Y - sp.Pos.Y);
                        if (!canFly && sp.LineId == "stone_golem" && dy > 96f) continue;
                        float score = canFly ? dPet : (dPet + (dy > 78f ? 260f : 0f));
                        if (score < bestScore) { bestScore = score; attackTarget = cand; }
                    }
                }

                if (attackTarget != null)
                {
                    float sign = sp.Pos.X <= attackTarget.Hurtbox.Center.X ? -1f : 1f;
                    float offset = sp.LineId == "flame_tiger"
                        ? (attackTarget.IsBoss ? 54f : 40f)
                        : (sp.LineId == "stone_golem" ? (attackTarget.IsBoss ? 52f : 38f) : (canFly ? 96f : 110f));
                    tx = attackTarget.Hurtbox.Center.X + sign * offset;
                    ty = canFly ? (attackTarget.Hurtbox.Center.Y - 18f) : (attackTarget.Pos.Y + attackTarget.Height - PetFootOffset);
                    chaseGain = sp.LineId == "flame_tiger" ? 0.066f : (sp.LineId == "stone_golem" ? 0.048f : (canFly ? 0.046f : 0.040f));
                    if (sp.LineId == "flame_tiger")
                    {
                        sp.TigerGaitMode = 2; // 发现敌人立即切换猎食狂奔冲锋姿态！
                        sp.TigerStrollPhaseTicks = 0;
                    }
                }
                else if (passiveLoot != null)
                {
                    tx = passiveLoot.Pos.X;
                    ty = canFly ? (passiveLoot.Pos.Y - 12f) : sp.Pos.Y;
                    chaseGain = 0.056f;
                    if (sp.LineId == "flame_tiger")
                    {
                        sp.TigerGaitMode = MathF.Abs(passiveLoot.Pos.X - sp.Pos.X) > 54f ? 2 : 1;
                        sp.TigerStrollPhaseTicks = 0;
                    }
                }
                else if (sp.LineId == "flame_tiger" && p.State != HfState.Dead)
                {
                    // 赤焰华虎日常伴随 AI：「走一走、停一停」自然散步节奏（主人远跑时自动小跑追上，无敌时踱步几步便驻足小憩）
                    float baseFollowX = Math.Clamp(p.Pos.X + p.Width * 0.5f - p.Facing * (50f + p.PlayerIndex * 28f), 28f, GetPetZoneMaxX(28f));
                    float distFollowX = MathF.Abs(baseFollowX - sp.Pos.X);
                    if (distFollowX > 148f || (sp.TigerGaitMode == 2 && distFollowX > 66f))
                    {
                        sp.TigerGaitMode = 2;
                        tx = baseFollowX;
                        chaseGain = 0.058f;
                    }
                    else
                    {
                        if (sp.TigerStrollPhaseTicks > 0) sp.TigerStrollPhaseTicks--;
                        if (sp.TigerGaitMode == 2)
                        {
                            sp.TigerGaitMode = 0;
                            sp.TigerStrollPhaseTicks = 44;
                        }
                        if (sp.TigerGaitMode == 0)
                        {
                            tx = sp.Pos.X;
                            if (distFollowX > 92f || sp.TigerStrollPhaseTicks <= 0)
                            {
                                sp.TigerGaitMode = 1;
                                sp.TigerStrollStepIndex = (sp.TigerStrollStepIndex + 1) & 3;
                                float patrolOff = sp.TigerStrollStepIndex switch { 0 => 58f, 1 => -34f, 2 => 72f, _ => -46f };
                                float rawOff = p.Facing * patrolOff;
                                float candTx = Math.Clamp(baseFollowX + rawOff, 28f, GetPetZoneMaxX(28f));
                                if (MathF.Abs(candTx - sp.Pos.X) < 52f)
                                    candTx = Math.Clamp(baseFollowX + (sp.Pos.X <= baseFollowX ? 64f : -56f), 28f, GetPetZoneMaxX(28f));
                                sp.TigerStrollOffsetX = candTx - baseFollowX;
                                sp.TigerStrollPhaseTicks = 64 + ((sp.TigerStrollStepIndex * 11) % 24); // ~1.05s..1.45s 充足散步迈腿
                                tx = candTx;
                            }
                        }
                        else // TigerGaitMode == 1 ("走一走")
                        {
                            tx = Math.Clamp(baseFollowX + sp.TigerStrollOffsetX, 28f, GetPetZoneMaxX(28f));
                            chaseGain = 0.046f;
                            if ((MathF.Abs(tx - sp.Pos.X) <= 8f || sp.TigerStrollPhaseTicks <= 0) && distFollowX <= 92f)
                            {
                                sp.TigerGaitMode = 0;
                                sp.TigerStrollPhaseTicks = 50 + ((sp.TigerStrollStepIndex * 13) % 32); // ~0.85s..1.35s 驻足停顿
                            }
                        }
                    }
                }
                else if (p.State != HfState.Dead && p.SpiritMode == SpiritMode.Assist)
                {
                    float ang = CurrentTick * 0.045f;
                    tx = p.Pos.X + p.Width * 0.5f - p.Facing * (36f + p.PlayerIndex * 42f) + MathF.Cos(ang) * 10f;
                    ty = canFly ? (p.Pos.Y - 22f + MathF.Sin(ang) * 8f) : (p.Pos.Y + p.Height - PetFootOffset);
                    chaseGain = 0.038f;
                }

                // Leash teleport: clean Mage Skill-3 style instant blink back to owner (450px ground pets / 560px Ice Dragon)
                float distToOwner = (sp.Pos - p.Hurtbox.Center).Length();
                if (distToOwner > leashDist)
                {
                    Vec2 oldPetPos = sp.Pos;
                    float destX = Math.Clamp(p.Pos.X + p.Width * 0.5f - p.Facing * 42f, 28f, GetPetZoneMaxX(28f));
                    float destY;
                    if (canFly)
                    {
                        destY = Math.Clamp(p.Pos.Y - 22f, 72f, GroundY - 36f);
                        sp.OnGround = false;
                    }
                    else
                    {
                        float ownerFootY = p.Pos.Y + p.Height;
                        Rect2D? ownerPlat = null;
                        for (int pli = 0; pli < OneWayPlatforms.Count; pli++)
                        {
                            var pl = OneWayPlatforms[pli];
                            if (p.Pos.X + p.Width > pl.X && p.Pos.X < pl.X + pl.W && MathF.Abs(ownerFootY - pl.Y) <= 10f)
                            {
                                ownerPlat = pl;
                                break;
                            }
                        }
                        if (ownerPlat.HasValue)
                        {
                            var op = ownerPlat.Value;
                            destX = Math.Clamp(destX, op.X + 12f, MathF.Max(op.X + 12f, op.X + op.W - 12f));
                            destY = op.Y - PetFootOffset;
                        }
                        else
                        {
                            float surfY = GetSurfaceYBelow(destX, ownerFootY);
                            destY = surfY - PetFootOffset;
                        }
                        sp.OnGround = true;
                    }
                    sp.Pos = new Vec2(destX, Math.Clamp(destY, 72f, GroundY - PetFootOffset));
                    sp.Vel = new Vec2(0f, 0f);
                    VisualEvents.Add(new CombatVisualEvent { Kind = "blink", X = oldPetPos.X, Y = oldPetPos.Y, Radius = 30f, Facing = sp.Facing });
                    VisualEvents.Add(new CombatVisualEvent { Kind = "blink", X = sp.Pos.X, Y = sp.Pos.Y, Radius = 36f, Facing = p.Facing });
                }
                else if (canFly)
                {
                    // 施法原地驻留定身：冰龙释放吐息/龙卷/奥义及收招硬直期间 (ActionAnimTicks > 0) 空中完全悬停定身，绝不边喷边滑走！
                    bool dragonCastLocked = sp.ActionAnimTicks > 0 && sp.ActionAnimKind is 40 or 41 or 42 or 43 or 44;
                    if (dragonCastLocked)
                    {
                        sp.Vel = new Vec2(0f, 0f);
                        sp.OnGround = false;
                    }
                    else if (sp.HurtRecoilTicks > 16)
                    {
                        sp.Vel.X *= 0.86f;
                        sp.Vel.Y *= 0.86f;
                        sp.Pos += sp.Vel;
                        sp.Pos.X = Math.Clamp(sp.Pos.X, 24f, GetPetZoneMaxX(24f));
                        sp.Pos.Y = Math.Clamp(sp.Pos.Y, 64f, GroundY - 28f);
                        sp.OnGround = false;
                    }
                    else
                    {
                        // True 2D free flight (exclusive to Ice Dragon: calm, majestic aerial cruise matched to player pace instead of darting!)
                        sp.Vel.X = (sp.Vel.X + (tx - sp.Pos.X) * chaseGain) * 0.78f;
                        sp.Vel.Y = (sp.Vel.Y + (ty - sp.Pos.Y) * chaseGain) * 0.78f;
                        float maxSpd = passiveLoot != null ? 4.75f : (attackTarget != null ? 4.10f : 3.65f);
                        float spd = sp.Vel.Length();
                        if (spd > maxSpd) { sp.Vel.X = sp.Vel.X / spd * maxSpd; sp.Vel.Y = sp.Vel.Y / spd * maxSpd; }
                        sp.Pos += sp.Vel;
                        sp.Pos.X = Math.Clamp(sp.Pos.X, 24f, GetPetZoneMaxX(24f));
                        sp.Pos.Y = Math.Clamp(sp.Pos.Y, 64f, GroundY - 28f);
                        sp.OnGround = false;
                    }
                }
                else
                {
                    // Non-flying ground locomotion (Purple Moon, Water Fairy, Stone Golem, Flame Tiger): walks horizontally, never flies up, drops off platform ledges naturally!
                    float prevFootY = sp.Pos.Y + PetFootOffset;
                    bool inTigerLunge = sp.LineId == "flame_tiger" && (
                        (sp.ActionAnimKind == 50 && sp.ActionAnimTicks > 12) ||
                        (sp.ActionAnimKind == 51 && sp.ActionAnimTicks > 16) ||
                        (sp.ActionAnimKind == 52 && sp.ActionAnimTicks > 18));
                    bool tigerCastPlanted = sp.LineId == "flame_tiger" && sp.ActionAnimTicks > 0 && !inTigerLunge && sp.ActionAnimKind is 50 or 51 or 52 or 53 or 54;
                    float maxHSpd;
                    if (sp.HurtRecoilTicks > 16)
                    {
                        sp.Vel.X *= 0.86f;
                        maxHSpd = 5.2f;
                    }
                    else if (sp.LineId == "flame_tiger")
                    {
                        if (tigerCastPlanted)
                        {
                            // 华虎施法/扑击落地收招驻留：原地四足稳踏地面放完技能与收招停顿后才可再次移动，绝不边吼边倒滑！
                            sp.Vel.X = 0f;
                            maxHSpd = 0f;
                        }
                        else if (inTigerLunge)
                        {
                            sp.Vel.X *= 0.86f;
                            maxHSpd = 5.60f;
                        }
                        else if (sp.TigerGaitMode == 0)
                        {
                            sp.Vel.X *= 0.56f;
                            if (MathF.Abs(sp.Vel.X) < 0.14f) sp.Vel.X = 0f;
                            maxHSpd = 1.75f;
                        }
                        else if (sp.TigerGaitMode == 1)
                        {
                            float rem = tx - sp.Pos.X;
                            float dirW = MathF.Abs(rem) < 1.5f ? 0f : MathF.Sign(rem);
                            float desiredWalk = dirW * Math.Clamp(MathF.Abs(rem) * 0.12f, 0.95f, 1.65f);
                            sp.Vel.X = sp.Vel.X * 0.62f + desiredWalk * 0.38f;
                            maxHSpd = 1.70f;
                        }
                        else // TigerGaitMode == 2: 遇敌四足奔袭 / 远距追主（沉稳有力量感，略低于角色冲刺极速，绝不乱窜）
                        {
                            sp.Vel.X = (sp.Vel.X + (tx - sp.Pos.X) * chaseGain) * 0.82f;
                            maxHSpd = attackTarget != null ? 4.85f : (passiveLoot != null ? 4.95f : 4.35f);
                        }
                    }
                    else
                    {
                        maxHSpd = passiveLoot != null ? 4.85f : 4.65f;
                        float remX = tx - sp.Pos.X;
                        float ownerSpd = MathF.Abs(p.Vel.X);
                        float heroCx = p.Pos.X + p.Width * 0.5f;
                        float distHeroX = MathF.Abs(sp.Pos.X - heroCx);
                        if (attackTarget == null && passiveLoot == null && ownerSpd <= 0.28f && distHeroX >= 24f && distHeroX <= (82f + p.PlayerIndex * 28f))
                        {
                            // 主人驻足时：灵宠已在身旁舒适伴随区 [24..82px] 内则自然收步驻足并与主人同向朝前，绝不来回横穿背对主人！
                            sp.Vel.X *= 0.42f;
                            if (MathF.Abs(sp.Vel.X) < 0.20f) sp.Vel.X = 0f;
                        }
                        else if (attackTarget == null && passiveLoot == null && ownerSpd > 0.28f && p.Facing != 0 && (remX * p.Facing < -2f))
                        {
                            // 主人刚转身反向奔跑时：灵宠立即同步转向主人前进方向小步伴行，等主人自然越过身位后无缝跟在身后，绝不背对主人反向跑！
                            sp.Vel.X = sp.Vel.X * 0.45f + (p.Facing * 0.85f) * 0.55f;
                        }
                        else if (attackTarget == null && passiveLoot == null && MathF.Abs(remX) < 58f)
                        {
                            float desiredVx = (MathF.Abs(remX) < 2.2f && ownerSpd < 0.22f)
                                ? 0f
                                : MathF.Sign(remX) * MathF.Min(maxHSpd, MathF.Abs(remX) * 0.18f + ownerSpd * 0.55f);
                            sp.Vel.X = sp.Vel.X * 0.50f + desiredVx * 0.50f;
                            if (MathF.Abs(remX) < 1.8f && ownerSpd < 0.18f && MathF.Abs(sp.Vel.X) < 0.16f)
                                sp.Vel.X = 0f;
                        }
                        else
                        {
                            sp.Vel.X = (sp.Vel.X + remX * chaseGain) * 0.78f;
                        }
                    }
                    sp.Vel.X = Math.Clamp(sp.Vel.X, -maxHSpd, maxHSpd);
                    sp.Pos.X = Math.Clamp(sp.Pos.X + sp.Vel.X, 24f, GetPetZoneMaxX(24f));

                    sp.Vel.Y = Math.Min(9.5f, MathF.Max(0f, sp.Vel.Y) + 0.44f);
                    float nextFootY = prevFootY + sp.Vel.Y;
                    bool landed = false;
                    for (int pli = 0; pli < OneWayPlatforms.Count; pli++)
                    {
                        var pl = OneWayPlatforms[pli];
                        if (sp.Pos.X >= pl.X + 2f && sp.Pos.X <= pl.X + pl.W - 2f &&
                            prevFootY <= pl.Y + 8f && nextFootY >= pl.Y)
                        {
                            nextFootY = pl.Y;
                            sp.Vel.Y = 0f;
                            landed = true;
                            break;
                        }
                    }
                    if (nextFootY >= GroundY)
                    {
                        nextFootY = GroundY;
                        sp.Vel.Y = 0f;
                        landed = true;
                    }
                    sp.OnGround = landed;
                    sp.Pos.Y = Math.Clamp(nextFootY - PetFootOffset, 72f, GroundY - PetFootOffset);
                }
                if (sp.ActionAnimTicks <= 0)
                {
                    float followDistX = MathF.Abs(tx - sp.Pos.X);
                    if (attackTarget != null && MathF.Abs(attackTarget.Hurtbox.Center.X - sp.Pos.X) > 10f && MathF.Abs(sp.Vel.X) < 0.45f)
                        sp.Facing = attackTarget.Hurtbox.Center.X >= sp.Pos.X ? 1 : -1;
                    else if (attackTarget == null && passiveLoot == null && (followDistX <= 18f || MathF.Abs(sp.Vel.X) <= 0.36f) && p.Facing != 0)
                        sp.Facing = p.Facing;
                    else if (MathF.Abs(sp.Vel.X) > 0.36f)
                        sp.Facing = sp.Vel.X >= 0f ? 1 : -1;
                    else if (p.Facing != 0)
                        sp.Facing = p.Facing;
                }
                float hSpd = MathF.Abs(sp.Vel.X);
                if (canFly)
                {
                    // 施法期间保持展翅吐息定格，收招完毕恢复连贯 10 步扇翅周期！
                    if (sp.ActionAnimTicks <= 0 || sp.ActionAnimKind is not (40 or 41 or 42 or 43 or 44))
                    {
                        float flySpd = sp.Vel.Length();
                        sp.WalkPhase += (flySpd > 0.75f) ? (0.158f + Math.Min(0.034f, flySpd * 0.006f)) : 0.145f;
                    }
                }
                else if (sp.LineId == "flame_tiger")
                {
                    // 8 帧丝滑巡游迈步（步幅与地面位移严格锁相零滑步） + 4 帧猎食飞跃疾奔 + 4 帧跃动火舌呼吸眨眼待机
                    sp.WalkPhase += (sp.TigerGaitMode == 2 && hSpd > 1.3f)
                        ? (0.162f + Math.Min(0.048f, hSpd * 0.008f))
                        : (hSpd > 0.16f ? (hSpd * 0.148f) : 0.045f);
                }
                else
                {
                    // 8 帧流畅行进/仙翼扇动/尾波游弋 + 4 帧呼吸眨眼待机
                    sp.WalkPhase += (hSpd > 0.22f) ? (0.185f + MathF.Min(0.18f, hSpd * 0.052f)) : 0.052f;
                }

                if (p.State == HfState.Dead) continue;

                // Pet Survival Mode: pets take combat damage in Attack/Assist modes (Follow mode is peaceful sanctuary)
                if (PetSurvivalMode && !IsSafeTown && sp.InvulnTicks <= 0 && p.SpiritMode != SpiritMode.Follow)
                {
                    float dmgTaken = 0f;
                    float kbDir = 1f;
                    for (int ei = 0; ei < Enemies.Count; ei++)
                    {
                        var e = Enemies[ei];
                        if (e.Dead) continue;
                        if ((e.Hurtbox.Center - sp.Pos).Length() <= e.Width * 0.48f + 16f)
                        {
                            dmgTaken = MathF.Max(8f, e.Atk * 0.42f);
                            kbDir = sp.Pos.X >= e.Hurtbox.Center.X ? 1f : -1f;
                            break;
                        }
                    }
                    if (dmgTaken <= 0f && p.SpiritMode != SpiritMode.Follow)
                    {
                        for (int pi = 0; pi < Projectiles.Count; pi++)
                        {
                            var pr = Projectiles[pi];
                            if (!pr.Active || !pr.IsEnemy) continue;
                            if ((pr.Pos - sp.Pos).Length() <= pr.Radius + 16f)
                            {
                                dmgTaken = MathF.Max(10f, pr.BaseDamage > 0f ? pr.BaseDamage * pr.DamageMult : pr.DamageMult * 22f);
                                kbDir = pr.Vel.X >= 0 ? 1f : -1f;
                                pr.Active = false;
                                break;
                            }
                        }
                    }
                    if (dmgTaken > 0f)
                    {
                        ApplyDamageToPet(p, sp, dmgTaken, kbDir, petSyn.DamageTakenMult);
                        if (sp.DownedTicks > 0) continue;
                    }
                }

                // Passive Auto-Pickup: gated strictly by Lv.10 unlock and active combat/assist mode (ground pets also magnetically pull coins down from overhead platforms!)
                if (sp.HasAutoPickup && sp.Level >= PetAutoPickupUnlockLevel && p.SpiritMode != SpiritMode.Follow)
                {
                    float directGrabR = canFly ? 145f : 118f;
                    for (int li = Loots.Count - 1; li >= 0; li--)
                    {
                        var l = Loots[li];
                        if (l.PickupDelayTicks > 0 || l.AbsorbPlayerIndex >= 0) continue;
                        bool inCoinZone = MathF.Min((l.Pos - p.Hurtbox.Center).Length(), (l.Pos - sp.Pos).Length()) <= coinRange;
                        bool closeOrOverhead = (l.Pos - sp.Pos).Length() <= directGrabR
                            || (inCoinZone && MathF.Abs(l.Pos.X - sp.Pos.X) <= 125f && MathF.Abs(l.Pos.Y - sp.Pos.Y) <= 265f);
                        if (closeOrOverhead)
                        {
                            if (l.Kind == LootKind.Equipment && IsSharedBagFull) continue;
                            l.AbsorbPlayerIndex = p.PlayerIndex;
                            l.AbsorbProgress = 0f;
                            l.AbsorbStartPos = l.Pos;
                        }
                    }
                }

                // Process pending delayed skill impacts (aligned with animation frames)
                if (sp.PendingSkillTicks > 0)
                {
                    sp.PendingSkillTicks--;
                    if (sp.PendingSkillTicks == 0)
                    {
                        CopyStats(GetPlayerStats(p), _scratchPetOwnerStats);
                        var ownerSt = _scratchPetOwnerStats;
                        float bestPow = MathF.Max(ownerSt.Atk, ownerSt.Mag);
                        ownerSt.Atk = bestPow;
                        ownerSt.Mag = bestPow;
                        if (sp.PendingSkillKind == 12)
                        {
                            EnemyEntity? secTarget = null;
                            for (int ei = 0; ei < Enemies.Count; ei++)
                            {
                                if (Enemies[ei].Id == sp.PendingSkillTargetId && !Enemies[ei].Dead) { secTarget = Enemies[ei]; break; }
                            }
                            if (secTarget == null)
                            {
                                for (int ei = 0; ei < Enemies.Count; ei++)
                                {
                                    var cand = Enemies[ei];
                                    if (!cand.Dead && cand.InvulnTicks <= 0 && (cand.Hurtbox.Center - sp.Pos).Length() < 110f) { secTarget = cand; break; }
                                }
                            }
                            if (secTarget != null)
                            {
                                ApplyDamageToEnemy(p, ownerSt, secTarget, isMagical: true, sp.PendingSkillMult, isProc: true);
                                if (petSyn.MpOnPetHit > 0f)
                                    p.Mp = MathF.Min(p.MaxMp, p.Mp + petSyn.MpOnPetHit);
                                VisualEvents.Add(new CombatVisualEvent { Kind = "heavy_slash", X = secTarget.Hurtbox.Center.X, Y = secTarget.Hurtbox.Center.Y, Radius = 36f, Facing = sp.PendingSkillDir });
                            }
                        }
                        else if (sp.PendingSkillKind == 14)
                        {
                            int dirSign = sp.PendingSkillDir;
                            bool hitAny = false;
                            for (int ei = 0; ei < Enemies.Count; ei++)
                            {
                                var em = Enemies[ei];
                                if (em.Dead || em.InvulnTicks > 0) continue;
                                if ((em.Hurtbox.Center - sp.Pos).Length() <= 138f)
                                {
                                    ApplyDamageToEnemy(p, ownerSt, em, isMagical: true, sp.PendingSkillMult, isProc: true);
                                    ApplyStatus(em.Statuses, StatusType.Slow, 120);
                                    hitAny = true;
                                }
                            }
                            if (hitAny && petSyn.MpOnPetHit > 0f)
                                p.Mp = MathF.Min(p.MaxMp, p.Mp + petSyn.MpOnPetHit);
                            for (int si = -1; si <= 1; si += 2)
                            {
                                Projectiles.Add(new ProjectileEntity
                                {
                                    Active = true,
                                    OwnerPlayerIndex = p.PlayerIndex,
                                    IsMagical = true,
                                    Pos = new Vec2(sp.Pos.X + dirSign * 14f, sp.Pos.Y - 12f),
                                    Vel = new Vec2(dirSign * 9.5f, si * 1.6f),
                                    Homing = true,
                                    HomingSpeed = 10.5f,
                                    PierceLeft = 1,
                                    Radius = 9f,
                                    DamageMult = sp.PendingSkillMult * 0.40f,
                                    LifeTicks = 52,
                                    Style = "golem_shard"
                                });
                            }
                            float quakeX = sp.Pos.X + dirSign * 38f;
                            float quakeSurfY = GetSurfaceYBelow(quakeX, sp.Pos.Y + 24f);
                            VisualEvents.Add(new CombatVisualEvent { Kind = "pet_quake", X = quakeX, Y = quakeSurfY, Radius = 120f, Facing = dirSign });
                        }
                        else if (sp.PendingSkillKind == 43)
                        {
                            EnemyEntity? novaTarget = null;
                            for (int ei = 0; ei < Enemies.Count; ei++)
                            {
                                if (Enemies[ei].Id == sp.PendingSkillTargetId && !Enemies[ei].Dead) { novaTarget = Enemies[ei]; break; }
                            }
                            Vec2 novaCenter = novaTarget != null ? novaTarget.Hurtbox.Center : new Vec2(sp.Pos.X + sp.PendingSkillDir * 85f, sp.Pos.Y);
                            float surfY = GetSurfaceYBelow(novaCenter.X, novaTarget != null ? (novaTarget.Pos.Y + novaTarget.Height) : (sp.Pos.Y + 24f));
                            bool hitNova = false;
                            for (int ei = 0; ei < Enemies.Count; ei++)
                            {
                                var em = Enemies[ei];
                                if (em.Dead || em.InvulnTicks > 0) continue;
                                if ((em.Hurtbox.Center - novaCenter).Length() <= 130f)
                                {
                                    ApplyDamageToEnemy(p, ownerSt, em, isMagical: true, sp.PendingSkillMult, isProc: true);
                                    int dur = em.IsBoss ? 60 : 84;
                                    em.FreezeTicks = Math.Max(em.FreezeTicks, dur);
                                    ApplyStatus(em.Statuses, em.IsBoss ? StatusType.Slow : StatusType.Freeze, dur);
                                    hitNova = true;
                                }
                            }
                            if (hitNova && petSyn.MpOnPetHit > 0f)
                                p.Mp = MathF.Min(p.MaxMp, p.Mp + petSyn.MpOnPetHit);
                            VisualEvents.Add(new CombatVisualEvent { Kind = "star_nova", X = novaCenter.X, Y = surfY, Radius = 115f, Facing = sp.PendingSkillDir });
                        }
                        sp.PendingSkillKind = 0;
                        sp.PendingSkillTargetId = -1;
                        sp.PendingSkillMult = 0f;
                    }
                }

                // Follow Mode: peaceful rest (only passive stat aura active; no attack, no cooldown countdown, no auto-pickup)
                if (p.SpiritMode == SpiritMode.Follow) continue;

                // Enemy-gated cooldown rule: cooldowns ONLY count down & attacks ONLY fire when at least 1 living enemy is inside the pet's coin range!
                EnemyEntity? nearestInZone = null;
                bool hasEnemyInCoinRange = false;
                bool anyEnemyAlive = false;
                float bestZoneDist = float.MaxValue;
                for (int ei = 0; ei < Enemies.Count; ei++)
                {
                    var cand = Enemies[ei];
                    if (cand.Dead) continue;
                    anyEnemyAlive = true;
                    float dMin = MathF.Min((cand.Hurtbox.Center - p.Hurtbox.Center).Length(), (cand.Hurtbox.Center - sp.Pos).Length());
                    if (dMin > coinRange) continue;
                    if (!canFly && sp.LineId == "stone_golem" && MathF.Abs(cand.Hurtbox.Center.Y - sp.Pos.Y) > 96f) continue;
                    hasEnemyInCoinRange = true;
                    if (cand.InvulnTicks <= 0)
                    {
                        float dPet = (cand.Hurtbox.Center - sp.Pos).Length();
                        if (dPet < bestZoneDist) { bestZoneDist = dPet; nearestInZone = cand; }
                    }
                }

                bool archerHealerActive = false;
                if (p.Class == PlayerClass.Archer && sp.IsHealer && anyEnemyAlive)
                {
                    float hThresh = p.SpiritMode == SpiritMode.Assist ? 0.86f : 0.72f;
                    for (int pi = 0; pi < Players.Count; pi++)
                    {
                        var ally = Players[pi];
                        if (ally.State != HfState.Dead && ally.Hp < ally.MaxHp * hThresh) { archerHealerActive = true; break; }
                    }
                }
                if (!hasEnemyInCoinRange && !archerHealerActive)
                    continue;

                if (sp.ActionCooldownTicks > 0)
                {
                    sp.ActionCooldownTicks--;
                    if (sp.ActionCooldownTicks == 0) sp.NaturalSkillWindowReady = true;
                }
                if (sp.BasicAttackCooldownTicks > 0)
                {
                    sp.BasicAttackCooldownTicks--;
                    if (sp.BasicAttackCooldownTicks == 0) sp.NaturalBasicWindowReady = true;
                }
                if (p.PetLineSkillCooldownTicks.Count > 0)
                {
                    _tmpPetLineKeys.Clear();
                    foreach (var lineKeyA in p.PetLineSkillCooldownTicks.Keys) _tmpPetLineKeys.Add(lineKeyA);
                    for (int ki = 0; ki < _tmpPetLineKeys.Count; ki++)
                    {
                        string lk = _tmpPetLineKeys[ki];
                        if (p.PetLineSkillCooldownTicks[lk] > 0) p.PetLineSkillCooldownTicks[lk]--;
                    }
                }
                if (p.PetLineBasicCooldownTicks.Count > 0)
                {
                    _tmpPetLineKeys.Clear();
                    foreach (var lineKeyB in p.PetLineBasicCooldownTicks.Keys) _tmpPetLineKeys.Add(lineKeyB);
                    for (int ki = 0; ki < _tmpPetLineKeys.Count; ki++)
                    {
                        string lk = _tmpPetLineKeys[ki];
                        if (p.PetLineBasicCooldownTicks[lk] > 0) p.PetLineBasicCooldownTicks[lk]--;
                    }
                }

                int evoForm = sp.EvolutionForm;
                float starMult = 1f + Math.Clamp(sp.StarLevel, 0, 3) * 0.12f;
                float modeMult = p.SpiritMode == SpiritMode.Attack ? 1.0f : 0.82f;
                int fullSkillCd = Math.Max(120, (int)MathF.Round(PetCatalog.GetSkillCooldownTicks(sp.LineId, evoForm) * petSyn.CdMult));
                int fullBasicCd = Math.Max(90, (int)MathF.Round(PetCatalog.BasicAttackCooldownTicks * petSyn.CdMult));
                bool usedSkillThisTick = false;

                // ─── PRIORITY 1: ACTIVE MORPH SKILL (5s / 5s / 8s / 12s, and 15s exclusively for Form-4 Ice Dragon!) ───
                if (sp.ActionCooldownTicks <= 0)
                {
                    if (sp.IsHealer)
                    {
                        float healThresh = p.SpiritMode == SpiritMode.Assist ? 0.86f : 0.72f;
                        PlayerEntity? lowestAlly = null;
                        float lowestRatio = 1f;
                        foreach (var ally in Players)
                        {
                            if (ally.State == HfState.Dead) continue;
                            float r = ally.Hp / MathF.Max(1f, ally.MaxHp);
                            if (r < healThresh && r < lowestRatio) { lowestRatio = r; lowestAlly = ally; }
                        }
                        if (lowestAlly != null)
                        {
                            if (evoForm == 1)
                            {
                                float heal = lowestAlly.MaxHp * 0.24f * petSyn.PowerMult * starMult;
                                lowestAlly.Hp = MathF.Min(lowestAlly.MaxHp, lowestAlly.Hp + heal);
                                VisualEvents.Add(new CombatVisualEvent { Kind = "heal", X = lowestAlly.Pos.X + 16, Y = lowestAlly.Pos.Y - 16, Text = $"+{(int)heal}" });
                                sp.ActionAnimTicks = 20;
                                sp.ActionAnimKind = 31;
                            }
                            else
                            {
                                float healPct = (evoForm == 2 ? 0.26f : (evoForm == 3 ? 0.34f : 0.42f)) * petSyn.PowerMult * starMult;
                                float mpPct = (evoForm == 2 ? 0.14f : (evoForm == 3 ? 0.20f : 0.25f)) * petSyn.PowerMult * starMult;
                                foreach (var ally in Players)
                                {
                                    if (ally.State == HfState.Dead) continue;
                                    float heal = ally.MaxHp * healPct;
                                    float mpRec = ally.MaxMp * mpPct;
                                    ally.Hp = MathF.Min(ally.MaxHp, ally.Hp + heal);
                                    ally.Mp = MathF.Min(ally.MaxMp, ally.Mp + mpRec);
                                    if (evoForm >= 3)
                                    {
                                        float nextMistMult = MathF.Max(1f, petSyn.PowerMult * starMult);
                                        ally.PetMistPowerMult = ally.PetMistTicks > 0 ? MathF.Max(ally.PetMistPowerMult, nextMistMult) : nextMistMult;
                                        ally.PetMistTicks = Math.Max(ally.PetMistTicks, 240);
                                    }
                                    if (evoForm >= 4)
                                    {
                                        ally.PetShieldTicks = Math.Max(ally.PetShieldTicks, 480);
                                        for (int ei = 0; ei < Enemies.Count; ei++)
                                        {
                                            var em = Enemies[ei];
                                            if (em.Dead) continue;
                                            float dx = em.Hurtbox.Center.X - ally.Hurtbox.Center.X;
                                            if (MathF.Abs(dx) < 115f && MathF.Abs(em.Hurtbox.Center.Y - ally.Hurtbox.Center.Y) < 70f)
                                            {
                                                float pushDir = dx >= 0f ? 1f : -1f;
                                                em.Vel.X = pushDir * (em.IsBoss ? 2.6f : 6.2f);
                                                em.HitstunTicks = Math.Max(em.HitstunTicks, em.SuperArmor ? 4 : 12);
                                            }
                                        }
                                    }
                                    VisualEvents.Add(new CombatVisualEvent { Kind = "heal", X = ally.Pos.X + 16, Y = ally.Pos.Y - 16, Text = $"+{(int)heal} / +{(int)mpRec}MP" });
                                }
                                sp.ActionAnimTicks = evoForm >= 4 ? 32 : 26;
                                sp.ActionAnimKind = 30 + evoForm;
                            }
                            sp.ActionCooldownTicks = RollPetSkillWindowCooldown(sp, fullSkillCd);
                            sp.BasicAttackCooldownTicks = Math.Max(sp.BasicAttackCooldownTicks, sp.ActionAnimTicks + _petTimingRng.RangeInt(8, 25));
                            usedSkillThisTick = true;
                        }
                    }
                    else if (sp.LineId == "stone_golem")
                    {
                        float range = evoForm >= 4 ? 136f : (evoForm == 3 ? 112f : (evoForm == 2 ? 96f : 88f));
                        EnemyEntity? target = (nearestInZone != null && (nearestInZone.Hurtbox.Center - sp.Pos).Length() <= range && MathF.Abs(nearestInZone.Hurtbox.Center.Y - sp.Pos.Y) <= 92f)
                            ? nearestInZone : null;
                        if (target != null)
                        {
                            CopyStats(GetPlayerStats(p), _scratchPetOwnerStats);
                            var ownerSt = _scratchPetOwnerStats;
                            float bestPow = MathF.Max(ownerSt.Atk, ownerSt.Mag);
                            ownerSt.Atk = bestPow; ownerSt.Mag = bestPow;
                            int dirSign = sp.Pos.X <= target.Hurtbox.Center.X ? 1 : -1;
                            sp.Facing = dirSign;
                            bool dealtImmediateHit = false;
                            if (evoForm == 1)
                            {
                                ApplyDamageToEnemy(p, ownerSt, target, isMagical: true, 0.95f * modeMult * petSyn.PowerMult * starMult, isProc: true);
                                dealtImmediateHit = true;
                                sp.ActionAnimTicks = 20; sp.ActionAnimKind = 11;
                            }
                            else if (evoForm == 2)
                            {
                                float perHit = 0.68f * modeMult * petSyn.PowerMult * starMult;
                                ApplyDamageToEnemy(p, ownerSt, target, isMagical: true, perHit, isProc: true);
                                dealtImmediateHit = true;
                                VisualEvents.Add(new CombatVisualEvent { Kind = "heavy_slash", X = target.Hurtbox.Center.X, Y = target.Hurtbox.Center.Y, Radius = 34f, Facing = dirSign });
                                sp.PendingSkillTicks = 13; sp.PendingSkillKind = 12; sp.PendingSkillTargetId = target.Id;
                                sp.PendingSkillMult = perHit; sp.PendingSkillDir = dirSign;
                                sp.ActionAnimTicks = 22; sp.ActionAnimKind = 12;
                            }
                            else if (evoForm == 3)
                            {
                                int hits = 0;
                                float mult = 2.45f * modeMult * petSyn.PowerMult * starMult;
                                for (int ei = 0; ei < Enemies.Count && hits < 3; ei++)
                                {
                                    var em = Enemies[ei];
                                    if (em.Dead || em.InvulnTicks > 0) continue;
                                    float dx = em.Hurtbox.Center.X - sp.Pos.X;
                                    if (dx * dirSign >= -14f && (em.Hurtbox.Center - sp.Pos).Length() <= 116f && MathF.Abs(em.Hurtbox.Center.Y - sp.Pos.Y) <= 92f)
                                    {
                                        ApplyDamageToEnemy(p, ownerSt, em, isMagical: true, mult, isProc: true);
                                        hits++;
                                    }
                                }
                                dealtImmediateHit = hits > 0;
                                VisualEvents.Add(new CombatVisualEvent { Kind = "heavy_slash", X = target.Hurtbox.Center.X, Y = target.Hurtbox.Center.Y, Radius = 52f, Facing = dirSign });
                                sp.ActionAnimTicks = 24; sp.ActionAnimKind = 13;
                            }
                            else
                            {
                                sp.PendingSkillTicks = 13; sp.PendingSkillKind = 14; sp.PendingSkillTargetId = target.Id;
                                sp.PendingSkillMult = 2.50f * modeMult * petSyn.PowerMult * starMult;
                                sp.PendingSkillDir = dirSign;
                                sp.ActionAnimTicks = 28; sp.ActionAnimKind = 14;
                            }
                            if (dealtImmediateHit && petSyn.MpOnPetHit > 0f)
                                p.Mp = MathF.Min(p.MaxMp, p.Mp + petSyn.MpOnPetHit);
                            sp.ActionCooldownTicks = RollPetSkillWindowCooldown(sp, fullSkillCd);
                            sp.BasicAttackCooldownTicks = Math.Max(sp.BasicAttackCooldownTicks, sp.ActionAnimTicks + _petTimingRng.RangeInt(8, 25));
                            usedSkillThisTick = true;
                        }
                    }
                    else if (sp.LineId == "frost_dragon")
                    {
                        var target = nearestInZone;
                        float drgEngageX = evoForm switch { 1 => 158f, 2 => 235f, 3 => 235f, _ => 208f };
                        float drgEngageY = evoForm is 2 or 3 ? 165f : 108f;
                        bool dragonInCastPos = target != null
                            && MathF.Abs(target.Hurtbox.Center.X - sp.Pos.X) <= drgEngageX
                            && MathF.Abs(target.Hurtbox.Center.Y - sp.Pos.Y) <= drgEngageY;
                        if (target != null && dragonInCastPos)
                        {
                            sp.Vel = new Vec2(0f, 0f); // 飞抵射程位立即空中悬停刹停施法！
                            CopyStats(GetPlayerStats(p), _scratchPetOwnerStats);
                            var ownerSt = _scratchPetOwnerStats;
                            float bestPow = MathF.Max(ownerSt.Atk, ownerSt.Mag);
                            ownerSt.Atk = bestPow; ownerSt.Mag = bestPow;
                            var dir = (target.Hurtbox.Center - sp.Pos).Normalized();
                            float baseAng = MathF.Atan2(dir.Y, dir.X);
                            int dirSign = sp.Pos.X <= target.Hurtbox.Center.X ? 1 : -1;
                            sp.Facing = dirSign;

                            if (evoForm == 1) // 霜鳞幼龙：《寒霜龙息》扇形穿透 2 敌 + 减速
                            {
                                int hits = 0;
                                float mult = 1.15f * modeMult * petSyn.PowerMult * starMult;
                                for (int ei = 0; ei < Enemies.Count && hits < 2; ei++)
                                {
                                    var em = Enemies[ei];
                                    if (em.Dead || em.InvulnTicks > 0) continue;
                                    Vec2 toEm = em.Hurtbox.Center - sp.Pos;
                                    float distEm = toEm.Length();
                                    float dot = distEm > 1f ? ((toEm.X * dir.X + toEm.Y * dir.Y) / distEm) : 1f;
                                    if (toEm.X * dirSign >= -10f && distEm <= 170f && dot >= 0.45f)
                                    {
                                        ApplyDamageToEnemy(p, ownerSt, em, isMagical: true, mult, isProc: true);
                                        ApplyStatus(em.Statuses, StatusType.Slow, 90);
                                        hits++;
                                    }
                                }
                                if (hits == 0 && target.InvulnTicks <= 0)
                                {
                                    ApplyDamageToEnemy(p, ownerSt, target, isMagical: true, mult, isProc: true);
                                    ApplyStatus(target.Statuses, StatusType.Slow, 90);
                                    hits = 1;
                                }
                                if (hits > 0 && petSyn.MpOnPetHit > 0f) p.Mp = MathF.Min(p.MaxMp, p.Mp + petSyn.MpOnPetHit);
                                float pitch1 = Math.Clamp(MathF.Atan2(target.Hurtbox.Center.Y - sp.Pos.Y, MathF.Max(24f, MathF.Abs(target.Hurtbox.Center.X - sp.Pos.X))), -0.45f, 0.45f);
                                VisualEvents.Add(new CombatVisualEvent
                                {
                                    Kind = "dragon_breath",
                                    X = sp.Pos.X + dirSign * 11f,
                                    Y = sp.Pos.Y - 3f,
                                    Radius = 95f,
                                    Facing = dirSign,
                                    Text = pitch1.ToString("F3", System.Globalization.CultureInfo.InvariantCulture)
                                });
                                sp.ActionAnimTicks = 32; sp.ActionAnimKind = 41;
                            }
                            else if (evoForm == 2) // 寒冰飞龙：《冰旋龙卷》全向冰霜龙卷穿透 4 敌 + 小怪冰冻（支持高空斜向俯冲与微追踪命中！）
                            {
                                float tornadoSpeed = 7.8f;
                                float tornadoVx = dir.X * tornadoSpeed;
                                float tornadoVy = dir.Y * tornadoSpeed;
                                if (MathF.Abs(tornadoVx) < 1.2f && MathF.Abs(tornadoVy) < 1.2f) tornadoVx = dirSign * 5.6f;
                                Projectiles.Add(new ProjectileEntity
                                {
                                    Active = true, OwnerPlayerIndex = p.PlayerIndex, IsMagical = true,
                                    Pos = new Vec2(sp.Pos.X + dirSign * 14f, sp.Pos.Y - 2f),
                                    Vel = new Vec2(tornadoVx, tornadoVy),
                                    Homing = true, HomingSpeed = 8.0f,
                                    IsPiercing = true, PierceLeft = 4, Radius = 24f,
                                    DamageMult = 1.60f * modeMult * petSyn.PowerMult * starMult,
                                    LifeTicks = 78, Style = "dragon_tornado"
                                });
                                sp.ActionAnimTicks = 32; sp.ActionAnimKind = 42;
                            }
                            else if (evoForm == 3) // 极冰巨龙：《霜星龙牙破》2 发追踪龙矛 + 12 帧后极寒冰棱阵爆裂
                            {
                                float spearMult = 0.70f * modeMult * petSyn.PowerMult * starMult;
                                foreach (float off in new[] { -0.18f, 0.18f })
                                {
                                    float a = baseAng + off;
                                    Projectiles.Add(new ProjectileEntity
                                    {
                                        Active = true, OwnerPlayerIndex = p.PlayerIndex, IsMagical = true,
                                        Pos = sp.Pos, Vel = new Vec2(MathF.Cos(a), MathF.Sin(a)) * 12.0f,
                                        Homing = true, HomingSpeed = 12.5f, IsPiercing = false, PierceLeft = 1, Radius = 10f,
                                        DamageMult = spearMult, LifeTicks = 76, Style = "dragon_fang"
                                    });
                                }
                                sp.PendingSkillTicks = 12; sp.PendingSkillKind = 43; sp.PendingSkillTargetId = target.Id;
                                sp.PendingSkillMult = 1.40f * modeMult * petSyn.PowerMult * starMult;
                                sp.PendingSkillDir = dirSign;
                                sp.ActionAnimTicks = 34; sp.ActionAnimKind = 43;
                            }
                            else // 天穹冰霜龙皇：《凛冬龙皇破》（唯一 15s 终极奥义：极光龙息洪流 + 寒霜破甲削韧 + 7 秒 12% 减伤龙鳞霜环！）
                            {
                                float torrentMult = 3.95f * modeMult * petSyn.PowerMult * starMult;
                                int hits = 0;
                                for (int ei = 0; ei < Enemies.Count && hits < 6; ei++)
                                {
                                    var em = Enemies[ei];
                                    if (em.Dead || em.InvulnTicks > 0) continue;
                                    float dx = em.Hurtbox.Center.X - sp.Pos.X;
                                    float dy = MathF.Abs(em.Hurtbox.Center.Y - target.Hurtbox.Center.Y);
                                    if ((dx * dirSign >= -28f && MathF.Abs(dx) <= 230f && dy <= 125f) || em.Id == target.Id)
                                    {
                                        ApplyDamageToEnemy(p, ownerSt, em, isMagical: true, torrentMult, isProc: true);
                                        int fDur = em.IsBoss ? 75 : 108;
                                        em.FreezeTicks = Math.Max(em.FreezeTicks, fDur);
                                        ApplyStatus(em.Statuses, em.IsBoss ? StatusType.Slow : StatusType.Freeze, fDur);
                                        // 专属特权 1：寒霜破甲 & 霸体削韧
                                        if (!em.IsBoss)
                                        {
                                            em.ArmorBreakMaxTicks = 180;
                                            em.ArmorBreakTicks = Math.Max(em.ArmorBreakTicks, 180);
                                        }
                                        else if (em.SuperArmor && em.ArmorBreakTicks <= 0 && em.BossPoiseImmunityTicks <= 0 && CurrentTick - em.BossLastPetPoiseTick >= 30 && !em.Dead)
                                        {
                                            em.BossLastPetPoiseTick = CurrentTick;
                                            em.BossPoiseIdleTicks = 0;
                                            float poiseScale = Players.Count >= 2 ? 0.78f : 1.0f;
                                            em.BossPoise = MathF.Min(100f, em.BossPoise + 24f * poiseScale);
                                            if (em.BossPoise >= 100f)
                                            {
                                                em.BossPoise = 0f;
                                                em.SuperArmor = false;
                                                if (em.BossBlinkWarnTicks > 0 || em.BossSlamWarnTicks > 0 || em.BossCastWindupTicks > 0)
                                                {
                                                    em.BossBlinkWarnTicks = 0; em.BossBlinkTargetY = 0f; em.BossSlamWarnTicks = 0; em.BossCastWindupTicks = 0; em.BossPendingSkillCode = 0; em.BossPostCastHoldTicks = 0;
                                                    em.BossSkillCdTicks = Math.Max(em.BossSkillCdTicks, 90);
                                                    ClearEnemyProjectiles(windupOnly: true);
                                                }
                                                if (em.BossChannelTicks > 0)
                                                {
                                                    em.BossChannelTicks = 0;
                                                    em.BossSkillCdTicks = Math.Max(em.BossSkillCdTicks, 135);
                                                    em.BossHealChannelCdTicks = Math.Max(em.BossHealChannelCdTicks, 420);
                                                }
                                                em.ArmorBreakMaxTicks = 150;
                                                em.ArmorBreakTicks = Math.Max(em.ArmorBreakTicks, 150);
                                                em.HitstunTicks = Math.Max(em.HitstunTicks, 26);
                                                VisualEvents.Add(new CombatVisualEvent { Kind = "poise_break", X = em.Hurtbox.Center.X, Y = em.Hurtbox.Center.Y, Radius = 96f, Facing = dirSign });
                                                VisualEvents.Add(new CombatVisualEvent { Kind = "crit", X = em.Hurtbox.Center.X, Y = em.Pos.Y - 34f, Text = "霸体击破!" });
                                            }
                                        }
                                        hits++;
                                    }
                                }
                                float waveMult = 0.75f * modeMult * petSyn.PowerMult * starMult;
                                foreach (float off in new[] { -0.14f, 0.14f })
                                {
                                    float a = baseAng + off;
                                    Projectiles.Add(new ProjectileEntity
                                    {
                                        Active = true, OwnerPlayerIndex = p.PlayerIndex, IsMagical = true,
                                        Pos = new Vec2(sp.Pos.X + dirSign * 22f, sp.Pos.Y),
                                        Vel = new Vec2(MathF.Cos(a), MathF.Sin(a)) * 12.6f,
                                        Homing = true, HomingSpeed = 13.0f, IsPiercing = true, PierceLeft = 3, Radius = 11f,
                                        DamageMult = waveMult, LifeTicks = 80, Style = "dragon_fang"
                                    });
                                }
                                // 专属特权 2：7 秒（420 ticks）龙鳞霜环护主（12% 减伤）
                                foreach (var ally in Players)
                                {
                                    if (ally.State == HfState.Dead) continue;
                                    if (ally.PlayerIndex == p.PlayerIndex || (ally.Hurtbox.Center - p.Hurtbox.Center).Length() <= 280f)
                                    {
                                        ally.DragonScaleShieldTicks = Math.Max(ally.DragonScaleShieldTicks, 420);
                                    }
                                }
                                if (hits > 0 && petSyn.MpOnPetHit > 0f) p.Mp = MathF.Min(p.MaxMp, p.Mp + petSyn.MpOnPetHit);
                                float pitch4 = Math.Clamp(MathF.Atan2(target.Hurtbox.Center.Y - sp.Pos.Y, MathF.Max(28f, MathF.Abs(target.Hurtbox.Center.X - sp.Pos.X))), -0.46f, 0.46f);
                                VisualEvents.Add(new CombatVisualEvent
                                {
                                    Kind = "dragon_emperor_breath",
                                    X = sp.Pos.X + dirSign * 18f,
                                    Y = sp.Pos.Y - 5f,
                                    Radius = 155f,
                                    Facing = dirSign,
                                    Text = pitch4.ToString("F3", System.Globalization.CultureInfo.InvariantCulture)
                                });
                                sp.ActionAnimTicks = 44; sp.ActionAnimKind = 44;
                            }
                            sp.ActionCooldownTicks = RollPetSkillWindowCooldown(sp, fullSkillCd);
                            sp.BasicAttackCooldownTicks = Math.Max(sp.BasicAttackCooldownTicks, sp.ActionAnimTicks + _petTimingRng.RangeInt(8, 25));
                            usedSkillThisTick = true;
                        }
                                        }
                    else if (sp.LineId == "flame_tiger") // 赤焰华虎四阶技能（遇敌先高速奔跑冲近再扑击释放，全命中挂 10s 叠层虎焰灼烧 + 主人攻其减抗30%！）
                    {
                        var target = nearestInZone;
                        float skillEngageRange = evoForm switch { 1 => 148f, 2 => 205f, 3 => 188f, _ => 225f };
                        bool tigerClosedInForSkill = target != null && (
                            MathF.Abs(target.Hurtbox.Center.X - sp.Pos.X) <= skillEngageRange ||
                            (MathF.Abs(target.Hurtbox.Center.Y - sp.Pos.Y) > 72f && MathF.Abs(target.Hurtbox.Center.X - sp.Pos.X) <= 220f));
                        if (target != null && tigerClosedInForSkill)
                        {
                            CopyStats(GetPlayerStats(p), _scratchPetOwnerStats);
                            var ownerSt = _scratchPetOwnerStats;
                            float bestPow = MathF.Max(ownerSt.Atk, ownerSt.Mag);
                            ownerSt.Atk = bestPow; ownerSt.Mag = bestPow;
                            var dir = (target.Hurtbox.Center - sp.Pos).Normalized();
                            int dirSign = sp.Pos.X <= target.Hurtbox.Center.X ? 1 : -1;
                            sp.Facing = dirSign;

                            if (evoForm == 1) // 1阶 豆豆虎：《火爪飞扑》(5s) 灵巧飞扑火爪撕裂 2 敌 + 10s 虎焰灼烧
                            {
                                sp.Vel.X = dirSign * 6.2f;
                                float clawMult = 1.22f * modeMult * petSyn.PowerMult * starMult;
                                int hits = 0;
                                for (int ei = 0; ei < Enemies.Count && hits < 2; ei++)
                                {
                                    var em = Enemies[ei];
                                    if (em.Dead || em.InvulnTicks > 0) continue;
                                    float dx = em.Hurtbox.Center.X - sp.Pos.X;
                                    float dy = MathF.Abs(em.Hurtbox.Center.Y - sp.Pos.Y);
                                    if (dx * dirSign >= -16f && MathF.Abs(dx) <= 155f && dy <= 95f)
                                    {
                                        ApplyDamageToEnemy(p, ownerSt, em, isMagical: false, clawMult, isProc: true);
                                        ApplyTigerBurnToEnemy(p, ownerSt, sp, em, addStacks: 1);
                                        hits++;
                                    }
                                }
                                if (hits == 0)
                                {
                                    Projectiles.Add(new ProjectileEntity
                                    {
                                        Active = true, OwnerPlayerIndex = p.PlayerIndex, IsMagical = false,
                                        Pos = new Vec2(sp.Pos.X + dirSign * 14f, sp.Pos.Y - 4f),
                                        Vel = new Vec2(dirSign * MathF.Max(8.5f, MathF.Abs(dir.X) * 11.2f), Math.Clamp(dir.Y * 8.5f, -5.2f, 5.2f)),
                                        IsPiercing = true, PierceLeft = 2, Radius = 15f,
                                        DamageMult = clawMult, LifeTicks = 48, Style = "tiger_fang",
                                        SourcePetEvoForm = evoForm, SourcePetStarLevel = sp.StarLevel
                                    });
                                }
                                else if (petSyn.MpOnPetHit > 0f) p.Mp = MathF.Min(p.MaxMp, p.Mp + petSyn.MpOnPetHit);
                                VisualEvents.Add(new CombatVisualEvent { Kind = "tiger_claw_burst", X = sp.Pos.X + dirSign * 20f, Y = sp.Pos.Y - 4f, Radius = 58f, Facing = dirSign });
                                sp.ActionAnimTicks = 24; sp.ActionAnimKind = 51;
                            }
                            else if (evoForm == 2) // 2阶 烈焰战虎：《炎轮冲锋》(5s) 呼啸火轮穿透 4 敌 + 直接叠 2 层 10s 虎焰灼烧
                            {
                                sp.Vel.X = dirSign * 5.4f;
                                float wheelVx = dirSign * MathF.Max(7.2f, MathF.Abs(dir.X) * 9.6f);
                                float wheelVy = Math.Clamp(dir.Y * 6.5f, -4.6f, 4.6f);
                                Projectiles.Add(new ProjectileEntity
                                {
                                    Active = true, OwnerPlayerIndex = p.PlayerIndex, IsMagical = false,
                                    Pos = new Vec2(sp.Pos.X + dirSign * 16f, sp.Pos.Y - 4f),
                                    Vel = new Vec2(wheelVx, wheelVy),
                                    IsPiercing = true, PierceLeft = 4, Radius = 24f,
                                    DamageMult = 1.65f * modeMult * petSyn.PowerMult * starMult,
                                    LifeTicks = 68, Style = "tiger_wheel",
                                    SourcePetEvoForm = evoForm, SourcePetStarLevel = sp.StarLevel
                                });
                                sp.ActionAnimTicks = 26; sp.ActionAnimKind = 52;
                            }
                            else if (evoForm == 3) // 3阶 赤炎猛虎王：《爆炎虎啸破》(8s) 震地熔岩火浪 AOE + 叠满 3 层 10s 灼烧 + 追击炎轮
                            {
                                float roarMult = 2.35f * modeMult * petSyn.PowerMult * starMult;
                                int hits = 0;
                                for (int ei = 0; ei < Enemies.Count && hits < 5; ei++)
                                {
                                    var em = Enemies[ei];
                                    if (em.Dead || em.InvulnTicks > 0) continue;
                                    float dx = em.Hurtbox.Center.X - sp.Pos.X;
                                    float dy = MathF.Abs(em.Hurtbox.Center.Y - sp.Pos.Y);
                                    if ((dx * dirSign >= -24f && MathF.Abs(dx) <= 198f && dy <= 115f) || em.Id == target.Id)
                                    {
                                        ApplyDamageToEnemy(p, ownerSt, em, isMagical: true, roarMult, isProc: true);
                                        ApplyTigerBurnToEnemy(p, ownerSt, sp, em, addStacks: 3);
                                        hits++;
                                    }
                                }
                                Projectiles.Add(new ProjectileEntity
                                {
                                    Active = true, OwnerPlayerIndex = p.PlayerIndex, IsMagical = true,
                                    Pos = new Vec2(sp.Pos.X + dirSign * 18f, sp.Pos.Y - 4f),
                                    Vel = new Vec2(dirSign * 9.8f, Math.Clamp(dir.Y * 5.2f, -3.6f, 3.6f)),
                                    IsPiercing = true, PierceLeft = 2, Radius = 20f,
                                    DamageMult = 0.65f * modeMult * petSyn.PowerMult * starMult,
                                    LifeTicks = 56, Style = "tiger_wheel",
                                    SourcePetEvoForm = evoForm, SourcePetStarLevel = sp.StarLevel
                                });
                                if (hits > 0 && petSyn.MpOnPetHit > 0f) p.Mp = MathF.Min(p.MaxMp, p.Mp + petSyn.MpOnPetHit);
                                float surfY = GetSurfaceYBelow(sp.Pos.X + dirSign * 36f, sp.Pos.Y + 18f);
                                VisualEvents.Add(new CombatVisualEvent { Kind = "tiger_roar", X = sp.Pos.X + dirSign * 44f, Y = surfY, Radius = 115f, Facing = dirSign });
                                sp.Vel.X = 0f; sp.ActionAnimTicks = 34; sp.ActionAnimKind = 53;
                            }
                            else // 4阶 焚天炎皇虎：《焚天虎皇破》（15s 终极奥义：焚天炎浪扑杀 + Boss 削韧 + 满 3 层 10s 灼烧 + 主人 8 秒【虎魄嗜血】！）
                            {
                                float empMult = 4.15f * modeMult * petSyn.PowerMult * starMult;
                                int hits = 0;
                                for (int ei = 0; ei < Enemies.Count && hits < 6; ei++)
                                {
                                    var em = Enemies[ei];
                                    if (em.Dead || em.InvulnTicks > 0) continue;
                                    float dx = em.Hurtbox.Center.X - sp.Pos.X;
                                    float dy = MathF.Abs(em.Hurtbox.Center.Y - sp.Pos.Y);
                                    if ((dx * dirSign >= -32f && MathF.Abs(dx) <= 240f && dy <= 135f) || em.Id == target.Id)
                                    {
                                        ApplyDamageToEnemy(p, ownerSt, em, isMagical: true, empMult, isProc: true);
                                        ApplyTigerBurnToEnemy(p, ownerSt, sp, em, addStacks: 3);
                                        if (em.IsBoss && em.SuperArmor && em.ArmorBreakTicks <= 0 && em.BossPoiseImmunityTicks <= 0 && CurrentTick - em.BossLastPetPoiseTick >= 30 && !em.Dead)
                                        {
                                            em.BossLastPetPoiseTick = CurrentTick;
                                            em.BossPoiseIdleTicks = 0;
                                            float poiseScale = Players.Count >= 2 ? 0.78f : 1.0f;
                                            em.BossPoise = MathF.Min(100f, em.BossPoise + 26f * poiseScale);
                                            if (em.BossPoise >= 100f)
                                            {
                                                em.BossPoise = 0f;
                                                em.SuperArmor = false;
                                                if (em.BossBlinkWarnTicks > 0 || em.BossSlamWarnTicks > 0 || em.BossCastWindupTicks > 0)
                                                {
                                                    em.BossBlinkWarnTicks = 0; em.BossBlinkTargetY = 0f; em.BossSlamWarnTicks = 0; em.BossCastWindupTicks = 0; em.BossPendingSkillCode = 0; em.BossPostCastHoldTicks = 0;
                                                    em.BossSkillCdTicks = Math.Max(em.BossSkillCdTicks, 90);
                                                    ClearEnemyProjectiles(windupOnly: true);
                                                }
                                                if (em.BossChannelTicks > 0)
                                                {
                                                    em.BossChannelTicks = 0;
                                                    em.BossSkillCdTicks = Math.Max(em.BossSkillCdTicks, 135);
                                                    em.BossHealChannelCdTicks = Math.Max(em.BossHealChannelCdTicks, 420);
                                                }
                                                em.ArmorBreakMaxTicks = 150;
                                                em.ArmorBreakTicks = Math.Max(em.ArmorBreakTicks, 150);
                                                em.HitstunTicks = Math.Max(em.HitstunTicks, 26);
                                                VisualEvents.Add(new CombatVisualEvent { Kind = "poise_break", X = em.Hurtbox.Center.X, Y = em.Hurtbox.Center.Y, Radius = 96f, Facing = dirSign });
                                                VisualEvents.Add(new CombatVisualEvent { Kind = "crit", X = em.Hurtbox.Center.X, Y = em.Pos.Y - 34f, Text = "霸体击破!" });
                                            }
                                        }
                                        hits++;
                                    }
                                }
                                float fangWaveMult = 0.62f * modeMult * petSyn.PowerMult * starMult;
                                foreach (float vyOff in s_tigerEmpFangVy)
                                {
                                    Projectiles.Add(new ProjectileEntity
                                    {
                                        Active = true, OwnerPlayerIndex = p.PlayerIndex, IsMagical = true,
                                        Pos = new Vec2(sp.Pos.X + dirSign * 22f, sp.Pos.Y - 6f),
                                        Vel = new Vec2(dirSign * 11.4f, Math.Clamp(dir.Y * 6.0f + vyOff, -4.5f, 4.5f)),
                                        IsPiercing = true, PierceLeft = 3, Radius = 16f,
                                        DamageMult = fangWaveMult, LifeTicks = 64, Style = "tiger_fang",
                                        SourcePetEvoForm = evoForm, SourcePetStarLevel = sp.StarLevel
                                    });
                                }
                                // 终极形态被动【虎魄嗜血】：直接赋予主人 8 秒（480 ticks）嗜血药水同款吸血状态（12%，若已服嗜血药水则 +6% 共鸣，攻灼烧目标再额外 +3%）！
                                if (p.State != HfState.Dead)
                                {
                                    p.TigerVampTicks = Math.Max(p.TigerVampTicks, 480);
                                    p.BuffVampPulseTicks = Math.Max(p.BuffVampPulseTicks, 16);
                                }
                                if (hits > 0 && petSyn.MpOnPetHit > 0f) p.Mp = MathF.Min(p.MaxMp, p.Mp + petSyn.MpOnPetHit);
                                float surfY = GetSurfaceYBelow(sp.Pos.X + dirSign * 44f, sp.Pos.Y + 18f);
                                VisualEvents.Add(new CombatVisualEvent { Kind = "tiger_emperor_roar", X = sp.Pos.X + dirSign * 52f, Y = surfY, Radius = 150f, Facing = dirSign });
                                sp.Vel.X = 0f; sp.ActionAnimTicks = 42; sp.ActionAnimKind = 54;
                            }
                            sp.ActionCooldownTicks = RollPetSkillWindowCooldown(sp, fullSkillCd);
                            sp.BasicAttackCooldownTicks = Math.Max(sp.BasicAttackCooldownTicks, sp.ActionAnimTicks + _petTimingRng.RangeInt(8, 25));
                            usedSkillThisTick = true;
                        }
                    }
                    else // 紫月系
                    {
                        var target = nearestInZone;
                        if (target != null)
                        {
                            var dir = (target.Hurtbox.Center - sp.Pos).Normalized();
                            float baseAng = MathF.Atan2(dir.Y, dir.X);
                            sp.Facing = sp.Pos.X <= target.Hurtbox.Center.X ? 1 : -1;

                            if (evoForm == 1)
                            {
                                Projectiles.Add(new ProjectileEntity
                                {
                                    Active = true, OwnerPlayerIndex = p.PlayerIndex, IsMagical = true,
                                    Pos = sp.Pos, Vel = dir * 8.4f, IsPiercing = false, PierceLeft = 1,
                                    Radius = 8f, DamageMult = 0.90f * modeMult * petSyn.PowerMult * starMult,
                                    LifeTicks = 64, Style = "ice_bead"
                                });
                                sp.ActionAnimTicks = 20; sp.ActionAnimKind = 21;
                            }
                            else if (evoForm == 2)
                            {
                                Projectiles.Add(new ProjectileEntity
                                {
                                    Active = true, OwnerPlayerIndex = p.PlayerIndex, IsMagical = true,
                                    Pos = sp.Pos, Vel = dir * (p.SpiritMode == SpiritMode.Attack ? 10.8f : 9.0f),
                                    IsPiercing = false, PierceLeft = 1, Radius = 10f,
                                    DamageMult = 1.28f * modeMult * petSyn.PowerMult * starMult,
                                    LifeTicks = 72, Style = "ice_freeze"
                                });
                                sp.ActionAnimTicks = 22; sp.ActionAnimKind = 22;
                            }
                            else if (evoForm == 3)
                            {
                                foreach (float off in s_moonF3Angles)
                                {
                                    float a = baseAng + off;
                                    Projectiles.Add(new ProjectileEntity
                                    {
                                        Active = true, OwnerPlayerIndex = p.PlayerIndex, IsMagical = true,
                                        Pos = sp.Pos, Vel = new Vec2(MathF.Cos(a), MathF.Sin(a)) * 11.2f,
                                        Homing = true, HomingSpeed = 11.8f, IsPiercing = false, PierceLeft = 1, Radius = 9f,
                                        DamageMult = 1.15f * modeMult * petSyn.PowerMult * starMult,
                                        LifeTicks = 76, Style = "ice_prism"
                                    });
                                }
                                sp.ActionAnimTicks = 22; sp.ActionAnimKind = 23;
                            }
                            else
                            {
                                int volleyId = _nextStarNovaVolleyId++;
                                float ringMult = 0.75f * modeMult * petSyn.PowerMult * starMult;
                                foreach (float off in s_moonF4Angles)
                                {
                                    float a = baseAng + off;
                                    Projectiles.Add(new ProjectileEntity
                                    {
                                        Active = true, OwnerPlayerIndex = p.PlayerIndex, IsMagical = true,
                                        Pos = sp.Pos, Vel = new Vec2(MathF.Cos(a), MathF.Sin(a)) * 11.8f,
                                        Homing = true, HomingSpeed = 12.2f, IsPiercing = true, PierceLeft = 3, Radius = 10f,
                                        DamageMult = 0.85f * modeMult * petSyn.PowerMult * starMult,
                                        LifeTicks = 80, Style = "ice_star",
                                        StarNovaVolleyId = volleyId, StarNovaMult = ringMult
                                    });
                                }
                                sp.ActionAnimTicks = 26; sp.ActionAnimKind = 24;
                            }
                            sp.ActionCooldownTicks = RollPetSkillWindowCooldown(sp, fullSkillCd);
                            sp.BasicAttackCooldownTicks = Math.Max(sp.BasicAttackCooldownTicks, sp.ActionAnimTicks + _petTimingRng.RangeInt(8, 25));
                            usedSkillThisTick = true;
                        }
                    }
                }

                // ─── PRIORITY 2: BASIC ATTACK (Unified 3.0s = 180 ticks when enemies are inside coinRange!) ───
                if (!usedSkillThisTick && sp.BasicAttackCooldownTicks <= 0 && nearestInZone != null)
                {
                    if (sp.LineId == "stone_golem")
                    {
                        if ((nearestInZone.Hurtbox.Center - sp.Pos).Length() <= 96f && MathF.Abs(nearestInZone.Hurtbox.Center.Y - sp.Pos.Y) <= 90f)
                        {
                            CopyStats(GetPlayerStats(p), _scratchPetOwnerStats);
                            var ownerSt = _scratchPetOwnerStats;
                            float bestPow = MathF.Max(ownerSt.Atk, ownerSt.Mag);
                            ownerSt.Atk = bestPow; ownerSt.Mag = bestPow;
                            sp.Facing = sp.Pos.X <= nearestInZone.Hurtbox.Center.X ? 1 : -1;
                            float bMult = (0.46f + (evoForm - 1) * 0.06f) * modeMult * petSyn.PowerMult * starMult;
                            ApplyDamageToEnemy(p, ownerSt, nearestInZone, isMagical: true, bMult, isProc: true);
                            if (petSyn.MpOnPetHit > 0f) p.Mp = MathF.Min(p.MaxMp, p.Mp + petSyn.MpOnPetHit);
                            sp.ActionAnimTicks = 18; sp.ActionAnimKind = 10;
                            sp.BasicAttackCooldownTicks = RollPetBasicWindowCooldown(sp, fullBasicCd);
                        }
                    }
                    else if (sp.LineId == "flame_tiger")
                    {
                        float hDistBite = MathF.Abs(nearestInZone.Hurtbox.Center.X - sp.Pos.X);
                        float vDistBite = MathF.Abs(nearestInZone.Hurtbox.Center.Y - sp.Pos.Y);
                        if (hDistBite <= 116f || (vDistBite > 72f && hDistBite <= 200f))
                        {
                            var dir = (nearestInZone.Hurtbox.Center - sp.Pos).Normalized();
                            sp.Facing = sp.Pos.X <= nearestInZone.Hurtbox.Center.X ? 1 : -1;
                            sp.Vel.X = sp.Facing * 4.2f;
                            Projectiles.Add(new ProjectileEntity
                            {
                                Active = true, OwnerPlayerIndex = p.PlayerIndex, IsMagical = false,
                                Pos = new Vec2(sp.Pos.X + sp.Facing * 14f, sp.Pos.Y - 4f),
                                Vel = new Vec2(sp.Facing * MathF.Max(8.8f, MathF.Abs(dir.X) * 11.4f), Math.Clamp(dir.Y * 7.2f, -4.4f, 4.4f)),
                                IsPiercing = false, PierceLeft = 1, Radius = 14f,
                                DamageMult = (0.58f + (evoForm - 1) * 0.08f) * modeMult * petSyn.PowerMult * starMult,
                                LifeTicks = 44, Style = "tiger_fang",
                                SourcePetEvoForm = evoForm, SourcePetStarLevel = sp.StarLevel
                            });
                            sp.ActionAnimTicks = 18; sp.ActionAnimKind = 50;
                            sp.BasicAttackCooldownTicks = RollPetBasicWindowCooldown(sp, fullBasicCd);
                        }
                    }
                    else
                    {
                        var dir = (nearestInZone.Hurtbox.Center - sp.Pos).Normalized();
                        sp.Facing = sp.Pos.X <= nearestInZone.Hurtbox.Center.X ? 1 : -1;
                        if (sp.LineId == "frost_dragon")
                        {
                            if ((nearestInZone.Hurtbox.Center - sp.Pos).Length() > 245f)
                                goto SkipBasicWhileClosing;
                            sp.Vel = new Vec2(0f, 0f);
                            Projectiles.Add(new ProjectileEntity
                            {
                                Active = true, OwnerPlayerIndex = p.PlayerIndex, IsMagical = true,
                                Pos = new Vec2(sp.Pos.X + sp.Facing * 14f, sp.Pos.Y - 4f), Vel = dir * 12.2f,
                                IsPiercing = false, PierceLeft = 1, Radius = 9f,
                                DamageMult = (0.54f + (evoForm - 1) * 0.08f) * modeMult * petSyn.PowerMult * starMult,
                                LifeTicks = 70, Style = "dragon_fang"
                            });
                            sp.ActionAnimTicks = 18; sp.ActionAnimKind = 40;
                        }
                        else if (sp.IsHealer)
                        {
                            Projectiles.Add(new ProjectileEntity
                            {
                                Active = true, OwnerPlayerIndex = p.PlayerIndex, IsMagical = true,
                                Pos = sp.Pos, Vel = dir * 8.6f,
                                IsPiercing = false, PierceLeft = 1, Radius = 7f,
                                DamageMult = (0.35f + (evoForm - 1) * 0.05f) * modeMult * petSyn.PowerMult * starMult,
                                LifeTicks = 62, Style = "water_drop"
                            });
                            sp.ActionAnimTicks = 18; sp.ActionAnimKind = 30;
                        }
                        else
                        {
                            Projectiles.Add(new ProjectileEntity
                            {
                                Active = true, OwnerPlayerIndex = p.PlayerIndex, IsMagical = true,
                                Pos = sp.Pos, Vel = dir * 8.8f,
                                IsPiercing = false, PierceLeft = 1, Radius = 7f,
                                DamageMult = (0.42f + (evoForm - 1) * 0.05f) * modeMult * petSyn.PowerMult * starMult,
                                LifeTicks = 64, Style = "ice_bead"
                            });
                            sp.ActionAnimTicks = 18; sp.ActionAnimKind = 20;
                        }
                        sp.BasicAttackCooldownTicks = RollPetBasicWindowCooldown(sp, fullBasicCd);
                        SkipBasicWhileClosing: ;
                    }
                }
                if (!string.IsNullOrEmpty(sp.LineId))
                {
                    p.PetLineSkillCooldownTicks[sp.LineId] = Math.Max(p.PetLineSkillCooldownTicks.GetValueOrDefault(sp.LineId, 0), sp.ActionCooldownTicks);
                    p.PetLineBasicCooldownTicks[sp.LineId] = Math.Max(p.PetLineBasicCooldownTicks.GetValueOrDefault(sp.LineId, 0), sp.BasicAttackCooldownTicks);
                }
            }
        }
    }

    private int RollPetSkillWindowCooldown(SpiritInstance sp, int nominalSkillCd)
    {
        int halfWin = Math.Max(12, (int)MathF.Round(nominalSkillCd * PetCatalog.SkillWindowJitterRatio));
        int prevOffset = sp.NaturalSkillWindowReady ? Math.Clamp(sp.SkillWindowOffsetTicks, -halfWin, halfWin) : 0;
        sp.NaturalSkillWindowReady = false;
        int nextOffset = _petTimingRng.RangeInt(-halfWin, halfWin + 1);
        sp.SkillWindowOffsetTicks = nextOffset;
        int floorTicks = Math.Max(90, sp.ActionAnimTicks + 24);
        return Math.Max(floorTicks, nominalSkillCd - prevOffset + nextOffset);
    }

    private int RollPetBasicWindowCooldown(SpiritInstance sp, int nominalBasicCd)
    {
        int halfWin = Math.Max(10, (int)MathF.Round(nominalBasicCd * PetCatalog.BasicAttackWindowJitterRatio));
        int prevOffset = sp.NaturalBasicWindowReady ? Math.Clamp(sp.BasicWindowOffsetTicks, -halfWin, halfWin) : 0;
        sp.NaturalBasicWindowReady = false;
        int nextOffset = _petTimingRng.RangeInt(-halfWin, halfWin + 1);
        sp.BasicWindowOffsetTicks = nextOffset;
        int floorTicks = Math.Max(66, sp.ActionAnimTicks + 14);
        return Math.Max(floorTicks, nominalBasicCd - prevOffset + nextOffset);
    }

    private void DealEnemyDamageToPlayer(PlayerEntity pl, float rawAtk, float sourceCenterX, float knockbackX = 4.0f, bool isMagical = false)
    {
        if (pl.IsPetFusionCasting) return; // Hard safety guarantee: 0 damage during 1.5s rising transformation
        var pSt = GetPlayerStats(pl);
        var plLo = pl.Loadouts[pl.ActiveLoadoutIndex];
        string? plWUuid = plLo.IsTwoHanded ? plLo.TwoHandUuid : plLo.RightHandUuid;
        var plW = FindSharedItemByUuid(plWUuid);
        bool inWhirl = _whirlTicks.GetValueOrDefault(pl.PlayerIndex, 0) > 0;
        float fusionDr = (pl.IsPetFused && pl.FusionPetLineId == "frost_dragon") ? (pl.FusionEvoForm >= 4 ? 0.85f : 0.88f) : 1.0f;
        float dmgScale = MathF.Max(0.45f, ((plW != null && plW.GodPassiveId == "dragon_flame") ? 0.85f : 1.0f) * (pl.PetShieldTicks > 0 ? 0.85f : 1.0f) * (pl.DragonScaleShieldTicks > 0 ? 0.88f : 1.0f) * fusionDr * (inWhirl ? 0.75f : 1.0f));
        var eSt = _scratchEnemyAtkStats;
        eSt.Atk = rawAtk * dmgScale;
        eSt.Mag = rawAtk * dmgScale;
        eSt.CritRate = 0.05f;
        float dummyAttackerHp = 100f;
        bool facingEnemy = (pl.Facing > 0 && sourceCenterX >= pl.Hurtbox.Center.X) || (pl.Facing < 0 && sourceCenterX <= pl.Hurtbox.Center.X);
        var res = Combat.ResolveHit(eSt, pSt, isMagical, 1.0f, 1.0f, facingEnemy, ref pl.ManaShieldPool, ref pl.Hp, ref dummyAttackerHp, 100f);
        if (res.Missed)
        {
            VisualEvents.Add(new CombatVisualEvent { Kind = "block", X = pl.Pos.X + 16, Y = pl.Pos.Y - 14, Text = "闪避!" });
            return;
        }
        if (!plLo.IsTwoHanded && !string.IsNullOrEmpty(plLo.LeftHandUuid) && pl.Hp > 0f && !res.Missed && (res.Blocked || res.FinalHpDamage > 0))
        {
            var offIt = FindSharedItemByUuid(plLo.LeftHandUuid);
            if (offIt?.GodPassiveId == "aegis_counter")
            {
                string icdKey = $"{pl.PlayerIndex}_aegis_counter";
                if (CurrentTick >= _godProcIcd.GetValueOrDefault(icdKey, 0))
                {
                    _godProcIcd[icdKey] = CurrentTick + 180;
                    float aegisInfMult = 1f + Math.Clamp(offIt.InfuseLevel - 1, 0, 4) * 0.10f;
                    int counterDmg = Math.Max(14, (int)MathF.Round(pSt.Def * 1.8f * aegisInfMult));
                    float healAmt = pl.MaxHp * 0.04f;
                    pl.Hp = MathF.Min(pl.MaxHp, pl.Hp + healAmt);
                    VisualEvents.Add(new CombatVisualEvent { Kind = "god_aegis", X = pl.Hurtbox.Center.X, Y = pl.Hurtbox.Center.Y, Radius = 120f, Facing = pl.Facing });
                    VisualEvents.Add(new CombatVisualEvent { Kind = "heal", X = pl.Hurtbox.Center.X, Y = pl.Pos.Y - 26f, Text = $"狮心反震+{counterDmg}" });
                    foreach (var foe in Enemies)
                    {
                        if (foe.Dead || foe.InvulnTicks > 0) continue;
                        if ((foe.Hurtbox.Center - pl.Hurtbox.Center).Length() <= 120f)
                        {
                            foe.Hp -= counterDmg;
                            foe.HitFlashTicks = 8;
                            foe.HurtDir = foe.Hurtbox.Center.X >= pl.Hurtbox.Center.X ? 1 : -1;
                            foe.HurtRecoilTicks = Math.Max(foe.HurtRecoilTicks, foe.IsBoss ? 13 : 16);
                            if (foe.Hp <= 0f && !foe.Dead) OnEnemyKilled(pl, foe);
                        }
                    }
                }
            }
        }
        pl.InvulnTicks = Math.Max(pl.InvulnTicks, knockbackX > 0f ? 45 : 18);
        if ((pl.IsCharging || pl.ChargeHoldTicks > 0) && knockbackX > 0f)
        {
            pl.IsCharging = false;
            pl.ChargeProgress = 0f;
            pl.ChargeHoldTicks = 0;
            pl.ChargeFullFlashTicks = 0;
            pl.ChargeInterruptedLock = true;
            VisualEvents.Add(new CombatVisualEvent { Kind = "dmg", X = pl.Pos.X + 16, Y = pl.Pos.Y - 32, Text = "蓄力打断!" });
        }
        float pushDir = pl.Hurtbox.Center.X >= sourceCenterX ? 1f : -1f;
        if (knockbackX > 0f && !inWhirl)
        {
            pl.HurtDir = pushDir >= 0f ? 1 : -1;
            pl.HurtRecoilTicks = res.Blocked ? 12 : 24;
            pl.Vel.X = pushDir * (res.Blocked ? knockbackX * 0.55f : MathF.Max(knockbackX, 4.8f));
            if (!res.Blocked && pl.OnGround)
            {
                pl.Vel.Y = -3.4f;
                pl.OnGround = false;
                pl.CoyoteTicks = 0;
            }
        }
        if (res.ShieldAbsorbed > 0)
        {
            pl.Mp = MathF.Max(0f, pl.Mp - res.ShieldAbsorbed * 0.35f);
            VisualEvents.Add(new CombatVisualEvent { Kind = "block", X = pl.Pos.X + 16, Y = pl.Pos.Y - 24, Text = $"护盾-{res.ShieldAbsorbed}" });
        }
        if (res.Blocked)
            VisualEvents.Add(new CombatVisualEvent { Kind = "block", X = pl.Pos.X + 16, Y = pl.Pos.Y - 12, Text = $"-{res.FinalHpDamage}" });
        else if (res.FinalHpDamage > 0)
            VisualEvents.Add(new CombatVisualEvent { Kind = "player_dmg", X = pl.Pos.X + 16, Y = pl.Pos.Y - 12, Text = $"-{res.FinalHpDamage}" });
        if (pl.Hp <= 0f)
        {
            if (TryAutoTriggerSelfRevivePotion(pl))
                return;

            pl.Hp = 0f;
            pl.State = HfState.Dead;
            pl.Vel = new Vec2(0f, 0f);
            pl.DownedScreenX = Math.Clamp(pl.Pos.X - CameraX, 64f, 1280f - pl.Width - 64f);
            pl.PartnerReviveTicks = 0;
            pl.PartnerReviveGraceTicks = 0;
            pl.PetShieldTicks = 0;
            pl.DragonScaleShieldTicks = 0;
            pl.TigerVampTicks = 0;
            pl.PetMistTicks = 0;
            pl.PetMistHealAccum = 0f;
            pl.PetMistPowerMult = 1f;
            pl.ClearTemporaryPotionBuffs();
            pl.ClearPetFusionState(resetCooldown: false);
            pl.SwapBufferFlag = false;
            pl.PotionHpBufferFlag = false;
            pl.PotionMpBufferFlag = false;
            pl.SpiritModeBufferFlag = false;
            pl.JumpBufferTicks = 0;
            pl.ComboBufferTicks = 0;
            pl.CoyoteTicks = 0;
            pl.IsCharging = false;
            pl.ChargeProgress = 0f;
            pl.ChargeHoldTicks = 0;
            pl.ChargeFullFlashTicks = 0;
            pl.ChargeInterruptedLock = false;
            _bufferedSkillSlot[pl.PlayerIndex] = 0;
            _comboStep[pl.PlayerIndex] = 0;
            _comboIdleTicks[pl.PlayerIndex] = 0;
            _archerGroundShotStep[pl.PlayerIndex] = 0;
            foreach (var sp in pl.ActiveSpirits)
            {
                sp.Hp = 0f;
                sp.DownedTicks = 999999;
                sp.PendingSkillTicks = 0;
                sp.PendingSkillKind = 0;
                sp.PendingSkillTargetId = -1;
                sp.PendingSkillMult = 0f;
                SyncActiveSpiritToBag(pl);
            }
            if (InfiniteHeroRevive)
            {
                pl.SoulReviveTicks = 180;
            }
            else if (pl.RemainingRevives > 0)
            {
                pl.RemainingRevives--;
                pl.SoulReviveTicks = 180;
            }
            else
            {
                pl.SoulReviveTicks = -1;
            }
            _whirlTicks[pl.PlayerIndex] = 0;
            _mageCastHoldTicks[pl.PlayerIndex] = 0;
            _mageCastHoldSlot[pl.PlayerIndex] = 0;
            _dashTicks[pl.PlayerIndex] = 0;
            _runAttackTicks[pl.PlayerIndex] = 0;
            _earthShatterPhase[pl.PlayerIndex] = 0;
            _earthShatterHang[pl.PlayerIndex] = 0;
            Orbs.RecycleForOwner(pl.PlayerIndex);

            if (!InfiniteHeroRevive)
            {
                bool allDown = true;
                for (int pi = 0; pi < Players.Count; pi++)
                {
                    if (Players[pi].State != HfState.Dead || Players[pi].SoulReviveTicks >= 0) { allDown = false; break; }
                }
                if (allDown) StageFailed = true;
            }
        }
    }

    private void StepPoisonClouds()
    {
        for (int i = PoisonClouds.Count - 1; i >= 0; i--)
        {
            var c = PoisonClouds[i];
            if (c.ActivationGraceTicks > 0) { c.ActivationGraceTicks--; continue; }
            c.TicksLeft--;
            if (c.TicksLeft <= 0) { PoisonClouds.RemoveAt(i); continue; }
            for (int pi = 0; pi < Players.Count; pi++)
            {
                var pl = Players[pi];
                int cd = c.PerPlayerCd.GetValueOrDefault(pl.PlayerIndex, 0);
                if (cd > 0) { c.PerPlayerCd[pl.PlayerIndex] = cd - 1; continue; }
                if (pl.State == HfState.Dead || pl.InvulnTicks > 0) continue;
                float dx = pl.Hurtbox.Center.X - c.X;
                float dy = pl.Hurtbox.Center.Y - c.Y;
                float rx = MathF.Max(16f, c.Radius);
                const float ry = 36f; // Flat 2.5D ground poison mist: jumping high cleanly clears the cloud!
                if ((dx * dx) / (rx * rx) + (dy * dy) / (ry * ry) <= 1f)
                {
                    DealEnemyDamageToPlayer(pl, c.Damage, c.X, knockbackX: 0f);
                    ApplyStatus(pl.Statuses, StatusType.Poison, 180, MathF.Max(3f, c.Damage * 0.35f), 45);
                    c.PerPlayerCd[pl.PlayerIndex] = 38;
                }
            }
        }
    }


    private void ApplyDamageToPet(PlayerEntity owner, SpiritInstance sp, float rawDmg, float kbDir, float synDamageTakenMult)
    {
        bool canFly = PetCatalog.CanFly(sp.LineId);
        var ownerDefSt = GetPlayerStats(owner);
        float defScale = 100f / (100f + ownerDefSt.Def * 1.4f);
        float dmgTaken = MathF.Min(sp.MaxHp * 0.28f, MathF.Max(4f, rawDmg * defScale * synDamageTakenMult));
        sp.Hp = MathF.Max(0f, sp.Hp - dmgTaken);
        sp.HitFlashTicks = 12;
        sp.HurtRecoilTicks = 28;
        sp.HurtDir = kbDir >= 0f ? 1 : -1;
        sp.InvulnTicks = 48;
        sp.Vel.X = sp.HurtDir * (canFly ? 3.8f : 4.2f);
        sp.Vel.Y = canFly ? -2.2f : -2.6f;
        VisualEvents.Add(new CombatVisualEvent
        {
            Kind = "pet_dmg",
            X = sp.Pos.X,
            Y = sp.Pos.Y - 18f,
            Facing = sp.HurtDir,
            Radius = EncodePetVfxLineRadius(sp),
            Text = $"-{(int)dmgTaken}"
        });
        if (sp.Hp <= 0f)
        {
            sp.PendingSkillTicks = 0;
            sp.PendingSkillKind = 0;
            sp.PendingSkillTargetId = -1;
            sp.HurtRecoilTicks = 0;
            sp.DownedTicks = InfinitePetRevive ? 540 : 9999;
            VisualEvents.Add(new CombatVisualEvent
            {
                Kind = "pet_down",
                X = sp.Pos.X,
                Y = sp.Pos.Y,
                Text = InfinitePetRevive ? $"{sp.Name} 充能中..." : $"{sp.Name} 休眠",
                Radius = EncodePetVfxLineRadius(sp)
            });
        }
    }

    private int ScaleBossCooldownForDifficulty(int baseCdTicks) => CurrentDifficulty switch
    {
        StageDifficulty.Easy => (int)MathF.Round(baseCdTicks * 1.18f),
        StageDifficulty.Hard => Math.Max(45, (int)MathF.Round(baseCdTicks * 0.85f)),
        StageDifficulty.Hell => Math.Max(40, (int)MathF.Round(baseCdTicks * 0.76f)),
        _                    => baseCdTicks
    };

    private void TriggerBossAntiBasicCounter(EnemyEntity e, PlayerEntity attacker)
    {
        e.BossBasicHitCounter = 0;
        e.BossCounterCdTicks = e.BossPhase >= 2 ? 120 : 155;
        int dirToPl = attacker.Hurtbox.Center.X >= e.Hurtbox.Center.X ? 1 : -1;
        e.Facing = dirToPl;
        float zoneLim = MathF.Min(WorldWidth, CurrentZoneMaxX) - e.Width - 60f;

        switch (e.BossKind)
        {
            case BossKind.DarkAssassin:
                // 影遁闪避反击：遭到纯普攻连砍时化影闪至玩家背后，留足 17 帧(0.28s)寒芒抬手预警后发动十字双刃斩！
                VisualEvents.Add(new CombatVisualEvent { Kind = "blink", X = e.Hurtbox.Center.X, Y = e.Hurtbox.Center.Y, Radius = 42f, Facing = dirToPl });
                float behindX = Math.Clamp(attacker.Hurtbox.Center.X + dirToPl * 88f - e.Width * 0.5f, 60f, MathF.Max(60f, zoneLim));
                float surfY = GetSurfaceYBelow(behindX + e.Width * 0.5f, attacker.Pos.Y + attacker.Height);
                e.Pos = new Vec2(behindX, surfY - e.Height);
                e.SkipNextInterp = true;
                e.Facing = attacker.Hurtbox.Center.X >= e.Hurtbox.Center.X ? 1 : -1;
                VisualEvents.Add(new CombatVisualEvent { Kind = "blink", X = e.Hurtbox.Center.X, Y = e.Hurtbox.Center.Y, Radius = 46f, Facing = e.Facing });
                BeginBossCastWindup(e, 83, 17, 85);
                break;

            case BossKind.MonkeyKing:
                // 灵猿翻身旋棍反击：腾空后翻拉开身位，经 17 帧可读蓄势后接金箍旋风突进！
                e.Vel.Y = -6.2f;
                e.Vel.X = -dirToPl * 4.2f;
                BeginBossCastWindup(e, 64, 17, 88);
                e.Vel.X = -dirToPl * 3.8f;
                break;

            case BossKind.StrongRabbit:
                // 猛兔后蹬蓄势 17 帧旋风锤反击！
                BeginBossCastWindup(e, 22, 17, 92);
                break;

            case BossKind.BaDaLu:
                // 巫医后跃脱身 + 天降三连太阳图腾柱！
                e.Vel.Y = -6.4f;
                BeginBossCastWindup(e, 32, 17, 95);
                e.Vel.X = -dirToPl * 5.2f;
                break;

            case BossKind.RedEyeSnake:
                // 毒蟒缩颈 18 帧蓄势后疾窜突袭！
                BeginBossCastWindup(e, 52, 18, 95);
                break;

            case BossKind.ElementalLord:
                // 元素相位瞬移换位 + 19 帧奥术聚能预警后三系元素齐射！
                VisualEvents.Add(new CombatVisualEvent { Kind = "blink", X = e.Hurtbox.Center.X, Y = e.Hurtbox.Center.Y, Radius = 52f, Facing = dirToPl });
                float shiftX = Math.Clamp(e.Pos.X + (e.Pos.X > (CurrentZoneMaxX - 420f) ? -240f : 240f), 80f, MathF.Max(80f, zoneLim));
                float elSurf = GetSurfaceYBelow(shiftX + e.Width * 0.5f, attacker.Pos.Y + attacker.Height);
                e.Pos = new Vec2(shiftX, elSurf - e.Height);
                e.SkipNextInterp = true;
                e.Facing = attacker.Hurtbox.Center.X >= e.Hurtbox.Center.X ? 1 : -1;
                VisualEvents.Add(new CombatVisualEvent { Kind = "god_star_burst", X = e.Hurtbox.Center.X, Y = e.Hurtbox.Center.Y, Radius = 58f, Facing = e.Facing });
                BeginBossCastWindup(e, 93, 19, 92);
                break;

            case BossKind.MushroomKing:
                // 毒蕈护体反震：原地散出 24 帧缓冲剧毒孢子雾并向后弹跳拉开！
                AddOrReplacePoisonCloud(e.Hurtbox.Center.X, e.Pos.Y + e.Height - 26f, 82f, 180, 24, e.Atk * 0.52f, maxClouds: 2);
                VisualEvents.Add(new CombatVisualEvent { Kind = "boss_spore_burst", X = e.Hurtbox.Center.X, Y = e.Pos.Y + e.Height, Radius = 96f, Facing = e.Facing });
                e.Vel.Y = -4.6f;
                e.Vel.X = -dirToPl * 4.0f;
                break;

            case BossKind.TreantKing:
                // 荆棘缠根反制：在贪刀普攻玩家脚下给出 18 帧(0.30s)地裂预警后爆出荆棘地刺！
                float spX = Math.Clamp(attacker.Hurtbox.Center.X, 52f, MathF.Min(WorldWidth, CurrentZoneMaxX) - 52f);
                float spY = GetSurfaceYBelow(spX, attacker.Pos.Y + attacker.Height);
                EarthSpikes.Add(new EarthSpikeHazard { OwnerPlayerIndex = -1, X = spX, Y = spY, DelayTicks = 18, MagSnapshot = e.Atk * 1.05f, Facing = dirToPl });
                VisualEvents.Add(new CombatVisualEvent { Kind = "boss_vine_erupt", X = e.Hurtbox.Center.X, Y = e.Pos.Y + e.Height, Radius = 86f, Facing = dirToPl });
                break;

            case BossKind.StoneGolem:
                // 巨岩铁壁震踏：正面硬扛普攻后发动 22 帧可读前摇重踏反震！
                if (e.Pos.Y + e.Height >= GroundY - 3f)
                {
                    e.BossSlamWarnTicks = 22;
                    e.BossSlamWarnMaxTicks = 22;
                    e.Vel.X = 0f;
                    e.Vel.Y = 0f;
                }
                break;
        }
    }

    private void AddOrReplacePoisonCloud(float x, float y, float radius, int ticksLeft, int graceTicks, float damage, int maxClouds = 2)
    {
        float arenaMaxX = MathF.Min(WorldWidth, CurrentZoneMaxX) - 80f;
        float clampedX = Math.Clamp(x, 80f, MathF.Max(80f, arenaMaxX));
        for (int ci = 0; ci < PoisonClouds.Count; ci++)
        {
            float dx = clampedX - PoisonClouds[ci].X;
            if (MathF.Abs(dx) < 110f && MathF.Abs(y - PoisonClouds[ci].Y) < 48f)
            {
                float shift = (dx >= 0f ? 1f : -1f) * (112f - MathF.Abs(dx));
                clampedX = Math.Clamp(clampedX + shift, 80f, MathF.Max(80f, arenaMaxX));
            }
        }
        while (PoisonClouds.Count >= maxClouds) PoisonClouds.RemoveAt(0);
        PoisonClouds.Add(new PoisonCloudHazard
        {
            X = clampedX,
            Y = y,
            Radius = radius,
            TicksLeft = ticksLeft,
            ActivationGraceTicks = graceTicks,
            MaxGraceTicks = Math.Max(1, graceTicks),
            Damage = damage
        });
    }

    private void BeginBossCastWindup(EnemyEntity e, int skillCode, int windupTicks, int nextSkillCdTicks)
    {
        e.BossPendingSkillCode = skillCode;
        e.BossCastWindupTicks = windupTicks;
        e.BossCastWindupMaxTicks = windupTicks;
        e.BossSkillCdTicks = ScaleBossCooldownForDifficulty(nextSkillCdTicks);
        e.BossSkillCount++;
        e.Vel.X = 0f;
    }

    private void ExecuteBossPendingSkill(EnemyEntity e, PlayerEntity? nearest)
    {
        int code = e.BossPendingSkillCode;
        e.BossPendingSkillCode = 0;
        if (nearest == null) return;
        int dirToPl = nearest.Hurtbox.Center.X >= e.Hurtbox.Center.X ? 1 : -1;
        if (MathF.Abs(nearest.Hurtbox.Center.X - e.Hurtbox.Center.X) > 16f)
            e.Facing = dirToPl;

        Vec2 castMuzzle = new(e.Hurtbox.Center.X + e.Facing * 24f, e.Pos.Y + e.Height - 54f);
        switch (code)
        {
            case 11: // MushroomKing: Target-Aimed Parabolic Royal Spore Bomb Fan Barrage (hits overhead platform campers & long-range kiters alike)!
                VisualEvents.Add(new CombatVisualEvent { Kind = "star_summon", X = castMuzzle.X, Y = castMuzzle.Y, Radius = 44f, Facing = e.Facing });
                float rawSpSignedDx = nearest.Hurtbox.Center.X - castMuzzle.X;
                float rawSpAbsDx = MathF.Abs(rawSpSignedDx);
                float spDy = nearest.Hurtbox.Center.Y - castMuzzle.Y;
                if (spDy < -55f && rawSpAbsDx < 180f)
                {
                    float upT = 28f;
                    float upVx = rawSpSignedDx / upT;
                    float upVy = Math.Clamp((spDy - 0.5f * 0.048f * upT * upT) / upT, -9.2f, -3.2f);
                    Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, Pos = castMuzzle, Vel = new Vec2(upVx, upVy), Radius = 17f, DamageMult = 0.95f, BaseDamage = e.Atk, LifeTicks = 135, Style = "boss_spore" });
                    Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, Pos = castMuzzle + new Vec2(0f, -8f), Vel = new Vec2(upVx - 1.2f, upVy - 0.8f), Radius = 16f, DamageMult = 0.90f, BaseDamage = e.Atk, LifeTicks = 135, Style = "boss_spore" });
                    if (e.BossPhase >= 2)
                        Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, Pos = castMuzzle + new Vec2(0f, 4f), Vel = new Vec2(upVx + 1.2f, upVy - 0.6f), Radius = 16f, DamageMult = 0.90f, BaseDamage = e.Atk, LifeTicks = 135, Style = "boss_spore" });
                }
                else
                {
                    float spDx = MathF.Max(160f, rawSpAbsDx);
                    float spFlightT = Math.Clamp(spDx / 7.3f, 22f, 86f);
                    float spMinVy = spDy < -60f ? -8.6f : -5.2f;
                    float spBaseVy = Math.Clamp((spDy - 0.5f * 0.048f * spFlightT * spFlightT) / spFlightT, spMinVy, -1.65f);
                    Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, Pos = castMuzzle, Vel = new Vec2(e.Facing * 7.3f, spBaseVy), Radius = 17f, DamageMult = 0.95f, BaseDamage = e.Atk, LifeTicks = 135, Style = "boss_spore" });
                    Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, Pos = castMuzzle + new Vec2(0f, -8f), Vel = new Vec2(e.Facing * 6.6f, spBaseVy - 1.25f), Radius = 16f, DamageMult = 0.90f, BaseDamage = e.Atk, LifeTicks = 135, Style = "boss_spore" });
                    if (e.BossPhase >= 2)
                        Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, Pos = castMuzzle + new Vec2(0f, 4f), Vel = new Vec2(e.Facing * 8.0f, MathF.Min(-1.05f, spBaseVy + 0.65f)), Radius = 16f, DamageMult = 0.90f, BaseDamage = e.Atk, LifeTicks = 135, Style = "boss_spore" });
                }
                e.BossPostCastHoldTicks = 14;
                break;

            case 21: // StrongRabbit: Giant Spinning Spiked Carrot War-Club Hurl + Agile High-Platform Vault!
                Vec2 rbMuzzle = new(e.Hurtbox.Center.X + e.Facing * 24f, e.Pos.Y + e.Height - 44f);
                float rbDy = nearest.Hurtbox.Center.Y - rbMuzzle.Y;
                float rbAbsDx = MathF.Abs(nearest.Hurtbox.Center.X - rbMuzzle.X);
                if (e.Pos.Y + e.Height >= GroundY - 2f)
                {
                    bool leapToHighPlat = (nearest.Pos.Y + nearest.Height) < (e.Pos.Y + e.Height) - 56f;
                    e.Vel.Y = leapToHighPlat ? -13.2f : -9.4f;
                    e.Vel.X = leapToHighPlat ? Math.Clamp((nearest.Hurtbox.Center.X - e.Hurtbox.Center.X) / 28f, -6.2f, 6.2f) : (e.Facing * 4.4f);
                }
                Vec2 rbVel;
                if (rbDy < -55f && rbAbsDx < 180f)
                {
                    rbVel = (nearest.Hurtbox.Center - rbMuzzle).Normalized() * 9.0f;
                }
                else
                {
                    float rbFlightT = MathF.Max(14f, rbAbsDx / 9.0f);
                    float rbPitchY = MathF.Abs(rbDy) > 14f ? Math.Clamp(rbDy / rbFlightT, -7.8f, 4.2f) : 0f;
                    rbVel = new Vec2(e.Facing * 9.0f, rbPitchY);
                }
                VisualEvents.Add(new CombatVisualEvent { Kind = "heavy_slash", X = rbMuzzle.X + e.Facing * 10f, Y = rbMuzzle.Y, Radius = 76f, Facing = e.Facing });
                Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, Pos = rbMuzzle, Vel = rbVel, Radius = 19f, DamageMult = 1.0f, BaseDamage = e.Atk, LifeTicks = 125, Style = "boss_carrot" });
                if (e.BossPhase >= 2)
                    Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, Pos = rbMuzzle + new Vec2(0f, -12f), Vel = new Vec2(rbVel.X * 0.91f, rbVel.Y - 1.35f), Radius = 18f, DamageMult = 0.92f, BaseDamage = e.Atk, LifeTicks = 125, Style = "boss_carrot" });
                e.BossPostCastHoldTicks = 16;
                break;

            case 31: // BaDaLu: Elevation-Aimed Tribal Golden Sun-Totem Sphere Volley!
                Vec2 bdMuzzle = new(e.Hurtbox.Center.X + e.Facing * 24f, e.Pos.Y + e.Height - 44f);
                float bdDy = nearest.Hurtbox.Center.Y - bdMuzzle.Y;
                float bdFlightT = MathF.Max(14f, MathF.Abs(nearest.Hurtbox.Center.X - bdMuzzle.X) / 7.8f);
                float bdPitchY = MathF.Abs(bdDy) > 14f ? Math.Clamp(bdDy / bdFlightT, -4.4f, 3.6f) : 0f;
                VisualEvents.Add(new CombatVisualEvent { Kind = "star_summon", X = bdMuzzle.X, Y = bdMuzzle.Y, Radius = 48f, Facing = e.Facing });
                Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, IsMagical = true, Pos = bdMuzzle, Vel = new Vec2(e.Facing * 7.8f, bdPitchY), Radius = 18f, DamageMult = 1.05f, BaseDamage = e.Atk, LifeTicks = 135, Style = "boss_light" });
                if (e.BossPhase >= 2)
                    Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, IsMagical = true, Pos = bdMuzzle + new Vec2(0f, -10f), Vel = new Vec2(e.Facing * 7.1f, bdPitchY - 1.35f), Radius = 16f, DamageMult = 0.95f, BaseDamage = e.Atk, LifeTicks = 135, Style = "boss_light" });
                e.BossPostCastHoldTicks = 14;
                break;

            case 41: // TreantKing Signature 3: Forest Thorn-Spirit Tri-Fan Volley (wide 3-way spread with delayed homing!)
                VisualEvents.Add(new CombatVisualEvent { Kind = "boss_vine_erupt", X = castMuzzle.X, Y = e.Pos.Y + e.Height, Radius = 92f, Facing = e.Facing });
                float tkFanCnt = e.BossPhase >= 2 ? 3 : 2;
                for (int ti = 0; ti < tkFanCnt; ti++)
                {
                    float vyFan = tkFanCnt >= 3 ? (-2.3f + ti * 1.9f) : (-1.8f + ti * 1.6f);
                    Projectiles.Add(new ProjectileEntity
                    {
                        Active = true, IsEnemy = true, IsMagical = true, Homing = true,
                        HomingSpeed = 4.5f, HomingDelayTicks = 16,
                        Pos = new Vec2(e.Hurtbox.Center.X + e.Facing * 22f, e.Pos.Y + e.Height - 68f + ti * 6f),
                        Vel = new Vec2(e.Facing * (6.2f - ti * 0.25f), vyFan),
                        Radius = 17f, DamageMult = 1.02f, BaseDamage = e.Atk,
                        LifeTicks = 118, Style = "boss_dark_orb"
                    });
                }
                e.BossPostCastHoldTicks = 18;
                break;

            case 42: // TreantKing: Colossal Abyssal Spirit Sphere release (re-sync direction if player crossed behind during windup!)
                for (int pi = Projectiles.Count - 1; pi >= 0; pi--)
                {
                    var heldOrb = Projectiles[pi];
                    if (heldOrb.IsEnemy && heldOrb.Style == "boss_dark_orb" && (heldOrb.HoldingBossId == e.Id || heldOrb.HoldingBossId == 0) && heldOrb.WindupHoldTicks <= 1 && heldOrb.LifeTicks >= 118)
                    {
                        heldOrb.HoldingBossId = 0;
                        heldOrb.Pos = new Vec2(e.Hurtbox.Center.X + e.Facing * 20f, e.Pos.Y + e.Height - 86f);
                        heldOrb.Vel = new Vec2(e.Facing * 5.5f, -1.3f);
                        heldOrb.Radius = 20f;
                        heldOrb.HomingSpeed = 4.9f;
                        break;
                    }
                }
                if (e.BossPhase >= 2)
                {
                    Projectiles.Add(new ProjectileEntity
                    {
                        Active = true, IsEnemy = true, IsMagical = true, Homing = true, HomingSpeed = 4.6f, HomingDelayTicks = 14,
                        Pos = new Vec2(e.Hurtbox.Center.X + e.Facing * 22f, e.Pos.Y + e.Height - 62f),
                        Vel = new Vec2(e.Facing * 6.0f, -2.6f), Radius = 17f, DamageMult = 1.05f, BaseDamage = e.Atk,
                        LifeTicks = 120, Style = "boss_dark_orb"
                    });
                }
                e.BossPostCastHoldTicks = 16;
                break;

            case 51: // RedEyeSnake: Zero-Drop Elevation-Aimed Giant Twin-Fang Emerald Venom Crescent Wave!
                Vec2 fangMuzzle = new(e.Hurtbox.Center.X + e.Facing * 26f, e.Pos.Y + e.Height - 44f);
                float snDy = nearest.Hurtbox.Center.Y - fangMuzzle.Y;
                float snFlightT = MathF.Max(14f, MathF.Abs(nearest.Hurtbox.Center.X - fangMuzzle.X) / 8.0f);
                float snPitchY = MathF.Abs(snDy) > 14f ? Math.Clamp(snDy / snFlightT, -4.2f, 3.6f) : 0f;
                Projectiles.Add(new ProjectileEntity
                {
                    Active = true, IsEnemy = true, IsMagical = true,
                    Pos = fangMuzzle,
                    Vel = new Vec2(e.Facing * 8.0f, snPitchY),
                    Radius = 18f, DamageMult = 1.0f, BaseDamage = e.Atk, LifeTicks = 125, Style = "boss_venom"
                });
                if (e.BossPhase >= 2)
                {
                    Projectiles.Add(new ProjectileEntity
                    {
                        Active = true, IsEnemy = true, IsMagical = true,
                        Pos = fangMuzzle + new Vec2(-e.Facing * 10f, -12f),
                        Vel = new Vec2(e.Facing * 7.2f, snPitchY - 1.35f),
                        Radius = 16f, DamageMult = 0.90f, BaseDamage = e.Atk, LifeTicks = 125, Style = "boss_venom"
                    });
                }
                e.BossPostCastHoldTicks = 16;
                break;

            case 61: // MonkeyKing: Colossal Mountain Runic Boulder + Edge-Smart Vault!
                var aim = (nearest.Hurtbox.Center - castMuzzle).Normalized() * 8.6f;
                VisualEvents.Add(new CombatVisualEvent { Kind = "heavy_slash", X = castMuzzle.X, Y = castMuzzle.Y, Radius = 78f, Facing = e.Facing });
                Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, Pos = castMuzzle, Vel = aim, Radius = 20f, DamageMult = 1.12f, BaseDamage = e.Atk, LifeTicks = 120, Style = "boss_boulder" });
                float mkArenaRight = MathF.Min(WorldWidth, CurrentZoneMaxX) - e.Width - 180f;
                int vaultDir = (e.Pos.X < 180f && e.Facing < 0) ? 1 : ((e.Pos.X > mkArenaRight && e.Facing > 0) ? -1 : e.Facing);
                e.Vel.Y = -10.5f;
                e.Vel.X = vaultDir * 5.2f;
                e.BossPostCastHoldTicks = 16;
                break;

            case 63: // MonkeyKing: Active Coiled Golden-Cudgel Lunge-Smash (deals real airborne cleave + touchdown shockwave!)
                e.Vel.X = e.Facing * (e.BossEnrageTicks > 0 ? 10.5f : 8.5f);
                e.Vel.Y = -5.4f;
                e.BossLungeStrikeTicks = 24;
                e.BossLungeHitMask = 0;
                VisualEvents.Add(new CombatVisualEvent { Kind = "heavy_slash", X = e.Hurtbox.Center.X + e.Facing * 32f, Y = e.Hurtbox.Center.Y, Radius = 96f, Facing = e.Facing });
                VisualEvents.Add(new CombatVisualEvent { Kind = "god_dragon_cleave", X = e.Hurtbox.Center.X + e.Facing * 28f, Y = e.Pos.Y + e.Height, Radius = 88f, Facing = e.Facing });
                e.BossPostCastHoldTicks = 16;
                break;

            case 72: // StoneGolem: Colossal Runic Megaboulder Hurl + Sky-Crashing Tectonic Crag Rockfall!
                float gZoneLim = MathF.Min(WorldWidth, CurrentZoneMaxX) - 60f;
                float gMeteorX = Math.Clamp(nearest.Hurtbox.Center.X, 60f, MathF.Max(60f, gZoneLim));
                float mY = GetSurfaceYBelow(gMeteorX, nearest.Pos.Y + nearest.Height);
                Vec2 boulderMuzzle = new(e.Hurtbox.Center.X + e.Facing * 28f, e.Pos.Y + e.Height - 36f);
                VisualEvents.Add(new CombatVisualEvent { Kind = "god_dragon_cleave", X = boulderMuzzle.X, Y = e.Pos.Y + e.Height, Radius = 92f, Facing = e.Facing });
                Projectiles.Add(new ProjectileEntity
                {
                    Active = true, IsEnemy = true,
                    Pos = boulderMuzzle,
                    Vel = new Vec2(e.Facing * 7.8f, 0f),
                    Radius = 21f, DamageMult = 1.10f, BaseDamage = e.Atk, LifeTicks = 125, Style = "boss_runic_boulder"
                });
                bool isFortressGolem = CurrentChapter != 12; // Ch.9 石怪 vs Ch.12 软云石魔支线差异化
                Meteors.Add(new MeteorWarning { OwnerPlayerIndex = -1, MeteorStyle = 1, ImpactRadius = 96f, X = gMeteorX, Y = mY, DelayTicks = 34, MaxDelayTicks = 34, MagSnapshot = e.Atk * 1.18f });
                if (e.BossPhase >= 2)
                {
                    // 212px flank spacing leaves a fair ~24px skill-dodge gap between the 96px & 92px impact zones!
                    float flankX = Math.Clamp(gMeteorX + e.Facing * 212f, 60f, MathF.Max(60f, gZoneLim));
                    if (MathF.Abs(flankX - gMeteorX) >= 110f)
                        Meteors.Add(new MeteorWarning { OwnerPlayerIndex = -1, MeteorStyle = 1, ImpactRadius = 92f, X = flankX, Y = GetSurfaceYBelow(flankX, nearest.Pos.Y + nearest.Height), DelayTicks = 44, MaxDelayTicks = 44, MagSnapshot = e.Atk * 1.12f });
                    if (isFortressGolem)
                    {
                        Projectiles.Add(new ProjectileEntity
                        {
                            Active = true, IsEnemy = true,
                            Pos = boulderMuzzle + new Vec2(0f, -14f),
                            Vel = new Vec2(e.Facing * 6.6f, -2.5f),
                            Radius = 17f, DamageMult = 0.96f, BaseDamage = e.Atk, LifeTicks = 120, Style = "boss_boulder"
                        });
                    }
                }
                e.BossPostCastHoldTicks = isFortressGolem ? 20 : 24;
                break;

            case 82: // DarkAssassin: Wide-Curving Phantom Cross-Chakram Fan!
                VisualEvents.Add(new CombatVisualEvent { Kind = "god_shadow_rend", X = castMuzzle.X + e.Facing * 8f, Y = castMuzzle.Y, Radius = 72f, Facing = e.Facing });
                Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, IsMagical = true, Homing = true, HomingSpeed = 5.3f, HomingDelayTicks = 9, Pos = castMuzzle, Vel = new Vec2(e.Facing * 7.0f, -0.3f), Radius = 17f, DamageMult = 1.15f, BaseDamage = e.Atk, LifeTicks = 110, Style = "boss_shadow_star" });
                Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, IsMagical = true, Homing = true, HomingSpeed = 5.0f, HomingDelayTicks = 13, Pos = castMuzzle + new Vec2(0f, -10f), Vel = new Vec2(e.Facing * 6.3f, -2.4f), Radius = 16f, DamageMult = 1.0f, BaseDamage = e.Atk, LifeTicks = 110, Style = "boss_shadow_star" });
                if (e.BossPhase >= 2)
                    Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, IsMagical = true, Homing = true, HomingSpeed = 5.0f, HomingDelayTicks = 13, Pos = castMuzzle + new Vec2(0f, 8f), Vel = new Vec2(e.Facing * 6.5f, 1.35f), Radius = 16f, DamageMult = 1.0f, BaseDamage = e.Atk, LifeTicks = 110, Style = "boss_shadow_star" });
                e.BossPostCastHoldTicks = 18;
                break;

            case 90: // ElementalLord: Colossal Abyssal Comet Sphere!
                VisualEvents.Add(new CombatVisualEvent { Kind = "god_star_burst", X = castMuzzle.X, Y = castMuzzle.Y, Radius = 64f, Facing = e.Facing });
                Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, IsMagical = true, Homing = true, HomingSpeed = 5.8f, Pos = castMuzzle, Vel = new Vec2(e.Facing * 6.5f, -0.8f), Radius = 20f, DamageMult = 1.25f, BaseDamage = e.Atk, LifeTicks = 160, Style = "boss_dark_orb" });
                if (e.BossPhase >= 2)
                    Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, IsMagical = true, Homing = true, HomingSpeed = 5.3f, HomingDelayTicks = 14, Pos = castMuzzle + new Vec2(0f, -14f), Vel = new Vec2(e.Facing * 5.9f, -2.8f), Radius = 18f, DamageMult = 1.12f, BaseDamage = e.Atk, LifeTicks = 150, Style = "boss_dark_orb" });
                e.BossPostCastHoldTicks = 16;
                break;

            case 91: // ElementalLord: Sky-Splitting Abyssal-Arcane Meteor Cataclysm!
                float mZoneLim = MathF.Min(WorldWidth, CurrentZoneMaxX) - 60f;
                float cxMeteor = Math.Clamp(nearest.Hurtbox.Center.X, 60f, MathF.Max(60f, mZoneLim));
                float emY = GetSurfaceYBelow(cxMeteor, nearest.Pos.Y + nearest.Height);
                VisualEvents.Add(new CombatVisualEvent { Kind = "god_star_burst", X = e.Hurtbox.Center.X, Y = e.Pos.Y + 12f, Radius = 72f, Facing = e.Facing });
                Meteors.Add(new MeteorWarning { OwnerPlayerIndex = -1, MeteorStyle = 2, ImpactRadius = 96f, X = cxMeteor, Y = emY, DelayTicks = 38, MaxDelayTicks = 38, MagSnapshot = e.Atk * 1.25f });
                if (e.BossPhase >= 2)
                {
                    float lx = Math.Clamp(cxMeteor - 188f, 60f, MathF.Max(60f, mZoneLim));
                    float rx = Math.Clamp(cxMeteor + 188f, 60f, MathF.Max(60f, mZoneLim));
                    if (MathF.Abs(lx - cxMeteor) >= 84f)
                        Meteors.Add(new MeteorWarning { OwnerPlayerIndex = -1, MeteorStyle = 2, ImpactRadius = 94f, X = lx, Y = GetSurfaceYBelow(lx, nearest.Pos.Y + nearest.Height), DelayTicks = 48, MaxDelayTicks = 48, MagSnapshot = e.Atk * 1.15f });
                    if (MathF.Abs(rx - cxMeteor) >= 84f)
                        Meteors.Add(new MeteorWarning { OwnerPlayerIndex = -1, MeteorStyle = 2, ImpactRadius = 94f, X = rx, Y = GetSurfaceYBelow(rx, nearest.Pos.Y + nearest.Height), DelayTicks = 58, MaxDelayTicks = 58, MagSnapshot = e.Atk * 1.15f });
                }
                e.BossPostCastHoldTicks = 18;
                break;

            case 92: // ElementalLord: Colossal Glacial Frost-Nova Sphere!
                VisualEvents.Add(new CombatVisualEvent { Kind = "god_star_burst", X = castMuzzle.X, Y = castMuzzle.Y, Radius = 64f, Facing = e.Facing });
                Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, IsMagical = true, Homing = true, HomingSpeed = 4.9f, Pos = castMuzzle, Vel = new Vec2(e.Facing * 7.5f, -0.4f), Radius = 20f, DamageMult = 1.15f, BaseDamage = e.Atk, LifeTicks = 140, Style = "boss_ice_orb" });
                if (e.BossPhase >= 2)
                    Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, IsMagical = true, Homing = true, HomingSpeed = 4.8f, HomingDelayTicks = 14, Pos = castMuzzle + new Vec2(0f, -12f), Vel = new Vec2(e.Facing * 6.8f, -2.5f), Radius = 18f, DamageMult = 1.05f, BaseDamage = e.Atk, LifeTicks = 140, Style = "boss_ice_orb" });
                e.BossPostCastHoldTicks = 16;
                break;

            case 12: // MushroomKing Signature 2: Agile Royal Bounce-Rush + Landing Toxic Spore Carpet!
                e.Vel.Y = -7.6f;
                e.Vel.X = e.Facing * 5.8f;
                e.BossLungeStrikeTicks = 24;
                e.BossLungeHitMask = 0;
                VisualEvents.Add(new CombatVisualEvent { Kind = "boss_spore_burst", X = e.Hurtbox.Center.X, Y = e.Pos.Y + e.Height, Radius = 92f, Facing = e.Facing });
                for (int si = -1; si <= 1; si += 2)
                    Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, Pos = castMuzzle, Vel = new Vec2(e.Facing * (5.8f + si * 1.4f), -3.8f), Radius = 16f, DamageMult = 0.92f, BaseDamage = e.Atk, LifeTicks = 120, Style = "boss_spore" });
                e.BossPostCastHoldTicks = 16;
                break;

            case 22: // StrongRabbit Signature 2: High-Speed Spinning Spiked-Carrot Cyclone Blitz!
                e.BossSpinTicks = e.BossPhase >= 2 ? 24 : 18;
                e.BossLungeStrikeTicks = e.BossSpinTicks;
                e.BossLungeHitMask = 0;
                if ((nearest.Pos.Y + nearest.Height) < (e.Pos.Y + e.Height) - 56f)
                {
                    e.Vel.Y = -13.2f; // High vault reaches platY=392!
                    e.Vel.X = Math.Clamp((nearest.Hurtbox.Center.X - e.Hurtbox.Center.X) / 26f, -7.8f, 7.8f);
                }
                else
                {
                    e.Vel.X = e.Facing * (e.BossPhase >= 2 ? 7.8f : 6.6f);
                    e.Vel.Y = -3.6f;
                }
                VisualEvents.Add(new CombatVisualEvent { Kind = "boss_carrot_cyclone", X = e.Hurtbox.Center.X, Y = e.Hurtbox.Center.Y, Radius = 104f, Facing = e.Facing });
                e.BossPostCastHoldTicks = 24;
                break;

            case 32: // BaDaLu Signature 2: Tribal Sky-Totem Golden Thunder Pillar Array!
                float tZoneLim = MathF.Min(WorldWidth, CurrentZoneMaxX) - 60f;
                float baseTx = Math.Clamp(nearest.Hurtbox.Center.X, 64f, MathF.Max(64f, tZoneLim));
                VisualEvents.Add(new CombatVisualEvent { Kind = "star_summon", X = e.Hurtbox.Center.X, Y = e.Pos.Y + 8f, Radius = 64f, Facing = e.Facing });
                int pillarCount = e.BossPhase >= 2 ? 3 : 2;
                for (int ti = 0; ti < pillarCount; ti++)
                {
                    float px = Math.Clamp(baseTx + (ti == 0 ? 0f : (ti == 1 ? e.Facing * 128f : -e.Facing * 124f)), 64f, MathF.Max(64f, tZoneLim));
                    float py = GetSurfaceYBelow(px, nearest.Pos.Y + nearest.Height);
                    Meteors.Add(new MeteorWarning { OwnerPlayerIndex = -1, MeteorStyle = 3, ImpactRadius = 86f, X = px, Y = py, DelayTicks = 26 + ti * 8, MaxDelayTicks = 26 + ti * 8, MagSnapshot = e.Atk * 1.12f });
                }
                e.BossPostCastHoldTicks = 14;
                break;

            case 43: // TreantKing Signature 2: 260px Thorn-Vine Whip Pull & Root-Prison Eruption!
                VisualEvents.Add(new CombatVisualEvent { Kind = "boss_vine_erupt", X = e.Hurtbox.Center.X + e.Facing * 88f, Y = e.Pos.Y + e.Height, Radius = 132f, Facing = e.Facing });
                for (int pi = 0; pi < Players.Count; pi++)
                {
                    var pl = Players[pi];
                    if (pl.State == HfState.Dead || pl.InvulnTicks > 0) continue;
                    float dxP = pl.Hurtbox.Center.X - e.Hurtbox.Center.X;
                    if (dxP * e.Facing > -16f && MathF.Abs(dxP) <= 265f && MathF.Abs(pl.Hurtbox.Center.Y - e.Hurtbox.Center.Y) <= 84f)
                    {
                        DealEnemyDamageToPlayer(pl, e.Atk * 1.08f, e.Hurtbox.Center.X + e.Facing * 260f, knockbackX: 0f);
                        if (pl.State != HfState.Dead)
                        {
                            pl.InvulnTicks = Math.Max(pl.InvulnTicks, 45);
                            pl.HurtDir = -e.Facing;
                            pl.HurtRecoilTicks = Math.Max(pl.HurtRecoilTicks, 16);
                            pl.Vel.X = -e.Facing * 6.8f; // Pure inward vine pull without contradictory outward snap!
                            if (pl.OnGround) { pl.Vel.Y = -2.8f; pl.OnGround = false; pl.CoyoteTicks = 0; }
                            ApplyStatus(pl.Statuses, StatusType.Slow, 110);
                        }
                    }
                    float trackX = Math.Clamp(pl.Hurtbox.Center.X, 52f, MathF.Min(WorldWidth, CurrentZoneMaxX) - 52f);
                    float trackY = GetSurfaceYBelow(trackX, pl.Pos.Y + pl.Height);
                    EarthSpikes.Add(new EarthSpikeHazard { OwnerPlayerIndex = -1, X = trackX, Y = trackY, DelayTicks = 20, MagSnapshot = e.Atk * 1.10f, Facing = e.Facing });
                }
                e.BossPostCastHoldTicks = 16;
                break;

            case 52: // RedEyeSnake Signature 2: Razor Serpentine Viper Fang-Blitz + Dual Venom Trail!
                e.Vel.X = e.Facing * (e.BossPhase >= 2 ? 10.6f : 9.2f);
                e.Vel.Y = nearest.Pos.Y + nearest.Height < e.Pos.Y - 24f ? -7.8f : -2.2f;
                e.BossLungeStrikeTicks = 20;
                e.BossLungeHitMask = 0;
                VisualEvents.Add(new CombatVisualEvent { Kind = "boss_viper_rush", X = e.Hurtbox.Center.X + e.Facing * 36f, Y = e.Hurtbox.Center.Y, Radius = 106f, Facing = e.Facing });
                AddOrReplacePoisonCloud(e.Hurtbox.Center.X, GetSurfaceYBelow(e.Hurtbox.Center.X, e.Pos.Y + e.Height) - 26f, 72f, 190, 28, e.Atk * 0.48f, maxClouds: 2);
                Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, IsMagical = true, Pos = castMuzzle, Vel = new Vec2(e.Facing * 8.6f, -0.6f), Radius = 17f, DamageMult = 0.96f, BaseDamage = e.Atk, LifeTicks = 110, Style = "boss_venom" });
                e.BossPostCastHoldTicks = 18;
                break;

            case 64: // MonkeyKing Signature 2: Golden-Cudgel Hurricane Advancing Combo!
                e.BossSpinTicks = e.BossEnrageTicks > 0 ? 26 : 20;
                e.BossLungeStrikeTicks = e.BossSpinTicks;
                e.BossLungeHitMask = 0;
                e.Vel.X = e.Facing * (e.BossEnrageTicks > 0 ? 8.2f : 6.8f);
                e.Vel.Y = nearest.Pos.Y + nearest.Height < e.Pos.Y - 24f ? -9.8f : -2.8f;
                VisualEvents.Add(new CombatVisualEvent { Kind = "boss_cudgel_spin", X = e.Hurtbox.Center.X, Y = e.Hurtbox.Center.Y, Radius = 112f, Facing = e.Facing });
                e.BossPostCastHoldTicks = 14;
                break;

            case 83: // DarkAssassin Signature 2: Lightning Phantom Cross-Slash Through-Dash + Returning Chakram!
                e.Vel.X = e.Facing * 11.2f;
                e.Vel.Y = nearest.Pos.Y + nearest.Height < e.Pos.Y - 22f ? -8.8f : -1.8f;
                e.BossLungeStrikeTicks = 16;
                e.BossLungeHitMask = 0;
                VisualEvents.Add(new CombatVisualEvent { Kind = "god_shadow_rend", X = e.Hurtbox.Center.X + e.Facing * 34f, Y = e.Hurtbox.Center.Y, Radius = 96f, Facing = e.Facing });
                Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, IsMagical = true, Homing = true, HomingSpeed = 5.6f, HomingDelayTicks = 10, Pos = castMuzzle, Vel = new Vec2(-e.Facing * 5.8f, -1.6f), Radius = 16f, DamageMult = 1.05f, BaseDamage = e.Atk, LifeTicks = 110, Style = "boss_shadow_star" });
                e.BossPostCastHoldTicks = 18;
                break;

            case 93: // ElementalLord Signature 2: Tri-Elemental Convergence Cataclysm (Abyssal + Glacial + Sky Meteor)!
                VisualEvents.Add(new CombatVisualEvent { Kind = "god_star_burst", X = e.Hurtbox.Center.X, Y = e.Hurtbox.Center.Y - 12f, Radius = 92f, Facing = e.Facing });
                Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, IsMagical = true, Homing = true, HomingSpeed = 5.5f, HomingDelayTicks = 10, Pos = castMuzzle + new Vec2(0f, -10f), Vel = new Vec2(e.Facing * 6.8f, -1.8f), Radius = 19f, DamageMult = 1.15f, BaseDamage = e.Atk, LifeTicks = 145, Style = "boss_dark_orb" });
                Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, IsMagical = true, Homing = true, HomingSpeed = 5.2f, HomingDelayTicks = 10, Pos = castMuzzle + new Vec2(0f, 8f), Vel = new Vec2(e.Facing * 7.2f, 1.2f), Radius = 19f, DamageMult = 1.12f, BaseDamage = e.Atk, LifeTicks = 140, Style = "boss_ice_orb" });
                float elLim = MathF.Min(WorldWidth, CurrentZoneMaxX) - 60f;
                float elMx = Math.Clamp(nearest.Hurtbox.Center.X, 60f, MathF.Max(60f, elLim));
                Meteors.Add(new MeteorWarning { OwnerPlayerIndex = -1, MeteorStyle = 2, ImpactRadius = 96f, X = elMx, Y = GetSurfaceYBelow(elMx, nearest.Pos.Y + nearest.Height), DelayTicks = 32, MaxDelayTicks = 32, MagSnapshot = e.Atk * 1.22f });
                e.BossPostCastHoldTicks = 15;
                break;
        }
    }

    private void StepEnemies()
    {
        for (int ei = 0; ei < Enemies.Count; ei++)
        {
            var e = Enemies[ei];
            if (e.Dead) continue;
            if (e.IsBoss && e.BossKind == BossKind.MonkeyKing && !e.BossEnragedOnce && e.Hp <= e.MaxHp * 0.65f)
            {
                e.BossEnragedOnce = true;
                e.BossEnrageTicks = 360;
                e.BossSkillCdTicks = Math.Min(e.BossSkillCdTicks, 18);
                VisualEvents.Add(new CombatVisualEvent { Kind = "crit", X = e.Hurtbox.Center.X, Y = e.Pos.Y - 28f, Text = "狂猿暴走!" });
            }
            if (e.IsBoss && e.BossPhase == 1 && e.Hp <= e.MaxHp * 0.5f)
            {
                e.BossPhase = 2;
                if (e.BossChannelTicks <= 0) e.InvulnTicks = e.BossKind == BossKind.ElementalLord ? 45 : 30;
                VisualEvents.Add(new CombatVisualEvent { Kind = "boss_phase2", X = e.Hurtbox.Center.X, Y = e.Pos.Y - 36f, Radius = 110f, Text = $"【{e.Name}】进入狂暴二阶段！" });
                if (e.BossKind == BossKind.ElementalLord)
                {
                    e.BossSkillCdTicks = Math.Max(e.BossSkillCdTicks, 85); // Prevent stacking 6 overlapping meteors back-to-back on P2 transition!
                    PlayerEntity? pTarget = null;
                    for (int pi = 0; pi < Players.Count; pi++)
                        if (Players[pi].State != HfState.Dead) { pTarget = Players[pi]; break; }
                    if (pTarget == null && Players.Count > 0) pTarget = Players[0];
                    if (pTarget != null)
                    {
                        float mZLim = MathF.Min(WorldWidth, CurrentZoneMaxX) - 60f;
                        float cxM = Math.Clamp(pTarget.Hurtbox.Center.X, 60f, MathF.Max(60f, mZLim));
                        float emY = GetSurfaceYBelow(cxM, pTarget.Pos.Y + pTarget.Height);
                        Meteors.Add(new MeteorWarning { OwnerPlayerIndex = -1, MeteorStyle = 2, ImpactRadius = 96f, X = cxM, Y = emY, DelayTicks = 40, MaxDelayTicks = 40, MagSnapshot = e.Atk * 1.25f });
                        float lxM = Math.Clamp(cxM - 188f, 60f, MathF.Max(60f, mZLim));
                        float rxM = Math.Clamp(cxM + 188f, 60f, MathF.Max(60f, mZLim));
                        if (MathF.Abs(lxM - cxM) >= 84f)
                            Meteors.Add(new MeteorWarning { OwnerPlayerIndex = -1, MeteorStyle = 2, ImpactRadius = 94f, X = lxM, Y = GetSurfaceYBelow(lxM, pTarget.Pos.Y + pTarget.Height), DelayTicks = 50, MaxDelayTicks = 50, MagSnapshot = e.Atk * 1.15f });
                        if (MathF.Abs(rxM - cxM) >= 84f)
                            Meteors.Add(new MeteorWarning { OwnerPlayerIndex = -1, MeteorStyle = 2, ImpactRadius = 94f, X = rxM, Y = GetSurfaceYBelow(rxM, pTarget.Pos.Y + pTarget.Height), DelayTicks = 60, MaxDelayTicks = 60, MagSnapshot = e.Atk * 1.15f });
                    }
                }
            }
            if (e.HitstopIcdTicks > 0) e.HitstopIcdTicks--;
            if (e.HitstopTicks > 0)
            {
                e.HitstopTicks--;
                continue;
            }
            if (e.InvulnTicks > 0) e.InvulnTicks--;
            if (e.AttackCooldownTicks > 0) e.AttackCooldownTicks--;
            if (e.FreezeTicks > 0) e.FreezeTicks--;
            if (e.HitFlashTicks > 0) e.HitFlashTicks--;
            if (e.HurtRecoilTicks > 0) e.HurtRecoilTicks--;
            if (e.BossPoiseImmunityTicks > 0) e.BossPoiseImmunityTicks--;
            if (e.MobProvokedTicks > 0) e.MobProvokedTicks--;
            if (e.ArmorBreakTicks > 0)
            {
                e.ArmorBreakTicks--;
                if (e.ArmorBreakTicks == 0 && e.IsBoss && e.BossChannelTicks <= 0)
                {
                    e.SuperArmor = true;
                    e.BossPoise = 0f;
                    e.BossPoiseImmunityTicks = 240; // 4.0s post-break poise immunity prevents chain perma-stunlock!
                }
            }
            if (e.HitstunTicks > 0) e.HitstunTicks--;
            if (e.MobPostAttackHoldTicks > 0) e.MobPostAttackHoldTicks--;
            if (e.BossSkillCdTicks > 0) e.BossSkillCdTicks--;
            if (e.BossHealChannelCdTicks > 0) e.BossHealChannelCdTicks--;
            if (e.BossCounterCdTicks > 0) e.BossCounterCdTicks--;
            if (e.BossSpinTicks > 0) e.BossSpinTicks--;
            if (e.BasicHitWindowTicks > 0)
            {
                e.BasicHitWindowTicks--;
                if (e.BasicHitWindowTicks == 0) e.BasicHitStreak = 0;
            }
            if (e.MobGritTicks > 0) e.MobGritTicks--;
            if (e.MobDashCdTicks > 0) e.MobDashCdTicks--;
            if (e.IsBoss && e.SuperArmor && e.BossPoise > 0f)
            {
                e.BossPoiseIdleTicks++;
                if (e.BossPoiseIdleTicks >= 180)
                    e.BossPoise = MathF.Max(0f, e.BossPoise - 0.22f);
            }

            bool frozen = !e.IsBoss && e.FreezeTicks > 0;
            float spdMult = (e.IsBoss && e.FreezeTicks > 0) ? 0.45f : 1.0f;
            for (int i = e.Statuses.Count - 1; i >= 0; i--)
            {
                var stEff = e.Statuses[i];
                if (stEff.Type == StatusType.Freeze && !e.IsBoss) frozen = true;
                if (stEff.Type == StatusType.Stun && !e.IsBoss) frozen = true;
                if (stEff.Type == StatusType.Slow) spdMult = MathF.Min(spdMult, 0.42f);
                if (stEff.Type == StatusType.Burn && !e.Dead)
                {
                    stEff.TickAccumulator++;
                    if (stEff.TickAccumulator >= Math.Max(20, stEff.TickInterval))
                    {
                        stEff.TickAccumulator = 0;
                        int bdmg = Math.Max(3, (int)MathF.Round(stEff.Magnitude));
                        e.Hp -= bdmg;
                        e.HitFlashTicks = 4;
                        VisualEvents.Add(new CombatVisualEvent { Kind = "burn_dmg", X = e.Hurtbox.Center.X, Y = e.Pos.Y - 14f, Text = stEff.IsTigerBurn ? $"{bdmg}" : $"灼烧-{bdmg}" });
                        if (e.Hp <= 0f && !e.Dead && Players.Count > 0) OnEnemyKilled(Players[Math.Clamp(stEff.SourcePlayerIndex, 0, Players.Count - 1)], e);
                    }
                }
                stEff.RemainingTicks--;
                if (stEff.RemainingTicks <= 0) e.Statuses.RemoveAt(i);
            }
            if (e.Dead) continue;

            // Zero-GC 2D nearest living player search with 48px stickiness hysteresis to prevent 2P equidistant moonwalk jitter
            PlayerEntity? nearest = null;
            float bestScore = float.MaxValue;
            for (int pi = 0; pi < Players.Count; pi++)
            {
                var pl = Players[pi];
                if (pl.State == HfState.Dead) continue;
                float ddx = pl.Hurtbox.Center.X - e.Hurtbox.Center.X;
                float ddy = pl.Hurtbox.Center.Y - e.Hurtbox.Center.Y;
                float dist = MathF.Sqrt(ddx * ddx + ddy * ddy);
                float score = (pl.PlayerIndex == e.AggroTargetPlayerIndex) ? MathF.Max(0f, dist - 48f) : dist;
                if (score < bestScore) { bestScore = score; nearest = pl; }
            }
            if (nearest != null) e.AggroTargetPlayerIndex = nearest.PlayerIndex;

            // Authentic per-Boss signature skills matching original 冒险王之神兵传奇
            if (e.BossEnrageTicks > 0) e.BossEnrageTicks--;
            if (e.IsBoss && e.ArmorBreakTicks > 0)
            {
                if (e.BossBlinkWarnTicks > 0 || e.BossSlamWarnTicks > 0 || e.BossCastWindupTicks > 0 || e.BossChannelTicks > 0)
                {
                    e.BossBlinkWarnTicks = 0;
                    e.BossBlinkTargetY = 0f;
                    e.BossSlamWarnTicks = 0;
                    e.BossCastWindupTicks = 0;
                    e.BossPendingSkillCode = 0;
                    if (e.BossChannelTicks > 0)
                        e.BossHealChannelCdTicks = Math.Max(e.BossHealChannelCdTicks, 420);
                    e.BossChannelTicks = 0;
                    ClearEnemyProjectiles(windupOnly: true);
                }
            }
            if (e.IsBoss && !frozen && e.ArmorBreakTicks <= 0 && nearest != null)
            {
                float distToPl = MathF.Abs(nearest.Hurtbox.Center.X - e.Hurtbox.Center.X);
                int dirToPl = nearest.Hurtbox.Center.X >= e.Hurtbox.Center.X ? 1 : -1;

                if (e.BossPostCastHoldTicks > 0 && e.BossSlamWarnTicks <= 0 && e.BossCastWindupTicks <= 0 && e.BossBlinkWarnTicks <= 0 && e.BossChannelTicks <= 0)
                {
                    e.BossPostCastHoldTicks--;
                    if (!(e.Pos.Y + e.Height < GroundY - 4f && (e.BossKind == BossKind.MonkeyKing || e.BossKind == BossKind.StrongRabbit)))
                        e.Vel.X = 0f;
                }

                if (e.BossBlinkWarnTicks > 0)
                {
                    e.Vel.X = 0f;
                    if (e.SuperArmor) e.HitstunTicks = 0;
                    e.BossBlinkWarnTicks--;
                    if (e.BossBlinkWarnTicks == 0)
                    {
                        VisualEvents.Add(new CombatVisualEvent { Kind = "blink", X = e.Hurtbox.Center.X, Y = e.Hurtbox.Center.Y, Radius = 44f, Facing = dirToPl });
                        float zoneMaxX = MathF.Min(WorldWidth, CurrentZoneMaxX) - e.Width - 60f;
                        e.Pos.X = Math.Clamp(e.BossBlinkTargetX, 60f, MathF.Max(60f, zoneMaxX));
                        float destSurfY = e.BossBlinkTargetY > 0f
                            ? e.BossBlinkTargetY
                            : GetSurfaceYBelow(e.Pos.X + e.Width * 0.5f, nearest.Pos.Y + nearest.Height);
                        // Ensure locked elevated platform still supports clamped X; otherwise drop cleanly to ground below X
                        if (destSurfY < GroundY - 4f)
                        {
                            float verifySurf = GetSurfaceYBelow(e.Pos.X + e.Width * 0.5f, destSurfY + 4f);
                            destSurfY = verifySurf;
                        }
                        e.Pos.Y = destSurfY - e.Height;
                        e.BossBlinkTargetY = 0f;
                        e.SkipNextInterp = true;
                        e.Vel.Y = 0f;
                        e.Vel.X = 0f;
                        e.BossPostCastHoldTicks = 18;
                        e.AttackCooldownTicks = Math.Max(e.AttackCooldownTicks, 24);
                        if (MathF.Abs(nearest.Hurtbox.Center.X - e.Hurtbox.Center.X) > 12f)
                            e.Facing = nearest.Hurtbox.Center.X >= e.Hurtbox.Center.X ? 1 : -1;
                        VisualEvents.Add(new CombatVisualEvent { Kind = "blink", X = e.Hurtbox.Center.X, Y = e.Hurtbox.Center.Y, Radius = 48f, Facing = e.Facing });
                        VisualEvents.Add(new CombatVisualEvent { Kind = "heavy_slash", X = e.Hurtbox.Center.X + e.Facing * 28f, Y = e.Hurtbox.Center.Y, Radius = 88f, Facing = e.Facing });
                        for (int pi = 0; pi < Players.Count; pi++)
                        {
                            var pl = Players[pi];
                            if (pl.State == HfState.Dead || pl.InvulnTicks > 0) continue;
                            if (MathF.Abs(pl.Hurtbox.Center.X - (e.Hurtbox.Center.X + e.Facing * 28f)) <= 68f && MathF.Abs(pl.Hurtbox.Center.Y - e.Hurtbox.Center.Y) <= 52f)
                                DealEnemyDamageToPlayer(pl, e.Atk * 1.15f, e.Hurtbox.Center.X, knockbackX: 6.5f);
                        }
                        Projectiles.Add(new ProjectileEntity
                        {
                            Active = true, IsEnemy = true, IsMagical = true, Homing = true, HomingSpeed = 5.2f,
                            Pos = new Vec2(e.Hurtbox.Center.X + e.Facing * 20f, e.Pos.Y + e.Height - 52f),
                            Vel = new Vec2(e.Facing * 6.6f, -0.6f), Radius = 17f, DamageMult = 1.10f, BaseDamage = e.Atk, LifeTicks = 105, Style = "boss_shadow_star"
                        });
                    }
                }
                else if (e.BossSlamWarnTicks > 0)
                {
                    // StoneGolem & TreantKing stay 100% planted (0.0px vertical lift); MushroomKing, StrongRabbit & MonkeyKing leap/charge dynamically mid-skill!
                    if (e.BossKind == BossKind.MonkeyKing && e.BossSlamWarnTicks == 20 && e.Pos.Y + e.Height >= GetSurfaceYBelow(e.Hurtbox.Center.X, e.Pos.Y + e.Height) - 4f)
                    {
                        e.Vel.Y = -5.6f;
                        e.Vel.X = e.Facing * 3.8f;
                    }
                    else if (e.BossKind == BossKind.MushroomKing && e.BossSlamWarnTicks == 19 && e.Pos.Y + e.Height >= GroundY - 4f)
                    {
                        e.Vel.Y = -4.9f;
                        e.Vel.X = e.Facing * 3.4f;
                    }
                    else if (e.BossKind == BossKind.StrongRabbit && e.BossSlamWarnTicks <= 14)
                    {
                        e.Vel.X = e.Facing * 4.4f;
                    }
                    else if (e.BossKind is BossKind.StoneGolem or BossKind.TreantKing)
                    {
                        e.Vel.X = 0f;
                        e.Vel.Y = 0f;
                    }
                    else if (e.BossSlamWarnTicks > 19)
                    {
                        e.Vel.X = 0f;
                    }

                    if (e.BossSlamWarnTicks > 1) e.BossSlamWarnTicks--;
                    else
                    {
                        float curSurf = GetSurfaceYBelow(e.Hurtbox.Center.X, e.Pos.Y + e.Height);
                        bool slamNeedsGround = e.BossKind is BossKind.MonkeyKing or BossKind.MushroomKing;
                        if (!slamNeedsGround || e.Pos.Y + e.Height >= curSurf - 5f || e.Vel.Y >= 11.5f)
                            e.BossSlamWarnTicks = 0;
                    }

                    if (e.BossSlamWarnTicks == 0)
                    {
                        e.Vel.X *= 0.18f;
                        float slamCx = e.Hurtbox.Center.X;
                        float slamSurfY = GetSurfaceYBelow(slamCx, e.Pos.Y + e.Height);
                        string slamVfx = e.BossKind switch
                        {
                            BossKind.MushroomKing => "boss_spore_burst",
                            BossKind.StrongRabbit => "boss_carrot_cyclone",
                            BossKind.TreantKing   => "boss_vine_erupt",
                            BossKind.MonkeyKing   => "god_dragon_cleave",
                            _                     => "earth_shatter"
                        };
                        VisualEvents.Add(new CombatVisualEvent { Kind = slamVfx, X = slamCx, Y = slamSurfY, Radius = 175f, Facing = e.Facing });
                        if (e.BossKind == BossKind.MushroomKing)
                        {
                            AddOrReplacePoisonCloud(slamCx, slamSurfY - 26f, 80f, 170, 26, e.Atk * 0.45f, maxClouds: 2);
                        }
                        if (e.BossKind == BossKind.TreantKing)
                        {
                            for (int pi = 0; pi < Players.Count; pi++)
                            {
                                var tpl = Players[pi];
                                if (tpl.State == HfState.Dead) continue;
                                float txSp = Math.Clamp(tpl.Hurtbox.Center.X, 52f, MathF.Min(WorldWidth, CurrentZoneMaxX) - 52f);
                                EarthSpikes.Add(new EarthSpikeHazard { OwnerPlayerIndex = -1, X = txSp, Y = GetSurfaceYBelow(txSp, tpl.Pos.Y + tpl.Height), DelayTicks = 18, MagSnapshot = e.Atk * 1.08f, Facing = e.Facing });
                            }
                        }
                        if (e.BossKind == BossKind.MushroomKing && e.BossPhase >= 2)
                        {
                            for (int sDir = -1; sDir <= 1; sDir += 2)
                            {
                                Projectiles.Add(new ProjectileEntity
                                {
                                    Active = true, IsEnemy = true,
                                    Pos = new Vec2(slamCx + sDir * 20f, slamSurfY - 46f),
                                    Vel = new Vec2(sDir * 5.2f, -3.4f),
                                    Radius = 16f, DamageMult = 0.88f, BaseDamage = e.Atk, LifeTicks = 115, Style = "boss_spore"
                                });
                            }
                        }
                        if (e.BossKind is BossKind.StoneGolem or BossKind.TreantKing)
                        {
                            bool isCloudBranchGolem = e.BossKind == BossKind.StoneGolem && CurrentChapter == 12;
                            int waves = isCloudBranchGolem ? (e.BossPhase >= 2 ? 2 : 1) : (e.BossPhase >= 2 ? 3 : 2);
                            float slamMaxX = MathF.Min(WorldWidth, CurrentZoneMaxX) - 48f;
                            for (int wi = 0; wi < waves; wi++)
                            {
                                float distOut = 186f + wi * 68f;
                                int waveDelay = 14 + wi * 7; // Fair 0.23s..0.46s cascading crack warning prevents frame-trap right outside 175px!
                                float fwdX = slamCx + e.Facing * distOut;
                                if (fwdX >= 48f && fwdX <= slamMaxX)
                                {
                                    EarthSpikes.Add(new EarthSpikeHazard
                                    {
                                        OwnerPlayerIndex = -1,
                                        X = fwdX,
                                        Y = GetSurfaceYBelow(fwdX, slamSurfY + 4f),
                                        DelayTicks = waveDelay,
                                        MagSnapshot = e.Atk * 1.08f,
                                        Facing = e.Facing
                                    });
                                }
                                if (e.BossKind == BossKind.StoneGolem)
                                {
                                    float backX = slamCx - e.Facing * distOut;
                                    if (backX >= 48f && backX <= slamMaxX)
                                    {
                                        EarthSpikes.Add(new EarthSpikeHazard
                                        {
                                            OwnerPlayerIndex = -1,
                                            X = backX,
                                            Y = GetSurfaceYBelow(backX, slamSurfY + 4f),
                                            DelayTicks = waveDelay,
                                            MagSnapshot = e.Atk * 1.08f,
                                            Facing = -e.Facing
                                        });
                                    }
                                }
                            }
                        }
                        for (int pi = 0; pi < Players.Count; pi++)
                        {
                            var pl = Players[pi];
                            if (pl.State != HfState.Dead && pl.InvulnTicks <= 0 &&
                                MathF.Abs(pl.Hurtbox.Center.X - slamCx) <= 175f && MathF.Abs((pl.Pos.Y + pl.Height) - slamSurfY) <= 52f)
                            {
                                DealEnemyDamageToPlayer(pl, e.Atk * 1.25f, slamCx, knockbackX: 8.5f);
                            }
                            if (PetSurvivalMode && !IsSafeTown && pl.State != HfState.Dead && !pl.IsPetFusionBusy && pl.SpiritMode != SpiritMode.Follow && pl.ActiveSpirit != null)
                            {
                                var sp = pl.ActiveSpirit;
                                bool petGroundedOrLow = !PetCatalog.CanFly(sp.LineId);
                                if (sp.DownedTicks <= 0 && sp.InvulnTicks <= 0 && petGroundedOrLow &&
                                    MathF.Abs(sp.Pos.X - slamCx) <= 175f && MathF.Abs((sp.Pos.Y + 18f) - slamSurfY) <= 52f)
                                {
                                    float pKb = sp.Pos.X >= slamCx ? 1f : -1f;
                                    var petSyn = ComputePetEquipSynergy(pl);
                                    ApplyDamageToPet(pl, sp, MathF.Max(12f, e.Atk * 0.52f), pKb, petSyn.DamageTakenMult);
                                }
                            }
                        }
                        e.BossPostCastHoldTicks = e.BossKind == BossKind.StoneGolem ? 24 : 18;
                        e.BossSkillCount++;
                        e.BossSkillCdTicks = ScaleBossCooldownForDifficulty(e.BossKind == BossKind.StoneGolem
                            ? (e.BossPhase >= 2 ? 115 : 145)
                            : (e.BossPhase >= 2 ? 88 : 115));
                    }
                }
                else if (e.BossCastWindupTicks > 0)
                {
                    bool airborneRetreating = (e.BossKind is BossKind.MonkeyKing or BossKind.BaDaLu) &&
                        (e.Vel.Y < 0f || e.Pos.Y + e.Height < GetSurfaceYBelow(e.Hurtbox.Center.X, e.Pos.Y + e.Height) - 4f);
                    if (!airborneRetreating) e.Vel.X = 0f;
                    if (e.SuperArmor) e.HitstunTicks = 0;
                    e.BossCastWindupTicks--;
                    if (e.BossCastWindupTicks == 0)
                    {
                        ExecuteBossPendingSkill(e, nearest);
                    }
                }
                else if (e.BossChannelTicks > 0)
                {
                    e.BossChannelTicks--;
                    e.Vel.X = 0f;
                    if (e.BossChannelTicks == 48)
                    {
                        VisualEvents.Add(new CombatVisualEvent { Kind = "star_summon", X = e.Hurtbox.Center.X, Y = e.Hurtbox.Center.Y, Radius = 82f, Facing = e.Facing });
                    }
                    if (e.BossChannelTicks == 0)
                    {
                        if (e.IsBoss && e.ArmorBreakTicks <= 0) e.SuperArmor = true;
                        float healAmt = e.MaxHp * 0.10f;
                        e.Hp = MathF.Min(e.MaxHp, e.Hp + healAmt);
                        VisualEvents.Add(new CombatVisualEvent { Kind = "heal", X = e.Hurtbox.Center.X, Y = e.Pos.Y - 20, Text = $"+{(int)healAmt}" });
                        VisualEvents.Add(new CombatVisualEvent { Kind = "nova", X = e.Hurtbox.Center.X, Y = e.Hurtbox.Center.Y, Radius = 72f, Facing = e.Facing });
                        e.BossPostCastHoldTicks = 14;
                        e.BossSkillCdTicks = ScaleBossCooldownForDifficulty(210);
                    }
                }
                else if (e.BossSkillCdTicks <= 0 && e.BossPostCastHoldTicks <= 0)
                {
                    if (distToPl > 18f) e.Facing = dirToPl;
                    bool playerElevated = (nearest.Pos.Y + nearest.Height) < (e.Pos.Y + e.Height) - 56f;
                    switch (e.BossKind)
                    {
                        case BossKind.MushroomKing:
                            if (playerElevated)
                            {
                                BeginBossCastWindup(e, 11, 18, e.BossPhase >= 2 ? 108 : 132);
                            }
                            else if (distToPl > 180f)
                            {
                                int mCode = (e.BossSkillCount >= 2 && e.BossSkillCount % 2 == 1) ? 12 : 11;
                                BeginBossCastWindup(e, mCode, 18, e.BossPhase >= 2 ? 108 : 132);
                            }
                            else if (e.Pos.Y + e.Height >= GroundY - 2f)
                            {
                                e.BossSlamWarnTicks = 28; e.BossSlamWarnMaxTicks = 28; e.Vel.X = 0f; e.Vel.Y = 0f;
                            }
                            break;

                        case BossKind.StrongRabbit:
                            if (!playerElevated && distToPl < 155f && (e.BossSkillCount < 2 || e.BossSkillCount % 3 == 1) && e.Pos.Y + e.Height >= GetSurfaceYBelow(e.Hurtbox.Center.X, e.Pos.Y + e.Height) - 3f)
                            {
                                e.BossSlamWarnTicks = 26; e.BossSlamWarnMaxTicks = 26; e.Vel.X = 0f; e.Vel.Y = 0f;
                            }
                            else if ((e.BossSkillCount >= 2 || playerElevated) && (distToPl < 210f || playerElevated) && e.BossSkillCount % 2 == 0)
                            {
                                BeginBossCastWindup(e, 22, 16, e.BossPhase >= 2 ? 84 : 112);
                            }
                            else
                            {
                                BeginBossCastWindup(e, 21, 18, e.BossPhase >= 2 ? 90 : 120);
                            }
                            break;

                        case BossKind.BaDaLu:
                            if (e.Hp < e.MaxHp * 0.88f && e.BossLastSkillIdx != 1 && e.BossHealChannelCdTicks <= 0)
                            {
                                e.BossLastSkillIdx = 1;
                                e.BossChannelTicks = 95;
                                e.BossChannelMaxTicks = 95;
                                e.BossHealChannelCdTicks = 380;
                                e.Vel.X = 0f;
                                e.SuperArmor = false; // 引导治疗期间卸下霸体，玩家可攻击打断并触发破防
                            }
                            else if (e.BossSkillCount >= 2 && (distToPl < 185f || e.BossSkillCount % 2 == 1))
                            {
                                e.BossLastSkillIdx = 2;
                                BeginBossCastWindup(e, 32, 17, e.BossPhase >= 2 ? 85 : 108);
                            }
                            else
                            {
                                e.BossLastSkillIdx = 0;
                                BeginBossCastWindup(e, 31, 18, e.BossPhase >= 2 ? 85 : 105);
                            }
                            break;

                        case BossKind.TreantKing:
                            if (!playerElevated && distToPl < 165f && e.Pos.Y + e.Height >= GroundY - 2f)
                            {
                                e.BossSlamWarnTicks = 30; e.BossSlamWarnMaxTicks = 30; e.Vel.X = 0f; e.Vel.Y = 0f;
                            }
                            else if (e.BossSkillCount >= 3 && distToPl <= 265f && e.BossSkillCount % 2 == 1)
                            {
                                BeginBossCastWindup(e, 43, 18, e.BossPhase >= 2 ? 96 : 126);
                            }
                            else if (e.BossSkillCount >= 2 && distToPl > 185f && e.BossSkillCount % 3 == 2)
                            {
                                BeginBossCastWindup(e, 41, 19, e.BossPhase >= 2 ? 98 : 128);
                            }
                            else
                            {
                                Projectiles.Add(new ProjectileEntity
                                {
                                    Active = true, IsEnemy = true, IsMagical = true, Homing = true, HomingSpeed = 4.3f,
                                    Pos = new Vec2(e.Hurtbox.Center.X + dirToPl * 18f, e.Pos.Y + e.Height - 86f),
                                    Vel = new Vec2(dirToPl * 4.7f, -1.5f), Radius = 20f, DamageMult = 1.25f, BaseDamage = e.Atk,
                                    LifeTicks = 120, WindupHoldTicks = 18, HoldingBossId = e.Id, Style = "boss_dark_orb"
                                });
                                BeginBossCastWindup(e, 42, 18, e.BossPhase >= 2 ? 105 : 138);
                            }
                            break;

                        case BossKind.RedEyeSnake:
                            if (e.BossSkillCount >= 2 && e.BossSkillCount % 2 == 1 && distToPl <= 360f)
                            {
                                BeginBossCastWindup(e, 52, 17, e.BossPhase >= 2 ? 88 : 115);
                            }
                            else
                            {
                                float maxCloudX = MathF.Min(WorldWidth, CurrentZoneMaxX) - 80f;
                                float cloudX = Math.Clamp(nearest.Hurtbox.Center.X + Rng.Range(-45f, 45f), 80f, MathF.Max(80f, maxCloudX));
                                float playerFootY = nearest.Pos.Y + nearest.Height;
                                if (playerFootY < GroundY - 4f)
                                {
                                    for (int pli = 0; pli < OneWayPlatforms.Count; pli++)
                                    {
                                        var pl = OneWayPlatforms[pli];
                                        if (MathF.Abs(playerFootY - pl.Y) <= 6f && nearest.Hurtbox.Center.X >= pl.X && nearest.Hurtbox.Center.X <= pl.X + pl.W && pl.W >= 64f)
                                        {
                                            cloudX = Math.Clamp(cloudX, pl.X + 28f, pl.X + pl.W - 28f);
                                            break;
                                        }
                                    }
                                }
                                float cloudSurfY = GetSurfaceYBelow(cloudX, playerFootY);
                                AddOrReplacePoisonCloud(cloudX, cloudSurfY - 26f, 76f, 220, 45, e.Atk * 0.45f, maxClouds: 2);
                                BeginBossCastWindup(e, 51, 21, e.BossPhase >= 2 ? 96 : 125);
                            }
                            break;

                        case BossKind.MonkeyKing:
                            float mkSurf = GetSurfaceYBelow(e.Hurtbox.Center.X, e.Pos.Y + e.Height);
                            if (nearest.Pos.Y + nearest.Height < e.Pos.Y - 24f)
                            {
                                BeginBossCastWindup(e, 61, 19, e.BossEnrageTicks > 0 ? 72 : 98);
                            }
                            else if (distToPl < 170f && e.Pos.Y + e.Height >= mkSurf - 3f)
                            {
                                if (e.BossSkillCount >= 1 && e.BossSkillCount % 2 == 1)
                                    BeginBossCastWindup(e, 64, 20, e.BossEnrageTicks > 0 ? 68 : 92);
                                else
                                {
                                    e.BossSlamWarnTicks = 32; e.BossSlamWarnMaxTicks = 32; e.Vel.X = 0f; e.Vel.Y = 0f;
                                }
                            }
                            else if (e.Pos.Y + e.Height >= mkSurf - 3f)
                            {
                                BeginBossCastWindup(e, 63, 21, e.BossEnrageTicks > 0 ? 68 : 95);
                            }
                            break;

                        case BossKind.StoneGolem:
                            if (!playerElevated && distToPl < 220f && e.Pos.Y + e.Height >= GroundY - 2f)
                            {
                                e.BossSlamWarnTicks = 30; e.BossSlamWarnMaxTicks = 30; e.Vel.X = 0f; e.Vel.Y = 0f;
                            }
                            else
                            {
                                int gCd = CurrentChapter == 12
                                    ? (e.BossPhase >= 2 ? 126 : 156)
                                    : (e.BossPhase >= 2 ? 108 : 140);
                                BeginBossCastWindup(e, 72, 20, gCd);
                            }
                            break;

                        case BossKind.DarkAssassin:
                            if (distToPl > 180f && e.BossBlinkWarnTicks <= 0)
                            {
                                float behindMaxX = MathF.Min(WorldWidth, CurrentZoneMaxX) - e.Width - 60f;
                                float behindX = Math.Clamp(nearest.Hurtbox.Center.X - nearest.Facing * 64f - e.Width * 0.5f, 60f, MathF.Max(60f, behindMaxX));
                                float warnSurfY = GetSurfaceYBelow(behindX + e.Width * 0.5f, nearest.Pos.Y + nearest.Height);
                                e.BossBlinkTargetX = behindX;
                                e.BossBlinkTargetY = warnSurfY;
                                e.BossBlinkWarnTicks = 32;
                                e.BossBlinkWarnMaxTicks = 32;
                                e.Vel.X = 0f;
                                VisualEvents.Add(new CombatVisualEvent { Kind = "boss_blink_warn", X = behindX + e.Width * 0.5f, Y = warnSurfY, Radius = 54f, Facing = dirToPl, Text = "暗影锁敌!" });
                                e.BossSkillCdTicks = ScaleBossCooldownForDifficulty(e.BossPhase >= 2 ? 86 : 118);
                                e.BossSkillCount++;
                            }
                            else if (e.BossSkillCount >= 2 && e.BossSkillCount % 2 == 1)
                            {
                                BeginBossCastWindup(e, 83, 15, e.BossPhase >= 2 ? 82 : 108);
                            }
                            else
                            {
                                BeginBossCastWindup(e, 82, 21, e.BossPhase >= 2 ? 88 : 118);
                            }
                            break;

                        case BossKind.ElementalLord:
                            if (e.BossSkillCount >= 3 && e.BossSkillCount % 3 == 0 && distToPl < 170f)
                            {
                                float elZLim = MathF.Min(WorldWidth, CurrentZoneMaxX) - e.Width - 60f;
                                float warpX = Math.Clamp(e.Pos.X + (e.Pos.X > (CurrentZoneMaxX - 420f) ? -250f : 250f), 80f, MathF.Max(80f, elZLim));
                                float warpSurf = GetSurfaceYBelow(warpX + e.Width * 0.5f, nearest.Pos.Y + nearest.Height);
                                VisualEvents.Add(new CombatVisualEvent { Kind = "blink", X = e.Hurtbox.Center.X, Y = e.Hurtbox.Center.Y, Radius = 52f, Facing = dirToPl });
                                e.Pos = new Vec2(warpX, warpSurf - e.Height);
                                e.SkipNextInterp = true;
                                e.Facing = nearest.Hurtbox.Center.X >= e.Hurtbox.Center.X ? 1 : -1;
                                VisualEvents.Add(new CombatVisualEvent { Kind = "god_star_burst", X = e.Hurtbox.Center.X, Y = e.Hurtbox.Center.Y, Radius = 60f, Facing = e.Facing });
                                BeginBossCastWindup(e, 93, 22, e.BossPhase >= 2 ? 92 : 120);
                            }
                            else
                            {
                                int elemPick = (e.BossLastSkillIdx + 1 + Rng.RangeInt(0, 2)) % 3;
                                e.BossLastSkillIdx = elemPick;
                                BeginBossCastWindup(e, 90 + elemPick, 20, e.BossPhase >= 2 ? 92 : 122);
                            }
                            break;
                    }
                }
            }

            if (e.HitstunTicks > 0)
            {
                // Interrupt normal mob windup/hold cleanly on hitstun & let knockback arcs carry with smooth drag
                if (!e.IsBoss)
                {
                    e.MobAttackWindupTicks = 0;
                    e.MobRangedWindupTicks = 0;
                    e.MobPostAttackHoldTicks = 0;
                }
                e.Vel.X *= 0.88f;
            }
            else if (!frozen && e.ArmorBreakTicks <= 0 && e.BossSlamWarnTicks <= 0 && e.BossCastWindupTicks <= 0 && e.BossPostCastHoldTicks <= 0 && e.BossChannelTicks <= 0 && e.BossBlinkWarnTicks <= 0 && nearest != null)
            {
                float dx = nearest.Hurtbox.Center.X - e.Hurtbox.Center.X;
                float absDx = MathF.Abs(dx);
                bool mobBusy = !e.IsBoss && (e.MobAttackWindupTicks > 0 || e.MobRangedWindupTicks > 0 || e.MobPostAttackHoldTicks > 0);
                float chaseRange = e.IsBoss ? 1180f : (e.MobProvokedTicks > 0 ? 1120f : 620f);
                if (!mobBusy && absDx < chaseRange && absDx > 30f)
                {
                    if (e.HurtRecoilTicks <= 0)
                        e.Facing = dx > 0 ? 1 : -1;
                    float mobBaseSpd = e.VisualKind switch
                    {
                        MobVisualKind.Slime => 1.15f,
                        MobVisualKind.Mushroom or MobVisualKind.Golem => 1.30f,
                        MobVisualKind.Treant or MobVisualKind.Elemental => 1.55f,
                        MobVisualKind.Snake or MobVisualKind.Monkey => 1.85f,
                        MobVisualKind.Rabbit or MobVisualKind.Shadow => 2.10f,
                        _ => 1.40f
                    };
                    float bossBaseSpd = e.BossKind switch
                    {
                        BossKind.DarkAssassin  => e.BossPhase >= 2 ? 3.70f : 3.00f,
                        BossKind.MonkeyKing    => e.BossPhase >= 2 ? 3.25f : 2.55f,
                        BossKind.StrongRabbit  => e.BossPhase >= 2 ? 3.20f : 2.50f,
                        BossKind.RedEyeSnake   => e.BossPhase >= 2 ? 3.10f : 2.42f,
                        BossKind.ElementalLord => e.BossPhase >= 2 ? 2.85f : 2.25f,
                        BossKind.BaDaLu        => e.BossPhase >= 2 ? 2.75f : 2.18f,
                        BossKind.MushroomKing  => e.BossPhase >= 2 ? 2.55f : 2.02f,
                        _                      => e.BossPhase >= 2 ? 2.45f : 1.85f
                    };
                    float spd = (e.IsBoss ? bossBaseSpd : mobBaseSpd * 1.12f) * spdMult;
                    bool preserveVaultVel = e.IsBoss && (e.BossLungeStrikeTicks > 0 || e.BossSpinTicks > 0 ||
                        (MathF.Abs(e.Vel.X) > 2.2f && (e.Pos.Y + e.Height < GroundY - 4f || e.Vel.Y < 0f)));
                    if (!preserveVaultVel)
                        e.Vel.X = e.Facing * spd;

                    // Wild Mob agile gap-closers & high-platform pounces (prevents passive basic-attack kiting & high-platform zero-threat camping!)
                    if (!e.IsBoss && e.MobDashCdTicks <= 0 && e.Pos.Y + e.Height >= GetSurfaceYBelow(e.Hurtbox.Center.X, e.Pos.Y + e.Height) - 4f)
                    {
                        bool targetHighAbove = nearest.Pos.Y + nearest.Height < e.Pos.Y - 36f;
                        bool isElitePursuer = e.Name.Contains("精英") || e.Name.Contains("精锐");
                        if (targetHighAbove && absDx <= 235f && (isElitePursuer || e.VisualKind is MobVisualKind.Rabbit or MobVisualKind.Monkey or MobVisualKind.Shadow or MobVisualKind.Snake))
                        {
                            e.Vel.X = e.Facing * 4.8f;
                            e.Vel.Y = -10.8f;
                            e.MobDashCdTicks = 125;
                        }
                        else if (e.VisualKind is MobVisualKind.Rabbit or MobVisualKind.Monkey && absDx >= 95f && absDx <= 195f)
                        {
                            e.Vel.X = e.Facing * 5.0f;
                            e.Vel.Y = nearest.Pos.Y + nearest.Height < e.Pos.Y - 16f ? -8.8f : -5.2f;
                            e.MobDashCdTicks = 135;
                        }
                        else if (e.VisualKind is MobVisualKind.Snake or MobVisualKind.Shadow && absDx >= 80f && absDx <= 165f)
                        {
                            e.Vel.X = e.Facing * 5.8f;
                            e.Vel.Y = -2.4f;
                            e.MobDashCdTicks = 140;
                        }
                    }
                }
                else if (mobBusy)
                {
                    e.Vel.X *= 0.45f;
                }
                else
                {
                    e.Vel.X *= 0.8f;
                }

                // Soft horizontal separation between normal ground/platform mobs (tie-broken, capped, and ledge-safe!)
                if (!e.IsBoss && !mobBusy)
                {
                    float sepPush = 0f;
                    for (int oi = 0; oi < Enemies.Count; oi++)
                    {
                        var other = Enemies[oi];
                        if (other.Id == e.Id || other.Dead || other.IsBoss) continue;
                        float sepDx = e.Pos.X - other.Pos.X;
                        if (MathF.Abs(sepDx) < 32f && MathF.Abs(e.Pos.Y - other.Pos.Y) < 28f)
                        {
                            float sign = MathF.Abs(sepDx) < 0.05f ? (e.Id > other.Id ? 1f : -1f) : (sepDx > 0f ? 1f : -1f);
                            sepPush += sign * 0.35f;
                        }
                    }
                    if (MathF.Abs(sepPush) > 0.001f)
                    {
                        sepPush = Math.Clamp(sepPush, -1.05f, 1.05f);
                        float footNow = e.Pos.Y + e.Height;
                        if (footNow < GroundY - 4f)
                        {
                            for (int pli = 0; pli < OneWayPlatforms.Count; pli++)
                            {
                                var pl = OneWayPlatforms[pli];
                                if (MathF.Abs(footNow - pl.Y) <= 3f && e.Pos.X + e.Width > pl.X && e.Pos.X < pl.X + pl.W)
                                {
                                    float nextX = e.Pos.X + e.Vel.X + sepPush;
                                    if (nextX < pl.X + 6f || nextX + e.Width > pl.X + pl.W - 6f)
                                        sepPush = 0f;
                                    break;
                                }
                            }
                        }
                        e.Vel.X += sepPush;
                    }
                }

                // Thematic ranged mob attacks (Mushroom spore / Elemental orb) with 14-tick readable cast windup & forward muzzle!
                if (!e.IsBoss && (e.VisualKind == MobVisualKind.Mushroom || e.VisualKind == MobVisualKind.Elemental))
                {
                    bool isElem = e.VisualKind == MobVisualKind.Elemental;
                    if (e.MobRangedWindupTicks > 0)
                    {
                        e.Vel.X *= 0.25f;
                        e.Facing = e.MobRangedPendingDir;
                        e.MobRangedWindupTicks--;
                        if (e.MobRangedWindupTicks == 0)
                        {
                            int activeMobShots = 0;
                            for (int pi = 0; pi < Projectiles.Count; pi++)
                            {
                                var pr = Projectiles[pi];
                                if (pr.Active && pr.IsEnemy && (pr.Style == "mob_spore" || pr.Style == "mob_elem")) activeMobShots++;
                            }
                            if (activeMobShots < 6)
                            {
                                int shotDir = e.MobRangedPendingDir != 0 ? e.MobRangedPendingDir : (dx >= 0 ? 1 : -1);
                                Vec2 mobMuzzle = new(e.Hurtbox.Center.X + shotDir * (isElem ? 18f : 15f), e.Pos.Y + e.Height - (isElem ? 31f : 26f));
                                float dyAim = nearest.Hurtbox.Center.Y - mobMuzzle.Y;
                                float flT = MathF.Max(16f, MathF.Abs(nearest.Hurtbox.Center.X - mobMuzzle.X) / (isElem ? 5.6f : 4.8f));
                                float vyAim = MathF.Abs(dyAim) > 18f ? Math.Clamp(dyAim / flT, -5.4f, 2.8f) : 0f;
                                Projectiles.Add(new ProjectileEntity
                                {
                                    Active = true,
                                    IsEnemy = true,
                                    IsMagical = isElem,
                                    Pos = mobMuzzle,
                                    Vel = new Vec2(shotDir * (isElem ? 5.6f : 4.8f), vyAim),
                                    Radius = isElem ? 10f : 9f,
                                    DamageMult = 0.78f,
                                    BaseDamage = e.Atk,
                                    LifeTicks = 95,
                                    Style = isElem ? "mob_elem" : "mob_spore"
                                });
                            }
                            e.MobPostAttackHoldTicks = 10;
                        }
                    }
                    else if (e.MobRangedCdTicks > 0)
                    {
                        e.MobRangedCdTicks--;
                    }
                    else if (e.MobAttackWindupTicks <= 0 && absDx >= 90f && absDx <= 560f && MathF.Abs(nearest.Hurtbox.Center.Y - e.Hurtbox.Center.Y) < 255f)
                    {
                        int activeMobShots = 0;
                        for (int pi = 0; pi < Projectiles.Count; pi++)
                        {
                            var pr = Projectiles[pi];
                            if (pr.Active && pr.IsEnemy && (pr.Style == "mob_spore" || pr.Style == "mob_elem")) activeMobShots++;
                        }
                        if (activeMobShots < 5)
                        {
                            int shotDir = dx >= 0 ? 1 : -1;
                            e.MobRangedPendingDir = shotDir;
                            e.Facing = shotDir;
                            e.MobRangedWindupTicks = 14;
                            e.MobRangedWindupMaxTicks = 14;
                            e.MobRangedCdTicks = isElem ? 115 : 135;
                            e.AttackCooldownTicks = Math.Max(e.AttackCooldownTicks, 38);
                            e.Vel.X = 0f;
                        }
                    }
                }

                // Check contact attack against ALL living non-invulnerable players (preferring AggroTargetPlayerIndex to avoid 2P flip-flop)
                if (e.AttackCooldownTicks <= 0 && e.InvulnTicks <= 0 && e.MobRangedWindupTicks <= 0)
                {
                    int mobMeleeCd = e.IsBoss ? 82 : (e.VisualKind switch
                    {
                        MobVisualKind.Rabbit or MobVisualKind.Shadow or MobVisualKind.Monkey => 72,
                        MobVisualKind.Golem or MobVisualKind.Treant => 104,
                        _ => 86
                    });
                    PlayerEntity? contactTarget = null;
                    var probeBox = e.IsBoss
                        ? new Rect2D(e.Facing >= 0 ? e.Pos.X - 6f : e.Pos.X - 24f, e.Pos.Y - 4f, e.Width + 30f, e.Height + 6f)
                        : new Rect2D(e.Pos.X - 6f, e.Pos.Y, e.Width + 12f, e.Height);
                    for (int pi = 0; pi < Players.Count; pi++)
                    {
                        var pl = Players[pi];
                        if (pl.State == HfState.Dead || pl.InvulnTicks > 0) continue;
                        if (probeBox.Intersects(pl.Hurtbox))
                        {
                            if (contactTarget == null || pl.PlayerIndex == e.AggroTargetPlayerIndex)
                                contactTarget = pl;
                        }
                    }
                    if (e.MobAttackWindupTicks > 0)
                    {
                        e.Vel.X = e.IsBoss ? 0f : (e.Vel.X * 0.30f);
                        bool adjHitstop = (contactTarget != null && contactTarget.HitstopTicks > 0)
                            || (nearest != null && nearest.HitstopTicks > 0 && MathF.Abs(nearest.Hurtbox.Center.X - e.Hurtbox.Center.X) <= 105f);
                        if (!adjHitstop)
                            e.MobAttackWindupTicks--;
                        if (e.MobAttackWindupTicks == 0)
                        {
                            if (e.IsBoss)
                            {
                                e.BossPostCastHoldTicks = Math.Max(e.BossPostCastHoldTicks, 14);
                                VisualEvents.Add(new CombatVisualEvent
                                {
                                    Kind = e.BossKind is BossKind.StoneGolem or BossKind.TreantKing or BossKind.MonkeyKing ? "god_dragon_cleave" : "heavy_slash",
                                    X = e.Hurtbox.Center.X + e.Facing * 28f,
                                    Y = e.BossKind is BossKind.StoneGolem or BossKind.TreantKing or BossKind.MonkeyKing ? e.Pos.Y + e.Height : e.Hurtbox.Center.Y,
                                    Radius = 74f,
                                    Facing = e.Facing
                                });
                            }
                            else e.MobPostAttackHoldTicks = 10;
                            var strikeBox = e.IsBoss ? probeBox : e.Hurtbox;
                            if (contactTarget != null && strikeBox.Intersects(contactTarget.Hurtbox))
                            {
                                DealEnemyDamageToPlayer(contactTarget, e.Atk, e.Hurtbox.Center.X, knockbackX: e.IsBoss ? 6.2f : 4.5f);
                                e.AttackCooldownTicks = mobMeleeCd;
                            }
                            else
                            {
                                e.AttackCooldownTicks = e.IsBoss ? 28 : 18;
                            }
                        }
                    }
                    else if (contactTarget != null)
                    {
                        int windT = CurrentDifficulty == StageDifficulty.Easy ? (e.IsBoss ? 20 : 15) : (e.IsBoss ? 16 : 12);
                        e.MobAttackWindupTicks = windT;
                        e.MobAttackWindupMaxTicks = windT;
                        if (MathF.Abs(contactTarget.Hurtbox.Center.X - e.Hurtbox.Center.X) > 16f)
                            e.Facing = contactTarget.Hurtbox.Center.X >= e.Hurtbox.Center.X ? 1 : -1;
                    }
                }
            }
            else
            {
                e.MobAttackWindupTicks = 0;
                e.MobRangedWindupTicks = 0;
                e.MobPostAttackHoldTicks = 0;
                bool bossAirVault = e.IsBoss && (e.BossLungeStrikeTicks > 0 || e.BossSpinTicks > 0 ||
                    (e.Pos.Y + e.Height < GroundY - 4f || e.Vel.Y < -0.5f));
                e.Vel.X *= bossAirVault ? 0.985f : 0.8f;
            }

            float enemyMaxX = MathF.Min(WorldWidth, CurrentZoneMaxX) - e.Width - 40f;
            float nextEnemyX = e.Pos.X + e.Vel.X;
            if (nextEnemyX <= 40f || nextEnemyX >= enemyMaxX)
            {
                e.Pos.X = Math.Clamp(nextEnemyX, 40f, MathF.Max(40f, enemyMaxX));
                e.Vel.X = 0f;
            }
            else
            {
                e.Pos.X = nextEnemyX;
            }
            float prevBottom = e.Pos.Y + e.Height;
            float enemyGrav = (!e.IsBoss && e.HitstunTicks > 0 && e.Vel.Y > 0f) ? 0.42f : 0.55f;
            e.Vel.Y = Math.Min(12f, e.Vel.Y + enemyGrav);
            e.Pos.Y = MathF.Max(24f, e.Pos.Y + e.Vel.Y);
            if (e.Pos.Y <= 24f && e.Vel.Y < 0f) e.Vel.Y = 0f;
            bool bossCanUsePlatforms = e.BossKind is BossKind.DarkAssassin or BossKind.MonkeyKing or BossKind.StrongRabbit or BossKind.BaDaLu or BossKind.ElementalLord;
            bool dropThroughForLowPlayer = e.IsBoss && nearest != null && (nearest.Pos.Y + nearest.Height > prevBottom + 36f);
            if ((!e.IsBoss || (bossCanUsePlatforms && !dropThroughForLowPlayer)) && e.Vel.Y >= 0f)
            {
                for (int pli = 0; pli < OneWayPlatforms.Count; pli++)
                {
                    var pl = OneWayPlatforms[pli];
                    if (e.Pos.X + e.Width > pl.X + 6f && e.Pos.X < pl.X + pl.W - 6f && prevBottom <= pl.Y + 12f && e.Pos.Y + e.Height >= pl.Y)
                    {
                        e.Pos.Y = pl.Y - e.Height;
                        e.Vel.Y = 0f;
                        break;
                    }
                }
            }
            if (e.IsBoss && e.BossLungeStrikeTicks > 0)
            {
                if (e.ArmorBreakTicks > 0 || e.Dead)
                {
                    e.BossLungeStrikeTicks = 0;
                    e.BossLungeHitMask = 0;
                }
                else
                {
                    e.BossLungeStrikeTicks--;
                    if (e.BossKind == BossKind.RedEyeSnake && e.BossLungeStrikeTicks == 10)
                        VisualEvents.Add(new CombatVisualEvent { Kind = "boss_viper_rush", X = e.Hurtbox.Center.X + e.Facing * 28f, Y = e.Hurtbox.Center.Y, Radius = 94f, Facing = e.Facing });
                    if (e.BossSpinTicks > 0 && (e.BossSpinTicks % 8 == 0))
                        e.BossLungeHitMask = 0;
                    var lungeBox = e.Facing >= 0
                        ? new Rect2D(e.Pos.X - 4f, e.Pos.Y - 4f, e.Width + 34f, e.Height + 8f)
                        : new Rect2D(e.Pos.X - 30f, e.Pos.Y - 4f, e.Width + 34f, e.Height + 8f);
                    for (int pi = 0; pi < Players.Count; pi++)
                    {
                        var pl = Players[pi];
                        int bit = 1 << pi;
                        if (pl.State == HfState.Dead || pl.InvulnTicks > 0 || (e.BossLungeHitMask & bit) != 0) continue;
                        if (lungeBox.Intersects(pl.Hurtbox))
                        {
                            e.BossLungeHitMask |= bit;
                            DealEnemyDamageToPlayer(pl, e.Atk * 1.18f, e.Hurtbox.Center.X, knockbackX: 7.5f);
                        }
                    }
                }
            }
            if (e.Pos.Y + e.Height >= GroundY)
            {
                bool lungeTouchdown = e.IsBoss && e.BossLungeStrikeTicks > 0 && prevBottom < GroundY - 0.5f;
                e.Pos.Y = GroundY - e.Height;
                e.Vel.Y = 0f;
                if (lungeTouchdown)
                {
                    e.BossLungeStrikeTicks = 0;
                    e.Vel.X = 0f;
                    e.BossPostCastHoldTicks = Math.Max(e.BossPostCastHoldTicks, 16);
                    float clubImpactX = e.BossKind == BossKind.MushroomKing ? e.Hurtbox.Center.X : (e.Hurtbox.Center.X + e.Facing * 24f);
                    if (e.BossKind == BossKind.MushroomKing)
                    {
                        AddOrReplacePoisonCloud(clubImpactX, GroundY - 26f, 76f, 175, 24, e.Atk * 0.48f, maxClouds: 2);
                        VisualEvents.Add(new CombatVisualEvent { Kind = "boss_spore_burst", X = clubImpactX, Y = GroundY, Radius = 104f, Facing = e.Facing });
                    }
                    else
                    {
                        VisualEvents.Add(new CombatVisualEvent { Kind = "god_dragon_cleave", X = clubImpactX, Y = GroundY, Radius = 94f, Facing = e.Facing });
                    }
                    for (int pi = 0; pi < Players.Count; pi++)
                    {
                        var pl = Players[pi];
                        int bit = 1 << pi;
                        if (pl.State == HfState.Dead || pl.InvulnTicks > 0 || (e.BossLungeHitMask & bit) != 0) continue;
                        if (MathF.Abs(pl.Hurtbox.Center.X - clubImpactX) <= 84f && pl.Pos.Y + pl.Height >= GroundY - 48f)
                        {
                            e.BossLungeHitMask |= bit;
                            DealEnemyDamageToPlayer(pl, e.Atk * 1.15f, clubImpactX, knockbackX: 7.2f);
                        }
                    }
                }
            }
        }
    }

    private void StepRespawns()
    {
        for (int ei = Enemies.Count - 1; ei >= 0; ei--)
            if (Enemies[ei].Dead) Enemies.RemoveAt(ei);
        if (IsSafeTown || StageCleared || _spawnSlots.Count == 0) return;

        // Wave-lock progression: only advance when all enemies in current wave are defeated
        if (Enemies.Count == 0)
        {
            if (CurrentWave < TotalWaves)
            {
                // Unlock right boundary so player can walk right toward the next round!
                CurrentZoneMaxX = GetWaveZoneMaxX(CurrentWave + 1);

                float triggerX = GetWaveAdvanceTriggerX(CurrentWave);
                bool playerAdvanced = false;
                for (int pi = 0; pi < Players.Count; pi++)
                {
                    if (Players[pi].State != HfState.Dead && Players[pi].Pos.X >= triggerX) { playerAdvanced = true; break; }
                }
                if (playerAdvanced)
                {
                    for (int pi = 0; pi < Players.Count; pi++)
                    {
                        if (Players[pi].FusionCooldownTicks > 0 && !Players[pi].IsPetFusionBusy)
                            Players[pi].FusionCooldownTicks = Math.Max(0, Players[pi].FusionCooldownTicks - 240);
                    }
                    SpawnWave(CurrentWave + 1);
                }
            }
            else
            {
                StageCleared = true;
                StageClearBannerTicks = 360;
                bool firstClearThisMode = !HasClearedChapterAtDifficulty(CurrentChapter, CurrentDifficulty);
                if (CurrentChapter >= 1)
                {
                    EasyClearedChapters.Add(CurrentChapter);
                    if (CurrentDifficulty >= StageDifficulty.Normal) ClearedChapters.Add(CurrentChapter);
                    if (CurrentDifficulty >= StageDifficulty.Hard) HardClearedChapters.Add(CurrentChapter);
                    if (CurrentDifficulty == StageDifficulty.Hell) NightmareClearedChapters.Add(CurrentChapter);
                }
                if (CurrentChapter >= 1 && !HasBoss) TryUnlockCodexForChapter(CurrentChapter);
                ClearEnemyProjectiles(windupOnly: false);
                ClearEnemyMeteors();
                ClearEnemyEarthSpikes();
                PoisonClouds.Clear();
                LuckyGems += (firstClearThisMode || CurrentDifficulty >= StageDifficulty.Hard) ? 2 : 1;
                int effClearCh = CurrentChapter == 12 ? 3 : Math.Max(1, CurrentChapter);
                float firstBonus = firstClearThisMode ? 1.50f : 1.00f;
                int clearGold = Math.Max(50, (int)MathF.Round((150f + effClearCh * 95f) * GetDifficultyGoldMult(CurrentDifficulty) * firstBonus));
                int clearEnergy = Math.Max(15, (int)MathF.Round((24f + effClearCh * 16f) * GetDifficultyDropRateMult(CurrentDifficulty) * firstBonus));
                SharedGold += clearGold;
                SpiritEnergy += clearEnergy;
                VisualEvents.Add(new CombatVisualEvent { Kind = "loot_feed", Text = $"通关赏金 +{clearGold}G · 灵能 +{clearEnergy}" });
                int clearExp = Math.Max(1, (int)MathF.Round((130f + effClearCh * 60f + effClearCh * effClearCh * 6.5f) * GetDifficultyExpMult(CurrentDifficulty)));
                foreach (var pl in Players)
                {
                    GrantPlayerExp(pl, clearExp);
                    var pet = pl.ActiveSpirit;
                    if (pet != null)
                    {
                        bool wasDowned = pet.DownedTicks > 0;
                        if (wasDowned)
                        {
                            pet.DownedTicks = 0;
                            pet.Hp = pet.MaxHp;
                            pet.Mp = pet.MaxMp;
                            pet.ReviveFlashTicks = 36;
                        }
                        if (pet.Level < MaxPetLevel)
                        {
                            float catchUpMult = pet.Level < pl.Level - 2
                                ? Math.Clamp(1.0f + (pl.Level - pet.Level) * 0.12f, 1.15f, 2.50f)
                                : 1.0f;
                            int petClearExp = Math.Max(20, (int)MathF.Round(clearExp * (wasDowned ? 0.42f : 0.56f) * catchUpMult));
                            ApplyExpToSpirit(pet, petClearExp, emitWorldEvents: true);
                        }
                        SyncActiveSpiritToBag(pl);
                    }
                }

                int nextUnlock = CurrentChapter switch
                {
                    1 => 2,  // 解锁原色村的树林 + 并联支线吧嗒路(4) & 软云坡(12)
                    3 => 5,  // 茂密林宇直接解锁雾霭森林
                    4 or 12 => HighestUnlockedChapter, // 支线不越级解锁主线
                    _ => Math.Min(11, CurrentChapter + 1)
                };
                HighestUnlockedChapter = Math.Max(HighestUnlockedChapter, nextUnlock);
            }
        }
    }

    private void StepLoots()
    {
        for (int i = Loots.Count - 1; i >= 0; i--)
        {
            var l = Loots[i];

            // Smooth pet absorption flight animation (~0.43s quadratic Bezier pull-in into active pet)
            if (l.AbsorbPlayerIndex >= 0 && l.AbsorbPlayerIndex < Players.Count)
            {
                var owner = Players[l.AbsorbPlayerIndex];
                var pet = owner.ActiveSpirit;
                bool petAlive = pet != null && pet.DownedTicks <= 0 && !owner.IsPetFusionBusy;
                if (owner.State == HfState.Dead && !petAlive)
                {
                    l.AbsorbPlayerIndex = -1;
                    l.AbsorbProgress = 0f;
                    l.PickupDelayTicks = 24;
                    l.Vel = new Vec2(0f, -1.5f);
                    continue;
                }
                if (petAlive) pet!.IsAbsorbingLoot = true;
                Vec2 targetPos = petAlive ? new Vec2(pet!.Pos.X, pet.Pos.Y - 10f) : owner.Hurtbox.Center;
                l.AbsorbProgress += 1f / 26f;
                float u = Math.Clamp(l.AbsorbProgress, 0f, 1f);
                float ease = u * u * (2.2f - 1.2f * u); // accelerating magnetic pull-in
                float arcLift = MathF.Sin(u * MathF.PI) * 38f;
                float swirlX = MathF.Sin(u * MathF.PI * 1.5f) * ((l.Id % 2 == 0 ? 1f : -1f) * 10f) * (1f - u);
                l.Pos = new Vec2(
                    l.AbsorbStartPos.X + (targetPos.X - l.AbsorbStartPos.X) * ease + swirlX,
                    l.AbsorbStartPos.Y + (targetPos.Y - l.AbsorbStartPos.Y) * ease - arcLift);
                if (l.AbsorbProgress >= 1f)
                {
                    if (TryCollectLoot(owner, l, byPet: true))
                    {
                        if (petAlive) pet!.AbsorbPulseTicks = 14;
                        Loots.RemoveAt(i);
                    }
                    else
                    {
                        l.AbsorbPlayerIndex = -1;
                        l.AbsorbProgress = 0f;
                        l.PickupDelayTicks = 24;
                        l.Vel = new Vec2(0f, -1.5f);
                    }
                }
                continue;
            }

            bool protectEquip = l.Kind == LootKind.Equipment && l.Item != null &&
                (IsSharedBagFull || EquipmentCatalog.GetRarityRank(l.Item.Rarity) >= 3);
            if (!protectEquip) l.LifeTicks--;
            if (l.PickupDelayTicks > 0) l.PickupDelayTicks--;
            float prevY = l.Pos.Y;
            // Slower, floatier classic Flash loot pop arc + gentle bounce on landing
            l.Vel.Y = Math.Min(6.2f, l.Vel.Y + 0.24f);
            float lootRightLim = IsSafeTown ? (WorldWidth - 24f) : (WorldWidth - 128f);
            l.Pos.X = Math.Clamp(l.Pos.X + l.Vel.X * 0.78f, 24f, lootRightLim);
            l.Pos.Y += l.Vel.Y;

            // Land on OneWayPlatforms so loot never falls through elevated ledges
            if (l.Vel.Y >= 0f)
            {
                for (int pli = 0; pli < OneWayPlatforms.Count; pli++)
                {
                    var pl = OneWayPlatforms[pli];
                    if (l.Pos.X >= pl.X + 4f && l.Pos.X <= pl.X + pl.W - 4f &&
                        prevY <= pl.Y + 2f && l.Pos.Y >= pl.Y - 10f)
                    {
                        l.Pos.Y = pl.Y - 10f;
                        l.Vel.Y = l.Vel.Y > 1.8f ? -l.Vel.Y * 0.38f : 0f;
                        l.Vel.X *= 0.65f;
                        break;
                    }
                }
            }

            if (l.Pos.Y >= GroundY - 10f)
            {
                l.Pos.Y = GroundY - 10f;
                l.Vel.Y = l.Vel.Y > 1.8f ? -l.Vel.Y * 0.38f : 0f;
                l.Vel.X *= 0.65f;
            }
            bool protectGroundEquip = l.Kind == LootKind.Equipment && l.Item != null &&
                (IsSharedBagFull || EquipmentCatalog.GetRarityRank(l.Item.Rarity) >= 3);
            if (l.LifeTicks <= 0 && !protectGroundEquip) Loots.RemoveAt(i);
        }
    }

    private static ItemInstance CloneItem(ItemInstance it) => new()
    {
        Uuid = it.Uuid,
        Slot = it.Slot,
        TemplateId = it.TemplateId,
        Name = it.Name,
        HandType = it.HandType,
        Category = it.Category,
        Rarity = it.Rarity,
        EnhanceLevel = it.EnhanceLevel,
        Atk = it.Atk,
        Mag = it.Mag,
        Def = it.Def,
        Crit = it.Crit,
        AttackSpeed = it.AttackSpeed,
        BlockChance = it.BlockChance,
        LifeSteal = it.LifeSteal,
        BonusHp = it.BonusHp,
        BonusMp = it.BonusMp,
        MoveSpeedBonus = it.MoveSpeedBonus,
        Affixes = new List<string>(it.Affixes),
        SocketedGems = new List<string>(it.SocketedGems),
        MaxSockets = it.MaxSockets,
        ArmorClass = it.ArmorClass,
        ClassReq = it.ClassReq,
        LevelReq = it.LevelReq,
        InfuseLevel = it.InfuseLevel,
        EnhanceFailBlessing = it.EnhanceFailBlessing,
        GodPassiveId = it.GodPassiveId,
        GodPassiveDesc = it.GodPassiveDesc,
        BaseAtk = it.BaseAtk,
        BaseMag = it.BaseMag,
        BaseDef = it.BaseDef,
        WeaponSubKind = it.WeaponSubKind,
        BowRangeBonus = it.BowRangeBonus,
        ArrowPierce = it.ArrowPierce,
        BaseBonusHp = it.BaseBonusHp,
        BaseBonusMp = it.BaseBonusMp,
        BaseAttackSpeed = it.BaseAttackSpeed,
        BaseCrit = it.BaseCrit,
        BaseBowRangeBonus = it.BaseBowRangeBonus,
        BaseArrowPierce = it.BaseArrowPierce,
        SpentLowCrystals = it.SpentLowCrystals,
        SpentMidCrystals = it.SpentMidCrystals,
        SpentHighCrystals = it.SpentHighCrystals,
        SetId = it.SetId,
        IsLocked = it.IsLocked,
        CustomStats = it.CustomStats != null ? new Dictionary<string, float>(it.CustomStats) : new Dictionary<string, float>(),
        MetaTags = it.MetaTags != null ? new Dictionary<string, string>(it.MetaTags) : new Dictionary<string, string>(),
        ExtensionData = it.ExtensionData != null ? new Dictionary<string, System.Text.Json.JsonElement>(it.ExtensionData) : null
    };

    private static SpiritInstance CloneSpirit(SpiritInstance sp) => new()
    {
        Id = sp.Id,
        LineId = sp.LineId,
        Name = sp.Name,
        Stage = sp.Stage,
        StarLevel = Math.Clamp(sp.StarLevel, 0, 3),
        Level = Math.Max(1, sp.Level),
        Exp = Math.Max(0, sp.Exp),
        Hp = sp.Hp,
        MaxHp = sp.MaxHp,
        Mp = sp.Mp,
        MaxMp = sp.MaxMp,
        DownedTicks = sp.DownedTicks,
        IsHealer = sp.IsHealer,
        HasAutoPickup = sp.HasAutoPickup,
        SignatureSkill = sp.SignatureSkill,
        AuraCritBonus = sp.AuraCritBonus,
        AuraPowerPct = sp.AuraPowerPct,
        AuraMpRegen = sp.AuraMpRegen,
        ActionCooldownTicks = sp.ActionCooldownTicks,
        BasicAttackCooldownTicks = sp.BasicAttackCooldownTicks,
        Pos = sp.Pos,
        Traits = sp.Traits != null ? new List<string>(sp.Traits) : new List<string>(),
        CustomStats = sp.CustomStats != null ? new Dictionary<string, float>(sp.CustomStats) : new Dictionary<string, float>(),
        MetaTags = sp.MetaTags != null ? new Dictionary<string, string>(sp.MetaTags) : new Dictionary<string, string>(),
        ExtensionData = sp.ExtensionData != null ? new Dictionary<string, System.Text.Json.JsonElement>(sp.ExtensionData) : null
    };

    public SaveDataV2 ExportSaveData(string mode = "standard")
    {
        foreach (var pl in Players) SyncActiveSpiritToBag(pl);
        var currenciesOut = new Dictionary<string, long>(CustomCurrencies);
        var stageRecordsOut = new Dictionary<string, StageProgressRecord>();
        foreach (var kv in StageRecords)
            if (kv.Value != null) stageRecordsOut[kv.Key] = kv.Value.Clone();

        var data = new SaveDataV2
        {
            SchemaVersion = SaveDataV2.LatestSchemaVersion,
            MinCompatibleSchemaVersion = 1,
            AppVersion = SaveMigrator.CurrentAppVersion,
            Mode = mode,
            SharedGold = SharedGold,
            SpiritEnergy = SpiritEnergy,
            UnlockedBagSlots = UnlockedBagSlots,
            BossFirstClearChapters = new List<int>(_bossFirstClearChapters),
            CurrentChapter = CurrentChapter,
            HighestUnlockedChapter = Math.Max(HighestUnlockedChapter, (CurrentChapter == 4 || CurrentChapter == 12) ? 1 : Math.Max(CurrentChapter, 1)),
            LuckyGems = LuckyGems,
            LowCrystals = LowCrystals,
            MidCrystals = MidCrystals,
            HighCrystals = HighCrystals,
            SocketGemBag = new Dictionary<string, int>(SocketGemBag),
            SharedPotionBag = new Dictionary<string, int>(SharedPotionBag),
            SharedOwnedSpirits = SharedOwnedSpirits.Select(CloneSpirit).ToList(),
            InfiniteHeroRevive = InfiniteHeroRevive,
            PetSurvivalMode = PetSurvivalMode,
            InfinitePetRevive = InfinitePetRevive,
            SavedDifficulty = CurrentDifficulty,
            AllDifficultiesSandboxUnlocked = AllDifficultiesSandboxUnlocked,
            NightmareMode = NightmareMode,
            EasyClearedChapters = new List<int>(EasyClearedChapters),
            ClearedChapters = new List<int>(ClearedChapters),
            HardClearedChapters = new List<int>(HardClearedChapters),
            NightmareClearedChapters = new List<int>(NightmareClearedChapters),
            DefeatedCodexIds = new List<string>(DefeatedCodexIds),
            TreasureFragments = new List<int>(TreasureFragments),
            UnlockedBadges = new List<string>(UnlockedBadges),
            SavedAtUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"),
            SharedInventory = SharedInventory.Select(CloneItem).ToList(),
            Currencies = currenciesOut,
            StageRecords = stageRecordsOut,
            FeatureFlags = new List<string>(FeatureFlags),
            Counters = new Dictionary<string, long>(CustomCounters),
            WorldMeta = new Dictionary<string, string>(WorldMeta),
            UnrecognizedPotions = new Dictionary<string, int>(UnrecognizedPotions),
            MigrationHistory = new List<string>(SaveMigrationHistory),
            ExtensionData = SaveExtensionData != null ? new Dictionary<string, System.Text.Json.JsonElement>(SaveExtensionData) : null
        };

        foreach (var p in Players)
        {
            data.Players.Add(new SavedPlayerState
            {
                PlayerIndex = p.PlayerIndex,
                Name = p.Name,
                Class = p.Class,
                Level = p.Level,
                Exp = p.Exp,
                ExpNext = p.ExpNext,
                Hp = p.Hp,
                Mp = p.Mp,
                SkillLevels = (int[])p.SkillLevels.Clone(),
                SkillPoints = p.SkillPoints,
                ActiveLoadoutIndex = p.ActiveLoadoutIndex,
                Loadouts = SaveMigrator.EnsureLoadoutsCapacity(p.Loadouts, p.Loadouts.Length),
                EquippedGear = new Dictionary<EquipSlot, string?>(p.EquippedGear),
                ExtraEquippedSlots = new Dictionary<string, string?>(p.ExtraEquippedSlots),
                ExtraSkillLevels = new Dictionary<string, int>(p.ExtraSkillLevels),
                CustomAttributes = new Dictionary<string, float>(p.CustomAttributes),
                UnlockedTalents = new List<string>(p.UnlockedTalents),
                SpiritMode = p.SpiritMode,
                ActiveSpirits = p.ActiveSpirits.Select(CloneSpirit).ToList(),
                ActiveSpiritIndex = p.ActiveSpiritIndex,
                HpPotions = GetHpPotions(p.PlayerIndex),
                MpPotions = GetMpPotions(p.PlayerIndex),
                FusionCooldownTicks = Math.Max(0, p.FusionCooldownTicks),
                ItemBelt = p.ItemBelt.Select(b => b.Clone()).ToList(),
                ExtensionData = p.SaveExtensionData != null ? new Dictionary<string, System.Text.Json.JsonElement>(p.SaveExtensionData) : null
            });
        }

        SaveMigrator.SyncCurrenciesContainerFromScalars(data);
        SaveMigrator.SyncStageRecordsFromLegacyLists(data);
        return data;
    }

    public bool ApplySaveData(SaveDataV2 data)
    {
        if (data == null) return false;
        SaveMigrator.MigrateAndNormalize(data);
        if (data.Players == null || data.Players.Count == 0) return false;

        Players.Clear();
        SharedInventory.Clear();
        VisualEvents.Clear();
        _hpPotions.Clear();
        _mpPotions.Clear();
        _whirlTicks.Clear();
        _mageCastHoldTicks.Clear();
        _mageCastHoldSlot.Clear();
        _dashTicks.Clear();
        _runAttackTicks.Clear();
        _earthShatterPhase.Clear();
        _earthShatterHang.Clear();
        SwordQiPillars.Clear();
        _swordQiCastHitCounts.Clear();
        _godProcIcd.Clear();
        Array.Clear(_godHitCounters);

        SharedGold = data.SharedGold;
        SpiritEnergy = data.SpiritEnergy;
        UnlockedBagSlots = Math.Clamp(data.UnlockedBagSlots <= 0 ? InitialSharedBagSlots : data.UnlockedBagSlots, InitialSharedBagSlots, MaxSharedBagSlots);
        _bossFirstClearChapters.Clear();
        if (data.BossFirstClearChapters != null) foreach (var ch in data.BossFirstClearChapters) _bossFirstClearChapters.Add(ch);
        LuckyGems = data.LuckyGems;
        LowCrystals = data.LowCrystals;
        MidCrystals = data.MidCrystals;
        HighCrystals = data.HighCrystals;
        SocketGemBag = data.SocketGemBag != null ? new Dictionary<string, int>(data.SocketGemBag) : new Dictionary<string, int>();
        SharedPotionBag = new Dictionary<string, int>();
        UnrecognizedPotions = data.UnrecognizedPotions != null ? new Dictionary<string, int>(data.UnrecognizedPotions) : new Dictionary<string, int>();
        if (data.SharedPotionBag != null)
        {
            foreach (var kv in data.SharedPotionBag)
            {
                if (kv.Value <= 0) continue;
                if (PotionCatalog.Get(kv.Key) != null)
                    SharedPotionBag[kv.Key] = kv.Value;
                else
                    UnrecognizedPotions[kv.Key] = Math.Max(UnrecognizedPotions.GetValueOrDefault(kv.Key, 0), kv.Value);
            }
        }
        CustomCurrencies = data.Currencies != null ? new Dictionary<string, long>(data.Currencies) : new Dictionary<string, long>();
        StageRecords = new Dictionary<string, StageProgressRecord>();
        if (data.StageRecords != null)
        {
            foreach (var kv in data.StageRecords)
                if (kv.Value != null) StageRecords[kv.Key] = kv.Value.Clone();
        }
        FeatureFlags = data.FeatureFlags != null ? new HashSet<string>(data.FeatureFlags.Where(x => !string.IsNullOrEmpty(x))) : new HashSet<string>();
        CustomCounters = data.Counters != null ? new Dictionary<string, long>(data.Counters) : new Dictionary<string, long>();
        WorldMeta = data.WorldMeta != null ? new Dictionary<string, string>(data.WorldMeta) : new Dictionary<string, string>();
        SaveMigrationHistory = data.MigrationHistory != null ? new List<string>(data.MigrationHistory) : new List<string>();
        SaveExtensionData = data.ExtensionData != null ? new Dictionary<string, System.Text.Json.JsonElement>(data.ExtensionData) : null;

        SharedOwnedSpirits = data.SharedOwnedSpirits != null ? data.SharedOwnedSpirits.Select(NormalizeLoadedSpirit).ToList() : new List<SpiritInstance>();
        InfiniteHeroRevive = data.InfiniteHeroRevive;
        PetSurvivalMode = data.PetSurvivalMode;
        InfinitePetRevive = data.InfinitePetRevive;
        AllDifficultiesSandboxUnlocked = data.AllDifficultiesSandboxUnlocked;
        CurrentDifficulty = data.SavedDifficulty ?? (data.NightmareMode ? StageDifficulty.Hell : StageDifficulty.Normal);
        if (data.NightmareMode && CurrentDifficulty == StageDifficulty.Normal)
            CurrentDifficulty = StageDifficulty.Hell;
        EasyClearedChapters.Clear();
        if (data.EasyClearedChapters != null) foreach (var ch in data.EasyClearedChapters) EasyClearedChapters.Add(ch);
        ClearedChapters.Clear();
        if (data.ClearedChapters != null) foreach (var ch in data.ClearedChapters) ClearedChapters.Add(ch);
        HardClearedChapters.Clear();
        if (data.HardClearedChapters != null) foreach (var ch in data.HardClearedChapters) HardClearedChapters.Add(ch);
        NightmareClearedChapters.Clear();
        if (data.NightmareClearedChapters != null) foreach (var ch in data.NightmareClearedChapters) NightmareClearedChapters.Add(ch);
        DefeatedCodexIds.Clear();
        if (data.DefeatedCodexIds != null) foreach (var cid in data.DefeatedCodexIds) DefeatedCodexIds.Add(cid);
        TreasureFragments.Clear();
        if (data.TreasureFragments != null) foreach (var tf in data.TreasureFragments) TreasureFragments.Add(tf);
        UnlockedBadges.Clear();
        if (data.UnlockedBadges != null) foreach (var ub in data.UnlockedBadges) if (!string.IsNullOrEmpty(ub)) UnlockedBadges.Add(ub);

        if (data.SharedInventory != null)
        {
            foreach (var it in data.SharedInventory)
                if (it != null) SharedInventory.Add(CloneItem(it));
        }

        foreach (var sp in data.Players)
        {
            if (sp == null) continue;
            var loadedSpirits = sp.ActiveSpirits != null
                ? sp.ActiveSpirits.Where(x => x != null).Select(NormalizeLoadedSpirit).ToList()
                : new List<SpiritInstance>();
            var safeLoadouts = SaveMigrator.EnsureLoadoutsCapacity(sp.Loadouts, 2);
            var p = new PlayerEntity
            {
                PlayerIndex = Players.Count,
                Width = 26,
                Height = 42,
                Name = string.IsNullOrWhiteSpace(sp.Name) ? $"冒险家{Players.Count + 1}P" : sp.Name,
                Class = Enum.IsDefined(typeof(PlayerClass), sp.Class) ? sp.Class : PlayerClass.Swordsman,
                Level = Math.Clamp(sp.Level, 1, MaxPlayerLevel),
                Exp = Math.Max(0, sp.Exp),
                ExpNext = GetExpRequiredForLevel(Math.Clamp(sp.Level, 1, MaxPlayerLevel)),
                SkillLevels = SaveMigrator.EnsureSkillLevelsCapacity(sp.SkillLevels, 4, 1),
                SkillPoints = Math.Max(0, sp.SkillPoints),
                ActiveLoadoutIndex = Math.Clamp(sp.ActiveLoadoutIndex, 0, safeLoadouts.Length - 1),
                Loadouts = safeLoadouts,
                EquippedGear = sp.EquippedGear != null ? new Dictionary<EquipSlot, string?>(sp.EquippedGear) : new Dictionary<EquipSlot, string?>(),
                ExtraEquippedSlots = sp.ExtraEquippedSlots != null ? new Dictionary<string, string?>(sp.ExtraEquippedSlots) : new Dictionary<string, string?>(),
                ExtraSkillLevels = sp.ExtraSkillLevels != null ? new Dictionary<string, int>(sp.ExtraSkillLevels) : new Dictionary<string, int>(),
                CustomAttributes = sp.CustomAttributes != null ? new Dictionary<string, float>(sp.CustomAttributes) : new Dictionary<string, float>(),
                UnlockedTalents = sp.UnlockedTalents != null ? new List<string>(sp.UnlockedTalents) : new List<string>(),
                SaveExtensionData = sp.ExtensionData != null ? new Dictionary<string, System.Text.Json.JsonElement>(sp.ExtensionData) : null,
                SpiritMode = sp.SpiritMode,
                ActiveSpirits = loadedSpirits,
                ActiveSpiritIndex = loadedSpirits.Count > 0 ? Math.Clamp(sp.ActiveSpiritIndex, 0, loadedSpirits.Count - 1) : 0,
                FusionCooldownTicks = Math.Clamp(sp.FusionCooldownTicks, 0, PlayerEntity.PetFusionCooldownDurationTicks),
                Inventory = SharedInventory
            };
            if (sp.ItemBelt != null)
            {
                for (int bi = 0; bi < Math.Min(PlayerEntity.MaxItemBeltSlots, sp.ItemBelt.Count); bi++)
                {
                    var b = sp.ItemBelt[bi];
                    if (b == null || b.IsEmpty) continue;
                    if (PotionCatalog.Get(b.PotionId) != null)
                        p.ItemBelt[bi] = b.Clone();
                    else if (!string.IsNullOrEmpty(b.PotionId))
                        UnrecognizedPotions[b.PotionId!] = UnrecognizedPotions.GetValueOrDefault(b.PotionId!, 0) + b.Count;
                }
            }
            Players.Add(p);
            if (p.PlayerIndex == 0 && SharedPotionBag.Count == 0 && p.ItemBelt.All(b => b.IsEmpty))
            {
                if (sp.HpPotions > 0) SharedPotionBag["hp_1"] = sp.HpPotions;
                if (sp.MpPotions > 0) SharedPotionBag["mp_1"] = sp.MpPotions;
            }
        }

        SyncCodexBonusToPlayers();
        RecalcAllPlayerVitals();
        for (int i = 0; i < Players.Count && i < data.Players.Count; i++)
        {
            Players[i].Hp = Math.Clamp(data.Players[i].Hp, 1f, Players[i].MaxHp);
            Players[i].Mp = Math.Clamp(data.Players[i].Mp, 0f, Players[i].MaxMp);
        }

        HighestUnlockedChapter = Math.Clamp(data.HighestUnlockedChapter, 1, TotalChapters);
        // Always return to Starter Village (原色村) after loading a save, preserving unlocked chapters and saved FusionCooldownTicks
        LoadChapter(0);
        for (int i = 0; i < Players.Count && i < data.Players.Count; i++)
        {
            if (data.Players[i] != null)
                Players[i].FusionCooldownTicks = Math.Clamp(data.Players[i].FusionCooldownTicks, 0, PlayerEntity.PetFusionCooldownDurationTicks);
        }
        return true;
    }

    private static SpiritInstance NormalizeLoadedSpirit(SpiritInstance src)
    {
        var sp = CloneSpirit(src);
        sp.Level = Math.Clamp(sp.Level, 1, MaxPetLevel);
        sp.Exp = Math.Max(0, sp.Exp);
        sp.StarLevel = Math.Clamp(sp.StarLevel, 0, 3);
        int minStageFromLv = sp.Level >= 20 ? 3 : (sp.Level >= 10 ? 2 : 1);
        sp.Stage = Math.Clamp(Math.Max(sp.Stage, minStageFromLv), 1, 3);
        sp.MaxHp = MathF.Max(120f, sp.MaxHp);
        sp.Hp = Math.Clamp(sp.Hp, 0f, sp.MaxHp);
        sp.MaxMp = MathF.Max(60f, sp.MaxMp);
        sp.Mp = Math.Clamp(sp.Mp, 0f, sp.MaxMp);
        sp.DownedTicks = sp.DownedTicks >= 99999 ? 0 : Math.Max(0, sp.DownedTicks);
        if (sp.DownedTicks == 0 && sp.Hp <= 0f) sp.Hp = sp.MaxHp;
        PetCatalog.SyncEvolutionIdentity(sp);
        return sp;
    }
}
