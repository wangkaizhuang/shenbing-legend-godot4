namespace ShenbingLegend.Core.Simulation;

public interface ISimulationWorld
{
    int CurrentTick { get; }
    void StepTick(in InputFrame p1, in InputFrame p2);
}

/// <summary>
/// Deterministic 60Hz simulation engine implementing SDD v2.0 10-step tick loop.
/// </summary>
public sealed class SimulationWorld : ISimulationWorld
{
    public const float GroundY = 560f;
    public const float WorldWidth = 2200f;

    public int CurrentTick { get; private set; }
    public bool IsPaused { get; set; }
    public int SharedGold { get; set; } = 150;
    public int LuckyGems { get; set; } = 3;

    public readonly DeterministicRng Rng;
    public readonly CombatResolver Combat;
    public readonly EquipmentService Equipment;
    public readonly HomingOrbSystem Orbs;
    public readonly ForgeAndEconomyService Forge;

    public readonly List<PlayerEntity> Players = new();
    public readonly List<EnemyEntity> Enemies = new();
    public readonly List<Rect2D> OneWayPlatforms = new()
    {
        new Rect2D(260, 440, 220, 16),
        new Rect2D(620, 360, 240, 16),
        new Rect2D(1040, 440, 240, 16),
        new Rect2D(1460, 360, 240, 16)
    };

    private int _nextEnemyId = 1;

    public SimulationWorld(ulong seed = 0x5EED_2026_1222UL)
    {
        Rng = new DeterministicRng(seed);
        Combat = new CombatResolver(Rng);
        Equipment = new EquipmentService();
        Orbs = new HomingOrbSystem(48);
        Forge = new ForgeAndEconomyService(Rng);
    }

    public PlayerEntity AddPlayer(PlayerClass cls, string name)
    {
        var p = new PlayerEntity
        {
            PlayerIndex = Players.Count,
            Class = cls,
            Name = name,
            Pos = new Vec2(160 + Players.Count * 60, GroundY - 52)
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
            var s1 = new ItemInstance { TemplateId = "wp_short_sword", Name = "疾风短剑", HandType = HandType.OneHand, Category = WeaponCategory.Sword, Rarity = Rarity.Rare, Atk = 20, AttackSpeed = 1.18f };
            var shield = new ItemInstance { TemplateId = "wp_holy_shield", Name = "圣光圆盾", HandType = HandType.OneHand, Category = WeaponCategory.Shield, Rarity = Rarity.Rare, Atk = 6, Def = 16, BlockChance = 0.35f };
            var gs = new ItemInstance { TemplateId = "wp_dragon_gs", Name = "斩龙巨剑", HandType = HandType.TwoHand, Category = WeaponCategory.Greatsword, Rarity = Rarity.Epic, Atk = 52, Crit = 0.14f, AttackSpeed = 0.78f };
            p.Inventory.AddRange(new[] { s1, shield, gs });
            p.Loadouts[0] = new LoadoutPreset { IsTwoHanded = false, RightHandUuid = s1.Uuid, LeftHandUuid = shield.Uuid };
            p.Loadouts[1] = new LoadoutPreset { IsTwoHanded = true, TwoHandUuid = gs.Uuid };
        }
        var st = StatAggregator.Compute(p);
        p.MaxHp = p.Hp = st.MaxHp;
        p.MaxMp = p.Mp = st.MaxMp;
        Players.Add(p);
        return p;
    }

    public EnemyEntity SpawnEnemy(string name, float x, float hp, bool isBoss = false)
    {
        var e = new EnemyEntity
        {
            Id = _nextEnemyId++,
            Name = name,
            IsBoss = isBoss,
            SuperArmor = isBoss,
            Pos = new Vec2(x, GroundY - (isBoss ? 76 : 42)),
            Width = isBoss ? 76 : 38,
            Height = isBoss ? 76 : 42,
            Hp = hp,
            MaxHp = hp,
            Atk = isBoss ? 28 : 12,
            Def = isBoss ? 22 : 8,
            ExpReward = isBoss ? 260 : 35,
            GoldReward = isBoss ? 180 : 20
        };
        Enemies.Add(e);
        return e;
    }

    public void StepTick(in InputFrame p1, in InputFrame p2)
    {
        if (IsPaused) return;
        CurrentTick++;

        var inputs = new[] { p1, p2 };
        for (int i = 0; i < Players.Count; i++)
            StepPlayer(Players[i], i < inputs.Length ? inputs[i] : default);

        Orbs.Tick(Players, Enemies, OnOrbImpact);
        StepEnemies();
    }

    private void StepPlayer(PlayerEntity p, in InputFrame input)
    {
        if (p.HitstopTicks > 0) { p.HitstopTicks--; return; }
        if (p.SwapDebounceTicks > 0) p.SwapDebounceTicks--;
        if (p.InvulnTicks > 0) p.InvulnTicks--;
        if (p.IgnoreOneWayTicks > 0) p.IgnoreOneWayTicks--;
        for (int i = 0; i < 4; i++) if (p.SkillCooldowns[i] > 0) p.SkillCooldowns[i]--;

        var st = StatAggregator.Compute(p);
        p.Mp = Math.Min(p.MaxMp, p.Mp + st.MpRegenPerSec / 60f);

        if (input.SwapLoadoutPressed) Equipment.TrySwapLoadout(p);

        // Coyote time & Jump buffer
        if (p.OnGround) p.CoyoteTicks = 6;
        else if (p.CoyoteTicks > 0) p.CoyoteTicks--;
        if (input.JumpPressed) p.JumpBufferTicks = 8;
        else if (p.JumpBufferTicks > 0) p.JumpBufferTicks--;

        // Horizontal movement
        float maxSpeed = p.Class == PlayerClass.Swordsman ? 4.2f : 4.0f;
        float accel = p.OnGround ? 0.85f : 0.55f;
        if (input.MoveX != 0)
        {
            p.Facing = input.MoveX;
            p.Vel.X = Math.Clamp(p.Vel.X + input.MoveX * accel, -maxSpeed, maxSpeed);
        }
        else
        {
            p.Vel.X *= p.OnGround ? 0.72f : 0.92f;
            if (MathF.Abs(p.Vel.X) < 0.08f) p.Vel.X = 0f;
        }

        // One-way platform drop-through (Down + Jump)
        if (p.OnGround && input.MoveY > 0 && input.JumpPressed && p.Pos.Y + p.Height < GroundY - 4f)
        {
            p.IgnoreOneWayTicks = 10;
            p.OnGround = false;
            p.JumpBufferTicks = 0;
        }
        else if (p.JumpBufferTicks > 0 && (p.CoyoteTicks > 0 || p.JumpsLeft > 0))
        {
            bool groundJump = p.CoyoteTicks > 0;
            p.Vel.Y = groundJump ? (p.Class == PlayerClass.Swordsman ? -11.8f : -11.5f) : -10.4f;
            if (groundJump) p.JumpsLeft = 1; else p.JumpsLeft--;
            p.CoyoteTicks = 0;
            p.JumpBufferTicks = 0;
            p.OnGround = false;
        }

        // Variable jump height cut
        if (!input.JumpHeld && p.Vel.Y < -2f) p.Vel.Y *= 0.52f;

        // Gravity & platform collision
        float prevBottom = p.Pos.Y + p.Height;
        p.Vel.Y = Math.Min(13.5f, p.Vel.Y + (p.Class == PlayerClass.Swordsman ? 0.58f : 0.56f));
        p.Pos.X = Math.Clamp(p.Pos.X + p.Vel.X, 16f, WorldWidth - p.Width - 16f);
        p.Pos.Y += p.Vel.Y;
        p.OnGround = false;

        if (p.Vel.Y >= 0 && p.IgnoreOneWayTicks <= 0)
        {
            foreach (var pl in OneWayPlatforms)
            {
                if (p.Pos.X + p.Width > pl.X + 4 && p.Pos.X < pl.X + pl.W - 4 &&
                    prevBottom <= pl.Y + 2f && p.Pos.Y + p.Height >= pl.Y)
                {
                    p.Pos.Y = pl.Y - p.Height;
                    p.Vel.Y = 0f;
                    p.OnGround = true;
                    p.JumpsLeft = 2;
                }
            }
        }
        if (p.Pos.Y + p.Height >= GroundY)
        {
            p.Pos.Y = GroundY - p.Height;
            p.Vel.Y = 0f;
            p.OnGround = true;
            p.JumpsLeft = 2;
        }

        // Skill 1: Mage Homing Orbs
        if (input.SkillSlotPressed == 1 && p.Class == PlayerClass.Mage && p.SkillCooldowns[0] <= 0 && p.Mp >= 18f)
        {
            p.Mp -= 18f;
            p.SkillCooldowns[0] = (int)(156 * (1f - st.Cdr));
            var lo = p.Loadouts[p.ActiveLoadoutIndex];
            Orbs.SpawnOrbs(p, p.SkillLevels[0], lo.IsTwoHanded, st.Mag, st.CritRate);
        }
    }

    private void OnOrbImpact(HomingOrbEntity orb, EnemyEntity target)
    {
        var caster = Players.FirstOrDefault(p => p.PlayerIndex == orb.OwnerPlayerIndex);
        if (caster == null) return;
        var atkStats = StatAggregator.Compute(caster);
        atkStats.Mag = orb.MagSnapshot;
        atkStats.CritRate = orb.CritSnapshot;
        var defStats = new StatBlock { Def = target.Def };
        float dummyShield = 0f;
        Combat.ResolveHit(atkStats, defStats, true, orb.DamageMult, 1.0f, false, ref dummyShield, ref target.Hp, ref caster.Hp, caster.MaxHp);
        if (target.Hp <= 0f)
        {
            target.Dead = true;
            SharedGold += target.GoldReward;
            caster.Exp += target.ExpReward;
        }
    }

    private void StepEnemies()
    {
        foreach (var e in Enemies)
        {
            if (e.Dead) continue;
            if (e.IsBoss && e.BossPhase == 1 && e.Hp <= e.MaxHp * 0.5f)
            {
                e.BossPhase = 2;
                e.InvulnTicks = 30;
            }
            if (e.InvulnTicks > 0) e.InvulnTicks--;
        }
    }
}
