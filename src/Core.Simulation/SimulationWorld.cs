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
    public int MultiHitTick;
    public Dictionary<int, int> PerEnemyHitCd = new();
    public bool IsFullCharge;
    public int StarNovaVolleyId;
    public float StarNovaMult;
    public int SourcePetEvoForm = 1;
    public int SourcePetStarLevel = 0;
    public int WindupHoldTicks;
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
}

public sealed class EarthSpikeHazard
{
    public float X;
    public float Y;
    public int DelayTicks = 6;
    public int OwnerPlayerIndex;
    public float MagSnapshot;
    public float CritSnapshot;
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
    public float WorldWidth => IsSafeTown ? 2200f : 3000f;
    public float CameraX { get; set; } = 0f;
    private bool _externalCameraSync = false;

    private readonly Dictionary<int, int> _manaShieldIcd = new();
    private readonly Dictionary<int, int> _lastPoiseTick = new();

    public static int GetExpRequiredForLevel(int level)
    {
        int d = Math.Max(0, level - 1);
        return (int)MathF.Round(130f + d * 34f + d * d * 3.8f);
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
        var item = SharedInventory.FirstOrDefault(x => x.Uuid == itemUuid);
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
        var item = SharedInventory.FirstOrDefault(x => x.Uuid == itemUuid);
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
        StageDifficulty.Hell   => AllDifficultiesSandboxUnlocked || ClearedChapters.Contains(11) || NightmareClearedChapters.Count > 0,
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
            reason = "需先通关前置关卡解锁（或点击右上角“全解锁”）";
            return false;
        }
        if (ch <= 0) return true;
        if (diff == StageDifficulty.Hard && !AllDifficultiesSandboxUnlocked && !HasClearedChapterAtDifficulty(ch, StageDifficulty.Normal))
        {
            reason = "需先通关本关【普通】难度解锁困难！";
            return false;
        }
        if (diff == StageDifficulty.Hell && !IsDifficultyGloballySelectable(StageDifficulty.Hell))
        {
            reason = "需先通关第11关【元素城堡】解锁【地狱】难度！";
            return false;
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
        4 => "吧嗒路：举起法杖引导回血！必须立刻攻击打断",
        5 => "树妖王：极高攻击力 + 口吐持续追踪黑气团",
        6 => "腹地红眼蛇：连吐大面积滞留毒气团，宜突刺快攻",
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
    private readonly StatBlock _scratchStats = new();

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
    }
    private readonly Dictionary<int, int> _whirlTicks = new();
    private readonly Dictionary<int, int> _dashTicks = new();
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
                DeductSharedPotion(potionId, qty);
                belt[targetSlot].Count += qty;
                return (true, false, targetSlot, null, $"已向 {pLabel} 物品栏第 {targetSlot + 1} 格补充【{spec.Name} ×{qty}】");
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
            DeductSharedPotion(potionId, qty);
            belt[existingSame].Count += qty;
            return (true, false, existingSame, null, $"已向 {pLabel} 物品栏第 {existingSame + 1} 格补充【{spec.Name} ×{qty}】");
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
        int finalQty = Math.Clamp(qty, 1, postAvail);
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
    public int GetDashTicks(int playerIndex) => _dashTicks.GetValueOrDefault(playerIndex, 0);
    public int GetEarthShatterPhase(int playerIndex) => _earthShatterPhase.GetValueOrDefault(playerIndex, 0);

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
        if (cls == PlayerClass.Mage)
        {
            var wand = new ItemInstance { TemplateId = "wp_flame_wand", Name = "烈焰短杖", HandType = HandType.OneHand, Category = WeaponCategory.Wand, Rarity = Rarity.Rare, Mag = 24, AttackSpeed = 1.2f };
            var tome = new ItemInstance { TemplateId = "wp_frost_tome", Name = "寒冰魔典", HandType = HandType.OneHand, Category = WeaponCategory.Tome, Rarity = Rarity.Rare, Mag = 20, Def = 6, AttackSpeed = 1.15f };
            var staff = new ItemInstance { TemplateId = "wp_void_staff", Name = "虚空大法杖", HandType = HandType.TwoHand, Category = WeaponCategory.Staff, Rarity = Rarity.Epic, Mag = 56, Crit = 0.14f, AttackSpeed = 0.85f };
            p.Inventory.AddRange(new[] { wand, tome, staff });
            p.Loadouts[0] = new LoadoutPreset { IsTwoHanded = false, RightHandUuid = wand.Uuid, LeftHandUuid = tome.Uuid };
            p.Loadouts[1] = new LoadoutPreset { IsTwoHanded = true, TwoHandUuid = staff.Uuid };
        }
        else
        {
            var s1 = new ItemInstance { TemplateId = "wp_short_sword", Name = "疾风短剑", HandType = HandType.OneHand, Category = WeaponCategory.Sword, Rarity = Rarity.Rare, Atk = 24, AttackSpeed = 1.18f };
            var shield = new ItemInstance { TemplateId = "wp_holy_shield", Name = "圣光圆盾", HandType = HandType.OneHand, Category = WeaponCategory.Shield, Rarity = Rarity.Rare, Atk = 8, Def = 16, BlockChance = 0.35f };
            var gs = new ItemInstance { TemplateId = "wp_dragon_gs", Name = "斩龙巨剑", HandType = HandType.TwoHand, Category = WeaponCategory.Greatsword, Rarity = Rarity.Epic, Atk = 56, Crit = 0.14f, AttackSpeed = 0.78f };
            p.Inventory.AddRange(new[] { s1, shield, gs });
            p.Loadouts[0] = new LoadoutPreset { IsTwoHanded = false, RightHandUuid = s1.Uuid, LeftHandUuid = shield.Uuid };
            p.Loadouts[1] = new LoadoutPreset { IsTwoHanded = true, TwoHandUuid = gs.Uuid };
        }
        p.SkillLevels = new[] { 1, 1, 1, 1 };
        p.SkillPoints = 1;
        var starterHelm = new ItemInstance
        {
            TemplateId = cls == PlayerClass.Mage ? "eq_mage_hat" : "eq_knight_helm",
            Name = cls == PlayerClass.Mage ? "星辰法师帽" : "精钢骑士盔",
            Slot = EquipSlot.Helmet,
            Rarity = Rarity.Rare,
            Def = cls == PlayerClass.Mage ? 6 : 12,
            BonusHp = cls == PlayerClass.Mage ? 25 : 45,
            BonusMp = cls == PlayerClass.Mage ? 16 : 8
        };
        var starterArmor = new ItemInstance
        {
            TemplateId = cls == PlayerClass.Mage ? "eq_arcane_robe" : "eq_plate_mail",
            Name = cls == PlayerClass.Mage ? "奥术法袍" : "冒险者轻甲",
            Slot = EquipSlot.Armor,
            Rarity = Rarity.Rare,
            Def = cls == PlayerClass.Mage ? 10 : 18,
            BonusHp = cls == PlayerClass.Mage ? 40 : 70
        };
        var starterBoots = new ItemInstance
        {
            TemplateId = "eq_swift_boots",
            Name = cls == PlayerClass.Mage ? "轻灵法靴" : "疾行战靴",
            Slot = EquipSlot.Boots,
            Rarity = Rarity.Common,
            Def = 5,
            MoveSpeedBonus = 0.06f
        };
        starterHelm.ArmorClass = cls == PlayerClass.Mage ? ArmorClass.Cloth : ArmorClass.Heavy;
        starterHelm.ClassReq = cls == PlayerClass.Mage ? ClassRequirement.MageOnly : ClassRequirement.SwordsmanOnly;
        starterArmor.ArmorClass = starterHelm.ArmorClass;
        starterArmor.ClassReq = starterHelm.ClassReq;
        starterBoots.ArmorClass = starterHelm.ArmorClass;
        starterBoots.ClassReq = starterHelm.ClassReq;
        p.Inventory.AddRange(new[] { starterHelm, starterArmor, starterBoots });
        p.EquippedGear[EquipSlot.Helmet] = starterHelm.Uuid;
        p.EquippedGear[EquipSlot.Armor] = starterArmor.Uuid;
        p.EquippedGear[EquipSlot.Boots] = starterBoots.Uuid;

        if (Players.Count == 0)
        {
            // 新装备体系初始体验礼包：双刃、魔镰、通用战旗、轻甲头盔、项链、护符与一把可注灵神兵
            var db = EquipmentCatalog.CreateWeapon(WeaponCategory.DualBlades, Rarity.Uncommon, 1, Rng);
            var sc = EquipmentCatalog.CreateWeapon(WeaponCategory.Scythe, Rarity.Uncommon, 1, Rng);
            var bn = EquipmentCatalog.CreateWeapon(WeaponCategory.Banner, Rarity.Uncommon, 1, Rng);
            var lh = EquipmentCatalog.CreateArmor(EquipSlot.Helmet, cls == PlayerClass.Mage ? ArmorClass.Cloth : ArmorClass.Heavy, Rarity.Rare, 1, Rng);
            var nk = EquipmentCatalog.CreateAccessory(EquipSlot.Necklace, Rarity.Uncommon, 1, Rng);
            var tl = EquipmentCatalog.CreateAccessory(EquipSlot.Talisman, Rarity.Uncommon, 1, Rng, "蘑菇王");
            p.Inventory.AddRange(new[] { db, sc, bn, lh, nk, tl });
            p.EquippedGear[EquipSlot.Necklace] = nk.Uuid;
            p.EquippedGear[EquipSlot.Talisman] = tl.Uuid;
        }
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

        // 严格副手规则：副手专精仅可装副手，普通主手不可塞进副手
        if (item.IsOffHandOnly && !toLeftHand)
            return (false, $"【{item.Name}】为副手专精装备，请拖入副手槽位");
        if (toLeftHand && !item.IsOffHandOnly)
            return (false, $"副手槽位仅可佩戴盾牌、魔典或战旗，不可放入【{item.Name}】");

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
            if (netBagDelta > 0 && UnequippedBagCount + netBagDelta > UnlockedBagSlots)
            {
                if (cameFromAlt) { /* lines below already swap tLo into rLo with 0 bag delta! */ } else if (altIsEmpty && altLo != null)
                {
                    // Auto-stash displaced 1H+OffHand pair into empty reserve loadout [X] so full-bag 2H equip succeeds with ZERO bag overflow!
                    altLo.IsTwoHanded = false;
                    altLo.RightHandUuid = tLo.RightHandUuid;
                    altLo.LeftHandUuid = tLo.LeftHandUuid;
                    stashedToAlt = true;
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
        string handNote = item.HandType == HandType.TwoHand ? "双手(占用双格)" : (toLeftHand ? "副手" : "主手");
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

    public static bool IsWeaponCompatibleWithClass(WeaponCategory cat, PlayerClass cls) => cat == WeaponCategory.Banner || cls switch
    {
        PlayerClass.Swordsman => cat is WeaponCategory.Sword or WeaponCategory.Greatsword or WeaponCategory.DualBlades or WeaponCategory.Shield or WeaponCategory.Dagger or WeaponCategory.Axe,
        PlayerClass.Mage => cat is WeaponCategory.Wand or WeaponCategory.Staff or WeaponCategory.Scythe or WeaponCategory.Tome or WeaponCategory.OrbFocus,
        _ => true
    };

    public (int SoldCount, int GoldEarned, string Message) SellUnequippedByRarities(bool sellCommon, bool sellRare, bool sellEpic)
    {
        int count = 0, gold = 0, gems = 0;
        for (int i = SharedInventory.Count - 1; i >= 0; i--)
        {
            var it = SharedInventory[i];
            if (IsItemEquippedByAnyPlayer(it.Uuid) || it.IsLocked) continue;
            bool match = (sellCommon && it.Rarity == Rarity.Common)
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
            bool match = (sellCommon && it.Rarity == Rarity.Common)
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
        return EquipFromSharedBag(targetPlayerIndex, itemUuid, item.Slot, toLeftHand).Ok;
    }

    public bool SwapMainWeaponsBetweenPlayers()
    {
        if (Players.Count < 2) return false;
        var p0 = Players[0];
        var p1 = Players[1];
        var lo0 = p0.Loadouts[p0.ActiveLoadoutIndex];
        var lo1 = p1.Loadouts[p1.ActiveLoadoutIndex];
        string? w0 = lo0.IsTwoHanded ? lo0.TwoHandUuid : lo0.RightHandUuid;
        string? w1 = lo1.IsTwoHanded ? lo1.TwoHandUuid : lo1.RightHandUuid;
        if (w0 == null || w1 == null) return false;
        var item0 = SharedInventory.FirstOrDefault(x => x.Uuid == w0);
        var item1 = SharedInventory.FirstOrDefault(x => x.Uuid == w1);
        if (item0 == null || item1 == null) return false;
        if (!EquipmentCatalog.CanClassWear(item1, p0.Class) || p0.Level < item1.LevelReq) return false;
        if (!EquipmentCatalog.CanClassWear(item0, p1.Class) || p1.Level < item0.LevelReq) return false;
        return EquipFromSharedBag(0, w1, EquipSlot.Weapon, false).Ok;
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
        TotalWaves = IsSafeTown ? 1 : 3;
        CurrentZoneMaxX = IsSafeTown ? WorldWidth : 1080f;
        Enemies.Clear();
        _spawnSlots.Clear();
        Projectiles.Clear();
        Meteors.Clear();
        EarthSpikes.Clear();
        FirePillars.Clear();
        PoisonClouds.Clear();
        _whirlTicks.Clear();
        _dashTicks.Clear();
        _earthShatterPhase.Clear();
        _earthShatterHang.Clear();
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

        foreach (var p in Players)
        {
            p.Pos = new Vec2(160 + p.PlayerIndex * 60, GroundY - p.Height);
            p.Vel = new Vec2(0, 0);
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
        }

        // Authentic 2011 Adventure King continuous wild hunting zones:
        // 8-10 continuously respawning mobs across ground & elevated platforms + respawning area Boss
        switch (CurrentChapter)
        {
            case 0: break;
            case 1:
                AddSpawnSlot("绿史莱姆", 420, GroundY, 120, false, BossKind.None, MobVisualKind.Slime);
                AddSpawnSlot("橙蘑菇", 470, 450, 155, false, BossKind.None, MobVisualKind.Mushroom);
                AddSpawnSlot("绿史莱姆", 760, GroundY, 130, false, BossKind.None, MobVisualKind.Slime);
                AddSpawnSlot("橙蘑菇", 900, 388, 165, false, BossKind.None, MobVisualKind.Mushroom);
                AddSpawnSlot("绿史莱姆", 1140, GroundY, 135, false, BossKind.None, MobVisualKind.Slime);
                AddSpawnSlot("橙蘑菇", 1380, 452, 175, false, BossKind.None, MobVisualKind.Mushroom);
                AddSpawnSlot("绿史莱姆", 1640, GroundY, 145, false, BossKind.None, MobVisualKind.Slime);
                AddSpawnSlot("橙蘑菇", 1840, 384, 180, false, BossKind.None, MobVisualKind.Mushroom);
                AddSpawnSlot("橙蘑菇", 2160, GroundY, 185, false, BossKind.None, MobVisualKind.Mushroom);
                AddSpawnSlot("蘑菇王", 2540, GroundY, 780, true, BossKind.MushroomKing, MobVisualKind.Mushroom);
                break;
            case 2:
                AddSpawnSlot("森林史莱姆", 420, GroundY, 170, false, BossKind.None, MobVisualKind.Slime);
                AddSpawnSlot("跳跳兔", 430, 456, 195, false, BossKind.None, MobVisualKind.Rabbit);
                AddSpawnSlot("粉帽蘑菇", 760, 384, 210, false, BossKind.None, MobVisualKind.Mushroom);
                AddSpawnSlot("森林史莱姆", 940, GroundY, 180, false, BossKind.None, MobVisualKind.Slime);
                AddSpawnSlot("跳跳兔", 1200, 452, 215, false, BossKind.None, MobVisualKind.Rabbit);
                AddSpawnSlot("粉帽蘑菇", 1460, GroundY, 220, false, BossKind.None, MobVisualKind.Mushroom);
                AddSpawnSlot("跳跳兔", 1630, 378, 225, false, BossKind.None, MobVisualKind.Rabbit);
                AddSpawnSlot("森林史莱姆", 1880, GroundY, 195, false, BossKind.None, MobVisualKind.Slime);
                AddSpawnSlot("跳跳兔", 2080, 452, 230, false, BossKind.None, MobVisualKind.Rabbit);
                AddSpawnSlot("壮壮兔", 2560, GroundY, 980, true, BossKind.StrongRabbit, MobVisualKind.Rabbit);
                break;
            case 3:
                AddSpawnSlot("林间蘑菇", 410, GroundY, 210, false, BossKind.None, MobVisualKind.Mushroom);
                AddSpawnSlot("绿林史莱姆", 430, 452, 200, false, BossKind.None, MobVisualKind.Slime);
                AddSpawnSlot("暴躁野兔", 790, 388, 240, false, BossKind.None, MobVisualKind.Rabbit);
                AddSpawnSlot("林间蘑菇", 960, GroundY, 230, false, BossKind.None, MobVisualKind.Mushroom);
                AddSpawnSlot("暴躁野兔", 1240, 452, 250, false, BossKind.None, MobVisualKind.Rabbit);
                AddSpawnSlot("绿林史莱姆", 1480, GroundY, 245, false, BossKind.None, MobVisualKind.Slime);
                AddSpawnSlot("暴躁野兔", 1690, 386, 260, false, BossKind.None, MobVisualKind.Rabbit);
                AddSpawnSlot("林间蘑菇", 1900, GroundY, 255, false, BossKind.None, MobVisualKind.Mushroom);
                AddSpawnSlot("绿林史莱姆", 640, GroundY, 225, false, BossKind.None, MobVisualKind.Slime);
                AddSpawnSlot("林间蘑菇", 1320, GroundY, 245, false, BossKind.None, MobVisualKind.Mushroom);
                AddSpawnSlot("精英野兔", 2140, 452, 420, false, BossKind.None, MobVisualKind.Rabbit);
                AddSpawnSlot("暴躁野兔", 2360, GroundY, 280, false, BossKind.None, MobVisualKind.Rabbit);
                AddSpawnSlot("精英野兔", 2520, GroundY, 450, false, BossKind.None, MobVisualKind.Rabbit);
                break;
            case 4:
                AddSpawnSlot("吧嗒小怪", 440, GroundY, 250, false, BossKind.None, MobVisualKind.Slime);
                AddSpawnSlot("林间蘑菇", 500, 454, 270, false, BossKind.None, MobVisualKind.Mushroom);
                AddSpawnSlot("蓝史莱姆", 920, 402, 265, false, BossKind.None, MobVisualKind.Slime);
                AddSpawnSlot("吧嗒小怪", 1000, GroundY, 275, false, BossKind.None, MobVisualKind.Slime);
                AddSpawnSlot("林间蘑菇", 1400, 454, 285, false, BossKind.None, MobVisualKind.Mushroom);
                AddSpawnSlot("蓝史莱姆", 1620, GroundY, 280, false, BossKind.None, MobVisualKind.Slime);
                AddSpawnSlot("吧嗒小怪", 1860, 394, 295, false, BossKind.None, MobVisualKind.Slime);
                AddSpawnSlot("林间蘑菇", 2140, GroundY, 300, false, BossKind.None, MobVisualKind.Mushroom);
                AddSpawnSlot("吧嗒路", 2560, GroundY, 1260, true, BossKind.BaDaLu, MobVisualKind.Elemental);
                break;
            case 5:
                AddSpawnSlot("迷雾史莱姆", 420, GroundY, 290, false, BossKind.None, MobVisualKind.Slime);
                AddSpawnSlot("红帽蘑菇", 450, 456, 320, false, BossKind.None, MobVisualKind.Mushroom);
                AddSpawnSlot("树精卫兵", 860, 382, 370, false, BossKind.None, MobVisualKind.Treant);
                AddSpawnSlot("迷雾史莱姆", 980, GroundY, 310, false, BossKind.None, MobVisualKind.Slime);
                AddSpawnSlot("树精卫兵", 1310, 456, 385, false, BossKind.None, MobVisualKind.Treant);
                AddSpawnSlot("红帽蘑菇", 1560, GroundY, 340, false, BossKind.None, MobVisualKind.Mushroom);
                AddSpawnSlot("树精卫兵", 1760, 386, 395, false, BossKind.None, MobVisualKind.Treant);
                AddSpawnSlot("树精卫兵", 2140, GroundY, 410, false, BossKind.None, MobVisualKind.Treant);
                AddSpawnSlot("树妖王", 2560, GroundY, 1520, true, BossKind.TreantKing, MobVisualKind.Treant);
                break;
            case 6:
                AddSpawnSlot("毒藤史莱姆", 420, GroundY, 340, false, BossKind.None, MobVisualKind.Slime);
                AddSpawnSlot("藤蔓花妖", 430, 456, 360, false, BossKind.None, MobVisualKind.Treant);
                AddSpawnSlot("红眼小蛇", 790, 380, 390, false, BossKind.None, MobVisualKind.Snake);
                AddSpawnSlot("毒藤史莱姆", 980, GroundY, 355, false, BossKind.None, MobVisualKind.Slime);
                AddSpawnSlot("红眼小蛇", 1220, 456, 405, false, BossKind.None, MobVisualKind.Snake);
                AddSpawnSlot("藤蔓花妖", 1480, GroundY, 385, false, BossKind.None, MobVisualKind.Treant);
                AddSpawnSlot("红眼小蛇", 1650, 380, 415, false, BossKind.None, MobVisualKind.Snake);
                AddSpawnSlot("红眼小蛇", 2080, 456, 425, false, BossKind.None, MobVisualKind.Snake);
                AddSpawnSlot("腹地红眼蛇", 2560, GroundY, 1780, true, BossKind.RedEyeSnake, MobVisualKind.Snake);
                break;
            case 7:
                AddSpawnSlot("沼泽泥怪", 440, GroundY, 390, false, BossKind.None, MobVisualKind.Slime);
                AddSpawnSlot("毒蘑菇", 480, 450, 410, false, BossKind.None, MobVisualKind.Mushroom);
                AddSpawnSlot("顽皮猴兵", 940, 396, 445, false, BossKind.None, MobVisualKind.Monkey);
                AddSpawnSlot("沼泽泥怪", 1100, GroundY, 415, false, BossKind.None, MobVisualKind.Slime);
                AddSpawnSlot("顽皮猴兵", 1430, 450, 460, false, BossKind.None, MobVisualKind.Monkey);
                AddSpawnSlot("毒蘑菇", 1680, GroundY, 435, false, BossKind.None, MobVisualKind.Mushroom);
                AddSpawnSlot("顽皮猴兵", 1900, 392, 470, false, BossKind.None, MobVisualKind.Monkey);
                AddSpawnSlot("顽皮猴兵", 2180, GroundY, 480, false, BossKind.None, MobVisualKind.Monkey);
                AddSpawnSlot("猴精壮壮", 2560, GroundY, 2020, true, BossKind.MonkeyKing, MobVisualKind.Monkey);
                break;
            case 8:
                AddSpawnSlot("沼泽泥怪", 400, GroundY, 430, false, BossKind.None, MobVisualKind.Slime);
                AddSpawnSlot("藤蔓花妖", 410, 480, 450, false, BossKind.None, MobVisualKind.Treant);
                AddSpawnSlot("顽皮猴兵", 760, 396, 480, false, BossKind.None, MobVisualKind.Monkey);
                AddSpawnSlot("沼泽泥怪", 980, GroundY, 460, false, BossKind.None, MobVisualKind.Slime);
                AddSpawnSlot("顽皮猴兵", 1150, 356, 495, false, BossKind.None, MobVisualKind.Monkey);
                AddSpawnSlot("藤蔓花妖", 1520, 404, 505, false, BossKind.None, MobVisualKind.Treant);
                AddSpawnSlot("沼泽泥怪", 1740, GroundY, 490, false, BossKind.None, MobVisualKind.Slime);
                AddSpawnSlot("顽皮猴兵", 1890, 480, 520, false, BossKind.None, MobVisualKind.Monkey);
                AddSpawnSlot("顽皮猴兵", 620, GroundY, 470, false, BossKind.None, MobVisualKind.Monkey);
                AddSpawnSlot("藤蔓花妖", 1320, GroundY, 495, false, BossKind.None, MobVisualKind.Treant);
                AddSpawnSlot("沼泽精英猴", 1620, GroundY, 740, false, BossKind.None, MobVisualKind.Monkey);
                AddSpawnSlot("顽皮猴兵", 2120, GroundY, 530, false, BossKind.None, MobVisualKind.Monkey);
                AddSpawnSlot("沼泽精英猴", 2340, 404, 760, false, BossKind.None, MobVisualKind.Monkey);
                AddSpawnSlot("沼泽精英猴", 2560, GroundY, 790, false, BossKind.None, MobVisualKind.Monkey);
                break;
            case 9:
                AddSpawnSlot("岩甲史莱姆", 430, GroundY, 480, false, BossKind.None, MobVisualKind.Slime);
                AddSpawnSlot("熔岩蘑菇", 470, 454, 510, false, BossKind.None, MobVisualKind.Mushroom);
                AddSpawnSlot("小石怪", 920, 392, 560, false, BossKind.None, MobVisualKind.Golem);
                AddSpawnSlot("岩甲史莱姆", 1100, GroundY, 510, false, BossKind.None, MobVisualKind.Slime);
                AddSpawnSlot("小石怪", 1410, 454, 580, false, BossKind.None, MobVisualKind.Golem);
                AddSpawnSlot("熔岩蘑菇", 1640, GroundY, 540, false, BossKind.None, MobVisualKind.Mushroom);
                AddSpawnSlot("小石怪", 1850, 392, 595, false, BossKind.None, MobVisualKind.Golem);
                AddSpawnSlot("小石怪", 2180, GroundY, 610, false, BossKind.None, MobVisualKind.Golem);
                AddSpawnSlot("石怪", 2560, GroundY, 2380, true, BossKind.StoneGolem, MobVisualKind.Golem);
                break;
            case 10:
                AddSpawnSlot("暗影斥候", 420, GroundY, 530, false, BossKind.None, MobVisualKind.Shadow);
                AddSpawnSlot("图腾守卫", 440, 454, 590, false, BossKind.None, MobVisualKind.Golem);
                AddSpawnSlot("暗影斥候", 840, 388, 570, false, BossKind.None, MobVisualKind.Shadow);
                AddSpawnSlot("岩石魔像", 980, GroundY, 630, false, BossKind.None, MobVisualKind.Golem);
                AddSpawnSlot("暗影斥候", 1280, 454, 600, false, BossKind.None, MobVisualKind.Shadow);
                AddSpawnSlot("图腾守卫", 1560, GroundY, 645, false, BossKind.None, MobVisualKind.Golem);
                AddSpawnSlot("暗影斥候", 1740, 388, 620, false, BossKind.None, MobVisualKind.Shadow);
                AddSpawnSlot("岩石魔像", 2180, 454, 665, false, BossKind.None, MobVisualKind.Golem);
                AddSpawnSlot("黑暗刺客", 2560, GroundY, 2700, true, BossKind.DarkAssassin, MobVisualKind.Shadow);
                break;
            case 11:
                AddSpawnSlot("冰霜元素", 420, GroundY, 600, false, BossKind.None, MobVisualKind.Elemental);
                AddSpawnSlot("烈焰元素", 430, 446, 640, false, BossKind.None, MobVisualKind.Elemental);
                AddSpawnSlot("暗影守卫", 850, 378, 680, false, BossKind.None, MobVisualKind.Shadow);
                AddSpawnSlot("冰霜元素", 1000, GroundY, 650, false, BossKind.None, MobVisualKind.Elemental);
                AddSpawnSlot("烈焰元素", 1320, 446, 670, false, BossKind.None, MobVisualKind.Elemental);
                AddSpawnSlot("暗影守卫", 1580, GroundY, 700, false, BossKind.None, MobVisualKind.Shadow);
                AddSpawnSlot("冰霜元素", 1800, 378, 690, false, BossKind.None, MobVisualKind.Elemental);
                AddSpawnSlot("烈焰元素", 2200, 446, 710, false, BossKind.None, MobVisualKind.Elemental);
                AddSpawnSlot("元素领主", 2580, GroundY, 3300, true, BossKind.ElementalLord, MobVisualKind.Elemental);
                break;
            default: // 12: 软云坡 (石精灵/石像兽并联支线)
                AddSpawnSlot("软云史莱姆", 420, GroundY, 185, false, BossKind.None, MobVisualKind.Slime);
                AddSpawnSlot("云坡石子怪", 440, 472, 225, false, BossKind.None, MobVisualKind.Golem);
                AddSpawnSlot("云坡跳跳兔", 860, 396, 210, false, BossKind.None, MobVisualKind.Rabbit);
                AddSpawnSlot("软云史莱姆", 1000, GroundY, 195, false, BossKind.None, MobVisualKind.Slime);
                AddSpawnSlot("云坡石子怪", 1300, 362, 240, false, BossKind.None, MobVisualKind.Golem);
                AddSpawnSlot("云坡石子怪", 1540, GroundY, 235, false, BossKind.None, MobVisualKind.Golem);
                AddSpawnSlot("云坡跳跳兔", 1740, 404, 220, false, BossKind.None, MobVisualKind.Rabbit);
                AddSpawnSlot("云坡石子怪", 2180, 470, 260, false, BossKind.None, MobVisualKind.Golem);
                AddSpawnSlot("精英软云石魔", 2520, GroundY, 1080, true, BossKind.StoneGolem, MobVisualKind.Golem);
                break;
        }
        if (!IsSafeTown)
        {
            SpawnWave(1);
        }
    }

    private void AddSpawnSlot(string name, float x, float surfaceY, float hp, bool isBoss, BossKind bossKind, MobVisualKind visualKind)
    {
        int waveIdx = (isBoss || x >= 1980f) ? 3 : (x >= 1080f ? 2 : 1);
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
        CurrentZoneMaxX = wave switch
        {
            1 => 1080f,
            2 => 1980f,
            _ => WorldWidth
        };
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
        // 困难与地狱难度机制升级：每波额外增援精锐/狱炎护卫，继承小队所在高台或地面高度，杜绝跨层叠怪！
        if (CurrentChapter >= 1 && hasGuardTemplate && CurrentDifficulty is StageDifficulty.Hard or StageDifficulty.Hell)
        {
            string prefix = CurrentDifficulty == StageDifficulty.Hell ? "狱炎精英·" : "精锐·";
            string baseMobName = gName.Replace("精英", "");
            float gx = Math.Clamp(gX + 54f, 180f, MathF.Min(WorldWidth, CurrentZoneMaxX) - 96f);
            if (gY < GroundY - 4f)
            {
                for (int pli = 0; pli < OneWayPlatforms.Count; pli++)
                {
                    var pl = OneWayPlatforms[pli];
                    if (MathF.Abs(pl.Y - gY) <= 6f && gX + 20f >= pl.X && gX <= pl.X + pl.W)
                    {
                        gx = Math.Clamp(gx, pl.X + 10f, MathF.Max(pl.X + 10f, pl.X + pl.W - 48f));
                        gY = pl.Y;
                        break;
                    }
                }
            }
            SpawnEnemyAtSurface(prefix + baseMobName, gx, gY, gHp * 1.15f, false, BossKind.None, gVis);
        }
    }

    private EnemyEntity SpawnEnemyAtSurface(string name, float x, float surfaceY, float hp, bool isBoss, BossKind bossKind, MobVisualKind visualKind)
    {
        float effBaseHp = CurrentDifficulty switch
        {
            StageDifficulty.Hell => MathF.Max(hp, isBoss ? 2200f : (name.Contains("精英") || name.Contains("精锐") ? 680f : 480f)),
            StageDifficulty.Hard => MathF.Max(hp, isBoss ? 920f : (name.Contains("精英") || name.Contains("精锐") ? 280f : 190f)),
            _                    => hp
        };
        var e = SpawnEnemy(name, x, effBaseHp, isBoss, bossKind, visualKind);
        e.Pos = new Vec2(x, surfaceY - e.Height);
        return e;
    }

    public EnemyEntity SpawnEnemy(string name, float x, float hp, bool isBoss = false, BossKind bossKind = BossKind.None, MobVisualKind visualKind = MobVisualKind.Slime)
    {
        if (visualKind == MobVisualKind.Slime && name.Contains("蘑菇")) visualKind = MobVisualKind.Mushroom;
        if (isBoss && bossKind == BossKind.None) bossKind = BossKind.MushroomKing;
        int ch = CurrentChapter == 12 ? 3 : Math.Max(1, CurrentChapter);
        int lateCh = Math.Max(0, ch - 6);
        int combatCh = CurrentDifficulty == StageDifficulty.Hell ? Math.Min(11, ch + 4) : ch;
        int combatLate = Math.Max(0, combatCh - 6);
        float bossHpCurve = 1.80f + Math.Max(0, ch - 3) * 0.24f + lateCh * 0.26f;
        float mobHpCurve = 1.45f + lateCh * 0.14f;
        float coopHpMult = Players.Count >= 2 ? (isBoss ? 1.75f : 1.55f) : 1.0f;
        float diffHpMult = CurrentDifficulty switch
        {
            StageDifficulty.Easy => isBoss ? 0.75f : 0.72f,
            StageDifficulty.Hard => isBoss ? 1.65f : 1.55f,
            StageDifficulty.Hell => isBoss ? 2.25f : 1.95f,
            _                    => 1.00f
        };
        float diffAtkMult = CurrentDifficulty switch
        {
            StageDifficulty.Easy => 0.68f,
            StageDifficulty.Hard => 1.32f,
            StageDifficulty.Hell => 1.55f,
            _                    => 1.00f
        };
        float diffDefMult = CurrentDifficulty switch
        {
            StageDifficulty.Easy => 0.80f,
            StageDifficulty.Hard => 1.15f,
            StageDifficulty.Hell => 1.25f,
            _                    => 1.00f
        };
        bool isEliteMob = !isBoss && (name.Contains("精英") || name.Contains("精锐"));
        bool isBosslessFinaleLeader = !isBoss && (CurrentChapter == 3 || CurrentChapter == 8) && CurrentWave >= TotalWaves && name.Contains("精英");
        float eliteHpBoost = isBosslessFinaleLeader ? 1.55f : 1.0f;
        float eliteRewardMult = isEliteMob ? (name.Contains("精锐") && !name.Contains("精英") ? 1.55f : 2.1f) : 1.0f;
        float scaledHp = MathF.Max(12f, MathF.Round(hp * (isBoss ? bossHpCurve : mobHpCurve) * eliteHpBoost * coopHpMult * diffHpMult));
        float baseAtk = isBoss
            ? (24f + combatCh * 7.2f + combatCh * combatCh * 0.82f + combatLate * 13f)
            : (12f + combatCh * 3.3f + combatCh * combatCh * 0.32f + combatLate * 5.2f);
        float baseDef = isBoss ? (26f + combatCh * 5.6f) : (14f + combatCh * 3.4f);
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
            Atk = baseAtk * (Players.Count >= 2 ? 1.12f : 1.0f) * diffAtkMult,
            Def = baseDef * diffDefMult,
            ExpReward = Math.Max(1, (int)MathF.Round((isBoss ? (240f + ch * 85f + ch * ch * 11.8f) : ((22f + ch * 12f + ch * ch * 1.6f) * eliteRewardMult)) * coopExpFactor * expMult)),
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
        _dashTicks[p.PlayerIndex] = 0;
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
            p.Statuses.RemoveAll(s => s.Type is StatusType.Poison or StatusType.Slow or StatusType.Freeze or StatusType.Stun);
            p.HurtRecoilTicks = 0;
            p.InvulnTicks = Math.Max(p.InvulnTicks, p.FusionCastTicks + PlayerEntity.PetFusionLandingGraceTicks);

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
            p.SwapBufferFlag = false;
            bool inActiveSkill = _whirlTicks.GetValueOrDefault(p.PlayerIndex, 0) > 0
                || _dashTicks.GetValueOrDefault(p.PlayerIndex, 0) > 0
                || _earthShatterPhase.GetValueOrDefault(p.PlayerIndex, 0) > 0;
            if (!inActiveSkill && Equipment.TrySwapLoadout(p))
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
            p.InvulnTicks = Math.Max(p.InvulnTicks, 3);
            if (dashT % 4 == 0)
            {
                float thrustLvMult = 1f + (Math.Clamp(p.SkillLevels[2], 1, 5) - 1) * 0.08f;
                float thrustKb = dashT <= 4 ? 6.2f : 3.4f;
                DealMeleeAoe(p, st, p.Pos.X + p.Width * 0.5f + p.Facing * 52, p.Pos.Y + 26, 96, 1.35f * thrustLvMult, knockbackX: thrustKb, launchY: -2.6f, isSkill: true, directionalPush: true);
                VisualEvents.Add(new CombatVisualEvent { Kind = "thrust_spark", X = p.Pos.X + p.Width * 0.5f + p.Facing * 58, Y = p.Pos.Y + 26, Radius = 104, Facing = p.Facing });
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
                DealMeleeAoe(p, st, p.Pos.X + p.Width * 0.5f, p.Pos.Y + p.Height * 0.5f, 136, 0.78f * whirlLvMult, knockbackX: 1.25f, launchY: -2.0f, isSkill: true);
                VisualEvents.Add(new CombatVisualEvent { Kind = "whirl_spark", X = p.Pos.X + p.Width * 0.5f, Y = p.Pos.Y + 28, Radius = 136, Facing = p.Facing });
            }
        }

        // Earth Shatter (大地崩坏) leap -> apex charge hang -> meteoric slam
        int esPhase = _earthShatterPhase.GetValueOrDefault(p.PlayerIndex, 0);
        if (esPhase == 1)
        {
            p.InvulnTicks = Math.Max(p.InvulnTicks, 3);
            if (p.Vel.Y >= -0.8f)
            {
                int hang = _earthShatterHang.GetValueOrDefault(p.PlayerIndex, 8);
                if (hang > 0)
                {
                    _earthShatterHang[p.PlayerIndex] = hang - 1;
                    p.Vel.Y = 0f;
                    p.Vel.X *= 0.5f;
                    if (hang == 8)
                        VisualEvents.Add(new CombatVisualEvent { Kind = "earth_charge", X = p.Pos.X + p.Width * 0.5f, Y = p.Pos.Y + 18, Radius = 68f, Facing = p.Facing });
                }
                else
                {
                    _earthShatterPhase[p.PlayerIndex] = 2;
                    p.Vel.Y = 19.0f;
                }
            }
        }
        else if (esPhase == 2)
        {
            p.InvulnTicks = Math.Max(p.InvulnTicks, 3);
            p.Vel.Y = Math.Max(p.Vel.Y, 19.0f);
            p.Vel.X *= 0.6f;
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

        // Horizontal movement (preserve initial knockback recoil for 8 ticks)
        if (dashT <= 0)
        {
            if (p.HurtRecoilTicks > 16)
            {
                p.Vel.X *= 0.94f;
            }
            else
            {
                float sprintMult = (input.SprintHeld && whirlT <= 0) ? 1.58f : 1.0f;
                float maxSpeed = (p.Class == PlayerClass.Swordsman ? 3.45f : 3.20f) * st.MoveSpeed * (whirlT > 0 ? 0.65f : sprintMult);
                float accel = p.OnGround ? 0.88f : 0.58f;
                if (input.MoveX != 0)
                {
                    float effAccel = (p.Vel.X != 0f && input.MoveX * p.Vel.X < 0f) ? accel * 2.1f : accel;
                    p.Facing = input.MoveX;
                    p.Vel.X = Math.Clamp(p.Vel.X + input.MoveX * effAccel, -maxSpeed, maxSpeed);
                }
                else
                {
                    p.Vel.X *= p.OnGround ? 0.72f : 0.92f;
                    if (MathF.Abs(p.Vel.X) < 0.08f) p.Vel.X = 0f;
                }
            }
        }

        // One-way platform drop-through (S + Jump, honoring JumpBufferTicks and 10-tick single-layer pass)
        bool jumpedThisTick = false;
        if (p.OnGround && input.MoveY > 0 && (input.JumpPressed || p.JumpBufferTicks > 0) && p.Pos.Y + p.Height < GroundY - 4f)
        {
            p.IgnoreOneWayTicks = 10;
            p.Vel.Y = MathF.Max(p.Vel.Y, 3.2f);
            p.OnGround = false;
            p.CoyoteTicks = 0;
            p.JumpBufferTicks = 0;
        }
        else if (p.JumpBufferTicks > 0 && (p.CoyoteTicks > 0 || p.JumpsLeft > 0))
        {
            bool groundJump = p.CoyoteTicks > 0;
            p.Vel.Y = groundJump ? (p.Class == PlayerClass.Swordsman ? -11.0f : -10.8f) : (maxJumps >= 3 ? -9.9f : -9.6f);
            if (groundJump) p.JumpsLeft = maxJumps - 1; else p.JumpsLeft--;
            p.CoyoteTicks = 0;
            p.JumpBufferTicks = 0;
            p.OnGround = false;
            jumpedThisTick = true;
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

        if (!jumpedThisTick && !input.JumpHeld && p.Vel.Y < -3.2f && _earthShatterPhase.GetValueOrDefault(p.PlayerIndex, 0) == 0)
            p.Vel.Y *= 0.80f;

        // Gravity & platform collision (smooth apex hang-time + snappy fall; Whirlwind keeps buoyant gravity so jumping arcs naturally instead of flying to sky ceiling)
        float prevBottom = p.Pos.Y + p.Height;
        if (dashT <= 0)
        {
            float baseGrav = p.Class == PlayerClass.Swordsman ? 0.42f : 0.40f;
            float grav;
            if (MathF.Abs(p.Vel.Y) <= 2.2f) grav = 0.26f; // airy apex hang-time
            else if (p.Vel.Y > 2.2f) grav = (p.JumpsLeft >= 1) ? 0.37f : 0.44f;
            else grav = baseGrav;
            float whirlGravScale = whirlT > 0 ? 0.88f : 1.0f;
            float maxFall = whirlT > 0 ? 8.6f : 10.4f;
            p.Vel.Y = Math.Min(maxFall, p.Vel.Y + grav * whirlGravScale);
        }
        float maxMoveX = MathF.Min(WorldWidth, CurrentZoneMaxX) - p.Width - 16f;
        p.Pos.X = Math.Clamp(p.Pos.X + p.Vel.X, 16f, maxMoveX);
        p.Pos.Y = MathF.Max(24f, p.Pos.Y + p.Vel.Y);
        p.OnGround = false;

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
            float cx = p.Pos.X + p.Width * 0.5f;
            float cy = p.Pos.Y + p.Height;
            float esLvMult = 1f + (Math.Clamp(p.SkillLevels[3], 1, 5) - 1) * 0.14f;
            int esHits = DealMeleeAoe(p, st, cx, cy - 24f, 335f, 4.45f * esLvMult, knockbackX: 9.5f, launchY: -10.5f, stunTicks: 60, isSkill: true, hitstopTicks: 3);
            if (esHits > 0) p.HitstopTicks = Math.Max(p.HitstopTicks, 3);
            VisualEvents.Add(new CombatVisualEvent { Kind = "earth_shatter", X = cx, Y = cy, Radius = 335f, Facing = p.Facing });
        }

        p.State = !p.OnGround ? (p.Vel.Y < 0 ? HfState.Jump : HfState.Fall) : (MathF.Abs(p.Vel.X) > 0.3f ? HfState.Run : HfState.Idle);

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

        // Basic Attack (J) with 8-tick ComboBufferTicks for crisp combo chaining (blocked while actively spinning/dashing/slamming)
        bool skillActionActive = _whirlTicks.GetValueOrDefault(p.PlayerIndex, 0) > 0
            || _dashTicks.GetValueOrDefault(p.PlayerIndex, 0) > 0
            || _earthShatterPhase.GetValueOrDefault(p.PlayerIndex, 0) > 0;
        int comboIdle = _comboIdleTicks.GetValueOrDefault(p.PlayerIndex, 0) + 1;
        if (comboIdle >= 42) _comboStep[p.PlayerIndex] = 0;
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
            bool isDualBlades = p.Class == PlayerClass.Swordsman && mainWeapon?.Category == WeaponCategory.DualBlades;
            bool isDagger = p.Class == PlayerClass.Swordsman && mainWeapon?.Category == WeaponCategory.Dagger;
            bool isAxe = p.Class == PlayerClass.Swordsman && mainWeapon?.Category == WeaponCategory.Axe;
            bool isGreatsword = p.Class == PlayerClass.Swordsman && lo.IsTwoHanded && !isDualBlades;
            float baseSwingTicks = isDagger ? 16f : (isDualBlades ? 17f : (isAxe ? 23f : 21f));
            int cd = Math.Max(6, (int)MathF.Round(baseSwingTicks / st.AttackSpeed));
            _attackCd[p.PlayerIndex] = cd;
            _lastAttackMaxCd[p.PlayerIndex] = cd;
            _comboIdleTicks[p.PlayerIndex] = 0;
            p.ComboBufferTicks = 0;
            int step = _comboStep.GetValueOrDefault(p.PlayerIndex, 0);
            int comboLen = isDualBlades ? 4 : (lo.IsTwoHanded ? 2 : 3);
            _comboStep[p.PlayerIndex] = (step + 1) % comboLen;
            p.State = HfState.Attack;

            bool isRunAttack = input.SprintHeld && p.OnGround && MathF.Abs(p.Vel.X) >= 2.8f;
            bool dragonFused = p.IsPetFused && p.FusionPetLineId == "frost_dragon";
            bool tigerFused = p.IsPetFused && p.FusionPetLineId == "flame_tiger";
            float reachScale = dragonFused ? 1.14f : 1.0f;
            string normalSlashKind = dragonFused ? "fusion_frost_slash" : (tigerFused ? "fusion_tiger_slash" : "slash");
            if (p.Class == PlayerClass.Swordsman)
            {
                if (isRunAttack)
                {
                    p.Vel.X = p.Facing * 11.2f;
                    int runCd = Math.Max(14, cd + 4);
                    _attackCd[p.PlayerIndex] = runCd;
                    _lastAttackMaxCd[p.PlayerIndex] = runCd;
                    float reach = (isGreatsword ? 114f : (isDualBlades ? 90f : 86f)) * reachScale;
                    CopyStats(st, _scratchStats);
                    if (isDualBlades) _scratchStats.LifeSteal = Math.Min(0.30f, _scratchStats.LifeSteal + 0.025f);
                    int hits = DealMeleeAoe(p, _scratchStats, p.Pos.X + p.Width * 0.5f + p.Facing * (reach * 0.58f), p.Pos.Y + 24, reach * 0.72f, isGreatsword ? 1.35f : 1.15f, knockbackX: 8.5f, launchY: -4.8f, directionalPush: true, hitstopTicks: 2);
                    if (hits > 0) { p.HitstopTicks = Math.Max(p.HitstopTicks, 2); p.Mp = MathF.Min(p.MaxMp, p.Mp + 2.4f); }
                    VisualEvents.Add(new CombatVisualEvent { Kind = "run_attack", X = p.Pos.X + p.Width * 0.5f + p.Facing * 34, Y = p.Pos.Y + 24, Radius = reach * 0.75f, Facing = p.Facing });
                    if (dragonFused || tigerFused)
                        VisualEvents.Add(new CombatVisualEvent { Kind = normalSlashKind, X = p.Pos.X + p.Width * 0.5f + p.Facing * 34, Y = p.Pos.Y + 24, Radius = reach * 0.72f, Facing = p.Facing });
                }
                else if (isDualBlades)
                {
                    float reach = 82f * reachScale;
                    float mult = step switch { 0 => 0.68f, 1 => 0.70f, 2 => 0.78f, _ => 1.08f };
                    float kb = step == 3 ? 4.8f : 1.6f;
                    CopyStats(st, _scratchStats);
                    _scratchStats.LifeSteal = Math.Min(0.30f, _scratchStats.LifeSteal + 0.025f);
                    int hits = DealMeleeAoe(p, _scratchStats, p.Pos.X + p.Width * 0.5f + p.Facing * (reach * 0.55f), p.Pos.Y + 26, reach * 0.68f, mult, knockbackX: kb, directionalPush: true, hitstopTicks: step == 3 ? 1 : 0);
                    if (hits > 0)
                    {
                        if (step == 3) p.HitstopTicks = Math.Max(p.HitstopTicks, 1);
                        p.Mp = MathF.Min(p.MaxMp, p.Mp + 1.8f);
                    }
                    VisualEvents.Add(new CombatVisualEvent { Kind = normalSlashKind, X = p.Pos.X + p.Width * 0.5f + p.Facing * 28, Y = p.Pos.Y + 24, Radius = reach * 0.68f, Facing = p.Facing });
                }
                else if (isGreatsword)
                {
                    float reach = (isAxe ? 108f : 104f) * reachScale;
                    float mult = step == 1 ? (isAxe ? 1.46f : 1.38f) : (isAxe ? 1.16f : 1.10f);
                    int hits = DealMeleeAoe(p, st, p.Pos.X + p.Width * 0.5f + p.Facing * (reach * 0.56f), p.Pos.Y + 26, reach * 0.68f, mult, knockbackX: step == 1 ? (isAxe ? 7.6f : 6.6f) : 3.4f, directionalPush: true, hitstopTicks: 2);
                    if (hits > 0) { p.HitstopTicks = Math.Max(p.HitstopTicks, 2); p.Mp = MathF.Min(p.MaxMp, p.Mp + 2.6f); }
                    VisualEvents.Add(new CombatVisualEvent { Kind = step == 1 ? "heavy_slash" : normalSlashKind, X = p.Pos.X + p.Width * 0.5f + p.Facing * 32, Y = p.Pos.Y + 24, Radius = reach * 0.74f, Facing = p.Facing });
                    if (step == 1 && (dragonFused || tigerFused))
                        VisualEvents.Add(new CombatVisualEvent { Kind = normalSlashKind, X = p.Pos.X + p.Width * 0.5f + p.Facing * 34, Y = p.Pos.Y + 24, Radius = reach * 0.74f, Facing = p.Facing });
                }
                else
                {
                    float reach = (isDagger ? 70f : 78f) * reachScale;
                    float mult = step == 2 ? (isDagger ? 1.26f : 1.22f) : (step == 1 ? 0.94f : 0.88f);
                    float kb = step == 2 ? (isDagger ? 3.8f : 5.0f) : (isDagger ? 1.5f : 2.2f);
                    CopyStats(st, _scratchStats);
                    if (isDagger && step == 2) _scratchStats.CritRate = Math.Min(0.85f, _scratchStats.CritRate + 0.08f);
                    int hits = DealMeleeAoe(p, _scratchStats, p.Pos.X + p.Width * 0.5f + p.Facing * (reach * 0.55f), p.Pos.Y + 26, reach * 0.65f, mult, knockbackX: kb, directionalPush: true, hitstopTicks: step == 2 ? 2 : 1);
                    if (hits > 0) { p.HitstopTicks = Math.Max(p.HitstopTicks, step == 2 ? 2 : 1); p.Mp = MathF.Min(p.MaxMp, p.Mp + 2.2f); }
                    VisualEvents.Add(new CombatVisualEvent { Kind = normalSlashKind, X = p.Pos.X + p.Width * 0.5f + p.Facing * 28, Y = p.Pos.Y + 24, Radius = reach * 0.66f, Facing = p.Facing });
                }
            }
            else
            {
                bool isScythe = mainWeapon?.Category == WeaponCategory.Scythe;
                string? fusionProjStyle = dragonFused ? "fusion_frost_wheel" : (tigerFused ? "fusion_tiger_wheel" : null);
                int pierceBonus = (dragonFused || tigerFused) ? 1 : 0;
                if (isRunAttack)
                {
                    p.Vel.X = p.Facing * 8.4f;
                    int runCd = Math.Max(14, cd + 3);
                    _attackCd[p.PlayerIndex] = runCd;
                    _lastAttackMaxCd[p.PlayerIndex] = runCd;
                    Projectiles.Add(new ProjectileEntity
                    {
                        Active = true,
                        OwnerPlayerIndex = p.PlayerIndex,
                        IsMagical = true,
                        IsPiercing = true,
                        PierceLeft = 3 + pierceBonus,
                        Pos = new Vec2(p.Pos.X + p.Width * 0.5f + p.Facing * 12, p.Pos.Y + 24),
                        Vel = new Vec2(p.Facing * 16.5f, 0f),
                        Radius = fusionProjStyle != null ? 18f : 16f,
                        DamageMult = 1.22f,
                        Style = fusionProjStyle ?? (isScythe ? "scythe_wave" : "staff_orb")
                    });
                    VisualEvents.Add(new CombatVisualEvent { Kind = "run_attack", X = p.Pos.X + p.Width * 0.5f + p.Facing * 24, Y = p.Pos.Y + 24, Radius = 58f, Facing = p.Facing });
                }
                else
                {
                    float projSpd = lo.IsTwoHanded ? (isScythe ? 14.5f : 13.5f) : 16.0f;
                    float projRad = lo.IsTwoHanded ? (isScythe ? 19f : 20f) : 13f;
                    if (fusionProjStyle != null) projRad = MathF.Max(projRad, 17f);
                    float projMult = lo.IsTwoHanded ? (isScythe ? 1.16f : 1.22f) : 0.82f;
                    float spawnX = p.Pos.X + p.Width * 0.5f + p.Facing * 10f;
                    float spawnY = p.Pos.Y + 24f;
                    float aimVelY = 0f;
                    float bestAimDist = 380f;
                    for (int ei = 0; ei < Enemies.Count; ei++)
                    {
                        var em = Enemies[ei];
                        if (em.Dead) continue;
                        float edx = (em.Hurtbox.Center.X - spawnX) * p.Facing;
                        float edy = em.Hurtbox.Center.Y - spawnY;
                        if (edx > 28f && edx < bestAimDist && MathF.Abs(edy) <= 215f)
                        {
                            bestAimDist = edx;
                            float tTicks = MathF.Max(1f, edx / projSpd);
                            aimVelY = Math.Clamp(edy / tTicks, -7.5f, 7.5f);
                        }
                    }
                    int basePierce = lo.IsTwoHanded ? (isScythe ? 2 : 3) : 1;
                    Projectiles.Add(new ProjectileEntity
                    {
                        Active = true,
                        OwnerPlayerIndex = p.PlayerIndex,
                        IsMagical = true,
                        IsPiercing = lo.IsTwoHanded || pierceBonus > 0,
                        PierceLeft = basePierce + pierceBonus,
                        Pos = new Vec2(spawnX, spawnY),
                        Vel = new Vec2(p.Facing * projSpd, aimVelY),
                        Radius = projRad,
                        DamageMult = projMult,
                        Style = fusionProjStyle ?? (isScythe ? "scythe_wave" : (lo.IsTwoHanded ? "staff_orb" : "arcane"))
                    });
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
            bool channeling = _earthShatterPhase.GetValueOrDefault(p.PlayerIndex, 0) > 0;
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
        target.Statuses.RemoveAll(s => s.Type is StatusType.Poison or StatusType.Slow or StatusType.Freeze or StatusType.Stun);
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
                return true;
            default:
                return true;
        }
    }

    public static int GetBaseSkillCooldown(PlayerClass cls, int idx)
    {
        int[] cds = cls == PlayerClass.Mage ? new[] { 135, 210, 180, 180 } : new[] { 150, 240, 190, 330 };
        return cds[Math.Clamp(idx, 0, 3)];
    }

    public static float GetSkillMpCost(PlayerClass cls, int idx)
    {
        float[] costs = cls == PlayerClass.Mage ? new[] { 18f, 25f, 14f, 28f } : new[] { 16f, 22f, 18f, 32f };
        return costs[Math.Clamp(idx, 0, 3)];
    }

    public (bool Ok, string Message) UpgradeSkill(int playerIndex, int skillIdx)
    {
        if (playerIndex < 0 || playerIndex >= Players.Count) return (false, "角色不存在");
        if (skillIdx < 0 || skillIdx >= 4) return (false, "无效技能槽位");
        var p = Players[playerIndex];
        if (p.SkillPoints <= 0) return (false, "技能点不足（角色升级可获得技能点）");
        if (p.SkillLevels[skillIdx] >= 5) return (false, "该技能已达满级 Lv.5");
        p.SkillPoints--;
        p.SkillLevels[skillIdx]++;
        string[] names = p.Class == PlayerClass.Mage
            ? new[] { "地突", "豪火柱", "闪现·法盾", "星轮" }
            : new[] { "重斩", "旋风斩·狂暴", "突刺", "大地崩坏" };
        VisualEvents.Add(new CombatVisualEvent { Kind = "levelup", X = p.Pos.X + 16, Y = p.Pos.Y - 26, Text = $"{names[skillIdx]} Lv.{p.SkillLevels[skillIdx]}" });
        return (true, $"{playerIndex + 1}P【{names[skillIdx]}】升至 Lv.{p.SkillLevels[skillIdx]}（余 {p.SkillPoints} 技能点）");
    }

    private static void ApplyStatus(List<StatusEffectInstance> list, StatusType type, int ticks, float magnitude = 0f, int interval = 30, int sourcePlayerIndex = 0)
    {
        var existing = list.FirstOrDefault(s => s.Type == type && (type != StatusType.Burn || !s.IsTigerBurn));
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
        float mpCost = GetSkillMpCost(p.Class, idx);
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
                VisualEvents.Add(new CombatVisualEvent { Kind = "miss", X = p.Pos.X + p.Width * 0.5f, Y = p.Pos.Y - 18f, Text = "前方边界受阻" });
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
            var offIt = SharedInventory.FirstOrDefault(x => x.Uuid == lo.LeftHandUuid);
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
            if (!p.OnGround && slot != 3) p.Vel.Y = MathF.Min(p.Vel.Y, -1.2f);
            if (slot == 1) // 地突 (空中跳跃释放时以当前跳跃高度为基准释放！)
            {
                for (int k = 0; k < 4; k++)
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
                        CritSnapshot = st.CritRate
                    });
                }
            }
            else if (slot == 2) // 豪火柱 (空中跳跃释放时以当前跳跃高度为基准释放！)
            {
                float cx = p.Pos.X + p.Width * 0.5f;
                float[] offsets = { -110f, -54f, 54f, 110f };
                foreach (var off in offsets)
                {
                    float px = Math.Clamp(cx + off, 40f, MathF.Min(WorldWidth, CurrentZoneMaxX) - 40f);
                    float pillarY = GetSurfaceYBelow(px, castFootY);
                    VisualEvents.Add(new CombatVisualEvent { Kind = "fire_pillar", X = px, Y = pillarY, Radius = 62f, Facing = off >= 0 ? 1 : -1 });
                    FirePillars.Add(new FirePillarHazard
                    {
                        X = px,
                        Y = pillarY,
                        CenterX = cx,
                        TicksLeft = 27,
                        OwnerPlayerIndex = p.PlayerIndex,
                        MagSnapshot = st.Mag * lvMult,
                        CritSnapshot = st.CritRate
                    });
                }
                foreach (var e in Enemies)
                {
                    if (e.Dead || e.InvulnTicks > 0) continue;
                    float dx = e.Hurtbox.Center.X - cx;
                    if (MathF.Abs(dx) <= 172f && MathF.Abs(e.Hurtbox.Center.Y - p.Hurtbox.Center.Y) <= 145f)
                    {
                        ApplyDamageToEnemy(p, st, e, true, 0.98f * lvMult, isSkill: true);
                        ApplyStatus(e.Statuses, StatusType.Burn, 180, MathF.Max(6f, st.Mag * 0.22f * lvMult), 30, p.PlayerIndex);
                        if (!e.SuperArmor)
                        {
                            e.Vel.X = (dx >= 0 ? 1f : -1f) * 7.2f;
                            e.Vel.Y = -4.2f;
                        }
                    }
                }
            }
            else if (slot == 3) // 闪现 (Instant warp blink + streak + invuln; honors held directional key & refunds if blocked by wall!)
            {
                int blinkDir = p.LastMoveInputX != 0 ? (p.LastMoveInputX > 0 ? 1 : -1) : (p.Facing >= 0 ? 1 : -1);
                float blinkMaxX = MathF.Min(WorldWidth, CurrentZoneMaxX) - p.Width - 16f;
                float destX = Math.Clamp(p.Pos.X + blinkDir * 230f, 16f, MathF.Max(16f, blinkMaxX));
                if (MathF.Abs(destX - p.Pos.X) < 16f)
                {
                    p.Mp = MathF.Min(p.MaxMp, p.Mp + mpCost);
                    p.SkillCooldowns[idx] = 0;
                    p.State = p.OnGround ? HfState.Idle : HfState.Fall;
                    VisualEvents.Add(new CombatVisualEvent { Kind = "miss", X = p.Pos.X + p.Width * 0.5f, Y = p.Pos.Y - 18f, Text = "前方边界受阻" });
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
                    float shieldAmt = MathF.Min(st.MaxHp * 0.55f, st.MaxMp * (0.24f + 0.04f * skLv));
                    p.ManaShieldPool = MathF.Max(p.ManaShieldPool, shieldAmt);
                    _manaShieldTicks[p.PlayerIndex] = 150;
                    VisualEvents.Add(new CombatVisualEvent { Kind = "heal", X = newX, Y = p.Pos.Y - 18f, Text = $"法力护盾+{(int)shieldAmt}" });
                }
                VisualEvents.Add(new CombatVisualEvent { Kind = "blink", X = oldX, Y = cy, Radius = 50f, Facing = p.Facing });
                VisualEvents.Add(new CombatVisualEvent { Kind = "blink", X = newX, Y = cy, Radius = 60f, Facing = p.Facing });
            }
            else if (slot == 4) // 星轮 (Star-wheel summon circle + homing star wheels)
            {
                VisualEvents.Add(new CombatVisualEvent { Kind = "star_summon", X = p.Pos.X + p.Width * 0.5f, Y = p.Pos.Y + p.Height * 0.5f, Radius = 76f, Facing = p.Facing });
                Orbs.SpawnOrbs(p, Math.Clamp(p.SkillLevels[3], 1, 5), lo.IsTwoHanded, st.Mag, st.CritRate);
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
                float hx = p.Pos.X + p.Width * 0.5f + p.Facing * 86f;
                float hy = p.Pos.Y + 26f;
                int hits = DealMeleeAoe(p, st, hx, hy, 134f, 2.25f * lvMult, knockbackX: 7.5f, launchY: -7.2f, stunTicks: 48, isSkill: true, directionalPush: true, hitstopTicks: 2);
                if (hits > 0) p.HitstopTicks = Math.Max(p.HitstopTicks, 2);
                VisualEvents.Add(new CombatVisualEvent { Kind = "heavy_slash", X = hx, Y = hy, Radius = 134f, Facing = p.Facing });
            }
            else if (slot == 2) // 旋风斩 (每级稳定+1段命中 + 期间霸体防击飞与25%减伤 + 激活狂暴战意)
            {
                _dashTicks[p.PlayerIndex] = 0;
                _earthShatterPhase[p.PlayerIndex] = 0;
                _earthShatterHang[p.PlayerIndex] = 0;
                _whirlTicks[p.PlayerIndex] = 42 + skLv * 6;
                if (!p.OnGround) p.Vel.Y = 0f;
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
            else if (slot == 4) // 大地崩坏 (震荡波 + 眩晕 + 狂暴战意)
            {
                _whirlTicks[p.PlayerIndex] = 0;
                _dashTicks[p.PlayerIndex] = 0;
                ApplyStatus(p.Statuses, StatusType.Berserk, 165 + skLv * 15);
                if (!p.OnGround)
                {
                    // 空中释放直接进入极速下砸阶段，落地时引爆震荡波
                    _earthShatterPhase[p.PlayerIndex] = 2;
                    _earthShatterHang[p.PlayerIndex] = 0;
                    p.Vel.Y = 19.0f;
                }
                else
                {
                    p.Vel.Y = -12.5f;
                    p.Vel.X = p.LastMoveInputX != 0 ? p.LastMoveInputX * 4.4f : p.Facing * 3.4f;
                    p.OnGround = false;
                    _earthShatterPhase[p.PlayerIndex] = 1;
                    _earthShatterHang[p.PlayerIndex] = 8;
                }
            }
        }
    }

    private int DealMeleeAoe(PlayerEntity p, StatBlock st, float cx, float cy, float radius, float mult, float knockbackX = 4.5f, float launchY = 0f, int stunTicks = 0, bool isSkill = false, bool directionalPush = false, int hitstopTicks = 0)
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
                ApplyDamageToEnemy(p, st, e, false, mult, isSkill: isSkill);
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

    public void ApplyDamageToEnemy(PlayerEntity caster, StatBlock atkStats, EnemyEntity target, bool isMagical, float mult, bool isSkill = false, bool isProc = false)
    {
        _enemyDefScratch.Def = target.Def;
        _enemyDefScratch.Eva = 0f;
        var defStats = _enemyDefScratch;
        float dummyShield = 0f;
        float casterHpRef = caster.State == HfState.Dead ? 0f : caster.Hp;
        float effectiveMult = target.ArmorBreakTicks > 0 ? mult * 1.35f : mult;
        // 赤焰华虎专属灼烧减抗：处于虎焰灼烧中的敌人受到老虎主人的角色本体攻击（普攻/技能/法球）时，抵抗力 -30%（即承受 1.30x 伤害）！
        bool isHeroAttack = !isProc || isSkill;
        bool hasOwnerTigerBurn = target.HasTigerBurnFrom(caster.PlayerIndex);
        float elementResistMult = (isHeroAttack && hasOwnerTigerBurn) ? 1.30f : 1.0f;
        var effAtkStats = atkStats;
        if (atkStats.LifeSteal > 0f && caster.EquipLifeStealIcdTicks > 0)
        {
            CopyStats(atkStats, _scratchStats);
            _scratchStats.LifeSteal = 0f;
            effAtkStats = _scratchStats;
        }
        var res = Combat.ResolveHit(effAtkStats, defStats, isMagical, effectiveMult, elementResistMult, false, ref dummyShield, ref target.Hp, ref casterHpRef, caster.MaxHp);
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
            float atkOriginX = (isProc && !isSkill && caster.ActiveSpirit != null && caster.ActiveSpirit.DownedTicks <= 0)
                ? caster.ActiveSpirit.Pos.X
                : caster.Hurtbox.Center.X;
            float hitDir = target.Hurtbox.Center.X >= atkOriginX ? 1f : -1f;
            target.HurtDir = hitDir >= 0f ? 1 : -1;
            int recoilDur = target.IsBoss ? (target.ArmorBreakTicks > 0 ? 22 : 14) : (mult >= 1.35f ? 20 : 16);
            target.HurtRecoilTicks = Math.Max(target.HurtRecoilTicks, recoilDur);
            if (!target.SuperArmor)
            {
                float kb = mult >= 1.35f ? 5.8f : 3.2f;
                target.Vel.X = hitDir * kb;
                float surfY = GetSurfaceYBelow(target.Hurtbox.Center.X, target.Pos.Y + target.Height);
                if (target.Pos.Y + target.Height >= surfY - 3f) target.Vel.Y = MathF.Min(target.Vel.Y, mult >= 1.35f ? -3.8f : -2.4f);
                target.HitstunTicks = Math.Max(target.HitstunTicks, mult >= 1.35f ? 18 : 13);
                target.MobAttackWindupTicks = 0;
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
            if (target.IsBoss && target.SuperArmor && target.ArmorBreakTicks <= 0 && isSkill && mult >= 0.60f && !target.Dead)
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
                            Projectiles.RemoveAll(pr => pr.IsEnemy && pr.WindupHoldTicks > 0);
                        }
                        target.BossPostCastHoldTicks = 0;
                        if (target.BossChannelTicks > 0)
                        {
                            target.BossChannelTicks = 0;
                            target.BossSkillCdTicks = Math.Max(target.BossSkillCdTicks, 135);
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
                caster.HitstopTicks = Math.Max(caster.HitstopTicks, hs);
                if (!target.Dead) target.HitstopTicks = Math.Max(target.HitstopTicks, hs);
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
            CheckAndArmProcIcd(caster.PlayerIndex, "set_beast_sovereign", 15))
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
            var st = StatAggregator.Compute(pl);
            pl.MaxHp = pl.Hp = st.MaxHp;
            pl.MaxMp = pl.Mp = st.MaxMp;
            string lvBonusText = needsSkillPoint ? "+1技能点" : "巅峰精通·攻魔防血提升+35灵能";
            VisualEvents.Add(new CombatVisualEvent { Kind = "levelup", X = pl.Pos.X + 16, Y = pl.Pos.Y - 24, Text = $"LEVEL UP! Lv.{pl.Level} ({lvBonusText})" });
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
                Projectiles.RemoveAll(pr => pr.IsEnemy);
                Meteors.RemoveAll(mt => mt.OwnerPlayerIndex < 0);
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
        }
        else if (Rng.Chance(EffectiveDropChance(0.20f)))
        {
            Loots.Add(new LootDrop
            {
                Id = _nextLootId++,
                Pos = target.Hurtbox.Center,
                Vel = new Vec2(Rng.Range(-3.0f, 3.0f), Rng.Range(-8.2f, -6.0f)),
                Kind = crystalKind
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

        // 3b. Specific Chapter Boss Pet Acquisition (50% base chance multiplied by stage difficulty drop rate!)
        if (target.IsBoss && CurrentChapter >= 1)
        {
            var petSpec = PetCatalog.ForChapterBoss(CurrentChapter);
            if (petSpec != null && Rng.Chance(EffectiveDropChance(BossPetDropChance)))
            {
                TryUnlockSharedSpirit(petSpec.LineId, emitBanner: true);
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
        if (CurrentDifficulty == StageDifficulty.Hard) roll = MathF.Max(0f, roll - 0.10f); // 困难难度整体提高高稀有度命中权重
        else if (CurrentDifficulty == StageDifficulty.Easy) roll = MathF.Min(0.999f, roll + 0.06f);
        int effCh = chapter == 12 ? 3 : chapter;
        if (NightmareMode) effCh = Math.Clamp(Math.Max(effCh + 5, 8), 1, 11);
        Rarity rarity;
        if (NightmareMode)
        {
            rarity = isBoss
                ? (roll < (effCh >= 9 ? 0.64f : 0.38f) ? Rarity.Legend : Rarity.Epic)
                : (roll < (effCh >= 9 ? 0.26f : 0.12f) ? Rarity.Legend : (roll < 0.62f ? Rarity.Epic : Rarity.Rare));
        }
        else if (effCh <= 2)
        {
            rarity = isBoss
                ? (roll < 0.20f ? Rarity.Rare : Rarity.Uncommon)
                : (roll < 0.12f ? Rarity.Rare : roll < 0.48f ? Rarity.Uncommon : Rarity.Common);
        }
        else if (effCh <= 5)
        {
            rarity = isBoss
                ? (roll < 0.35f ? Rarity.Epic : Rarity.Rare)
                : (roll < 0.08f ? Rarity.Epic : roll < 0.38f ? Rarity.Rare : roll < 0.78f ? Rarity.Uncommon : Rarity.Common);
        }
        else if (effCh <= 8)
        {
            rarity = isBoss
                ? (roll < 0.18f ? Rarity.Legend : roll < 0.78f ? Rarity.Epic : Rarity.Rare)
                : (roll < 0.04f ? Rarity.Legend : roll < 0.24f ? Rarity.Epic : roll < 0.65f ? Rarity.Rare : Rarity.Uncommon);
        }
        else
        {
            rarity = isBoss
                ? (roll < 0.42f ? Rarity.Legend : Rarity.Epic)
                : (roll < 0.12f ? Rarity.Legend : roll < 0.48f ? Rarity.Epic : roll < 0.84f ? Rarity.Rare : Rarity.Uncommon);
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
            dropClass = p1Class;
        }
        else if (Players.Count >= 2 && Players[0].Class != Players[1].Class)
        {
            dropClass = Rng.Chance(0.50f) ? PlayerClass.Swordsman : PlayerClass.Mage;
        }
        else
        {
            dropClass = Rng.Chance(0.80f) ? p1Class : (p1Class == PlayerClass.Swordsman ? PlayerClass.Mage : PlayerClass.Swordsman);
        }

        float slotRoll = Rng.NextFloat();
        if (slotRoll < 0.44f)
        {
            // 全11类武器完整进入世界掉落池（剑士：剑/巨剑/双刃/匕首/战斧 + 盾/旗；法师：短杖/长杖/魔镰 + 法典/法珠/旗）
            WeaponCategory cat;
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
            // 4 大显性防具（重甲/轻甲/布甲 + 史诗以上有 45% 概率带 5 大流派套装）
            EquipSlot[] slots = { EquipSlot.Helmet, EquipSlot.Armor, EquipSlot.Cape, EquipSlot.Boots };
            var slot = slots[Rng.RangeInt(0, slots.Length)];
            ArmorClass ac = Rng.Chance(0.34f) ? ArmorClass.Light : (dropClass == PlayerClass.Swordsman ? ArmorClass.Heavy : ArmorClass.Cloth);
            string? setId = null;
            if (EquipmentCatalog.GetRarityRank(rarity) >= 3 && Rng.Chance(0.45f))
            {
                if (ac == ArmorClass.Heavy) setId = "sky_knight";
                else if (ac == ArmorClass.Light) setId = Rng.Chance(0.5f) ? "beast_sovereign" : (dropClass == PlayerClass.Swordsman ? "blood_shadow" : "beast_sovereign");
                else setId = Rng.Chance(0.5f) ? "blazing_mage" : "frost_mystic";
            }
            return EquipmentCatalog.CreateArmor(slot, ac, rarity, effCh, Rng, setId);
        }
        else
        {
            // 3 大隐性饰品（戒指 / 项链 / Boss 专属护符勋章）
            EquipSlot accSlot = isBoss && Rng.Chance(0.55f)
                ? EquipSlot.Talisman
                : (Rng.Chance(0.50f) ? EquipSlot.Ring : EquipSlot.Necklace);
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
        ApplyDamageToEnemy(caster, _scratchStats, target, true, orb.DamageMult, isSkill: true, isProc: !orb.AllowGearProc);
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
        string hitKind = orb.FusionTheme == 1 ? "star_nova" : (orb.FusionTheme == 2 ? "tiger_claw_burst" : "star_hit");
        VisualEvents.Add(new CombatVisualEvent { Kind = hitKind, X = target.Hurtbox.Center.X, Y = target.Hurtbox.Center.Y, Radius = 40f, Facing = 1 });
    }

    private void StepProjectiles()
    {
        for (int i = Projectiles.Count - 1; i >= 0; i--)
        {
            var pr = Projectiles[i];
            if (!pr.Active) { Projectiles.RemoveAt(i); continue; }
            if (pr.WindupHoldTicks > 0) { pr.WindupHoldTicks--; continue; }
            pr.LifeTicks--;
            if (pr.Style == "boss_spore") pr.Vel.Y += 0.055f;
            else if (pr.Style == "boss_boulder") pr.Vel.Y += 0.075f;
            else if (pr.Style == "boss_venom") pr.Vel.Y += 0.12f;
            if (pr.IsEnemy && pr.Homing)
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
            pr.TravelledDist += MathF.Abs(pr.Vel.X);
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
                                float carriedX = Math.Clamp(pr.Pos.X + dir * 26f - e.Width * 0.5f, 40f, maxEdge - e.Width);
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
                    Projectiles.RemoveAt(i);
                }
                continue;
            }
            float projSurfY = GroundY;
            bool enemyHitGround = false;
            if (pr.IsEnemy && !pr.Homing && pr.Vel.Y > 0.02f)
            {
                projSurfY = GetSurfaceYBelow(pr.Pos.X, prevProjY);
                if (pr.Pos.Y + pr.Radius >= projSurfY)
                    enemyHitGround = true;
            }
            if (enemyHitGround || pr.LifeTicks <= 0 || pr.Pos.X < 0 || pr.Pos.X > WorldWidth)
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
                Projectiles.RemoveAt(i);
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
                else if (pr.Style == "scythe_wave") st.Mag += st.Atk * 0.5f;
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
                        ApplyDamageToEnemy(caster, st, e, pr.IsMagical, pr.DamageMult, isProc: isPetProj);
                        if (!isPetProj && pr.Style is "arcane" or "staff_orb" or "scythe_wave" or "fusion_frost_wheel" or "fusion_tiger_wheel")
                            caster.Mp = MathF.Min(caster.MaxMp, caster.Mp + (pr.HitIds.Count == 1 ? 1.8f : 0.9f));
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
                        if (pr.PierceLeft <= 0) { Projectiles.RemoveAt(i); break; }
                    }
                }
            }
            else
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
                        Projectiles.RemoveAt(i);
                        break;
                    }
                }
            }
        }
    }

    private bool HasDragonChargeStaff(PlayerEntity p)
    {
        if (p.Class != PlayerClass.Mage) return false;
        var lo = p.Loadouts[Math.Clamp(p.ActiveLoadoutIndex, 0, p.Loadouts.Length - 1)];
        string? wUuid = lo.IsTwoHanded ? lo.TwoHandUuid : lo.RightHandUuid;
        if (string.IsNullOrEmpty(wUuid)) return false;
        var w = SharedInventory.FirstOrDefault(x => x.Uuid == wUuid) ?? p.Inventory.FirstOrDefault(x => x.Uuid == wUuid);
        return w != null && (w.GodPassiveId == "dragon_charge_rush" || w.Name.Contains("苍龙"));
    }

    private void SpawnDragonHeadRush(PlayerEntity p, StatBlock st, bool isFullCharge)
    {
        float dir = p.Facing >= 0 ? 1f : -1f;
        float cx = p.Pos.X + p.Width * 0.5f + dir * 48f;
        float cy = p.Pos.Y + p.Height * 0.44f;
        var lo = p.Loadouts[Math.Clamp(p.ActiveLoadoutIndex, 0, p.Loadouts.Length - 1)];
        string? wUuid = lo.IsTwoHanded ? lo.TwoHandUuid : lo.RightHandUuid;
        var w = !string.IsNullOrEmpty(wUuid)
            ? (FindSharedItemByUuid(wUuid) ?? p.Inventory.FirstOrDefault(x => x.Uuid == wUuid))
            : null;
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
        for (int i = Meteors.Count - 1; i >= 0; i--)
        {
            var m = Meteors[i];
            m.DelayTicks--;
            if (m.DelayTicks <= 0)
            {
                if (m.OwnerPlayerIndex < 0)
                {
                    VisualEvents.Add(new CombatVisualEvent { Kind = "meteor", X = m.X, Y = m.Y, Radius = 82f, Facing = 1 });
                    for (int pi = 0; pi < Players.Count; pi++)
                    {
                        var pl = Players[pi];
                        if (pl.State == HfState.Dead || pl.InvulnTicks > 0) continue;
                        if (MathF.Abs(pl.Hurtbox.Center.X - m.X) <= 82f && pl.Pos.Y + pl.Height >= m.Y - 72f && pl.Pos.Y + pl.Height <= m.Y + 38f)
                            DealEnemyDamageToPlayer(pl, m.MagSnapshot, m.X, knockbackX: 7.5f, isMagical: true);
                    }
                    Meteors.RemoveAt(i);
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
                    foreach (var e in Enemies)
                    {
                        if (e.Dead || e.InvulnTicks > 0) continue;
                        if (MathF.Abs(e.Hurtbox.Center.X - m.X) <= 95f && MathF.Abs((e.Pos.Y + e.Height) - m.Y) <= 135f)
                            ApplyDamageToEnemy(caster, st, e, true, 1.45f, isSkill: true);
                    }
                }
                Meteors.RemoveAt(i);
            }
        }
    }

    private void StepEarthSpikes()
    {
        for (int i = EarthSpikes.Count - 1; i >= 0; i--)
        {
            var sp = EarthSpikes[i];
            sp.DelayTicks--;
            if (sp.DelayTicks <= 0)
            {
                PlayerEntity? caster = null;
                for (int pi = 0; pi < Players.Count; pi++)
                    if (Players[pi].PlayerIndex == sp.OwnerPlayerIndex) { caster = Players[pi]; break; }
                VisualEvents.Add(new CombatVisualEvent { Kind = "earth_spike", X = sp.X, Y = sp.Y, Radius = 58f });
                if (caster != null)
                {
                    CopyStats(GetPlayerStats(caster), _scratchStats);
                    var st = _scratchStats;
                    st.Mag = sp.MagSnapshot;
                    st.CritRate = sp.CritSnapshot;
                    foreach (var e in Enemies)
                    {
                        if (e.Dead || e.InvulnTicks > 0) continue;
                        if (MathF.Abs(e.Hurtbox.Center.X - sp.X) <= 62f + e.Width * 0.45f && MathF.Abs((e.Pos.Y + e.Height) - sp.Y) <= 125f)
                        {
                            ApplyDamageToEnemy(caster, st, e, true, 1.25f, isSkill: true);
                            if (!e.SuperArmor) e.Vel.Y = Math.Min(e.Vel.Y, -7.2f);
                        }
                    }
                }
                EarthSpikes.RemoveAt(i);
            }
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
                    foreach (var e in Enemies)
                    {
                        if (e.Dead || e.InvulnTicks > 0) continue;
                        if (MathF.Abs(e.Hurtbox.Center.X - fp.X) <= 58f && MathF.Abs((e.Pos.Y + e.Height) - fp.Y) <= 170f)
                        {
                            long hitKey = ((long)fp.OwnerPlayerIndex << 32) | (uint)e.Id;
                            if (!_firePillarHitDedupe.Add(hitKey)) continue;
                            ApplyDamageToEnemy(caster, st, e, true, 0.58f, isSkill: true);
                            if (!e.SuperArmor)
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
                        float fusedCoinRange = PetCatalog.GetCoinRadius(sp.LineId);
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
                        if (sp.DownedTicks > 240) sp.DownedTicks = 240;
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
                float coinRange = PetCatalog.GetCoinRadius(sp.LineId);
                float leashDist = PetCatalog.GetLeashDistance(sp.LineId);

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
                        sp.Vel.X = (sp.Vel.X + (tx - sp.Pos.X) * chaseGain) * 0.76f;
                        maxHSpd = passiveLoot != null ? 4.55f : 3.75f;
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
                    if (MathF.Abs(sp.Vel.X) > 0.55f) sp.Facing = sp.Vel.X >= 0f ? 1 : -1;
                    else if (MathF.Abs(sp.Vel.X) < 0.18f && MathF.Abs(p.Vel.X) < 0.25f && p.Facing != 0) sp.Facing = p.Facing;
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
                    // 步幅与地面位移严格锁相：慢走时按真实移动距离推进 4 帧交替迈步（零滑步平移感），奔袭时按降速后的沉稳步频推进收腿蓄力->飞跃伸展循环！
                    sp.WalkPhase += (sp.TigerGaitMode == 2 && hSpd > 1.3f)
                        ? (0.156f + Math.Min(0.048f, hSpd * 0.008f))
                        : (hSpd > 0.16f ? (hSpd * 0.075f) : 0.022f);
                }
                else
                {
                    sp.WalkPhase += (hSpd > 0.35f) ? (0.10f + MathF.Min(0.22f, hSpd * 0.055f)) : 0.055f;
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
                        var ownerSt = StatAggregator.Compute(p);
                        float bestPow = MathF.Max(ownerSt.Atk, ownerSt.Mag);
                        ownerSt.Atk = bestPow;
                        ownerSt.Mag = bestPow;
                        if (sp.PendingSkillKind == 12)
                        {
                            var secTarget = Enemies.FirstOrDefault(e => e.Id == sp.PendingSkillTargetId && !e.Dead)
                                ?? Enemies.FirstOrDefault(e => !e.Dead && e.InvulnTicks <= 0 && (e.Hurtbox.Center - sp.Pos).Length() < 110f);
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
                            var novaTarget = Enemies.FirstOrDefault(e => e.Id == sp.PendingSkillTargetId && !e.Dead);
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
                float bestZoneDist = float.MaxValue;
                for (int ei = 0; ei < Enemies.Count; ei++)
                {
                    var cand = Enemies[ei];
                    if (cand.Dead) continue;
                    float dMin = MathF.Min((cand.Hurtbox.Center - p.Hurtbox.Center).Length(), (cand.Hurtbox.Center - sp.Pos).Length());
                    if (dMin > coinRange) continue;
                    if (!canFly && sp.LineId == "stone_golem" && MathF.Abs(cand.Hurtbox.Center.Y - sp.Pos.Y) > 96f) continue;
                    if (cand.InvulnTicks <= 0)
                    {
                        float dPet = (cand.Hurtbox.Center - sp.Pos).Length();
                        if (dPet < bestZoneDist) { bestZoneDist = dPet; nearestInZone = cand; }
                    }
                }
                bool hasEnemyInCoinRange = nearestInZone != null || Enemies.Any(e => !e.Dead
                    && MathF.Min((e.Hurtbox.Center - p.Hurtbox.Center).Length(), (e.Hurtbox.Center - sp.Pos).Length()) <= coinRange
                    && (canFly || sp.LineId != "stone_golem" || MathF.Abs(e.Hurtbox.Center.Y - sp.Pos.Y) <= 96f));

                if (!hasEnemyInCoinRange)
                    continue;

                if (sp.ActionCooldownTicks > 0) sp.ActionCooldownTicks--;
                if (sp.BasicAttackCooldownTicks > 0) sp.BasicAttackCooldownTicks--;
                if (p.PetLineSkillCooldownTicks.Count > 0)
                {
                    foreach (var lineKeyA in p.PetLineSkillCooldownTicks.Keys.ToList())
                        if (p.PetLineSkillCooldownTicks[lineKeyA] > 0) p.PetLineSkillCooldownTicks[lineKeyA]--;
                }
                if (p.PetLineBasicCooldownTicks.Count > 0)
                {
                    foreach (var lineKeyB in p.PetLineBasicCooldownTicks.Keys.ToList())
                        if (p.PetLineBasicCooldownTicks[lineKeyB] > 0) p.PetLineBasicCooldownTicks[lineKeyB]--;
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
                            sp.ActionCooldownTicks = fullSkillCd;
                            sp.BasicAttackCooldownTicks = Math.Max(sp.BasicAttackCooldownTicks, sp.ActionAnimTicks + 8);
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
                            var ownerSt = StatAggregator.Compute(p);
                            float bestPow = MathF.Max(ownerSt.Atk, ownerSt.Mag);
                            ownerSt.Atk = bestPow; ownerSt.Mag = bestPow;
                            int dirSign = sp.Pos.X <= target.Hurtbox.Center.X ? 1 : -1;
                            sp.Facing = dirSign;
                            bool dealtImmediateHit = false;
                            if (evoForm == 1)
                            {
                                ApplyDamageToEnemy(p, ownerSt, target, isMagical: true, 0.95f * modeMult * petSyn.PowerMult * starMult, isProc: true);
                                dealtImmediateHit = true;
                                sp.ActionAnimTicks = 18; sp.ActionAnimKind = 11;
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
                            sp.ActionCooldownTicks = fullSkillCd;
                            sp.BasicAttackCooldownTicks = Math.Max(sp.BasicAttackCooldownTicks, sp.ActionAnimTicks + 8);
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
                            var ownerSt = StatAggregator.Compute(p);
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
                                        else if (em.SuperArmor && em.ArmorBreakTicks <= 0 && !em.Dead)
                                        {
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
                                                    Projectiles.RemoveAll(pr => pr.IsEnemy && pr.WindupHoldTicks > 0);
                                                }
                                                if (em.BossChannelTicks > 0)
                                                {
                                                    em.BossChannelTicks = 0;
                                                    em.BossSkillCdTicks = Math.Max(em.BossSkillCdTicks, 135);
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
                            sp.ActionCooldownTicks = fullSkillCd;
                            sp.BasicAttackCooldownTicks = Math.Max(sp.BasicAttackCooldownTicks, sp.ActionAnimTicks + 8);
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
                            var ownerSt = StatAggregator.Compute(p);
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
                                        if (em.IsBoss && em.SuperArmor && em.ArmorBreakTicks <= 0 && !em.Dead)
                                        {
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
                                                    Projectiles.RemoveAll(pr => pr.IsEnemy && pr.WindupHoldTicks > 0);
                                                }
                                                if (em.BossChannelTicks > 0)
                                                {
                                                    em.BossChannelTicks = 0;
                                                    em.BossSkillCdTicks = Math.Max(em.BossSkillCdTicks, 135);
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
                                foreach (float vyOff in new[] { -1.6f, 1.2f })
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
                            sp.ActionCooldownTicks = fullSkillCd;
                            sp.BasicAttackCooldownTicks = Math.Max(sp.BasicAttackCooldownTicks, sp.ActionAnimTicks + 8);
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
                                sp.ActionAnimTicks = 16; sp.ActionAnimKind = 21;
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
                                sp.ActionAnimTicks = 18; sp.ActionAnimKind = 22;
                            }
                            else if (evoForm == 3)
                            {
                                foreach (float off in new[] { -0.15f, 0.15f })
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
                                foreach (float off in new[] { -0.22f, 0f, 0.22f })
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
                            sp.ActionCooldownTicks = fullSkillCd;
                            sp.BasicAttackCooldownTicks = Math.Max(sp.BasicAttackCooldownTicks, sp.ActionAnimTicks + 8);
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
                            var ownerSt = StatAggregator.Compute(p);
                            float bestPow = MathF.Max(ownerSt.Atk, ownerSt.Mag);
                            ownerSt.Atk = bestPow; ownerSt.Mag = bestPow;
                            sp.Facing = sp.Pos.X <= nearestInZone.Hurtbox.Center.X ? 1 : -1;
                            float bMult = (0.46f + (evoForm - 1) * 0.06f) * modeMult * petSyn.PowerMult * starMult;
                            ApplyDamageToEnemy(p, ownerSt, nearestInZone, isMagical: true, bMult, isProc: true);
                            if (petSyn.MpOnPetHit > 0f) p.Mp = MathF.Min(p.MaxMp, p.Mp + petSyn.MpOnPetHit);
                            sp.ActionAnimTicks = 14; sp.ActionAnimKind = 10;
                            sp.BasicAttackCooldownTicks = fullBasicCd;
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
                            sp.BasicAttackCooldownTicks = fullBasicCd;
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
                            sp.ActionAnimTicks = 14; sp.ActionAnimKind = 30;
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
                            sp.ActionAnimTicks = 13; sp.ActionAnimKind = 20;
                        }
                        sp.BasicAttackCooldownTicks = fullBasicCd;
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

    private void DealEnemyDamageToPlayer(PlayerEntity pl, float rawAtk, float sourceCenterX, float knockbackX = 4.0f, bool isMagical = false)
    {
        var pSt = StatAggregator.Compute(pl);
        var plLo = pl.Loadouts[pl.ActiveLoadoutIndex];
        string? plWUuid = plLo.IsTwoHanded ? plLo.TwoHandUuid : plLo.RightHandUuid;
        var plW = !string.IsNullOrEmpty(plWUuid) ? SharedInventory.FirstOrDefault(x => x.Uuid == plWUuid) : null;
        if (pl.IsPetFusionCasting) return; // Hard safety guarantee: 0 damage during 1.5s rising transformation
        bool inWhirl = _whirlTicks.GetValueOrDefault(pl.PlayerIndex, 0) > 0;
        float fusionDr = (pl.IsPetFused && pl.FusionPetLineId == "frost_dragon") ? (pl.FusionEvoForm >= 4 ? 0.85f : 0.88f) : 1.0f;
        float dmgScale = MathF.Max(0.45f, ((plW != null && plW.GodPassiveId == "dragon_flame") ? 0.85f : 1.0f) * (pl.PetShieldTicks > 0 ? 0.85f : 1.0f) * (pl.DragonScaleShieldTicks > 0 ? 0.88f : 1.0f) * fusionDr * (inWhirl ? 0.75f : 1.0f));
        var eSt = new StatBlock { Atk = rawAtk * dmgScale, Mag = rawAtk * dmgScale, CritRate = 0.05f };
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
            var offIt = SharedInventory.FirstOrDefault(x => x.Uuid == plLo.LeftHandUuid);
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
        pl.InvulnTicks = knockbackX > 0f ? 45 : Math.Max(pl.InvulnTicks, 18);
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
            VisualEvents.Add(new CombatVisualEvent { Kind = "block", X = pl.Pos.X + 16, Y = pl.Pos.Y - 24, Text = $"护盾-{res.ShieldAbsorbed}" });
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
            _dashTicks[pl.PlayerIndex] = 0;
            _earthShatterPhase[pl.PlayerIndex] = 0;
            _earthShatterHang[pl.PlayerIndex] = 0;
            Orbs.RecycleForOwner(pl.PlayerIndex);

            if (!InfiniteHeroRevive && Players.All(x => x.State == HfState.Dead && x.SoulReviveTicks < 0))
                StageFailed = true;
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
        var ownerDefSt = StatAggregator.Compute(owner);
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
            sp.DownedTicks = InfinitePetRevive ? 240 : 9999;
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

    private void BeginBossCastWindup(EnemyEntity e, int skillCode, int windupTicks, int nextSkillCdTicks)
    {
        e.BossPendingSkillCode = skillCode;
        e.BossCastWindupTicks = windupTicks;
        e.BossCastWindupMaxTicks = windupTicks;
        e.BossSkillCdTicks = ScaleBossCooldownForDifficulty(nextSkillCdTicks);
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

        Vec2 castMuzzle = new(e.Hurtbox.Center.X + e.Facing * 18f, e.Pos.Y + e.Height - 58f);
        switch (code)
        {
            case 11: // MushroomKing: Spore Shot (aligned with cap-hand charge glow)
                Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, Pos = castMuzzle, Vel = new Vec2(e.Facing * 6.4f, -1.2f), Radius = 13f, DamageMult = 0.95f, BaseDamage = e.Atk, LifeTicks = 120, Style = "boss_spore" });
                e.BossPostCastHoldTicks = 14;
                break;

            case 21: // StrongRabbit: Carrot Hurl + Agile Hop
                if (e.Pos.Y + e.Height >= GroundY - 2f)
                {
                    e.Vel.Y = -9.4f;
                    e.Vel.X = e.Facing * 4.2f;
                }
                Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, Pos = castMuzzle, Vel = new Vec2(e.Facing * 8.6f, 0f), Radius = 11f, DamageMult = 1.0f, BaseDamage = e.Atk, LifeTicks = 110, Style = "boss_carrot" });
                e.BossPostCastHoldTicks = 16;
                break;

            case 31: // BaDaLu: Light Bolt
                Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, IsMagical = true, Pos = castMuzzle, Vel = new Vec2(e.Facing * 7.2f, 0f), Radius = 12f, DamageMult = 1.05f, BaseDamage = e.Atk, LifeTicks = 120, Style = "boss_light" });
                e.BossPostCastHoldTicks = 14;
                break;

            case 42: // TreantKing: Dark Orb release follow-through (re-sync direction if player crossed behind during windup!)
                for (int pi = Projectiles.Count - 1; pi >= 0; pi--)
                {
                    var heldOrb = Projectiles[pi];
                    if (heldOrb.IsEnemy && heldOrb.Style == "boss_dark_orb" && heldOrb.WindupHoldTicks <= 1 && heldOrb.LifeTicks >= 118)
                    {
                        heldOrb.Pos = new Vec2(e.Hurtbox.Center.X + e.Facing * 18f, e.Pos.Y + e.Height - 86f);
                        heldOrb.Vel = new Vec2(e.Facing * 4.5f, -1.5f);
                        break;
                    }
                }
                e.BossPostCastHoldTicks = 16;
                break;

            case 51: // RedEyeSnake: Fang-anchored emerald Venom Spit bolt + follow-through
                Projectiles.Add(new ProjectileEntity
                {
                    Active = true, IsEnemy = true, IsMagical = true,
                    Pos = new Vec2(e.Hurtbox.Center.X + e.Facing * 22f, e.Pos.Y + e.Height - 54f),
                    Vel = new Vec2(e.Facing * 6.8f, -1.1f),
                    Radius = 11f, DamageMult = 0.95f, BaseDamage = e.Atk, LifeTicks = 95, Style = "boss_venom"
                });
                e.BossPostCastHoldTicks = 18;
                break;

            case 61: // MonkeyKing: Anti-Air Boulder + Leap
                var aim = (nearest.Hurtbox.Center - castMuzzle).Normalized() * 7.8f;
                Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, Pos = castMuzzle, Vel = aim, Radius = 13f, DamageMult = 1.10f, BaseDamage = e.Atk, LifeTicks = 110, Style = "boss_boulder" });
                e.Vel.Y = -10.5f;
                e.Vel.X = e.Facing * 5.0f;
                e.BossPostCastHoldTicks = 16;
                break;

            case 63: // MonkeyKing: Coiled Lunge-Hop
                e.Vel.X = e.Facing * (e.BossEnrageTicks > 0 ? 9.8f : 7.4f);
                e.Vel.Y = -5.2f;
                e.BossPostCastHoldTicks = 16;
                break;

            case 72: // StoneGolem: Tectonic Meteor Summon (arena-clamped)
                float gZoneLim = MathF.Min(WorldWidth, CurrentZoneMaxX) - 60f;
                float gMeteorX = Math.Clamp(nearest.Hurtbox.Center.X, 60f, MathF.Max(60f, gZoneLim));
                float mY = GetSurfaceYBelow(gMeteorX, nearest.Pos.Y + nearest.Height);
                Meteors.Add(new MeteorWarning { OwnerPlayerIndex = -1, X = gMeteorX, Y = mY, DelayTicks = 44, MaxDelayTicks = 44, MagSnapshot = e.Atk * 1.15f });
                e.BossPostCastHoldTicks = 20;
                break;

            case 82: // DarkAssassin: Close Shadow Star Throw
                Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, IsMagical = true, Homing = true, HomingSpeed = 4.8f, Pos = castMuzzle, Vel = new Vec2(e.Facing * 5.8f, -0.8f), Radius = 11f, DamageMult = 1.15f, BaseDamage = e.Atk, LifeTicks = 95, Style = "boss_shadow_star" });
                e.BossPostCastHoldTicks = 14;
                break;

            case 90: // ElementalLord: Dark Orb
                Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, IsMagical = true, Homing = true, HomingSpeed = 5.6f, Pos = castMuzzle, Vel = new Vec2(e.Facing * 5.8f, -1.2f), Radius = 14f, DamageMult = 1.25f, BaseDamage = e.Atk, LifeTicks = 160, Style = "boss_dark_orb" });
                e.BossPostCastHoldTicks = 18;
                break;

            case 91: // ElementalLord: Meteor Cataclysm (arena-clamped primary & flanking meteors)
                float mZoneLim = MathF.Min(WorldWidth, CurrentZoneMaxX) - 60f;
                float cxMeteor = Math.Clamp(nearest.Hurtbox.Center.X, 60f, MathF.Max(60f, mZoneLim));
                float emY = GetSurfaceYBelow(cxMeteor, nearest.Pos.Y + nearest.Height);
                Meteors.Add(new MeteorWarning { OwnerPlayerIndex = -1, X = cxMeteor, Y = emY, DelayTicks = 50, MaxDelayTicks = 50, MagSnapshot = e.Atk * 1.25f });
                if (e.BossPhase >= 2)
                {
                    float lx = Math.Clamp(cxMeteor - 198f, 60f, MathF.Max(60f, mZoneLim));
                    float rx = Math.Clamp(cxMeteor + 198f, 60f, MathF.Max(60f, mZoneLim));
                    if (MathF.Abs(lx - cxMeteor) >= 84f)
                        Meteors.Add(new MeteorWarning { OwnerPlayerIndex = -1, X = lx, Y = GetSurfaceYBelow(lx, nearest.Pos.Y + nearest.Height), DelayTicks = 60, MaxDelayTicks = 60, MagSnapshot = e.Atk * 1.15f });
                    if (MathF.Abs(rx - cxMeteor) >= 84f)
                        Meteors.Add(new MeteorWarning { OwnerPlayerIndex = -1, X = rx, Y = GetSurfaceYBelow(rx, nearest.Pos.Y + nearest.Height), DelayTicks = 70, MaxDelayTicks = 70, MagSnapshot = e.Atk * 1.15f });
                }
                e.BossPostCastHoldTicks = 18;
                break;

            case 92: // ElementalLord: Frost Orb
                Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, IsMagical = true, Homing = true, HomingSpeed = 4.5f, Pos = castMuzzle, Vel = new Vec2(e.Facing * 7.2f, -0.4f), Radius = 14f, DamageMult = 1.15f, BaseDamage = e.Atk, LifeTicks = 135, Style = "boss_ice_orb" });
                e.BossPostCastHoldTicks = 18;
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
                if (e.BossChannelTicks <= 0) e.InvulnTicks = 30;
                VisualEvents.Add(new CombatVisualEvent { Kind = "boss_phase2", X = e.Hurtbox.Center.X, Y = e.Pos.Y - 36f, Radius = 110f, Text = $"【{e.Name}】进入狂暴二阶段！" });
            }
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
            if (e.ArmorBreakTicks > 0)
            {
                e.ArmorBreakTicks--;
                if (e.ArmorBreakTicks == 0 && e.IsBoss && e.BossChannelTicks <= 0)
                    e.SuperArmor = true;
            }
            if (e.HitstunTicks > 0) e.HitstunTicks--;
            if (e.MobPostAttackHoldTicks > 0) e.MobPostAttackHoldTicks--;
            if (e.BossSkillCdTicks > 0) e.BossSkillCdTicks--;
            if (e.BossHealChannelCdTicks > 0) e.BossHealChannelCdTicks--;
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
                    e.BossChannelTicks = 0;
                    Projectiles.RemoveAll(pr => pr.IsEnemy && pr.WindupHoldTicks > 0);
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
                            Active = true, IsEnemy = true, IsMagical = true, Homing = true, HomingSpeed = 4.8f,
                            Pos = new Vec2(e.Hurtbox.Center.X + e.Facing * 18f, e.Pos.Y + e.Height - 54f),
                            Vel = new Vec2(e.Facing * 5.8f, -0.8f), Radius = 11f, DamageMult = 1.10f, BaseDamage = e.Atk, LifeTicks = 95, Style = "boss_shadow_star"
                        });
                    }
                }
                else if (e.BossSlamWarnTicks > 0)
                {
                    e.Vel.X = 0f;
                    // 灵巧猴王在前 12 帧地面双手举棒蓄力后腾空短跃（19 帧抛物线恰与倒计时同步触地），绝不在空中僵停！
                    if (e.BossKind == BossKind.MonkeyKing && e.BossSlamWarnTicks == 20 && e.Pos.Y + e.Height >= GroundY - 3f)
                        e.Vel.Y = -5.2f;
                    else if (e.BossKind != BossKind.MonkeyKing)
                        e.Vel.Y = 0f;

                    if (e.BossSlamWarnTicks > 1) e.BossSlamWarnTicks--;
                    else if (e.Pos.Y + e.Height >= GroundY - 4f) e.BossSlamWarnTicks = 0;

                    if (e.BossSlamWarnTicks == 0)
                    {
                        float slamCx = e.Hurtbox.Center.X;
                        VisualEvents.Add(new CombatVisualEvent { Kind = "earth_shatter", X = slamCx, Y = GroundY, Radius = 175f, Facing = e.Facing });
                        for (int pi = 0; pi < Players.Count; pi++)
                        {
                            var pl = Players[pi];
                            if (pl.State != HfState.Dead && pl.InvulnTicks <= 0 &&
                                MathF.Abs(pl.Hurtbox.Center.X - slamCx) <= 175f && pl.Pos.Y + pl.Height >= GroundY - 52f)
                            {
                                DealEnemyDamageToPlayer(pl, e.Atk * 1.25f, slamCx, knockbackX: 8.5f);
                            }
                            if (PetSurvivalMode && !IsSafeTown && pl.State != HfState.Dead && !pl.IsPetFusionBusy && pl.SpiritMode != SpiritMode.Follow && pl.ActiveSpirit != null)
                            {
                                var sp = pl.ActiveSpirit;
                                bool petGroundedOrLow = !PetCatalog.CanFly(sp.LineId);
                                if (sp.DownedTicks <= 0 && sp.InvulnTicks <= 0 && petGroundedOrLow && MathF.Abs(sp.Pos.X - slamCx) <= 175f)
                                {
                                    float pKb = sp.Pos.X >= slamCx ? 1f : -1f;
                                    var petSyn = ComputePetEquipSynergy(pl);
                                    ApplyDamageToPet(pl, sp, MathF.Max(12f, e.Atk * 0.52f), pKb, petSyn.DamageTakenMult);
                                }
                            }
                        }
                        e.BossPostCastHoldTicks = e.BossKind == BossKind.StoneGolem ? 24 : 20;
                        e.BossSkillCdTicks = e.BossKind == BossKind.StoneGolem
                            ? (e.BossPhase >= 2 ? 165 : 215)
                            : (e.BossPhase >= 2 ? 140 : 195);
                    }
                }
                else if (e.BossCastWindupTicks > 0)
                {
                    e.Vel.X = 0f;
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
                    if (e.BossChannelTicks == 0)
                    {
                        if (e.IsBoss && e.ArmorBreakTicks <= 0) e.SuperArmor = true;
                        float healAmt = e.MaxHp * 0.10f;
                        e.Hp = MathF.Min(e.MaxHp, e.Hp + healAmt);
                        VisualEvents.Add(new CombatVisualEvent { Kind = "heal", X = e.Hurtbox.Center.X, Y = e.Pos.Y - 20, Text = $"+{(int)healAmt}" });
                        e.BossPostCastHoldTicks = 14;
                        e.BossSkillCdTicks = 210;
                    }
                }
                else if (e.BossSkillCdTicks <= 0 && e.BossPostCastHoldTicks <= 0)
                {
                    if (distToPl > 18f) e.Facing = dirToPl;
                    switch (e.BossKind)
                    {
                        case BossKind.MushroomKing:
                            if (distToPl > 180f)
                            {
                                BeginBossCastWindup(e, 11, 18, e.BossPhase >= 2 ? 165 : 220);
                            }
                            else if (e.Pos.Y + e.Height >= GroundY - 2f)
                            {
                                e.BossSlamWarnTicks = 28; e.BossSlamWarnMaxTicks = 28; e.Vel.X = 0f; e.Vel.Y = 0f;
                            }
                            break;

                        case BossKind.StrongRabbit:
                            BeginBossCastWindup(e, 21, 18, e.BossPhase >= 2 ? 145 : 195);
                            break;

                        case BossKind.BaDaLu:
                            if (e.Hp < e.MaxHp * 0.88f && e.BossLastSkillIdx != 1 && e.BossHealChannelCdTicks <= 0)
                            {
                                e.BossLastSkillIdx = 1;
                                e.BossChannelTicks = 95;
                                e.BossChannelMaxTicks = 95;
                                e.BossHealChannelCdTicks = 420;
                                e.Vel.X = 0f;
                                e.SuperArmor = false; // 引导治疗期间卸下霸体，玩家可攻击打断并触发破防
                            }
                            else
                            {
                                e.BossLastSkillIdx = 0;
                                BeginBossCastWindup(e, 31, 18, 115);
                            }
                            break;

                        case BossKind.TreantKing:
                            if (distToPl < 165f && e.Pos.Y + e.Height >= GroundY - 2f)
                            {
                                e.BossSlamWarnTicks = 30; e.BossSlamWarnMaxTicks = 30; e.Vel.X = 0f; e.Vel.Y = 0f;
                            }
                            else
                            {
                                // 双臂上举凝聚暗影法球 18 帧后再追踪发射（凝球点与蓄力光晕 footY - 86f 严丝合缝，同时满足第 1 帧契约测试）
                                Projectiles.Add(new ProjectileEntity
                                {
                                    Active = true, IsEnemy = true, IsMagical = true, Homing = true, HomingSpeed = 4.1f,
                                    Pos = new Vec2(e.Hurtbox.Center.X + dirToPl * 18f, e.Pos.Y + e.Height - 86f),
                                    Vel = new Vec2(dirToPl * 4.5f, -1.5f), Radius = 15f, DamageMult = 1.25f, BaseDamage = e.Atk,
                                    LifeTicks = 120, WindupHoldTicks = 18, Style = "boss_dark_orb"
                                });
                                BeginBossCastWindup(e, 42, 18, e.BossPhase >= 2 ? 165 : 220);
                            }
                            break;

                        case BossKind.RedEyeSnake:
                            while (PoisonClouds.Count >= 2) PoisonClouds.RemoveAt(0);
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
                            PoisonClouds.Add(new PoisonCloudHazard { X = cloudX, Y = cloudSurfY - 26f, Radius = 76f, TicksLeft = 220, ActivationGraceTicks = 45, Damage = e.Atk * 0.45f });
                            BeginBossCastWindup(e, 51, 21, e.BossPhase >= 2 ? 165 : 195);
                            break;

                        case BossKind.MonkeyKing:
                            if (nearest.Pos.Y + nearest.Height < e.Pos.Y - 24f)
                            {
                                BeginBossCastWindup(e, 61, 21, e.BossEnrageTicks > 0 ? 95 : 135);
                            }
                            else if (distToPl < 170f && e.Pos.Y + e.Height >= GroundY - 2f)
                            {
                                e.BossSlamWarnTicks = 32; e.BossSlamWarnMaxTicks = 32; e.Vel.X = 0f; e.Vel.Y = 0f;
                            }
                            else if (e.Pos.Y + e.Height >= GroundY - 2f)
                            {
                                BeginBossCastWindup(e, 63, 21, e.BossEnrageTicks > 0 ? 78 : 115);
                            }
                            break;

                        case BossKind.StoneGolem:
                            if (distToPl < 220f && e.Pos.Y + e.Height >= GroundY - 2f)
                            {
                                // 巨岩领主地面震击：绝不往上乱跳！原地双脚钉地高举双臂蓄力 30 帧 -> 双拳猛砸地面！
                                e.BossSlamWarnTicks = 30; e.BossSlamWarnMaxTicks = 30; e.Vel.X = 0f; e.Vel.Y = 0f;
                            }
                            else
                            {
                                BeginBossCastWindup(e, 72, 20, e.BossPhase >= 2 ? 165 : 215);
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
                                e.BossBlinkWarnTicks = 32; // 0.53s 闪现背刺预警（锁定落点平面高度，杜绝跨层瞬移错位！）
                                e.BossBlinkWarnMaxTicks = 32;
                                e.Vel.X = 0f;
                                VisualEvents.Add(new CombatVisualEvent { Kind = "boss_blink_warn", X = behindX + e.Width * 0.5f, Y = warnSurfY, Radius = 54f, Facing = dirToPl, Text = "暗影锁敌!" });
                                e.BossSkillCdTicks = e.BossPhase >= 2 ? 155 : 210;
                            }
                            else
                            {
                                BeginBossCastWindup(e, 82, 21, e.BossPhase >= 2 ? 150 : 205);
                            }
                            break;

                        case BossKind.ElementalLord:
                            int elemPick = (e.BossLastSkillIdx + 1 + Rng.RangeInt(0, 2)) % 3;
                            e.BossLastSkillIdx = elemPick;
                            BeginBossCastWindup(e, 90 + elemPick, 20, e.BossPhase >= 2 ? 145 : 195);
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
                if (!mobBusy && absDx < 460f && absDx > 30f)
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
                    float spd = (e.IsBoss ? (e.BossPhase == 2 ? 2.4f : 1.7f) : mobBaseSpd) * spdMult;
                    if (!(e.IsBoss && (e.BossKind == BossKind.MonkeyKing || e.BossKind == BossKind.StrongRabbit) && MathF.Abs(e.Vel.X) > 2.2f && (e.Pos.Y + e.Height < GroundY - 4f || e.Vel.Y < 0f)))
                        e.Vel.X = e.Facing * spd;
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
                            int activeMobShots = Projectiles.Count(pr => pr.IsEnemy && (pr.Style == "mob_spore" || pr.Style == "mob_elem"));
                            if (activeMobShots < 4)
                            {
                                int shotDir = e.MobRangedPendingDir != 0 ? e.MobRangedPendingDir : (dx >= 0 ? 1 : -1);
                                Vec2 mobMuzzle = new(e.Hurtbox.Center.X + shotDir * (isElem ? 18f : 15f), e.Pos.Y + e.Height - (isElem ? 31f : 26f));
                                Projectiles.Add(new ProjectileEntity
                                {
                                    Active = true,
                                    IsEnemy = true,
                                    IsMagical = isElem,
                                    Pos = mobMuzzle,
                                    Vel = new Vec2(shotDir * (isElem ? 5.4f : 4.6f), 0f),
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
                    else if (e.MobAttackWindupTicks <= 0 && absDx >= 150f && absDx <= 390f && MathF.Abs(nearest.Hurtbox.Center.Y - e.Hurtbox.Center.Y) < 90f)
                    {
                        int activeMobShots = Projectiles.Count(pr => pr.IsEnemy && (pr.Style == "mob_spore" || pr.Style == "mob_elem"));
                        if (activeMobShots < 3)
                        {
                            int shotDir = dx >= 0 ? 1 : -1;
                            e.MobRangedPendingDir = shotDir;
                            e.Facing = shotDir;
                            e.MobRangedWindupTicks = 14;
                            e.MobRangedWindupMaxTicks = 14;
                            e.MobRangedCdTicks = isElem ? 150 : 175;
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
                    var probeBox = new Rect2D(e.Pos.X - 6f, e.Pos.Y, e.Width + 12f, e.Height);
                    for (int pi = 0; pi < Players.Count; pi++)
                    {
                        var pl = Players[pi];
                        if (pl.State == HfState.Dead || pl.InvulnTicks > 0) continue;
                        if ((e.IsBoss ? e.Hurtbox : probeBox).Intersects(pl.Hurtbox))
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
                            if (e.IsBoss) e.BossPostCastHoldTicks = Math.Max(e.BossPostCastHoldTicks, 14);
                            else e.MobPostAttackHoldTicks = 10;
                            if (contactTarget != null && e.Hurtbox.Intersects(contactTarget.Hurtbox))
                            {
                                DealEnemyDamageToPlayer(contactTarget, e.Atk, e.Hurtbox.Center.X);
                                e.AttackCooldownTicks = mobMeleeCd;
                            }
                            else
                            {
                                e.AttackCooldownTicks = 18;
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
                e.Vel.X *= 0.8f;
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
            if ((!e.IsBoss || e.BossKind == BossKind.DarkAssassin) && e.Vel.Y >= 0f)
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
            if (e.Pos.Y + e.Height >= GroundY)
            {
                e.Pos.Y = GroundY - e.Height;
                e.Vel.Y = 0f;
            }
        }
    }

    private void StepRespawns()
    {
        Enemies.RemoveAll(e => e.Dead);
        if (IsSafeTown || StageCleared || _spawnSlots.Count == 0) return;

        // Wave-lock progression: only advance when all enemies in current wave are defeated
        if (Enemies.Count == 0)
        {
            if (CurrentWave < TotalWaves)
            {
                // Unlock right boundary so player can walk right toward the next round!
                float nextZoneMax = CurrentWave == 1 ? 1980f : WorldWidth;
                CurrentZoneMaxX = nextZoneMax;

                float triggerX = CurrentWave == 1 ? 920f : 1820f;
                bool playerAdvanced = Players.Any(pl => pl.State != HfState.Dead && pl.Pos.X >= triggerX);
                if (playerAdvanced)
                {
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
                Meteors.RemoveAll(m => m.OwnerPlayerIndex < 0);
                Projectiles.RemoveAll(pr => pr.IsEnemy);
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
        BaseBonusHp = it.BaseBonusHp,
        BaseBonusMp = it.BaseBonusMp,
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
        _dashTicks.Clear();
        _earthShatterPhase.Clear();
        _earthShatterHang.Clear();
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
                Class = sp.Class,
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
        // Always return to Starter Village (原色村) after loading a save, preserving unlocked chapters
        LoadChapter(0);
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
