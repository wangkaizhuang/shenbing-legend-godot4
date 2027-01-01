namespace ShenbingLegend.Core.Simulation;

public sealed class ForgeAndEconomyService
{
    // 精确锁定的 +1~+10 强化数值表
    private static readonly int[] GoldCosts = { 0, 100, 200, 350, 500, 700, 1000, 1400, 1900, 2600, 3500 };
    private static readonly float[] BaseSuccessRates = { 1f, 1f, 1f, 1f, 1f, 1f, 0.80f, 0.65f, 0.50f, 0.40f, 0.30f };
    private static readonly int[] InfuseEnergyCosts = { 0, 120, 220, 360, 550 };
    private static readonly int[] InfuseGoldCosts   = { 0, 1000, 2000, 3500, 5500 };

    private readonly DeterministicRng _rng;
    public ForgeAndEconomyService(DeterministicRng rng) => _rng = rng;

    public static bool IsDualSlotArcherWeapon(ItemInstance? item) =>
        item != null && item.Slot == EquipSlot.Weapon && (item.Category == WeaponCategory.Bow || item.Category == WeaponCategory.Arrow);

    public static int GetGoldCost(int currentEnhanceLevel, ItemInstance? item = null)
    {
        int nextLv = Math.Clamp(currentEnhanceLevel + 1, 1, 10);
        int raw = GoldCosts[nextLv];
        if (IsDualSlotArcherWeapon(item))
            return Math.Max(50, ((int)MathF.Round(raw * 0.50f / 10f)) * 10);
        return raw;
    }

    public static (int EnergyCost, int GoldCost) GetInfuseCost(int currentInfuseLevel, ItemInstance? item = null)
    {
        int idx = Math.Clamp(currentInfuseLevel, 1, 4);
        int eCost = InfuseEnergyCosts[idx];
        int gCost = InfuseGoldCosts[idx];
        if (IsDualSlotArcherWeapon(item))
        {
            eCost = Math.Max(50, ((int)MathF.Round(eCost * 0.50f / 5f)) * 5);
            gCost = Math.Max(400, ((int)MathF.Round(gCost * 0.50f / 50f)) * 50);
        }
        return (eCost, gCost);
    }

    public static float GetInfuseStatBonusPct(int infuseLevel) => infuseLevel switch
    {
        <= 1 => 0f,
        2    => 0.08f,
        3    => 0.16f,
        4    => 0.26f,
        _    => 0.40f
    };

    /// <summary>
    /// 阶梯晶石：+0~+2 需低级强化晶石，+3~+6 需中级强化晶石，+7~+9 需高级强化晶石
    /// </summary>
    public static int GetRequiredCrystalTier(int currentEnhanceLevel)
    {
        if (currentEnhanceLevel < 3) return 1;
        if (currentEnhanceLevel < 7) return 2;
        return 3;
    }

    public static string GetCrystalTierName(int tier) => tier switch
    {
        1 => "低级强化晶石",
        2 => "中级强化晶石",
        _ => "高级强化晶石"
    };

    /// <summary>
    /// +1~+5 必成(100%)；+6~+10 基础 80%/65%/50%/40%/30% + 晶石/幸运石加成 + 失败保底祝福(+15%/次)
    /// </summary>
    public const float LuckyGemBonus = 0.25f;

    public static float ComputeSuccessRate(int currentEnhanceLevel, int crystalsUsed, bool useLuckyGem, int failBlessingPct = 0)
    {
        int nextLv = Math.Clamp(currentEnhanceLevel + 1, 1, 10);
        if (nextLv <= 5) return 1.0f;
        int clamped = Math.Clamp(crystalsUsed, 1, 4);
        float extraCrystalBonus = (clamped - 1) * 0.12f;
        float rate = BaseSuccessRates[nextLv] + extraCrystalBonus + (useLuckyGem ? LuckyGemBonus : 0f) + (failBlessingPct / 100f);
        return Math.Clamp(rate, 0.15f, 1.0f);
    }

    private static float ResolveBaseBowRangeBonus(ItemInstance item)
    {
        if (item.BaseBowRangeBonus > 0f) return item.BaseBowRangeBonus;
        if (item.BaseBowRangeBonus == 0f && item.BowRangeBonus <= 0f) return 0f;
        float perLv = item.Category == WeaponCategory.Bow ? 0.030f : (item.Slot == EquipSlot.Talisman && item.ClassReq == ClassRequirement.ArcherOnly ? 0.008f : 0f);
        return MathF.Max(0f, MathF.Round(item.BowRangeBonus - Math.Max(0, item.EnhanceLevel) * perLv, 3));
    }

    private static int ResolveBaseArrowPierce(ItemInstance item)
    {
        if (item.BaseArrowPierce > 0) return item.BaseArrowPierce;
        if (item.BaseArrowPierce == 0 && item.ArrowPierce <= 0) return item.Category == WeaponCategory.Arrow ? 1 : 0;
        int dec = item.Category == WeaponCategory.Arrow ? (Math.Max(0, item.EnhanceLevel) / 3) : 0;
        return Math.Max(item.Category == WeaponCategory.Arrow ? 1 : 0, item.ArrowPierce - dec);
    }

    public static float PreviewNextQuiverRangeBonus(ItemInstance item)
    {
        float bRng = ResolveBaseBowRangeBonus(item);
        int nextLv = Math.Min(10, item.EnhanceLevel + 1);
        return MathF.Round(bRng + nextLv * 0.008f, 3);
    }

    public static (float AttackSpeed, float BowRangeBonus, float Crit) PreviewNextBowStats(ItemInstance item)
    {
        float bSpd = item.BaseAttackSpeed > 0f ? item.BaseAttackSpeed : (item.EnhanceLevel > 0 ? MathF.Round(item.AttackSpeed / (1f + item.EnhanceLevel * 0.022f), 3) : item.AttackSpeed);
        float bRng = ResolveBaseBowRangeBonus(item);
        float bCrt = (item.BaseCrit > 0f || (item.BaseCrit == 0f && item.Crit <= 0f)) ? MathF.Max(0f, item.BaseCrit) : MathF.Max(0f, MathF.Round(item.Crit - item.EnhanceLevel * 0.008f, 3));
        int nextLv = Math.Min(10, item.EnhanceLevel + 1);
        return (
            MathF.Round(bSpd * (1f + nextLv * 0.022f), 3),
            MathF.Round(bRng + nextLv * 0.030f, 3),
            MathF.Round(bCrt + nextLv * 0.008f, 3)
        );
    }

    public static int PreviewNextArrowPierce(ItemInstance item)
    {
        int bPierce = Math.Max(1, ResolveBaseArrowPierce(item));
        int nextLv = Math.Min(10, item.EnhanceLevel + 1);
        return bPierce + (nextLv / 3);
    }

    public static (float Atk, float Mag, float Def, float Hp, float Mp) PreviewNextStats(ItemInstance item)
    {
        float bAtk = item.BaseAtk >= 0f ? item.BaseAtk : item.Atk;
        float bMag = item.BaseMag >= 0f ? item.BaseMag : item.Mag;
        float bDef = item.BaseDef >= 0f ? item.BaseDef : item.Def;
        float bHp  = item.BaseBonusHp >= 0f ? item.BaseBonusHp : item.BonusHp;
        float bMp  = item.BaseBonusMp >= 0f ? item.BaseBonusMp : item.BonusMp;
        int nextLv = Math.Min(10, item.EnhanceLevel + 1);
        float atkMult = item.Category == WeaponCategory.Bow ? (1f + nextLv * 0.04f) : (1f + nextLv * 0.10f);
        float mult = 1f + nextLv * 0.10f;
        return (
            bAtk > 0 ? MathF.Round(bAtk * atkMult) : 0f,
            bMag > 0 ? MathF.Round(bMag * mult) : 0f,
            bDef > 0 ? MathF.Round(bDef * mult) : 0f,
            bHp  > 0 ? MathF.Round(bHp * mult)  : 0f,
            bMp  > 0 ? MathF.Round(bMp * mult)  : 0f
        );
    }

    public (bool Success, string Message) EnhanceWithCrystals(
        ItemInstance item,
        ref int sharedGold,
        ref int crystalStock,
        int crystalsUsed,
        ref int luckyGems,
        bool useLuckyGem,
        bool luckyModeOverride = false)
    {
        if (item.EnhanceLevel >= 10) return (false, "装备已强化至满级 +10");
        int nextLv = item.EnhanceLevel + 1;
        int cost = GetGoldCost(item.EnhanceLevel, item);
        // +1~+5 必成阶段强制仅消耗 1 颗晶石，且不消耗幸运宝石；基础+晶石+祝福已达 100% 时亦不白耗幸运宝石
        int used = nextLv <= 5 ? 1 : Math.Clamp(crystalsUsed, 1, 4);
        while (used > 1 && ComputeSuccessRate(item.EnhanceLevel, used - 1, false, item.EnhanceFailBlessing) >= 1.0f)
            used--;
        bool rateAlreadyFull = nextLv <= 5 || ComputeSuccessRate(item.EnhanceLevel, used, false, item.EnhanceFailBlessing) >= 1.0f;
        bool effectiveLucky = useLuckyGem && !luckyModeOverride && !rateAlreadyFull;
        int tier = GetRequiredCrystalTier(item.EnhanceLevel);
        string stoneName = GetCrystalTierName(tier);

        if (sharedGold < cost) return (false, $"金币不足（需 {cost}G）");
        if (crystalStock < used) return (false, $"{stoneName}不足（需 {used} 颗，现有 {crystalStock} 颗）");
        if (effectiveLucky && luckyGems <= 0) return (false, "幸运宝石不足");

        if (item.EnhanceLevel == 0 && item.BaseAtk < 0f)
        {
            item.BaseAtk = item.Atk;
            item.BaseMag = item.Mag;
            item.BaseDef = item.Def;
            item.BaseBonusHp = item.BonusHp;
            item.BaseBonusMp = item.BonusMp;
        }
        if (item.BaseAttackSpeed < 0f || (item.BaseAttackSpeed == 0f && item.AttackSpeed > 0f))
            item.BaseAttackSpeed = item.EnhanceLevel > 0 && item.Category == WeaponCategory.Bow ? MathF.Round(item.AttackSpeed / (1f + item.EnhanceLevel * 0.022f), 3) : item.AttackSpeed;
        if (item.BaseCrit < 0f || (item.BaseCrit == 0f && item.Crit > 0f))
            item.BaseCrit = item.EnhanceLevel > 0 && item.Category == WeaponCategory.Bow ? MathF.Max(0f, MathF.Round(item.Crit - item.EnhanceLevel * 0.008f, 3)) : item.Crit;
        if (item.BaseBowRangeBonus < 0f || (item.BaseBowRangeBonus == 0f && item.BowRangeBonus > 0f))
            item.BaseBowRangeBonus = ResolveBaseBowRangeBonus(item);
        if (item.BaseArrowPierce < 0 || (item.BaseArrowPierce == 0 && item.ArrowPierce > 0))
            item.BaseArrowPierce = ResolveBaseArrowPierce(item);

        sharedGold -= cost;
        crystalStock -= used;
        if (tier == 1) item.SpentLowCrystals += used;
        else if (tier == 2) item.SpentMidCrystals += used;
        else item.SpentHighCrystals += used;
        if (effectiveLucky) luckyGems--;

        float rate = ComputeSuccessRate(item.EnhanceLevel, used, effectiveLucky, item.EnhanceFailBlessing);
        bool ok = luckyModeOverride || _rng.Chance(rate);
        if (ok)
        {
            var nxt = PreviewNextStats(item);
            if (item.Category == WeaponCategory.Bow)
            {
                var bNxt = PreviewNextBowStats(item);
                item.AttackSpeed = bNxt.AttackSpeed;
                item.BowRangeBonus = bNxt.BowRangeBonus;
                item.Crit = bNxt.Crit;
            }
            else if (item.Category == WeaponCategory.Arrow)
            {
                item.ArrowPierce = PreviewNextArrowPierce(item);
            }
            else if (item.Slot == EquipSlot.Talisman && item.ClassReq == ClassRequirement.ArcherOnly && (item.BaseBowRangeBonus >= 0f || item.BowRangeBonus > 0f))
            {
                item.BowRangeBonus = PreviewNextQuiverRangeBonus(item);
            }
            item.EnhanceLevel = nextLv;
            item.EnhanceFailBlessing = 0;
            item.Atk = nxt.Atk;
            item.Mag = nxt.Mag;
            item.Def = nxt.Def;
            item.BonusHp = nxt.Hp;
            item.BonusMp = nxt.Mp;
            string routeNote = item.Category == WeaponCategory.Bow
                ? $"（攻击 {item.Atk:0} · 射速 {item.AttackSpeed:0.00} · 射程 +{(int)MathF.Round(item.BowRangeBonus * 100f)}% · 暴击 +{(int)MathF.Round(item.Crit * 100f)}%）"
                : (item.Category == WeaponCategory.Arrow ? $"（攻击 {item.Atk:0} · 穿透 {item.ArrowPierce}）" : "");
            return (true, $"强化成功！{item.Name} +{item.EnhanceLevel}{routeNote}");
        }

        item.EnhanceFailBlessing = Math.Min(100, item.EnhanceFailBlessing + 15);
        return (false, $"强化失败，装备保级未损坏（保底祝福已叠加至 +{item.EnhanceFailBlessing}%）");
    }

    // Legacy overload preserved for unit tests
    public (bool Success, string Message) EnhanceWeapon(ItemInstance item, ref int sharedGold, ref int luckyGems, bool useLuckyGem, bool luckyModeOverride = false)
    {
        int dummyCrystals = 99;
        return EnhanceWithCrystals(item, ref sharedGold, ref dummyCrystals, 1, ref luckyGems, useLuckyGem, luckyModeOverride);
    }

    private static (int Low, int Mid, int High) ResolveEffectiveSpentCrystals(ItemInstance item)
    {
        // +1~+5 仅消耗 1 颗晶石/级（+1..+3 低级共3颗，+4..+5 中级2颗），+6..+7 中级，+8..+10 高级
        int low = item.SpentLowCrystals > 0 ? item.SpentLowCrystals : Math.Min(item.EnhanceLevel, 3);
        int mid = item.SpentMidCrystals > 0 ? item.SpentMidCrystals : Math.Clamp(item.EnhanceLevel - 3, 0, 4);
        int high = item.SpentHighCrystals > 0 ? item.SpentHighCrystals : Math.Clamp(item.EnhanceLevel - 7, 0, 3) * 2;
        return (low, mid, high);
    }

    /// <summary>
    /// 神兵注灵升级（Lv.1 -> Lv.5，100%成功）：
    /// 仅支持玩家手动选择【灵能+金币】或【手动放入背包内未穿戴的同名神兵】升 1 级，绝不自动抵扣。
    /// 若被消耗的同名神兵曾经强化或镶嵌，自动无损退回全部宝石并返还 60% 强化晶石。
    /// </summary>
    public static (bool Ok, string Message) InfuseGodWeapon(
        ItemInstance target,
        ItemInstance? manualDuplicate,
        ref int sharedGold,
        ref int spiritEnergy,
        Dictionary<string, int> socketGemBag)
    {
        int dummyLow = 0, dummyMid = 0, dummyHigh = 0;
        return InfuseGodWeaponWithCrystalRefund(
            target, manualDuplicate, ref sharedGold, ref spiritEnergy,
            ref dummyLow, ref dummyMid, ref dummyHigh, socketGemBag);
    }

    public static (bool Ok, string Message) InfuseGodWeaponWithCrystalRefund(
        ItemInstance target,
        ItemInstance? manualDuplicate,
        ref int sharedGold,
        ref int spiritEnergy,
        ref int lowCrystals,
        ref int midCrystals,
        ref int highCrystals,
        Dictionary<string, int> socketGemBag)
    {
        if (!target.IsGodWeapon) return (false, "仅橙金神兵武器支持注灵升级");
        if (target.InfuseLevel >= 5) return (false, $"【{target.Name}】已注灵至满阶 Lv.5");

        var (energyCost, goldCost) = GetInfuseCost(target.InfuseLevel, target);

        if (manualDuplicate != null)
        {
            if (manualDuplicate.Uuid == target.Uuid) return (false, "不能选择自身作为注灵材料");
            bool sameWeapon = manualDuplicate.IsGodWeapon &&
                (manualDuplicate.TemplateId == target.TemplateId || manualDuplicate.Name == target.Name);
            if (!sameWeapon) return (false, $"必须手动选择同名神兵【{target.Name}】作为升级材料");

            // 同名神兵同源注灵：免除金币手续费，且当胚子拆解灵能高于当前阶位所需灵能时自动返还溢出灵能（彻底消除低阶同源注灵亏灵能陷阱）
            int excessEnergy = Math.Max(0, manualDuplicate.DismantleEnergyValue - energyCost);
            if (excessEnergy > 0)
                spiritEnergy += excessEnergy;

            // 无损退回被消耗同名神兵上已镶嵌的宝石
            foreach (var gid in manualDuplicate.SocketedGems)
                socketGemBag[gid] = socketGemBag.GetValueOrDefault(gid) + 1;
            manualDuplicate.SocketedGems.Clear();

            // 同步返还被消耗强化胚子的 60% 晶石
            int crystalRefundTotal = 0;
            if (manualDuplicate.EnhanceLevel > 0)
            {
                var dis = PreviewDismantle(manualDuplicate);
                lowCrystals += dis.RefundLow;
                midCrystals += dis.RefundMid;
                highCrystals += dis.RefundHigh;
                crystalRefundTotal = dis.RefundLow + dis.RefundMid + dis.RefundHigh;
            }

            target.InfuseLevel++;
            var extraParts = new List<string>();
            if (excessEnergy > 0) extraParts.Add($"返还溢出灵能 +{excessEnergy}");
            if (crystalRefundTotal > 0) extraParts.Add($"返还胚子晶石 {crystalRefundTotal} 颗");
            string refundNote = extraParts.Count > 0 ? $"（免金币，{string.Join("、", extraParts)}）" : "（免金币）";
            return (true, $"同源神兵注灵成功！【{target.Name}】升至 Lv.{target.InfuseLevel}{refundNote}");
        }
        else
        {
            if (target.InfuseLevel >= 3)
                return (false, $"【{target.Name}】突破 Lv.{target.InfuseLevel + 1} 高阶神兵需消耗 1 把未穿戴的同名神兵本体！");
            if (sharedGold < goldCost) return (false, $"金币不足（需 {goldCost}G）");
            if (spiritEnergy < energyCost) return (false, $"灵能不足（需 {energyCost} 灵能，现有 {spiritEnergy}）");

            sharedGold -= goldCost;
            spiritEnergy -= energyCost;
            target.InfuseLevel++;
            return (true, $"注灵成功！【{target.Name}】升至 Lv.{target.InfuseLevel}（消耗 {energyCost} 灵能 + {goldCost}G）");
        }
    }

    /// <summary>
    /// 预览拆解单件装备可获得的灵能、60% 晶石返还与无损宝石退回
    /// </summary>
    public static (int Energy, int RefundLow, int RefundMid, int RefundHigh, int GemCount) PreviewDismantle(ItemInstance item)
    {
        int energy = item.DismantleEnergyValue + item.EnhanceLevel * Math.Max(2, EquipmentCatalog.GetRarityRank(item.Rarity) * 3);
        int rLow = 0, rMid = 0, rHigh = 0;
        if (item.EnhanceLevel > 0)
        {
            var (lowSpent, midSpent, highSpent) = ResolveEffectiveSpentCrystals(item);
            rLow = (int)MathF.Floor(lowSpent * 0.60f);
            rMid = (int)MathF.Floor(midSpent * 0.60f);
            rHigh = (int)MathF.Floor(highSpent * 0.60f);
            if (item.EnhanceLevel >= 2 && rLow + rMid + rHigh == 0 && lowSpent > 0) rLow = 1;
        }
        return (energy, rLow, rMid, rHigh, item.SocketedGems.Count);
    }

    public static (int GoldFee, int RefundLow, int RefundMid, int RefundHigh, List<string> ReturnedGems) PreviewReset(
        ItemInstance item, bool resetEnhance, bool resetGems)
    {
        int fee = 0;
        int rLow = 0, rMid = 0, rHigh = 0;
        var gems = new List<string>();
        if (resetEnhance && item.EnhanceLevel > 0)
        {
            fee += 30 + item.EnhanceLevel * 15;
            var (lowSpent, midSpent, highSpent) = ResolveEffectiveSpentCrystals(item);
            // 严格 75% 向下取整返还（防止 +1/+2/+3 利用 Ceiling 100% 无损白嫖套现晶石）
            rLow = (int)MathF.Floor(lowSpent * 0.75f);
            rMid = (int)MathF.Floor(midSpent * 0.75f);
            rHigh = (int)MathF.Floor(highSpent * 0.75f);
        }
        if (resetGems && item.SocketedGems.Count > 0)
        {
            fee += 20 * item.SocketedGems.Count;
            gems.AddRange(item.SocketedGems);
        }
        return (fee, rLow, rMid, rHigh, gems);
    }

    public static (bool Ok, string Message) ExecuteReset(
        ItemInstance item,
        bool resetEnhance,
        bool resetGems,
        ref int sharedGold,
        ref int lowCrystals,
        ref int midCrystals,
        ref int highCrystals,
        Dictionary<string, int> socketGemBag)
    {
        bool canEnh = resetEnhance && item.EnhanceLevel > 0;
        bool canGem = resetGems && item.SocketedGems.Count > 0;
        if (!canEnh && !canGem) return (false, "请至少勾选一项可重置内容");

        var prev = PreviewReset(item, canEnh, canGem);
        if (sharedGold < prev.GoldFee) return (false, $"金币不足（需手续费 {prev.GoldFee}G）");
        sharedGold -= prev.GoldFee;

        var parts = new List<string>();
        if (canEnh)
        {
            if (item.BaseAtk >= 0f)
            {
                item.Atk = item.BaseAtk;
                item.Mag = item.BaseMag;
                item.Def = item.BaseDef;
                item.BonusHp = item.BaseBonusHp;
                item.BonusMp = item.BaseBonusMp;
            }
            else
            {
                float mult = 1f + item.EnhanceLevel * 0.10f;
                float atkMult = item.Category == WeaponCategory.Bow ? (1f + item.EnhanceLevel * 0.04f) : mult;
                if (item.Atk > 0) item.Atk = MathF.Max(1f, MathF.Round(item.Atk / atkMult));
                if (item.Mag > 0) item.Mag = MathF.Max(1f, MathF.Round(item.Mag / mult));
                if (item.Def > 0) item.Def = MathF.Max(1f, MathF.Round(item.Def / mult));
                if (item.BonusHp > 0) item.BonusHp = MathF.Max(1f, MathF.Round(item.BonusHp / mult));
                if (item.BonusMp > 0) item.BonusMp = MathF.Max(1f, MathF.Round(item.BonusMp / mult));
            }
            if (item.BaseAttackSpeed > 0f) item.AttackSpeed = item.BaseAttackSpeed;
            else if (item.Category == WeaponCategory.Bow && item.EnhanceLevel > 0) item.AttackSpeed = MathF.Round(item.AttackSpeed / (1f + item.EnhanceLevel * 0.022f), 3);
            if (item.BaseCrit > 0f || (item.BaseCrit == 0f && item.Category != WeaponCategory.Bow)) item.Crit = item.BaseCrit;
            else if (item.Category == WeaponCategory.Bow && item.EnhanceLevel > 0) item.Crit = MathF.Max(0f, MathF.Round(item.Crit - item.EnhanceLevel * 0.008f, 3));
            if (item.BowRangeBonus > 0f || item.BaseBowRangeBonus > 0f)
            {
                item.BaseBowRangeBonus = ResolveBaseBowRangeBonus(item);
                item.BowRangeBonus = item.BaseBowRangeBonus;
            }
            if (item.Category == WeaponCategory.Arrow || item.ArrowPierce > 0 || item.BaseArrowPierce > 0)
            {
                item.BaseArrowPierce = ResolveBaseArrowPierce(item);
                item.ArrowPierce = item.BaseArrowPierce;
            }
            item.EnhanceLevel = 0;
            item.EnhanceFailBlessing = 0;
            item.SpentLowCrystals = 0;
            item.SpentMidCrystals = 0;
            item.SpentHighCrystals = 0;
            lowCrystals += prev.RefundLow;
            midCrystals += prev.RefundMid;
            highCrystals += prev.RefundHigh;
            parts.Add($"强化已归 +0（返还晶石 {prev.RefundLow + prev.RefundMid + prev.RefundHigh} 颗）");
        }
        if (canGem)
        {
            foreach (var gid in prev.ReturnedGems)
                socketGemBag[gid] = socketGemBag.GetValueOrDefault(gid) + 1;
            item.SocketedGems.Clear();
            parts.Add($"无损卸下 {prev.ReturnedGems.Count} 颗宝石回背包");
        }
        return (true, string.Join("；", parts));
    }
}
