namespace ShenbingLegend.Core.Simulation;

public readonly record struct DamageResult(bool Missed, bool Blocked, bool IsCrit, int FinalHpDamage, int ShieldAbsorbed, int LifestealHealed);

public sealed class CombatResolver
{
    private readonly DeterministicRng _rng;
    public CombatResolver(DeterministicRng rng) => _rng = rng;

    /// <summary>
    /// Exact 8-step combat pipeline per SDD Ch4.1.
    /// Base accuracy is 1.00 (eliminating arbitrary 5% whiffs against 0-Eva mobs while preserving Eva dodge).
    /// </summary>
    public DamageResult ResolveHit(
        StatBlock attacker,
        StatBlock defender,
        bool isMagical,
        float skillMult,
        float elementMult,
        bool defenderFacingAttacker,
        ref float defenderManaShieldPool,
        ref float defenderHp,
        ref float attackerHp,
        float attackerMaxHp)
    {
        // Step 2: Hit check
        float hitChance = Math.Clamp(1.00f + attacker.Acc - defender.Eva, 0.25f, 1.0f);
        if (hitChance < 1.0f && !_rng.Chance(hitChance))
            return new DamageResult(true, false, false, 0, 0, 0);

        // Step 3: Base damage * skillMult * variance * element
        float basePower = isMagical ? attacker.Mag : attacker.Atk;
        float dmg = basePower * skillMult * _rng.Range(0.94f, 1.06f) * elementMult;

        // Step 4: Defense mitigation
        float safeFlatPen = float.IsFinite(attacker.FlatPen) ? MathF.Max(0f, attacker.FlatPen) : 0f;
        float safePctPen = float.IsFinite(attacker.PctPen) ? Math.Clamp(attacker.PctPen, 0f, 0.90f) : 0f;
        float effDef = Math.Max(0f, (defender.Def - safeFlatPen) * (1f - safePctPen));
        dmg *= 100f / (100f + effDef);

        // Step 5: Critical strike
        bool isCrit = _rng.Chance(attacker.CritRate);
        if (isCrit) dmg *= attacker.CritDmg;

        // Step 6: Shield Block (requires facing attacker)
        bool blocked = false;
        if (!isMagical && defenderFacingAttacker && defender.BlockChance > 0f && _rng.Chance(defender.BlockChance))
        {
            blocked = true;
            dmg *= 0.50f;
        }

        // Step 7: Mana Shield absorb + minimum damage floor >= 1
        int shieldAbsorbed = 0;
        if (defenderManaShieldPool > 0f)
        {
            float absorbed = Math.Min(defenderManaShieldPool, dmg);
            defenderManaShieldPool -= absorbed;
            dmg -= absorbed;
            shieldAbsorbed = (int)MathF.Round(absorbed);
        }

        int finalHpDmg = dmg > 0f ? Math.Max(1, (int)MathF.Round(dmg)) : 0;
        defenderHp = Math.Max(0f, defenderHp - finalHpDmg);

        // Step 8: Lifesteal capped at 8% attacker MaxHP per hit
        int healed = 0;
        if (finalHpDmg > 0 && attacker.LifeSteal > 0f)
        {
            float rawHeal = Math.Min(attackerMaxHp * 0.08f, finalHpDmg * attacker.LifeSteal);
            healed = (int)MathF.Round(rawHeal);
            attackerHp = Math.Min(attackerMaxHp, attackerHp + healed);
        }

        return new DamageResult(false, blocked, isCrit, finalHpDmg, shieldAbsorbed, healed);
    }
}
