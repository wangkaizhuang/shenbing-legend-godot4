namespace ShenbingLegend.Core.Simulation;

public static class StatAggregator
{
    public static StatBlock Compute(PlayerEntity p)
    {
        var s = new StatBlock
        {
            MaxHp = (p.Class == PlayerClass.Swordsman ? 220 : 165) + (p.Level - 1) * (p.Class == PlayerClass.Swordsman ? 30 : 18),
            MaxMp = (p.Class == PlayerClass.Mage ? 170 : 100) + (p.Level - 1) * (p.Class == PlayerClass.Mage ? 26 : 12),
            Atk = (p.Class == PlayerClass.Swordsman ? 18 : 8) + (p.Level - 1) * 3.5f,
            Mag = (p.Class == PlayerClass.Mage ? 20 : 6) + (p.Level - 1) * 3.5f,
            Def = 8 + (p.Level - 1) * 2.0f,
            MpRegenPerSec = p.Class == PlayerClass.Mage ? 8.0f : 4.5f
        };

        var lo = p.Loadouts[p.ActiveLoadoutIndex];
        var setCounts = new Dictionary<string, int>();

        void CountSet(ItemInstance? item)
        {
            if (item?.SetId is { Length: > 0 } sid)
                setCounts[sid] = setCounts.GetValueOrDefault(sid) + 1;
        }

        if (lo.IsTwoHanded)
        {
            var w = p.Inventory.FirstOrDefault(x => x.Uuid == lo.TwoHandUuid);
            if (w != null)
            {
                s.Atk += w.Atk; s.Mag += w.Mag; s.Def += w.Def;
                s.CritRate += w.Crit; s.AttackSpeed = w.AttackSpeed;
                s.LifeSteal += w.LifeSteal;
                CountSet(w);
            }
        }
        else
        {
            var rw = p.Inventory.FirstOrDefault(x => x.Uuid == lo.RightHandUuid);
            var lw = p.Inventory.FirstOrDefault(x => x.Uuid == lo.LeftHandUuid);
            if (rw != null)
            {
                s.Atk += rw.Atk; s.Mag += rw.Mag; s.Def += rw.Def;
                s.CritRate += rw.Crit; s.LifeSteal += rw.LifeSteal;
                CountSet(rw);
            }
            if (lw != null)
            {
                // Off-hand contributes 0.85x offensive stats per SDD Ch4.1
                s.Atk += lw.Atk * 0.85f; s.Mag += lw.Mag * 0.85f; s.Def += lw.Def;
                s.CritRate += lw.Crit * 0.75f; s.BlockChance += lw.BlockChance;
                s.LifeSteal += lw.LifeSteal;
                if (lw.Category == WeaponCategory.Tome) { s.MaxMp *= 1.12f; s.Cdr += 0.08f; }
                CountSet(lw);
            }
            if (rw != null && lw != null) s.AttackSpeed = ((rw.AttackSpeed + lw.AttackSpeed) * 0.5f) * 1.12f;
            else if (rw != null) s.AttackSpeed = rw.AttackSpeed;
            else if (lw != null) s.AttackSpeed = lw.AttackSpeed;
        }

        foreach (var kv in setCounts)
        {
            if (kv.Value >= 2) { s.Atk *= 1.08f; s.Mag *= 1.08f; }
            if (kv.Value >= 4) { s.CritRate += 0.10f; s.Def *= 1.15f; }
        }

        foreach (var sp in p.ActiveSpirits)
        {
            if (sp.DownedTicks > 0) continue;
            s.CritRate += sp.AuraCritBonus;
            s.Atk *= (1f + sp.AuraPowerPct);
            s.Mag *= (1f + sp.AuraPowerPct);
            s.MpRegenPerSec += sp.AuraMpRegen;
        }

        if (p.Statuses.Any(st => st.Type == StatusType.Berserk))
        {
            s.Atk *= 1.35f; s.AttackSpeed *= 1.25f; s.CritRate += 0.12f;
        }

        // Strict clamping per SDD Ch4.1
        s.CritRate = Math.Clamp(s.CritRate, 0.05f, 0.80f);
        s.Eva = Math.Clamp(s.Eva, 0.0f, 0.50f);
        s.AttackSpeed = Math.Clamp(s.AttackSpeed, 0.50f, 2.20f);
        s.Cdr = Math.Clamp(s.Cdr, 0.0f, 0.45f);
        return s;
    }
}
