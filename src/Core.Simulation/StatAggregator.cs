namespace ShenbingLegend.Core.Simulation;

public static class StatAggregator
{
    private static ItemInstance? FindInBag(List<ItemInstance> inv, string? uuid)
    {
        if (string.IsNullOrEmpty(uuid)) return null;
        for (int i = 0; i < inv.Count; i++)
        {
            var it = inv[i];
            if (it.Uuid == uuid) return it;
        }
        return null;
    }

    public static Dictionary<string, int> GetActiveSetCounts(PlayerEntity p)
    {
        var counts = new Dictionary<string, int>();
        var lo = p.Loadouts[p.ActiveLoadoutIndex];
        void Add(string? uuid)
        {
            var it = FindInBag(p.Inventory, uuid);
            if (it?.SetId is { Length: > 0 } sid)
                counts[sid] = counts.GetValueOrDefault(sid) + 1;
        }
        if (lo.IsTwoHanded) Add(lo.TwoHandUuid);
        else { Add(lo.RightHandUuid); Add(lo.LeftHandUuid); }
        foreach (var kv in p.EquippedGear)
            if (kv.Key != EquipSlot.Weapon) Add(kv.Value);
        return counts;
    }

    public static StatBlock Compute(PlayerEntity p)
    {
        var s = new StatBlock();
        ComputeInto(p, s);
        return s;
    }

    /// <summary>
    /// Zero-allocation in-place StatBlock computation used by SimulationWorld and Presentation HUD caching.
    /// </summary>
    public static void ComputeInto(PlayerEntity p, StatBlock s)
    {
        s.MaxHp = (p.Class == PlayerClass.Swordsman ? 220 : (p.Class == PlayerClass.Archer ? 190 : 165))
            + (p.Level - 1) * (p.Class == PlayerClass.Swordsman ? 21 : (p.Class == PlayerClass.Archer ? 17 : 14));
        s.MaxMp = (p.Class == PlayerClass.Mage ? 108 : (p.Class == PlayerClass.Archer ? 100 : 96))
            + (p.Level - 1) * (p.Class == PlayerClass.Mage ? 20 : (p.Class == PlayerClass.Archer ? 15 : 13));
        s.Atk = (p.Class == PlayerClass.Swordsman ? 11 : (p.Class == PlayerClass.Archer ? 10.5f : 6))
            + (p.Level - 1) * (p.Class == PlayerClass.Archer ? 2.35f : 2.4f);
        s.Mag = (p.Class == PlayerClass.Mage ? 12 : 5) + (p.Level - 1) * 2.5f;
        s.Def = (p.Class == PlayerClass.Archer ? 7.5f : 8f) + (p.Level - 1) * (p.Class == PlayerClass.Archer ? 0.85f : 0.95f);
        s.Acc = 0.0f;
        s.Eva = p.Class == PlayerClass.Archer ? 0.04f : 0.02f;
        s.CritRate = p.Class == PlayerClass.Archer ? 0.09f : 0.08f;
        s.CritDmg = 1.75f;
        s.AttackSpeed = 1.0f;
        s.MoveSpeed = p.Class == PlayerClass.Archer ? 1.03f : 1.0f;
        s.BowRangeMult = 1.0f;
        s.ArrowPierceCount = 0;
        s.AirTripleBonusSet = false;
        s.PierceRampBonusSet = false;
        s.Cdr = 0.0f;
        s.LifeSteal = 0.0f;
        s.FlatPen = 0.0f;
        s.PctPen = 0.0f;
        s.BlockChance = 0.0f;
        s.MpRegenPerSec = 1.0f + (p.Level - 1) * 0.26f;
        if (p.Level > 16)
        {
            int masteryLv = p.Level - 16;
            s.MaxHp += masteryLv * 8f;
            s.Def += masteryLv * 0.65f;
        }

        var lo = p.Loadouts[p.ActiveLoadoutIndex];
        int skCnt = 0, bsCnt = 0, bmCnt = 0, fmCnt = 0, bvCnt = 0, whCnt = 0, shCnt = 0;
        string? unkSid0 = null, unkSid1 = null, unkSid2 = null;
        int unkCnt0 = 0, unkCnt1 = 0, unkCnt2 = 0;
        Dictionary<string, int>? unkExtra = null;

        void CountSetAndGems(ItemInstance? item)
        {
            if (item == null) return;
            if (item.SetId is { Length: > 0 } sid)
            {
                switch (sid)
                {
                    case "sky_knight": skCnt++; break;
                    case "blood_shadow": bsCnt++; break;
                    case "blazing_mage": bmCnt++; break;
                    case "frost_mystic": fmCnt++; break;
                    case "beast_sovereign": bvCnt++; break;
                    case "wind_hunter": whCnt++; break;
                    case "sky_hawkeye": shCnt++; break;
                    default:
                        if (unkSid0 == null || unkSid0 == sid) { unkSid0 = sid; unkCnt0++; }
                        else if (unkSid1 == null || unkSid1 == sid) { unkSid1 = sid; unkCnt1++; }
                        else if (unkSid2 == null || unkSid2 == sid) { unkSid2 = sid; unkCnt2++; }
                        else
                        {
                            unkExtra ??= new Dictionary<string, int>(4);
                            unkExtra[sid] = unkExtra.GetValueOrDefault(sid) + 1;
                        }
                        break;
                }
            }
            var gems = item.SocketedGems;
            if (gems != null)
            {
                for (int gi = 0; gi < gems.Count; gi++)
                {
                    var g = GemCatalog.Get(gems[gi]);
                    if (g == null) continue;
                    s.Atk += g.Atk;
                    s.Mag += g.Mag;
                    s.CritRate += g.Crit;
                    s.CritDmg += g.CritDmg;
                    s.MaxHp += g.Hp;
                    s.Def += g.Def;
                    s.MaxMp += g.Mp;
                    s.MoveSpeed += g.MoveSpeed;
                }
            }
        }

        void AddWeaponStats(ItemInstance w, float mult)
        {
            float infuseMult = w.IsGodWeapon ? (1f + ForgeAndEconomyService.GetInfuseStatBonusPct(w.InfuseLevel)) : 1f;
            s.Atk += w.Atk * mult * infuseMult;
            s.Mag += w.Mag * mult * infuseMult;
            s.Def += w.Def * infuseMult;
            s.CritRate += w.Crit;
            s.LifeSteal += w.LifeSteal;
            s.BlockChance += w.BlockChance;
            s.MaxHp += w.BonusHp * infuseMult;
            s.MaxMp += w.BonusMp * infuseMult;
            s.MoveSpeed += w.MoveSpeedBonus;
            if (w.Category == WeaponCategory.Axe) s.PctPen += 0.22f;
            else if (w.Category == WeaponCategory.Scythe) s.PctPen += 0.15f;
            else if (w.Category == WeaponCategory.Greatsword) s.PctPen += 0.08f;
            else if (w.Category == WeaponCategory.Dagger) s.FlatPen += 12f;
            else if (w.Category == WeaponCategory.Arrow && w.WeaponSubKind == 0) s.PctPen += 0.13f;
            else if (w.Category == WeaponCategory.Arrow && w.WeaponSubKind == 1) s.CritDmg += 0.08f;
            else if (w.Category == WeaponCategory.Bow && w.WeaponSubKind == 1) s.CritDmg += 0.08f;
            CountSetAndGems(w);
        }

        bool hasMpFocus = false;
        if (lo.IsTwoHanded)
        {
            var w = FindInBag(p.Inventory, lo.TwoHandUuid);
            if (w != null)
            {
                AddWeaponStats(w, 1.0f);
                s.AttackSpeed = w.AttackSpeed;
            }
        }
        else if (p.Class == PlayerClass.Archer)
        {
            var arrowIt = FindInBag(p.Inventory, lo.RightHandUuid);
            var bowIt = FindInBag(p.Inventory, lo.LeftHandUuid);
            if (arrowIt != null)
            {
                AddWeaponStats(arrowIt, 1.0f);
                s.ArrowPierceCount += Math.Max(1, arrowIt.ArrowPierce);
            }
            if (bowIt != null)
            {
                AddWeaponStats(bowIt, 1.0f);
                int bowInfExtra = bowIt.IsGodWeapon ? Math.Clamp(bowIt.InfuseLevel - 1, 0, 4) : 0;
                float bowInfuse = bowIt.IsGodWeapon ? (1f + ForgeAndEconomyService.GetInfuseStatBonusPct(bowIt.InfuseLevel)) : 1f;
                if (bowInfExtra > 0)
                {
                    s.Atk += bowInfExtra * 3.5f;
                    s.CritRate += bowInfExtra * 0.006f;
                }
                s.BowRangeMult += bowIt.BowRangeBonus * bowInfuse;
                float arrowSpdBlend = arrowIt != null ? (1f + (arrowIt.AttackSpeed - 1.24f) * 0.35f) : 1f;
                s.AttackSpeed = bowIt.AttackSpeed * arrowSpdBlend * (1f + bowInfExtra * 0.015f);
            }
            else if (arrowIt != null)
            {
                s.AttackSpeed = arrowIt.AttackSpeed;
            }
        }
        else
        {
            var rw = FindInBag(p.Inventory, lo.RightHandUuid);
            var lw = FindInBag(p.Inventory, lo.LeftHandUuid);
            if (rw != null) AddWeaponStats(rw, 1.0f);
            if (lw != null)
            {
                AddWeaponStats(lw, rw == null ? 1.0f : 0.68f);
                if (lw.Category is WeaponCategory.Tome or WeaponCategory.OrbFocus)
                {
                    s.Cdr += 0.08f;
                    s.MpRegenPerSec += 2.0f + Math.Max(0, EquipmentCatalog.GetRarityRank(lw.Rarity) - 2) * 0.90f;
                    hasMpFocus = true;
                }
                if (lw.Category == WeaponCategory.Banner)
                {
                    s.CritRate += 0.04f;
                    s.MoveSpeed += 0.05f;
                }
            }
            if (rw != null) s.AttackSpeed = rw.AttackSpeed;
            else if (lw != null) s.AttackSpeed = lw.AttackSpeed;
        }

        foreach (var kv in p.EquippedGear)
        {
            if (kv.Key == EquipSlot.Weapon || string.IsNullOrEmpty(kv.Value)) continue;
            var gear = FindInBag(p.Inventory, kv.Value);
            if (gear == null) continue;
            s.MaxHp += gear.BonusHp;
            s.MaxMp += gear.BonusMp;
            s.Atk += gear.Atk;
            s.Mag += gear.Mag;
            s.Def += gear.Def;
            s.CritRate += gear.Crit;
            s.BlockChance += gear.BlockChance;
            s.MoveSpeed += gear.MoveSpeedBonus;
            s.LifeSteal += gear.LifeSteal;
            if (gear.ArrowPierce > 0) s.ArrowPierceCount += gear.ArrowPierce;
            CountSetAndGems(gear);
        }
        if (hasMpFocus) s.MaxMp *= 1.12f;

        // 7 大流派套装 2件 / 4件 精确加成（零堆分配）
        if (skCnt >= 2) { s.BlockChance += 0.10f; s.MaxHp += 120f; }
        if (skCnt >= 4) { s.Def *= 1.22f; }

        if (bsCnt >= 2) { s.AttackSpeed *= 1.12f; s.CritRate += 0.08f; }
        if (bsCnt >= 4) { s.LifeSteal += 0.06f; s.CritDmg += 0.25f; }

        if (bmCnt >= 2) { s.Mag *= 1.14f; s.CritRate += 0.06f; }
        if (bmCnt >= 4) { s.Mag *= 1.18f; }

        if (fmCnt >= 2) { s.MpRegenPerSec += 3.5f; s.Cdr += 0.10f; }
        if (fmCnt >= 4) { s.MaxMp *= 1.18f; s.Mag *= 1.12f; }

        if (bvCnt >= 2) { s.MoveSpeed += 0.10f; s.Atk *= 1.10f; s.Mag *= 1.10f; }
        if (bvCnt >= 4) { s.CritRate += 0.08f; s.MpRegenPerSec += 2.5f; }

        if (whCnt >= 2) { s.AttackSpeed *= 1.12f; s.MoveSpeed += 0.08f; }
        if (whCnt >= 4) { s.CritRate += 0.08f; s.Eva += 0.06f; s.AirTripleBonusSet = true; }

        if (shCnt >= 2) { s.CritRate += 0.10f; s.BowRangeMult += 0.15f; }
        if (shCnt >= 4) { s.ArrowPierceCount += 1; s.CritDmg += 0.22f; s.PctPen += 0.08f; s.PierceRampBonusSet = true; }

        void ApplyGenericSetBonus(int cnt)
        {
            if (cnt >= 2) { s.Atk *= 1.08f; s.Mag *= 1.08f; }
            if (cnt >= 4) { s.CritRate += 0.10f; s.Def *= 1.15f; }
        }
        if (unkCnt0 >= 2) ApplyGenericSetBonus(unkCnt0);
        if (unkCnt1 >= 2) ApplyGenericSetBonus(unkCnt1);
        if (unkCnt2 >= 2) ApplyGenericSetBonus(unkCnt2);
        if (unkExtra != null)
        {
            foreach (var kv in unkExtra)
                if (kv.Value >= 2) ApplyGenericSetBonus(kv.Value);
        }

        if (p.Level > 16)
        {
            float masteryPow = 1f + (p.Level - 16) * 0.015f;
            s.Atk *= masteryPow;
            s.Mag *= masteryPow;
        }
        if (p.CodexUnlockedCount > 0)
        {
            s.Atk += p.CodexUnlockedCount * CodexCatalog.AtkPerEntry;
            s.Mag += p.CodexUnlockedCount * CodexCatalog.MagPerEntry;
        }

        var activeSp = p.ActiveSpirit;
        if (activeSp != null && activeSp.DownedTicks <= 0)
        {
            float starMult = 1f + Math.Clamp(activeSp.StarLevel, 0, 3) * 0.12f;
            s.CritRate += activeSp.AuraCritBonus * starMult;
            s.Atk *= (1f + activeSp.AuraPowerPct * starMult);
            s.Mag *= (1f + activeSp.AuraPowerPct * starMult);
            s.MpRegenPerSec += activeSp.AuraMpRegen * starMult;
        }

        // Royal Pet Armor Fusion (灵宠化铠) 20.0s Combat Empowerment (Form 3 vs Form 4)
        if (p.IsPetFusionBusy)
        {
            bool f4 = p.FusionEvoForm >= 4;
            float fStarScale = 1f + Math.Clamp(p.FusionStarLevel, 0, 3) * 0.03f;
            if (p.FusionPetLineId == "frost_dragon")
            {
                float powMult = 1f + (f4 ? 0.32f : 0.24f) * fStarScale;
                s.Atk *= powMult;
                s.Mag *= powMult;
                s.CritRate += f4 ? 0.12f : 0.09f;
                s.CritDmg += f4 ? 0.22f : 0.15f;
                s.AttackSpeed *= 1f + (f4 ? 0.14f : 0.10f);
                s.Def *= 1f + (f4 ? 0.20f : 0.14f);
                s.MoveSpeed *= 1f + (f4 ? 0.14f : 0.11f);
                s.MpRegenPerSec += f4 ? 4.8f : 3.4f;
            }
            else if (p.FusionPetLineId == "flame_tiger")
            {
                float powMult = 1f + (f4 ? 0.28f : 0.22f) * fStarScale;
                s.Atk *= powMult;
                s.Mag *= powMult;
                s.CritRate += f4 ? 0.12f : 0.10f;
                s.CritDmg += f4 ? 0.25f : 0.20f;
                s.AttackSpeed *= 1f + (f4 ? 0.16f : 0.12f);
                s.MoveSpeed *= 1f + (f4 ? 0.18f : 0.15f);
            }
        }

        bool hasBerserk = false;
        for (int i = 0; i < p.Statuses.Count; i++)
        {
            if (p.Statuses[i].Type == StatusType.Berserk) { hasBerserk = true; break; }
        }
        if (hasBerserk)
        {
            s.Atk *= 1.28f; s.AttackSpeed *= 1.20f; s.CritRate += 0.10f;
        }

        // 30-second temporary percentage potion buffs (unified Atk+Mag % and multiplicative MoveSpeed %)
        if (p.BuffPowerTicks > 0 && p.BuffPowerPct > 0f)
        {
            float pMult = 1f + p.BuffPowerPct;
            s.Atk *= pMult;
            s.Mag *= pMult;
        }
        if (p.BuffSpeedTicks > 0 && p.BuffSpeedPct > 0f)
        {
            s.MoveSpeed *= (1f + p.BuffSpeedPct);
        }

        if (s.CritRate > 0.85f)
            s.CritDmg += (s.CritRate - 0.85f) * 0.75f;
        s.CritRate = Math.Clamp(s.CritRate, 0.05f, 0.85f);
        s.CritDmg = Math.Clamp(s.CritDmg, 1.25f, 3.25f);
        s.Eva = Math.Clamp(s.Eva, 0.0f, 0.50f);
        s.BlockChance = Math.Clamp(s.BlockChance, 0.0f, 0.65f);
        s.LifeSteal = Math.Clamp(s.LifeSteal, 0.0f, 0.30f);
        if (s.BowRangeMult > 1.85f)
        {
            float rngOverflow = s.BowRangeMult - 1.85f;
            s.Atk *= 1f + rngOverflow * 0.18f;
        }
        s.BowRangeMult = Math.Clamp(s.BowRangeMult, 0.85f, 1.95f);
        if (s.AttackSpeed > 2.20f)
        {
            float asOverflow = s.AttackSpeed - 2.20f;
            s.Atk *= 1f + asOverflow * 0.22f;
            s.Mag *= 1f + asOverflow * 0.22f;
        }
        s.AttackSpeed = Math.Clamp(s.AttackSpeed, 0.50f, 2.20f);
        s.MoveSpeed = Math.Clamp(s.MoveSpeed, 0.70f, 1.80f);
        s.Cdr = Math.Clamp(s.Cdr, 0.0f, 0.45f);
        s.PctPen = Math.Clamp(s.PctPen, 0.0f, 0.45f);
    }
}
