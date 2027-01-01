namespace ShenbingLegend.Core.Simulation;

public enum PlayerClass { Swordsman, Mage, Archer }
public enum EquipSlot { Weapon, Helmet, Armor, Cape, Boots, Ring, Necklace, Talisman }
public enum HandType { OneHand, TwoHand }
public enum ArmorClass { None, Heavy, Light, Cloth }
public enum ClassRequirement { Any, SwordsmanOnly, MageOnly, ArcherOnly }
public enum WeaponCategory { Sword, Dagger, Shield, Greatsword, Axe, Wand, Tome, OrbFocus, Staff, DualBlades, Scythe, Banner, Bow, Arrow }
public enum Rarity { Common = 0, Rare = 1, Epic = 2, Legend = 3, Mythic = 4, Uncommon = 5 }
public enum LootKind { Gold, Equipment, HpPotion, MpPotion, LuckyGem, LowCrystal, MidCrystal, HighCrystal, SocketGem }
public enum HfState { Idle, Run, DashRun, Jump, DoubleJump, Fall, ClimbLadder, Attack, SkillCast, Hitstun, Knockdown, Dead }
public enum StatusType { Freeze, Slow, Burn, Poison, Stun, Berserk, ManaShield, Invulnerable, SuperArmor }
public enum OrbPhase { Orbit, Homing, Recycled }
public enum BossKind { None, MushroomKing, StrongRabbit, BaDaLu, TreantKing, RedEyeSnake, MonkeyKing, StoneGolem, DarkAssassin, ElementalLord }
public enum MobVisualKind { Slime, Mushroom, Rabbit, Treant, Snake, Monkey, Golem, Shadow, Elemental }

public enum GemKind { Atk = 0, Mag = 1, Crit = 2, CritDmg = 3, Hp = 4, Def = 5, Mp = 6, Speed = 7 }

public sealed record GemSpec(
    string Id,
    GemKind Kind,
    int Tier,
    string Name,
    string ShortTag,
    string StatText,
    string SourceText,
    float Atk = 0f,
    float Mag = 0f,
    float Crit = 0f,
    float CritDmg = 0f,
    float Hp = 0f,
    float Def = 0f,
    float Mp = 0f,
    float MoveSpeed = 0f);

public static class GemCatalog
{
    public static readonly string[] KindPrefixes = { "atk", "mag", "crit", "critdmg", "hp", "def", "mp", "spd" };

    public static readonly GemSpec[] All =
    {
        // 1. 红曜宝石 (物攻 · 绯红剑锋菱切)
        new("atk_1",     GemKind.Atk,     1, "1阶·红曜宝石", "红曜·物攻", "物攻 +8",    "第1~4关怪物/BOSS掉落",  Atk: 8f),
        new("atk_2",     GemKind.Atk,     2, "2阶·红曜宝石", "红曜·物攻", "物攻 +18",   "第5~8关怪物/BOSS掉落",  Atk: 18f),
        new("atk_3",     GemKind.Atk,     3, "3阶·红曜宝石", "红曜·物攻", "物攻 +32",   "第9~11关怪物/BOSS掉落", Atk: 32f),

        // 2. 蓝冥宝石 (魔攻 · 湛蓝水滴晶切)
        new("mag_1",     GemKind.Mag,     1, "1阶·蓝冥宝石", "蓝冥·魔攻", "魔攻 +8",    "第1~4关怪物/BOSS掉落",  Mag: 8f),
        new("mag_2",     GemKind.Mag,     2, "2阶·蓝冥宝石", "蓝冥·魔攻", "魔攻 +18",   "第5~8关怪物/BOSS掉落",  Mag: 18f),
        new("mag_3",     GemKind.Mag,     3, "3阶·蓝冥宝石", "蓝冥·魔攻", "魔攻 +32",   "第9~11关怪物/BOSS掉落", Mag: 32f),

        // 3. 琥珀宝石 (暴击几率 · 琥珀八角星芒)
        new("crit_1",    GemKind.Crit,    1, "1阶·琥珀宝石", "琥珀·暴击", "暴击 +3%",   "第1~4关怪物/BOSS掉落",  Crit: 0.03f),
        new("crit_2",    GemKind.Crit,    2, "2阶·琥珀宝石", "琥珀·暴击", "暴击 +6%",   "第5~8关怪物/BOSS掉落",  Crit: 0.06f),
        new("crit_3",    GemKind.Crit,    3, "3阶·琥珀宝石", "琥珀·暴击", "暴击 +10%",  "第9~11关怪物/BOSS掉落", Crit: 0.10f),

        // 4. 赤焰宝石 (暴击伤害 · 炽橙烈焰棱晶)
        new("critdmg_1", GemKind.CritDmg, 1, "1阶·赤焰宝石", "赤焰·暴伤", "暴伤 +12%",  "第1~4关怪物/BOSS掉落",  CritDmg: 0.12f),
        new("critdmg_2", GemKind.CritDmg, 2, "2阶·赤焰宝石", "赤焰·暴伤", "暴伤 +24%",  "第5~8关怪物/BOSS掉落",  CritDmg: 0.24f),
        new("critdmg_3", GemKind.CritDmg, 3, "3阶·赤焰宝石", "赤焰·暴伤", "暴伤 +40%",  "第9~11关怪物/BOSS掉落", CritDmg: 0.40f),

        // 5. 翠玉宝石 (生命上限 · 翡翠生命护盾)
        new("hp_1",      GemKind.Hp,      1, "1阶·翠玉宝石", "翠玉·生命", "生命 +60",   "第1~4关怪物/BOSS掉落",  Hp: 60f),
        new("hp_2",      GemKind.Hp,      2, "2阶·翠玉宝石", "翠玉·生命", "生命 +140",  "第5~8关怪物/BOSS掉落",  Hp: 140f),
        new("hp_3",      GemKind.Hp,      3, "3阶·翠玉宝石", "翠玉·生命", "生命 +260",  "第9~11关怪物/BOSS掉落", Hp: 260f),

        // 6. 玄铁宝石 (物理防御 · 钢青六角坚壁)
        new("def_1",     GemKind.Def,     1, "1阶·玄铁宝石", "玄铁·防御", "防御 +6",    "第1~4关怪物/BOSS掉落",  Def: 6f),
        new("def_2",     GemKind.Def,     2, "2阶·玄铁宝石", "玄铁·防御", "防御 +14",   "第5~8关怪物/BOSS掉落",  Def: 14f),
        new("def_3",     GemKind.Def,     3, "3阶·玄铁宝石", "玄铁·防御", "防御 +26",   "第9~11关怪物/BOSS掉落", Def: 26f),

        // 7. 紫晶宝石 (魔法上限 · 幻紫月牙晶簇)
        new("mp_1",      GemKind.Mp,      1, "1阶·紫晶宝石", "紫晶·魔力", "魔力 +35",   "第1~4关怪物/BOSS掉落",  Mp: 35f),
        new("mp_2",      GemKind.Mp,      2, "2阶·紫晶宝石", "紫晶·魔力", "魔力 +80",   "第5~8关怪物/BOSS掉落",  Mp: 80f),
        new("mp_3",      GemKind.Mp,      3, "3阶·紫晶宝石", "紫晶·魔力", "魔力 +150",  "第9~11关怪物/BOSS掉落", Mp: 150f),

        // 8. 疾风宝石 (移动速度 · 青碧羽翼斜切)
        new("spd_1",     GemKind.Speed,   1, "1阶·疾风宝石", "疾风·移速", "移速 +5%",   "第1~4关怪物/BOSS掉落",  MoveSpeed: 0.05f),
        new("spd_2",     GemKind.Speed,   2, "2阶·疾风宝石", "疾风·移速", "移速 +10%",  "第5~8关怪物/BOSS掉落",  MoveSpeed: 0.10f),
        new("spd_3",     GemKind.Speed,   3, "3阶·疾风宝石", "疾风·移速", "移速 +16%",  "第9~11关怪物/BOSS掉落", MoveSpeed: 0.16f),
    };

    public static GemSpec? Get(string? id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        if (id.StartsWith("hpdef_")) id = "hp_" + id.Substring(6);
        foreach (var g in All) if (g.Id == id) return g;
        return null;
    }

    public static GemSpec[] ByTier(int tier)
    {
        var list = new List<GemSpec>(8);
        foreach (var g in All) if (g.Tier == tier) list.Add(g);
        return list.ToArray();
    }

    public static int GetDefaultSockets(Rarity r) => r switch
    {
        Rarity.Mythic or Rarity.Legend => 3,
        Rarity.Epic or Rarity.Rare     => 2,
        _                              => 1
    };
}



public sealed record PetSpec(
    string LineId,
    string Name,
    string RoleTag,
    string SignatureSkill,
    string AuraDesc,
    string DropSource,
    int MinChapter,
    int MaxChapter,
    bool IsHealer,
    float AuraCritBonus,
    float AuraPowerPct,
    float AuraMpRegen);

public static class PetCatalog
{
    public const int BasicAttackCooldownTicks = 180; // 全宠物统一 3.0s 基准普通攻击周期（仅金币圈内有怪时计时，实际每次在固定时间窗内随机时间点触发）
    public const float BasicAttackWindowJitterRatio = 0.20f; // 普攻固定时间窗随机偏移比例 (±20%: 3.0s 基准窗内 [2.40s..3.60s] 随机点出击)
    public const float SkillWindowJitterRatio = 0.15f;       // 技能固定时间窗随机偏移比例 (±15%: 在每个基准技能时间段内随机时间点释放)

    public static (int Nominal, int MinFirstWindow, int MaxFirstWindow, int HalfWindow) GetBasicCooldownWindow(float cdMult = 1f)
    {
        int nominal = Math.Max(90, (int)MathF.Round(BasicAttackCooldownTicks * cdMult));
        int half = Math.Max(10, (int)MathF.Round(nominal * BasicAttackWindowJitterRatio));
        return (nominal, Math.Max(66, nominal - half), nominal + half, half);
    }

    public static (int Nominal, int MinFirstWindow, int MaxFirstWindow, int HalfWindow) GetSkillCooldownWindow(string? lineId, int evolutionForm, float cdMult = 1f)
    {
        int nominal = Math.Max(120, (int)MathF.Round(GetSkillCooldownTicks(lineId, evolutionForm) * cdMult));
        int half = Math.Max(12, (int)MathF.Round(nominal * SkillWindowJitterRatio));
        return (nominal, Math.Max(90, nominal - half), nominal + half, half);
    }

    public static readonly PetSpec[] All =
    {
        new("purple_moon",  "紫月兽",   "冰霜暴击型",     "冰山一角",   "暴击 +4% · 攻魔 +6%",               "原色村的树林(第2关) BOSS壮壮兔 50%概率掉落",   2,  2, false, 0.04f, 0.06f, 0f),
        new("water_fairy",  "沃特宝",   "群体治愈型",     "完美愈合",   "回蓝 +2.2/s · 群体回复",            "吧嗒路(第4关) BOSS吧嗒路 50%概率掉落",        4,  4, true,  0f,    0f,    2.2f),
        new("stone_golem",  "石像恶魔", "重装爆发型",     "石拳重击",   "暴击 +3% · 攻魔 +8%",               "软云坡(第12关) BOSS精英软云石魔 50%概率掉落", 12, 12, false, 0.03f, 0.08f, 0f),
        new("frost_dragon", "天穹冰龙", "皇室飞行破甲型", "凛冬龙皇破", "暴击 +5% · 攻魔 +10% · 回蓝 +1.5/s", "商店「灵宠」专栏限定兑换（地图绝不掉落）",      0,  0, false, 0.05f, 0.10f, 1.5f),
        new("flame_tiger",  "赤焰华虎", "皇室狂战灼烧型", "焚天虎皇破", "暴击 +6% · 攻魔 +12%",               "商店「灵宠」专栏限定兑换（地图绝不掉落）",      0,  0, false, 0.06f, 0.12f, 0f),
    };

    public static bool CanFly(string? lineId) => lineId == "frost_dragon";
    public static float GetCoinRadius(string? lineId) => lineId == "frost_dragon" ? 480f : (lineId == "flame_tiger" ? 440f : 380f);
    public static float GetLeashDistance(string? lineId) => lineId == "frost_dragon" ? 560f : 450f;

    public static int GetSkillCooldownTicks(string? lineId, int evolutionForm) => Math.Clamp(evolutionForm, 1, 4) switch
    {
        1 => 300, // 5.0s
        2 => 300, // 5.0s
        3 => 480, // 8.0s
        _ => (lineId == "frost_dragon" || lineId == "flame_tiger") ? 900 : 720, // 商店皇家双神宠(冰龙/华虎)第4形态终极奥义均为 15.0s (900帧)，普通三宠为 12.0s (720帧)
    };

    public static PetSpec? Get(string? lineId)
    {
        if (string.IsNullOrEmpty(lineId)) return null;
        foreach (var p in All) if (p.LineId == lineId) return p;
        return null;
    }

    public static PetSpec? ForChapterBoss(int chapter) => chapter switch
    {
        2  => All[0], // 原色村的树林 -> 紫月兽
        4  => All[1], // 吧嗒路       -> 沃特宝
        12 => All[2], // 软云坡       -> 石像恶魔
        _  => null    // 其余关卡 BOSS 不掉落宠物
    };

    public static (string Name, string SkillName, string SkillDesc) GetFormMeta(string? lineId, bool isHealer, int form)
    {
        int f = Math.Clamp(form, 1, 4);
        if (isHealer || lineId == "water_fairy")
        {
            return f switch
            {
                1 => ("沃特种子", "嫩芽露珠", "弹跳为血量最低的队友回血"),
                2 => ("沃特宝",   "完美愈合", "跃起洒水，全队回血并少量回蓝"),
                3 => ("沃特花仙", "莲华甘露", "陆行 · 3s水滴普攻 + 8s全队回血回蓝+4秒泉雾回复"),
                _ => ("圣泉花灵神", "圣泉庇护", "陆行 · 3s水滴普攻 + 12s全队高额回复+8秒水盾减伤15%"),
            };
        }
        if (lineId == "frost_dragon")
        {
            return f switch
            {
                1 => ("霜鳞幼龙",     "寒霜龙息",   "自由飞行 · 3s龙牙普攻 + 5s扇形龙息穿2敌减速"),
                2 => ("寒冰飞龙",     "冰旋龙卷",   "自由飞行 · 3s龙牙普攻 + 5s冰旋龙卷穿4敌冰冻"),
                3 => ("极冰巨龙",     "霜星龙牙破", "自由飞行 · 3s龙牙普攻 + 8s双追踪龙矛与冰棱阵爆裂"),
                _ => ("天穹冰霜龙皇", "凛冬龙皇破", "自由飞行 · 15s极光龙息洪流+寒霜破甲削韧+7秒12%减伤龙鳞霜环"),
            };
        }
        if (lineId == "flame_tiger")
        {
            return f switch
            {
                1 => ("豆豆虎",     "火爪飞扑",   "陆行 · 3s撕咬+5s火爪穿2敌挂10s灼烧(主人攻其减抗30%/吸血+3%)"),
                2 => ("烈焰战虎",   "炎轮冲锋",   "陆行 · 3s撕咬+5s炎轮穿4敌叠2层10s灼烧(主人攻其减抗30%/吸血+3%)"),
                3 => ("赤炎猛虎王", "爆炎虎啸破", "陆行 · 3s撕咬+8s爆炎火浪叠满3层10s灼烧(主人攻其减抗30%/吸血+3%)"),
                _ => ("焚天炎皇虎", "焚天虎皇破", "陆行 · 15s焚天火海削韧+满层10s灼烧+主人8秒嗜血(药水+6%/灼烧+3%)"),
            };
        }
        if (lineId == "stone_golem")
        {
            return f switch
            {
                1 => ("石子怪",   "滚石顶撞", "陆行 · 3s直拳普攻 + 5s缩球猛撞单体击退"),
                2 => ("石像怪",   "石拳连锤", "陆行 · 3s直拳普攻 + 5s左右重拳2段连击"),
                3 => ("石像恶魔", "紫晶重拳", "陆行 · 3s直拳普攻 + 8s蓄力前方扇形紫晶冲击波"),
                _ => ("熔晶霸主", "熔岩晶爆", "陆行 · 3s直拳普攻 + 12s腾空砸地AOE+减速+双追踪晶刺"),
            };
        }
        return f switch
        {
            1 => ("紫月幼兽", "冰露吐息", "陆行 · 3s寒星普攻 + 5s凝结强力寒冰珠命中单体"),
            2 => ("紫月兽",   "寒霜冰锥", "陆行 · 3s寒星普攻 + 5s高速寒霜冰锥+冰冻减速"),
            3 => ("紫月神兽", "双星冰棱", "陆行 · 3s寒星普攻 + 8s齐发2枚高伤追踪冰棱"),
            _ => ("星蚀月神", "星月极光", "陆行 · 3s寒星普攻 + 12s三连穿透追踪星弹+大冰环减速"),
        };
    }

    public static void SyncEvolutionIdentity(SpiritInstance sp)
    {
        var meta = GetFormMeta(sp.LineId, sp.IsHealer, sp.EvolutionForm);
        sp.Name = meta.Name;
        sp.SignatureSkill = meta.SkillName;
    }

    public static SpiritInstance CreateInstance(PetSpec spec)
    {
        // 双轨成长：新获得的宠物从 Lv.1 幼体小豆豆形态起步，Lv.10/Lv.20 自动进化，Lv.20+3★ 觉醒变异究极体
        int stage = 1;
        int lv = 1;
        float hpMult = spec.LineId == "stone_golem" ? 1.35f : ((spec.LineId == "frost_dragon" || spec.LineId == "flame_tiger") ? 1.28f : 1.0f);
        float maxHp = MathF.Round((180f + lv * 16f) * hpMult);
        var meta = GetFormMeta(spec.LineId, spec.IsHealer, 1);
        return new()
        {
            Id = $"shared_{spec.LineId}",
            LineId = spec.LineId,
            Name = meta.Name,
            Stage = stage,
            Level = lv,
            Hp = maxHp,
            MaxHp = maxHp,
            IsHealer = spec.IsHealer,
            HasAutoPickup = true,
            SignatureSkill = meta.SkillName,
            AuraCritBonus = spec.AuraCritBonus,
            AuraPowerPct = spec.AuraPowerPct,
            AuraMpRegen = spec.AuraMpRegen
        };
    }
}

public sealed class PoisonCloudHazard
{
    public float X;
    public float Y;
    public float Radius = 72f;
    public int TicksLeft = 240;
    public float Damage = 14f;
    public int ActivationGraceTicks;
    public int MaxGraceTicks;
    public int DamageCd;
    public Dictionary<int, int> PerPlayerCd = new();
}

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

public enum SpiritMode { Attack = 0, Assist = 1, Follow = 2 }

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
    public int ItemSlotPressed;  // 0 = none, 1..4 = item belt slot
    public bool PotionHpPressed;
    public bool PotionMpPressed;
    public bool CycleSpiritModePressed;
    public bool PetFusionPressed;
    public bool SprintHeld;
}

public sealed class StatBlock
{
    public float MaxHp, MaxMp, Atk, Mag, Def;
    public float Acc = 0.0f, Eva = 0.02f;
    public float CritRate = 0.08f, CritDmg = 1.75f;
    public float AttackSpeed = 1.0f, MoveSpeed = 1.0f, Cdr = 0.0f;
    public float LifeSteal = 0.0f, FlatPen = 0.0f, PctPen = 0.0f, BlockChance = 0.0f;
    public float MpRegenPerSec = 5.0f;
    public float BowRangeMult = 1.0f;
    public int ArrowPierceCount = 0;
    public bool AirTripleBonusSet = false;
    public bool PierceRampBonusSet = false;
}

public sealed class WeaponTemplate
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public EquipSlot Slot { get; set; } = EquipSlot.Weapon;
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
    public EquipSlot Slot { get; set; } = EquipSlot.Weapon;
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
    public float BonusHp { get; set; }
    public float BonusMp { get; set; }
    public float MoveSpeedBonus { get; set; }
    public List<string> Affixes { get; set; } = new();
    public List<string> SocketedGems { get; set; } = new();
    public int MaxSockets { get; set; }
    public int WeaponSubKind { get; set; } = 0; // Bow: 0=疾风反曲弓, 1=苍鹰长弓, 2=龙骨战弓; Arrow: 0=破甲重簇箭, 1=锯齿短柄刺箭, 2=鸣镝裂风羽箭
    public float BowRangeBonus { get; set; } = 0f;
    public int ArrowPierce { get; set; } = 0;
    public float BaseAttackSpeed { get; set; } = -1f;
    public float BaseCrit { get; set; } = -1f;
    public float BaseBowRangeBonus { get; set; } = -1f;
    public int BaseArrowPierce { get; set; } = -1;
    public int EffectiveMaxSockets => Category == WeaponCategory.Bow
        ? (MaxSockets > 0 ? MaxSockets : (EquipmentCatalog.GetRarityRank(Rarity) >= 3 ? 2 : 1))
        : (Category == WeaponCategory.Arrow
            ? (MaxSockets > 0 ? MaxSockets : (EquipmentCatalog.GetRarityRank(Rarity) >= 2 ? 1 : 0))
            : (IsOffHandOnly ? 0 : (MaxSockets > 0 ? MaxSockets : GemCatalog.GetDefaultSockets(Rarity))));
    public ArmorClass ArmorClass { get; set; } = ArmorClass.None;
    public ClassRequirement ClassReq { get; set; } = ClassRequirement.Any;
    public int LevelReq { get; set; } = 1;
    public int InfuseLevel { get; set; } = 1;
    public int EnhanceFailBlessing { get; set; } = 0;
    public string? GodPassiveId { get; set; }
    public string? GodPassiveDesc { get; set; }
    public float BaseAtk { get; set; } = -1f;
    public float BaseMag { get; set; } = -1f;
    public float BaseDef { get; set; } = -1f;
    public float BaseBonusHp { get; set; } = -1f;
    public float BaseBonusMp { get; set; } = -1f;
    public int SpentLowCrystals { get; set; }
    public int SpentMidCrystals { get; set; }
    public int SpentHighCrystals { get; set; }
    public string? SetId { get; set; }
    public bool IsLocked { get; set; }
    public Dictionary<string, float> CustomStats { get; set; } = new();
    public Dictionary<string, string> MetaTags { get; set; } = new();
    [System.Text.Json.Serialization.JsonExtensionData]
    public Dictionary<string, System.Text.Json.JsonElement>? ExtensionData { get; set; }

    /// <summary>
    /// 盾牌、魔典、法球、战旗属于副手专精装备，仅允许装备在副手槽位。
    /// </summary>
    public bool IsOffHandOnly => Slot == EquipSlot.Weapon &&
        (Category is WeaponCategory.Shield or WeaponCategory.Tome or WeaponCategory.OrbFocus or WeaponCategory.Banner or WeaponCategory.Bow);

    public bool IsGodWeapon => Slot == EquipSlot.Weapon && Rarity is Rarity.Legend or Rarity.Mythic;

    /// <summary>
    /// 装备出售价格（按品质 + 单手/双手/副手定位差异换算共享金币）。
    /// </summary>
    public int SellValue => EquipmentCatalog.GetSellGoldForItem(this) + EnhanceLevel * 45;

    /// <summary>
    /// 装备拆解产出灵能（普通3 / 精良10 / 稀有30 / 史诗90 / 神兵300）。
    /// </summary>
    public int DismantleEnergyValue => EquipmentCatalog.GetDismantleEnergy(Rarity);
}

public sealed class LoadoutPreset
{
    public bool IsTwoHanded { get; set; }
    public string? RightHandUuid { get; set; }
    public string? LeftHandUuid { get; set; }
    public string? TwoHandUuid { get; set; }
    [System.Text.Json.Serialization.JsonExtensionData]
    public Dictionary<string, System.Text.Json.JsonElement>? ExtensionData { get; set; }
}

public sealed class StatusEffectInstance
{
    public StatusType Type { get; set; }
    public int RemainingTicks { get; set; }
    public int TickInterval { get; set; } = 30;
    public int TickAccumulator { get; set; }
    public int Stacks { get; set; } = 1;
    public float Magnitude { get; set; }
    public int SourcePlayerIndex { get; set; } = 0;
    public bool IsTigerBurn { get; set; }
    public int TigerOwnerMask { get; set; }
}

public sealed class HomingOrbEntity
{
    public bool Active;
    public OrbPhase Phase;
    public int OwnerPlayerIndex;
    public int SpawnOrdinal;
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
    public bool AllowGearProc;
    public int FusionTheme; // 0 = normal, 1 = Frost-Dragon frost wheel, 2 = Flame-Tiger flame wheel
    public int FusionEvoForm;
    public int FusionStarLevel;
    public float CurveSign;
}

public sealed class SpiritInstance
{
    public string Id { get; set; } = "";
    public string LineId { get; set; } = "";
    public string Name { get; set; } = "";
    public int Stage { get; set; } = 1; // 1=Junior, 2=Mid, 3=Senior
    public int StarLevel { get; set; } = 0; // 0..3 重复宠物喂养升星（最高3星）
    public int EvolutionForm => (Stage >= 3 && StarLevel >= 3) ? 4 : Math.Clamp(Stage, 1, 3);
    public int Level { get; set; } = 1;
    public int Exp { get; set; }
    public int ExpNext => 80 + Math.Max(1, Level) * 45;
    public float Hp { get; set; } = 120;
    public float MaxHp { get; set; } = 120;
    public float Mp { get; set; } = 80;
    public float MaxMp { get; set; } = 80;
    public bool IsHealer { get; set; }
    public bool HasAutoPickup { get; set; } = true; // 原版宠物被动：自动拾取金币、药水、幸运石与掉落装备
    public string SignatureSkill { get; set; } = "冰冻术";
    public int DownedTicks { get; set; }
    public int HitFlashTicks { get; set; }
    public int InvulnTicks { get; set; }
    [System.Text.Json.Serialization.JsonIgnore] public int HurtRecoilTicks { get; set; }
    [System.Text.Json.Serialization.JsonIgnore] public int HurtDir { get; set; } = 1;
    public int ReviveFlashTicks { get; set; }
    public int ActionCooldownTicks { get; set; }
    public int BasicAttackCooldownTicks { get; set; }
    [System.Text.Json.Serialization.JsonIgnore] public int SkillWindowOffsetTicks { get; set; }
    [System.Text.Json.Serialization.JsonIgnore] public int BasicWindowOffsetTicks { get; set; }
    [System.Text.Json.Serialization.JsonIgnore] public bool NaturalSkillWindowReady { get; set; }
    [System.Text.Json.Serialization.JsonIgnore] public bool NaturalBasicWindowReady { get; set; }
    [System.Text.Json.Serialization.JsonIgnore] public bool OnGround { get; set; }
    public Vec2 Pos;
    public Vec2 Vel;
    public int Facing = 1;
    public float WalkPhase = 0f;
    public int ActionAnimTicks = 0;
    public int ActionAnimKind = 0; // 0=none, 1=golem_punch, 2=moon_cast, 3=water_heal
    public int AbsorbPulseTicks = 0;
    public bool IsAbsorbingLoot = false;
    public float AuraCritBonus { get; set; }
    public float AuraPowerPct { get; set; }
    public float AuraMpRegen { get; set; }
    public List<string> Traits { get; set; } = new();
    public Dictionary<string, float> CustomStats { get; set; } = new();
    public Dictionary<string, string> MetaTags { get; set; } = new();
    [System.Text.Json.Serialization.JsonExtensionData]
    public Dictionary<string, System.Text.Json.JsonElement>? ExtensionData { get; set; }
    [System.Text.Json.Serialization.JsonIgnore] public int PendingSkillTicks;
    [System.Text.Json.Serialization.JsonIgnore] public int PendingSkillKind; // 12=石拳连锤第2段, 14=熔岩晶爆落地砸地
    [System.Text.Json.Serialization.JsonIgnore] public int PendingSkillTargetId = -1;
    [System.Text.Json.Serialization.JsonIgnore] public float PendingSkillMult;
    [System.Text.Json.Serialization.JsonIgnore] public int PendingSkillDir = 1;
    // 赤焰华虎专属行为状态机：0=驻足停顿(停一停), 1=闲庭漫步(走一走), 2=猎食疾奔(遇敌冲锋/远距追主)
    [System.Text.Json.Serialization.JsonIgnore] public int TigerGaitMode = 0;
    [System.Text.Json.Serialization.JsonIgnore] public int TigerStrollPhaseTicks = 36;
    [System.Text.Json.Serialization.JsonIgnore] public int TigerStrollStepIndex = 0;
    [System.Text.Json.Serialization.JsonIgnore] public float TigerStrollOffsetX = 0f;
}

public sealed class EnemyEntity
{
    public int Id;
    public string TemplateId = "";
    public string Name = "";
    public bool IsBoss;
    public BossKind BossKind = BossKind.None;
    public MobVisualKind VisualKind = MobVisualKind.Slime;
    public int BossPhase = 1;
    public int BossChannelTicks;
    public int BossChannelMaxTicks = 95;
    public int ArmorBreakTicks;
    public int ArmorBreakMaxTicks = 180;
    public int BossPoiseIdleTicks;
    public int BossHealChannelCdTicks;
    public int MobAttackWindupTicks;
    public int MobAttackWindupMaxTicks = 12;
    public int MobPostAttackHoldTicks;
    public int MobRangedWindupTicks;
    public int MobRangedWindupMaxTicks = 14;
    public int MobRangedPendingDir = -1;
    public int BossEnrageTicks;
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
    public int HurtRecoilTicks;
    public int HurtDir = -1;
    public int FreezeTicks;
    public int AttackCooldownTicks;
    public int HitFlashTicks;
    [System.Text.Json.Serialization.JsonIgnore] public int HitstopTicks;
    [System.Text.Json.Serialization.JsonIgnore] public int HitstopIcdTicks;
    public int BossSkillCdTicks = 150;
    public int BossSlamWarnTicks;
    public int BossSlamWarnMaxTicks = 26;
    public int BossCastWindupTicks;
    public int BossCastWindupMaxTicks = 18;
    public int BossPendingSkillCode;
    public int BossPostCastHoldTicks;
    [System.Text.Json.Serialization.JsonIgnore] public int BossLungeStrikeTicks;
    [System.Text.Json.Serialization.JsonIgnore] public int BossLungeHitMask;
    [System.Text.Json.Serialization.JsonIgnore] public int BossSkillCount;
    [System.Text.Json.Serialization.JsonIgnore] public int BossBasicHitCounter;
    [System.Text.Json.Serialization.JsonIgnore] public int BossCounterCdTicks;
    [System.Text.Json.Serialization.JsonIgnore] public int BossSpinTicks;
    [System.Text.Json.Serialization.JsonIgnore] public int BasicHitStreak;
    [System.Text.Json.Serialization.JsonIgnore] public int BasicHitWindowTicks;
    [System.Text.Json.Serialization.JsonIgnore] public int MobGritTicks;
    [System.Text.Json.Serialization.JsonIgnore] public int MobDashCdTicks;
    [System.Text.Json.Serialization.JsonIgnore] public int MobProvokedTicks;
    [System.Text.Json.Serialization.JsonIgnore] public int BossPoiseImmunityTicks;
    [System.Text.Json.Serialization.JsonIgnore] public int BossLastPetPoiseTick = -999;
    public float BossPoise;
    public int BossBlinkWarnTicks;
    public int BossBlinkWarnMaxTicks = 32;
    public float BossBlinkTargetX;
    public float BossBlinkTargetY;
    [System.Text.Json.Serialization.JsonIgnore] public bool SkipNextInterp;
    public int BossLastSkillIdx = -1;
    public bool BossEnragedOnce;
    public int MobRangedCdTicks = 90;
    [System.Text.Json.Serialization.JsonIgnore] public int AggroTargetPlayerIndex = -1;
    public HashSet<int> HitByAttackIds = new();
    public List<StatusEffectInstance> Statuses = new();
    public Rect2D Hurtbox => new(Pos.X, Pos.Y, Width, Height);

    public bool HasAnyBurn
    {
        get
        {
            for (int i = 0; i < Statuses.Count; i++)
                if (Statuses[i].Type == StatusType.Burn && Statuses[i].RemainingTicks > 0) return true;
            return false;
        }
    }

    public bool HasTigerBurnFrom(int playerIndex)
    {
        if (playerIndex < 0 || playerIndex >= 8) return false;
        int bit = 1 << playerIndex;
        for (int i = 0; i < Statuses.Count; i++)
        {
            var s = Statuses[i];
            if (s.Type == StatusType.Burn && s.IsTigerBurn && s.RemainingTicks > 0 && (s.TigerOwnerMask & bit) != 0)
                return true;
        }
        return false;
    }

    public int GetTigerBurnStacks()
    {
        for (int i = 0; i < Statuses.Count; i++)
        {
            var s = Statuses[i];
            if (s.Type == StatusType.Burn && s.IsTigerBurn && s.RemainingTicks > 0)
                return Math.Clamp(s.Stacks, 1, 3);
        }
        return 0;
    }
}

public sealed class PlayerEntity
{
    public int HurtRecoilTicks;
    public int HurtDir = -1;
    public int PlayerIndex;
    public string Name = "冒险者";
    public PlayerClass Class;
    public int Level = 1;
    public int Exp;
    public int ExpNext = 220;
    public float Hp = 220, MaxHp = 220;
    public float Mp = 120, MaxMp = 120;
    public float ManaShieldPool;
    public Vec2 Pos;
    public Vec2 Vel;
    public float Width = 26, Height = 42;
    public int Facing = 1;
    public bool OnGround;
    [System.Text.Json.Serialization.JsonIgnore] public bool IsSprinting;
    public int JumpsLeft = 2;
    public int CoyoteTicks;
    public int JumpBufferTicks;
    public int ComboBufferTicks;
    public bool SwapBufferFlag;
    public bool PotionHpBufferFlag;
    public bool PotionMpBufferFlag;
    [System.Text.Json.Serialization.JsonIgnore] public bool SpiritModeBufferFlag;
    [System.Text.Json.Serialization.JsonIgnore] public bool PetFusionBufferFlag;
    public const int PetFusionCastDurationTicks = 90;       // 1.5s @ 60fps invincible rising transformation
    public const int PetFusionActiveDurationTicks = 1200;   // 20.0s @ 60fps active fusion combat empowerment
    public const int PetFusionCooldownDurationTicks = 5400; // 90.0s @ 60fps cooldown (paused during 1.5s cast)
    public const int PetFusionLandingGraceTicks = 15;       // 0.25s @ 60fps post-touchdown grace I-frame
    public const int PetFusionWingFlapDurationTicks = 15;   // 1 jump = 1 crisp single wing-flap cycle
    [System.Text.Json.Serialization.JsonIgnore] public int FusionCastTicks;
    [System.Text.Json.Serialization.JsonIgnore] public int FusionActiveTicks;
    [System.Text.Json.Serialization.JsonIgnore] public int FusionCooldownTicks;
    [System.Text.Json.Serialization.JsonIgnore] public string FusionPetLineId = "";
    [System.Text.Json.Serialization.JsonIgnore] public int FusionEvoForm;
    [System.Text.Json.Serialization.JsonIgnore] public int FusionStarLevel;
    [System.Text.Json.Serialization.JsonIgnore] public float FusionCastAnchorX;
    [System.Text.Json.Serialization.JsonIgnore] public float FusionCastBaseY;
    [System.Text.Json.Serialization.JsonIgnore] public bool FusionCastWasGrounded;
    [System.Text.Json.Serialization.JsonIgnore] public Vec2 FusionPetOriginPos;
    [System.Text.Json.Serialization.JsonIgnore] public int FusionPetOriginFacing = 1;
    [System.Text.Json.Serialization.JsonIgnore] public int FusionWingFlapTicks;
    [System.Text.Json.Serialization.JsonIgnore] public int FusionRevertShimmerTicks;
    public bool IsPetFusionCasting => FusionCastTicks > 0;
    public bool IsPetFused => FusionCastTicks <= 0 && FusionActiveTicks > 0;
    public bool IsPetFusionBusy => FusionCastTicks > 0 || FusionActiveTicks > 0;
    public float FusionCastProgress01 => FusionCastTicks > 0
        ? Math.Clamp(1f - FusionCastTicks / (float)PetFusionCastDurationTicks, 0f, 1f)
        : 0f;
    public bool IsFusionArmorVisible => IsPetFused || (FusionCastTicks > 0 && FusionCastProgress01 >= 0.50f);
    public bool IsFrostDragonFused => IsPetFusionBusy && FusionPetLineId == "frost_dragon";
    public bool IsFlameTigerFused => IsPetFusionBusy && FusionPetLineId == "flame_tiger";
    public int MaxJumpCount => (IsPetFused && FusionPetLineId == "frost_dragon") ? 3 : 2;
    public void ClearPetFusionState(bool resetCooldown = false)
    {
        FusionCastTicks = 0;
        FusionActiveTicks = 0;
        if (resetCooldown) FusionCooldownTicks = 0;
        FusionPetLineId = "";
        FusionEvoForm = 0;
        FusionStarLevel = 0;
        FusionWingFlapTicks = 0;
        FusionRevertShimmerTicks = 0;
        PetFusionBufferFlag = false;
        if (JumpsLeft > 2) JumpsLeft = 2;
        CachedStatsTick = -1;
    }
    public bool IsCharging;
    public float ChargeProgress;
    public int ChargeHoldTicks;
    public int ChargeFullFlashTicks;
    public bool ChargeInterruptedLock;
    public int IgnoreOneWayTicks;
    [System.Text.Json.Serialization.JsonIgnore] public float IgnoreOneWayOriginY;
    public HfState State = HfState.Idle;
    public int StateTicks;
    public int InvulnTicks;
    public int HitstopTicks;
    public int SwapDebounceTicks;
    public int SoulReviveTicks;
    public int PartnerReviveTicks;
    public int PartnerReviveGraceTicks;
    public float DownedScreenX = -1f;
    public int ReviveFlashTicks;
    public int RemainingRevives = 0; // 2011原版标准模式无每关免费3条命（依赖复活药水与双人救援）
    public int CodexUnlockedCount;
    public int PetShieldTicks; // 圣泉庇护 水盾减伤15%
    public int DragonScaleShieldTicks; // 天穹冰霜龙皇 7秒龙鳞霜环减伤12%
    public int PetMistTicks;   // 莲华甘露 持续泉雾回血
    public float PetMistPowerMult = 1f; // 莲华甘露持续回血倍率（随星级与协同缩放）
    public float PetMistHealAccum;      // 每30tick飘字累计回血量
    public int[] SkillCooldowns = new int[4];
    public int[] SkillLevels = new int[] { 1, 1, 1, 1 };
    public int SkillPoints = 1;
    public int PotionHpCdTicks;
    public int PotionMpCdTicks;
    public int PotionReviveCdTicks;
    public int PotionPowerCdTicks;
    public int PotionVampCdTicks;
    public int PotionSpeedCdTicks;

    // 30-second (1800-tick) temporary percentage potion buffs (non-stacking within same category; cleared on death/stage change)
    public int BuffPowerTicks;
    public float BuffPowerPct;
    public int BuffPowerTier;

    public int BuffVampTicks;
    public float BuffVampPct;
    public int BuffVampTier;
    public int BuffVampIcdTicks;
    [System.Text.Json.Serialization.JsonIgnore] public int EquipLifeStealIcdTicks;
    public int BuffVampPulseTicks; // Subtle chest crimson glint ticks on bloodthirst hit
    public int TigerVampTicks;     // 8-second (480-tick) Form-4 焚天炎皇虎 passive bloodthirst state (12% base, +6% potion synergy!)
    [System.Text.Json.Serialization.JsonIgnore] public int LastVampHealTick = -999;
    [System.Text.Json.Serialization.JsonIgnore] public int LastVampHealTargetValue = 0;
    [System.Text.Json.Serialization.JsonIgnore] public Dictionary<string, int> PetLineSkillCooldownTicks { get; set; } = new();
    [System.Text.Json.Serialization.JsonIgnore] public Dictionary<string, int> PetLineBasicCooldownTicks { get; set; } = new();

    public float GetActiveOmnivampPct(bool againstBurningTarget = false, bool tigerBurnBonusEligible = false)
    {
        float pct = 0f;
        bool tigerFused = IsPetFused && FusionPetLineId == "flame_tiger";
        float tigerBaseVamp = TigerVampTicks > 0
            ? 0.12f
            : (tigerFused ? (FusionEvoForm >= 4 ? 0.12f : 0.08f) : 0f);
        if (tigerBaseVamp > 0f)
        {
            float potSyn = (TigerVampTicks > 0 || FusionEvoForm >= 4) ? 0.06f : 0.04f;
            pct = BuffVampTicks > 0 ? (MathF.Max(tigerBaseVamp, BuffVampPct) + potSyn) : tigerBaseVamp;
        }
        else if (BuffVampTicks > 0)
            pct = BuffVampPct;

        if (againstBurningTarget && (tigerBurnBonusEligible || tigerFused || TigerVampTicks > 0 || (ActiveSpirit != null && ActiveSpirit.DownedTicks <= 0 && ActiveSpirit.LineId == "flame_tiger")))
            pct += 0.03f;
        return pct;
    }

    public int BuffSpeedTicks;
    public float BuffSpeedPct;
    public int BuffSpeedTier;

    public int PotionDrinkAuraTicks;
    public int PotionDrinkAuraKind;

    public int GetPotionCooldownTicks(PotionCategory cat) => cat switch
    {
        PotionCategory.HpRecovery => PotionHpCdTicks,
        PotionCategory.MpRecovery => PotionMpCdTicks,
        PotionCategory.Revive => PotionReviveCdTicks,
        PotionCategory.DualPowerBuff => PotionPowerCdTicks,
        PotionCategory.OmnivampBuff => PotionVampCdTicks,
        PotionCategory.MoveSpeedBuff => PotionSpeedCdTicks,
        _ => 0
    };

    public void SetPotionCooldownTicks(PotionCategory cat, int ticks)
    {
        switch (cat)
        {
            case PotionCategory.HpRecovery: PotionHpCdTicks = ticks; break;
            case PotionCategory.MpRecovery: PotionMpCdTicks = ticks; break;
            case PotionCategory.Revive: PotionReviveCdTicks = ticks; break;
            case PotionCategory.DualPowerBuff: PotionPowerCdTicks = ticks; break;
            case PotionCategory.OmnivampBuff: PotionVampCdTicks = ticks; break;
            case PotionCategory.MoveSpeedBuff: PotionSpeedCdTicks = ticks; break;
        }
    }

    public void ClearTemporaryPotionBuffs()
    {
        BuffPowerTicks = 0; BuffPowerPct = 0f; BuffPowerTier = 0;
        BuffVampTicks = 0;  BuffVampPct = 0f;  BuffVampTier = 0; BuffVampIcdTicks = 0; BuffVampPulseTicks = 0;
        LastVampHealTick = -999; LastVampHealTargetValue = 0;
        BuffSpeedTicks = 0; BuffSpeedPct = 0f; BuffSpeedTier = 0;
        PotionDrinkAuraTicks = 0;
        CachedStatsTick = -1;
    }
    public const int MaxItemBeltSlots = 4;
    public PotionBeltSlot[] ItemBelt = new[] { new PotionBeltSlot(), new PotionBeltSlot(), new PotionBeltSlot(), new PotionBeltSlot() };
    [System.Text.Json.Serialization.JsonIgnore] public int PendingUseItemSlot = -1;
    [System.Text.Json.Serialization.JsonIgnore] public int LastMoveInputX;
    [System.Text.Json.Serialization.JsonIgnore] public int LastCastHintTick = -999;
    public List<ItemInstance> Inventory = new();
    public int MaxBagSlots = 360; // 10页 × 36格 = 360格共用背包
    public LoadoutPreset[] Loadouts = new[] { new LoadoutPreset(), new LoadoutPreset() };
    public int ActiveLoadoutIndex;
    public Dictionary<EquipSlot, string?> EquippedGear = new();
    public List<SpiritInstance> ActiveSpirits = new();
    public int ActiveSpiritIndex = 0;
    public SpiritInstance? ActiveSpirit =>
        ActiveSpirits.Count > 0
            ? ActiveSpirits[Math.Clamp(ActiveSpiritIndex, 0, ActiveSpirits.Count - 1)]
            : null;
    public SpiritMode SpiritMode = SpiritMode.Attack;
    public List<StatusEffectInstance> Statuses = new();
    public Dictionary<string, string?> ExtraEquippedSlots = new();
    public Dictionary<string, int> ExtraSkillLevels = new();
    public Dictionary<string, float> CustomAttributes = new();
    public List<string> UnlockedTalents = new();
    [System.Text.Json.Serialization.JsonIgnore] public Dictionary<string, System.Text.Json.JsonElement>? SaveExtensionData;
    [System.Text.Json.Serialization.JsonIgnore] internal readonly StatBlock CachedStats = new();
    [System.Text.Json.Serialization.JsonIgnore] internal int CachedStatsTick = -1;
    public Rect2D Hurtbox => new(Pos.X, Pos.Y, Width, Height);
}

public sealed class SavedPlayerState
{
    public int PlayerIndex { get; set; }
    public string Name { get; set; } = "冒险者";
    public PlayerClass Class { get; set; }
    public int Level { get; set; } = 1;
    public int Exp { get; set; }
    public int ExpNext { get; set; } = 130;
    public float Hp { get; set; } = 220f;
    public float Mp { get; set; } = 120f;
    public int[] SkillLevels { get; set; } = new[] { 1, 1, 1, 1 };
    public int SkillPoints { get; set; } = 1;
    public int ActiveLoadoutIndex { get; set; }
    public LoadoutPreset[] Loadouts { get; set; } = new[] { new LoadoutPreset(), new LoadoutPreset() };
    public Dictionary<EquipSlot, string?> EquippedGear { get; set; } = new();
    public Dictionary<string, string?> ExtraEquippedSlots { get; set; } = new();
    public Dictionary<string, int> ExtraSkillLevels { get; set; } = new();
    public Dictionary<string, float> CustomAttributes { get; set; } = new();
    public List<string> UnlockedTalents { get; set; } = new();
    public SpiritMode SpiritMode { get; set; } = SpiritMode.Attack;
    public List<SpiritInstance> ActiveSpirits { get; set; } = new();
    public int ActiveSpiritIndex { get; set; } = 0;
    public int HpPotions { get; set; } = 8;
    public int MpPotions { get; set; } = 8;
    public int FusionCooldownTicks { get; set; }
    public List<PotionBeltSlot> ItemBelt { get; set; } = new();
    [System.Text.Json.Serialization.JsonExtensionData]
    public Dictionary<string, System.Text.Json.JsonElement>? ExtensionData { get; set; }
}

public enum StageDifficulty
{
    Easy = 0,
    Normal = 1,
    Hard = 2,
    Hell = 3
}

public sealed class StageProgressRecord
{
    public int Chapter { get; set; }
    public string Difficulty { get; set; } = nameof(StageDifficulty.Normal);
    public bool Cleared { get; set; }
    public int ClearCount { get; set; }
    public int BestClearTicks { get; set; }
    public int BestStars { get; set; }
    public bool FirstClearedBoss { get; set; }
    public Dictionary<string, string> Meta { get; set; } = new();
    [System.Text.Json.Serialization.JsonExtensionData]
    public Dictionary<string, System.Text.Json.JsonElement>? ExtensionData { get; set; }

    public StageProgressRecord Clone() => new()
    {
        Chapter = Chapter,
        Difficulty = Difficulty,
        Cleared = Cleared,
        ClearCount = ClearCount,
        BestClearTicks = BestClearTicks,
        BestStars = BestStars,
        FirstClearedBoss = FirstClearedBoss,
        Meta = Meta != null ? new Dictionary<string, string>(Meta) : new Dictionary<string, string>(),
        ExtensionData = ExtensionData != null ? new Dictionary<string, System.Text.Json.JsonElement>(ExtensionData) : null
    };
}

public sealed class SaveDataV2
{
    public const int LatestSchemaVersion = 3;
    public const string CurrentAppVersion = "1.0.0";

    public int SchemaVersion { get; set; } = LatestSchemaVersion;
    public int MinCompatibleSchemaVersion { get; set; } = 1;
    public string AppVersion { get; set; } = CurrentAppVersion;
    public string Mode { get; set; } = "standard";
    public int SharedGold { get; set; }
    public int SpiritEnergy { get; set; } = 240;
    public int UnlockedBagSlots { get; set; } = 216;
    public List<int> BossFirstClearChapters { get; set; } = new();
    public int HighestUnlockedChapter { get; set; } = 1;
    public int CurrentChapter { get; set; } = 1;
    public int LuckyGems { get; set; } = 5;
    public int LowCrystals { get; set; } = 6;
    public int MidCrystals { get; set; } = 2;
    public int HighCrystals { get; set; } = 0;
    public Dictionary<string, int> SocketGemBag { get; set; } = new();
    public Dictionary<string, int> SharedPotionBag { get; set; } = new();
    public List<SpiritInstance> SharedOwnedSpirits { get; set; } = new();
    public bool InfiniteHeroRevive { get; set; } = false;
    public bool PetSurvivalMode { get; set; } = true;
    public bool InfinitePetRevive { get; set; } = true;
    public StageDifficulty? SavedDifficulty { get; set; } = null;
    public bool AllDifficultiesSandboxUnlocked { get; set; } = false;
    public bool NightmareMode { get; set; } = false;
    public List<int> EasyClearedChapters { get; set; } = new();
    public List<int> ClearedChapters { get; set; } = new();
    public List<int> HardClearedChapters { get; set; } = new();
    public List<int> NightmareClearedChapters { get; set; } = new();
    public List<string> DefeatedCodexIds { get; set; } = new();
    public string SavedAtUtc { get; set; } = "";
    public List<int> TreasureFragments { get; set; } = new();
    public List<string> UnlockedBadges { get; set; } = new();
    public List<ItemInstance> SharedInventory { get; set; } = new();
    public List<SavedPlayerState> Players { get; set; } = new();
    // Release 1.0 Extensible Containers & Migration Audit Ledger (forward/backward compatible)
    public Dictionary<string, long> Currencies { get; set; } = new();
    public Dictionary<string, StageProgressRecord> StageRecords { get; set; } = new();
    public List<string> FeatureFlags { get; set; } = new();
    public Dictionary<string, long> Counters { get; set; } = new();
    public Dictionary<string, string> WorldMeta { get; set; } = new();
    public Dictionary<string, int> UnrecognizedPotions { get; set; } = new();
    public List<string> MigrationHistory { get; set; } = new();
    public string? ChecksumSha256 { get; set; }
    [System.Text.Json.Serialization.JsonExtensionData]
    public Dictionary<string, System.Text.Json.JsonElement>? ExtensionData { get; set; }
}

public sealed record CodexEntrySpec(string Id, int Chapter, string Name, string Title, string Habitat, string DropHint);

public static class CodexCatalog
{
    public const float AtkPerEntry = 2f;
    public const float MagPerEntry = 2f;

    public static readonly CodexEntrySpec[] All =
    {
        new("codex_ch1",  1,  "蘑菇王",       "广场霸主",   "原色广场",       "掉落：低级强化晶石、蘑菇护符"),
        new("codex_ch2",  2,  "壮壮兔",       "林间疾影",   "原色村的树林",   "掉落：紫月兽宠物、稀有兵器"),
        new("codex_ch3",  3,  "精英野兔群",   "茂林疾锋",   "茂密林宇",       "掉落：单/双手武器、强化晶石"),
        new("codex_ch4",  4,  "吧嗒路",       "潮汐祭司",   "吧嗒路",         "掉落：沃特宝宠物、法系装备"),
        new("codex_ch5",  5,  "树妖王",       "雾林古灵",   "雾霭森林",       "掉落：中级晶石、史诗防具"),
        new("codex_ch6",  6,  "腹地红眼蛇",   "毒藤魔蟒",   "通天藤林",       "掉落：2阶宝石、史诗饰品"),
        new("codex_ch7",  7,  "猴精壮壮",     "狂暴妖猴",   "枯藤沼泽",       "掉落：血影/狂战套装组件"),
        new("codex_ch8",  8,  "沼泽藤魔群",   "藤梯伏兵",   "藤梯沼泽",       "掉落：中级晶石、史诗兵器"),
        new("codex_ch9",  9,  "石怪",         "巨岩守卫",   "岩石丘陵",       "掉落：高级强化晶石、重甲神兵"),
        new("codex_ch10", 10, "黑暗刺客",     "影刃鬼魅",   "图腾山丘",       "掉落：3阶宝石、传说双刃/魔镰"),
        new("codex_ch11", 11, "元素领主",     "终极魔尊",   "元素城堡",       "掉落：全系终极橙金神兵"),
        new("codex_ch12", 12, "软云石魔",     "石灵守护者", "软云坡",         "掉落：石像恶魔宠物、护符")
    };

    public static CodexEntrySpec? ForChapter(int chapter) => All.FirstOrDefault(x => x.Chapter == chapter);
    public static CodexEntrySpec? Get(string id) => All.FirstOrDefault(x => x.Id == id);
}

public sealed class PotionBeltSlot
{
    public string? PotionId { get; set; }
    public int Count { get; set; }
    [System.Text.Json.Serialization.JsonExtensionData]
    public Dictionary<string, System.Text.Json.JsonElement>? ExtensionData { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public bool IsEmpty => string.IsNullOrEmpty(PotionId) || Count <= 0;

    public void Clear()
    {
        PotionId = null;
        Count = 0;
    }

    public PotionBeltSlot Clone() => IsEmpty
        ? new PotionBeltSlot()
        : new PotionBeltSlot
        {
            PotionId = PotionId,
            Count = Count,
            ExtensionData = ExtensionData != null ? new Dictionary<string, System.Text.Json.JsonElement>(ExtensionData) : null
        };
}

public enum PotionCategory
{
    HpRecovery = 0,
    MpRecovery = 1,
    Revive = 2,
    DualPowerBuff = 3,
    OmnivampBuff = 4,
    MoveSpeedBuff = 5
}

public sealed record PotionSpec(
    string Id,
    string Name,
    string ShortTag,
    PotionCategory Category,
    int Tier,
    int FlatAmount,
    float PercentValue,
    int LevelReq,
    int ShopPackCount,
    int SellGold,
    int BuyPackGold,
    int CooldownTicks,
    int DurationTicks,
    bool MonsterDroppable,
    int MinChapter,
    Rarity Rarity,
    string SourceText)
{
    public bool IsHp => Category == PotionCategory.HpRecovery;
    public bool IsMp => Category == PotionCategory.MpRecovery;
    public bool IsBuff => DurationTicks > 0;

    public string GetEffectSummary() => Category switch
    {
        PotionCategory.HpRecovery    => $"立即恢复 +{FlatAmount} 点生命",
        PotionCategory.MpRecovery    => $"立即恢复 +{FlatAmount} 点魔法",
        PotionCategory.Revive        => $"致命自救/瞬救队友(回{(int)MathF.Round(PercentValue * 100f)}%血蓝)",
        PotionCategory.DualPowerBuff => $"30秒当前物攻与魔攻 +{(int)MathF.Round(PercentValue * 100f)}%",
        PotionCategory.OmnivampBuff  => $"30秒物/法命中回{(int)MathF.Round(PercentValue * 100f)}%攻魔血量",
        PotionCategory.MoveSpeedBuff => $"30秒当前总移动速度 +{(int)MathF.Round(PercentValue * 100f)}%",
        _ => Name
    };
}

public static class PotionCatalog
{
    // 6 Categories (19 Potions total):
    // - Monsters ONLY drop HpRecovery (hp_1..4) and MpRecovery (mp_1..4).
    // - Revive & 30s Percentage Buff Potions are Shop-only, pure Gold, gated by character LevelReq; SellGold = 50% of single-bottle buy price.
    public static readonly PotionSpec[] All =
    {
        // 1. 生命药水 (4阶: Lv.1 / 8 / 15 / 22, 6.5s冷却)
        new("hp_1", "初级生命药水", "初红", PotionCategory.HpRecovery, 1, 120,  0f,    1,  3, 15,  90,  390,  0,    true,  1,  Rarity.Common,   "第1~3关及软云坡怪物掉落 / 商店 Lv.1 可购"),
        new("hp_2", "中级生命药水", "中红", PotionCategory.HpRecovery, 2, 320,  0f,    8,  3, 35,  210, 390,  0,    true,  4,  Rarity.Uncommon, "第4~6关怪物掉落 / 商店 Lv.8 可购"),
        new("hp_3", "高级生命药水", "高红", PotionCategory.HpRecovery, 3, 680,  0f,    15, 3, 75,  450, 390,  0,    true,  7,  Rarity.Rare,     "第7~9关怪物掉落 / 商店 Lv.15 可购"),
        new("hp_4", "特级生命药水", "特红", PotionCategory.HpRecovery, 4, 1250, 0f,    22, 3, 150, 900, 390,  0,    true,  10, Rarity.Epic,     "第10~11关及噩梦怪物掉落 / 商店 Lv.22 可购"),

        // 2. 魔法药水 (4阶: Lv.1 / 8 / 15 / 22, 5.5s冷却)
        new("mp_1", "初级魔法药水", "初蓝", PotionCategory.MpRecovery, 1, 60,   0f,    1,  3, 15,  90,  330,  0,    true,  1,  Rarity.Common,   "第1~3关及软云坡怪物掉落 / 商店 Lv.1 可购"),
        new("mp_2", "中级魔法药水", "中蓝", PotionCategory.MpRecovery, 2, 150,  0f,    8,  3, 35,  210, 330,  0,    true,  4,  Rarity.Uncommon, "第4~6关怪物掉落 / 商店 Lv.8 可购"),
        new("mp_3", "高级魔法药水", "高蓝", PotionCategory.MpRecovery, 3, 300,  0f,    15, 3, 75,  450, 330,  0,    true,  7,  Rarity.Rare,     "第7~9关怪物掉落 / 商店 Lv.15 可购"),
        new("mp_4", "特级魔法药水", "特蓝", PotionCategory.MpRecovery, 4, 550,  0f,    22, 3, 150, 900, 330,  0,    true,  10, Rarity.Epic,     "第10~11关及噩梦怪物掉落 / 商店 Lv.22 可购"),

        // 3. 复活药水 (2阶: Lv.8 / 18, 怪物不掉落, 仅商店纯金币购买, 90s冷却)
        new("rev_1", "初级复活药水", "初复", PotionCategory.Revive,    1, 0,    0.50f, 8,  1, 180, 360, 5400, 0,    false, 1,  Rarity.Rare,     "怪物不掉落 · 仅限商店纯金币购买 (需 Lv.8)"),
        new("rev_2", "高级复活药水", "高复", PotionCategory.Revive,    2, 0,    1.00f, 18, 1, 400, 800, 5400, 0,    false, 1,  Rarity.Legend,   "怪物不掉落 · 仅限商店纯金币购买 (需 Lv.18)"),

        // 4. 神力药水 · 物攻+魔攻双攻统一 (3阶: Lv.5 / 14 / 22, 持续30秒, 45s冷却防无缝永续)
        new("atk_1", "初级神力药水", "初攻", PotionCategory.DualPowerBuff, 1, 0, 0.15f, 5,  1, 60,  120, 2700, 1800, false, 1,  Rarity.Uncommon, "怪物不掉落 · 仅限商店纯金币购买 (需 Lv.5)"),
        new("atk_2", "中级神力药水", "中攻", PotionCategory.DualPowerBuff, 2, 0, 0.25f, 14, 1, 140, 280, 2700, 1800, false, 1,  Rarity.Rare,     "怪物不掉落 · 仅限商店纯金币购买 (需 Lv.14)"),
        new("atk_3", "特级神力药水", "特攻", PotionCategory.DualPowerBuff, 3, 0, 0.35f, 22, 1, 280, 560, 2700, 1800, false, 1,  Rarity.Epic,     "怪物不掉落 · 仅限商店纯金币购买 (需 Lv.22)"),

        // 5. 嗜血药水 · 物法双吸按当前物攻/魔攻计算 (3阶: Lv.5 / 14 / 22, 持续30秒, 45s冷却)
        new("vamp_1", "初级嗜血药水", "初吸", PotionCategory.OmnivampBuff, 1, 0, 0.08f, 5,  1, 70,  140, 2700, 1800, false, 1,  Rarity.Uncommon, "怪物不掉落 · 仅限商店纯金币购买 (需 Lv.5)"),
        new("vamp_2", "中级嗜血药水", "中吸", PotionCategory.OmnivampBuff, 2, 0, 0.13f, 14, 1, 160, 320, 2700, 1800, false, 1,  Rarity.Rare,     "怪物不掉落 · 仅限商店纯金币购买 (需 Lv.14)"),
        new("vamp_3", "特级嗜血药水", "特吸", PotionCategory.OmnivampBuff, 3, 0, 0.18f, 22, 1, 320, 640, 2700, 1800, false, 1,  Rarity.Epic,     "怪物不掉落 · 仅限商店纯金币购买 (需 Lv.22)"),

        // 6. 疾风药水 · 当前总移速百分比加成 (3阶: Lv.5 / 14 / 22, 持续30秒, 45s冷却)
        new("spd_1", "初级疾风药水", "初速", PotionCategory.MoveSpeedBuff, 1, 0, 0.15f, 5,  1, 50,  100, 2700, 1800, false, 1,  Rarity.Uncommon, "怪物不掉落 · 仅限商店纯金币购买 (需 Lv.5)"),
        new("spd_2", "中级疾风药水", "中速", PotionCategory.MoveSpeedBuff, 2, 0, 0.25f, 14, 1, 120, 240, 2700, 1800, false, 1,  Rarity.Rare,     "怪物不掉落 · 仅限商店纯金币购买 (需 Lv.14)"),
        new("spd_3", "特级疾风药水", "特速", PotionCategory.MoveSpeedBuff, 3, 0, 0.35f, 22, 1, 240, 480, 2700, 1800, false, 1,  Rarity.Epic,     "怪物不掉落 · 仅限商店纯金币购买 (需 Lv.22)")
    };

    public static PotionSpec? Get(string? id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        for (int i = 0; i < All.Length; i++)
            if (All[i].Id == id) return All[i];
        return null;
    }

    public static int GetMaxBeltStack(PotionCategory cat) => cat switch
    {
        PotionCategory.HpRecovery or PotionCategory.MpRecovery => 15,
        PotionCategory.Revive => 2,
        _ => 5
    };

    public static PotionSpec GetByTier(bool isHp, int tier)
    {
        int t = Math.Clamp(tier, 1, 4);
        string id = isHp ? $"hp_{t}" : $"mp_{t}";
        return Get(id)!;
    }
}
