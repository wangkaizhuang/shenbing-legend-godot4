namespace ShenbingLegend.Core.Simulation;

public enum PlayerClass { Swordsman, Mage }
public enum HandType { OneHand, TwoHand }
public enum WeaponCategory { Sword, Dagger, Shield, Greatsword, Axe, Wand, Tome, OrbFocus, Staff }
public enum Rarity { Common, Rare, Epic, Legend }
public enum HfState { Idle, Run, DashRun, Jump, DoubleJump, Fall, ClimbLadder, Attack, SkillCast, Hitstun, Knockdown, Dead }
public enum StatusType { Freeze, Slow, Burn, Poison, Stun, Berserk, ManaShield, Invulnerable, SuperArmor }
public enum OrbPhase { Orbit, Homing, Recycled }

public struct Vec2
{
    public float X;
    public float Y;
    public Vec2(float x, float y) { X = x; Y = y; }
    public float Length() => MathF.Sqrt(X * X + Y * Y);
    public Vec2 Normalized()
    {
        float len = Length();
        return len > 1e-5f ? new Vec2(X / len, Y / len) : new Vec2(1f, 0f);
    }
    public static Vec2 operator +(Vec2 a, Vec2 b) => new(a.X + b.X, a.Y + b.Y);
    public static Vec2 operator -(Vec2 a, Vec2 b) => new(a.X - b.X, a.Y - b.Y);
    public static Vec2 operator *(Vec2 a, float s) => new(a.X * s, a.Y * s);
}

public struct Rect2D
{
    public float X, Y, W, H;
    public Rect2D(float x, float y, float w, float h) { X = x; Y = y; W = w; H = h; }
    public bool Intersects(in Rect2D o) => X < o.X + o.W && X + W > o.X && Y < o.Y + o.H && Y + H > o.Y;
    public Vec2 Center => new(X + W * 0.5f, Y + H * 0.5f);
}

public struct InputFrame
{
    public int MoveX;          // -1, 0, +1
    public int MoveY;          // -1 (up), 0, +1 (down)
    public bool JumpPressed;
    public bool JumpHeld;
    public bool AttackPressed;
    public bool AttackHeld;
    public bool PickupPressed;
    public bool SwapLoadoutPressed;
    public int SkillSlotPressed; // 0 = none, 1..4 = skill slot
    public bool PotionHpPressed;
    public bool PotionMpPressed;
}

public sealed class StatBlock
{
    public float MaxHp, MaxMp, Atk, Mag, Def;
    public float Acc = 0.0f, Eva = 0.02f;
    public float CritRate = 0.08f, CritDmg = 1.75f;
    public float AttackSpeed = 1.0f, MoveSpeed = 1.0f, Cdr = 0.0f;
    public float LifeSteal = 0.0f, FlatPen = 0.0f, PctPen = 0.0f, BlockChance = 0.0f;
    public float MpRegenPerSec = 5.0f;
}

public sealed class WeaponTemplate
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public HandType HandType { get; set; }
    public WeaponCategory Category { get; set; }
    public string[] ClassRestriction { get; set; } = Array.Empty<string>();
    public int LevelReq { get; set; } = 1;
    public float Atk { get; set; }
    public float Mag { get; set; }
    public float Def { get; set; }
    public float Crit { get; set; }
    public float AttackSpeed { get; set; } = 1.0f;
    public float BlockChance { get; set; }
    public string? SetId { get; set; }
    public int BaseValue { get; set; } = 100;
}

public sealed class ItemInstance
{
    public string Uuid { get; set; } = Guid.NewGuid().ToString("N");
    public string TemplateId { get; set; } = "";
    public string Name { get; set; } = "";
    public HandType HandType { get; set; }
    public WeaponCategory Category { get; set; }
    public Rarity Rarity { get; set; }
    public int EnhanceLevel { get; set; }
    public float Atk { get; set; }
    public float Mag { get; set; }
    public float Def { get; set; }
    public float Crit { get; set; }
    public float AttackSpeed { get; set; } = 1.0f;
    public float BlockChance { get; set; }
    public float LifeSteal { get; set; }
    public List<string> Affixes { get; set; } = new();
    public List<string> SocketedGems { get; set; } = new();
    public int MaxSockets { get; set; }
    public string? SetId { get; set; }
    public bool IsLocked { get; set; }
}

public sealed class LoadoutPreset
{
    public bool IsTwoHanded { get; set; }
    public string? RightHandUuid { get; set; }
    public string? LeftHandUuid { get; set; }
    public string? TwoHandUuid { get; set; }
}

public sealed class StatusEffectInstance
{
    public StatusType Type { get; set; }
    public int RemainingTicks { get; set; }
    public int TickInterval { get; set; } = 30;
    public int TickAccumulator { get; set; }
    public int Stacks { get; set; } = 1;
    public float Magnitude { get; set; }
}

public sealed class HomingOrbEntity
{
    public bool Active;
    public OrbPhase Phase;
    public int OwnerPlayerIndex;
    public Vec2 Pos;
    public Vec2 Vel;
    public float OrbitAngle;
    public int OrbitTicksLeft;
    public int LaunchDelayTicks;
    public int FlightTicks;
    public int MaxLifetimeTicks = 240;
    public int TargetEnemyId = -1;
    public float DamageMult;
    public float MagSnapshot;
    public float CritSnapshot;
}

public sealed class SpiritInstance
{
    public string Id { get; set; } = "";
    public string LineId { get; set; } = "";
    public string Name { get; set; } = "";
    public int Stage { get; set; } = 1; // 1=Junior, 2=Mid, 3=Senior
    public int Level { get; set; } = 1;
    public int Exp { get; set; }
    public float Hp { get; set; } = 120;
    public float MaxHp { get; set; } = 120;
    public float Mp { get; set; } = 80;
    public float MaxMp { get; set; } = 80;
    public bool IsHealer { get; set; }
    public int DownedTicks { get; set; }
    public int ActionCooldownTicks { get; set; }
    public Vec2 Pos;
    public Vec2 Vel;
    public float AuraCritBonus { get; set; }
    public float AuraPowerPct { get; set; }
    public float AuraMpRegen { get; set; }
}

public sealed class EnemyEntity
{
    public int Id;
    public string TemplateId = "";
    public string Name = "";
    public bool IsBoss;
    public int BossPhase = 1;
    public bool SuperArmor;
    public bool Dead;
    public Vec2 Pos;
    public Vec2 Vel;
    public float Width = 38;
    public float Height = 42;
    public int Facing = -1;
    public float Hp, MaxHp, Atk, Def;
    public int ExpReward, GoldReward;
    public int HitstunTicks;
    public int InvulnTicks;
    public int AttackCooldownTicks;
    public HashSet<int> HitByAttackIds = new();
    public List<StatusEffectInstance> Statuses = new();
    public Rect2D Hurtbox => new(Pos.X, Pos.Y, Width, Height);
}

public sealed class PlayerEntity
{
    public int PlayerIndex;
    public string Name = "冒险者";
    public PlayerClass Class;
    public int Level = 1;
    public int Exp;
    public int ExpNext = 100;
    public float Hp = 220, MaxHp = 220;
    public float Mp = 120, MaxMp = 120;
    public float ManaShieldPool;
    public Vec2 Pos;
    public Vec2 Vel;
    public float Width = 34, Height = 52;
    public int Facing = 1;
    public bool OnGround;
    public int JumpsLeft = 2;
    public int CoyoteTicks;
    public int JumpBufferTicks;
    public int ComboBufferTicks;
    public int IgnoreOneWayTicks;
    public int LastTapDir;
    public int DoubleTapWindowTicks;
    public HfState State = HfState.Idle;
    public int StateTicks;
    public int InvulnTicks;
    public int HitstopTicks;
    public int SwapDebounceTicks;
    public int SoulReviveTicks;
    public int[] SkillCooldowns = new int[4];
    public int[] SkillLevels = new int[] { 1, 1, 1, 1 };
    public int PotionHpCdTicks;
    public int PotionMpCdTicks;
    public List<ItemInstance> Inventory = new();
    public int MaxBagSlots = 36;
    public LoadoutPreset[] Loadouts = new[] { new LoadoutPreset(), new LoadoutPreset() };
    public int ActiveLoadoutIndex;
    public List<SpiritInstance> ActiveSpirits = new();
    public List<StatusEffectInstance> Statuses = new();
    public Rect2D Hurtbox => new(Pos.X, Pos.Y, Width, Height);
}

public sealed class SaveDataV2
{
    public int SchemaVersion { get; set; } = 2;
    public string Mode { get; set; } = "standard";
    public int SharedGold { get; set; }
    public int HighestUnlockedChapter { get; set; } = 1;
    public List<int> TreasureFragments { get; set; } = new();
    public List<string> UnlockedBadges { get; set; } = new();
    public string? ChecksumSha256 { get; set; }
}
