namespace ShenbingLegend.Core.Simulation;

public sealed record SetBonusSpec(
    string SetId,
    string Name,
    ArmorClass ArmorClass,
    ClassRequirement ClassReq,
    string TwoPieceDesc,
    string FourPieceDesc);

public sealed record ShopOffer(
    string OfferId,
    int TabIndex, // 0=基础军备, 1=套装与进阶, 2=神兵秘库
    string DisplayName,
    string Subtitle,
    int GoldCost,
    int EnergyCost,
    ClassRequirement ClassReq,
    Rarity Rarity,
    string ItemKind, // "equip", "hp_potion", "mp_potion", "low_crystal", "mid_crystal"
    Func<ItemInstance>? CreateEquip = null,
    int MinChapter = 1,
    int LevelReq = 1);

public static class EquipmentCatalog
{
    public static readonly SetBonusSpec[] AllSets =
    {
        new("sky_knight",     "苍穹骑士套", ArmorClass.Heavy, ClassRequirement.SwordsmanOnly,
            "2件: 格挡 +10% · 生命 +120",
            "4件: 物理防御 +22% · 重击触发苍穹护盾回血"),
        new("blood_shadow",   "狂血影刃套", ArmorClass.Light, ClassRequirement.SwordsmanOnly,
            "2件: 攻速 +12% · 暴击 +8%",
            "4件: 吸血 +6% · 暴伤 +25% · 暴击触发血影撕裂"),
        new("blazing_mage",   "炽焰魔导套", ArmorClass.Cloth, ClassRequirement.MageOnly,
            "2件: 魔攻 +14% · 暴击 +6%",
            "4件: 魔攻 +18% · 技能命中触发炽焰范围灼烧"),
        new("frost_mystic",   "极冰秘法套", ArmorClass.Cloth, ClassRequirement.MageOnly,
            "2件: 回蓝 +3.5/s · 冷却缩减 +10%",
            "4件: 魔力 +18% · 魔攻 +12% · 减速与寒霜碎冰"),
        new("beast_sovereign","驭兽王权套", ArmorClass.Light, ClassRequirement.Any,
            "2件: 移速 +10% · 攻魔 +10%",
            "4件: 暴击 +8% · 回蓝 +2.5/s · 协同灵兽共鸣"),
    };

    public static SetBonusSpec? GetSet(string? setId)
    {
        if (string.IsNullOrEmpty(setId)) return null;
        foreach (var s in AllSets) if (s.SetId == setId) return s;
        return null;
    }

    public static int GetRarityRank(Rarity r) => r switch
    {
        Rarity.Common   => 0,
        Rarity.Uncommon => 1,
        Rarity.Rare     => 2,
        Rarity.Epic     => 3,
        _               => 4 // Legend / Mythic -> 神兵
    };

    public static string GetRarityName(Rarity r) => r switch
    {
        Rarity.Common   => "普通",
        Rarity.Uncommon => "精良",
        Rarity.Rare     => "稀有",
        Rarity.Epic     => "史诗",
        _               => "神兵"
    };

    public static int GetLevelReqForRarity(Rarity r) => r switch
    {
        Rarity.Common   => 1,
        Rarity.Uncommon => 1,
        Rarity.Rare     => 5,
        Rarity.Epic     => 9,
        _               => 15
    };

    public static int GetDismantleEnergy(Rarity r) => r switch
    {
        Rarity.Common   => 3,
        Rarity.Uncommon => 10,
        Rarity.Rare     => 30,
        Rarity.Epic     => 90,
        _               => 300
    };

    public static int GetSellGold(Rarity r) => r switch
    {
        Rarity.Common   => 35,
        Rarity.Uncommon => 110,
        Rarity.Rare     => 260,
        Rarity.Epic     => 650,
        _               => 2000
    };

    public static int GetSellGoldForItem(ItemInstance it)
    {
        int baseVal = GetSellGold(it.Rarity);
        if (it.Slot == EquipSlot.Weapon)
        {
            float mult = it.HandType == HandType.TwoHand ? 1.35f : (it.IsOffHandOnly ? 0.75f : 1.0f);
            return (int)(MathF.Round((baseVal * mult) / 5f) * 5f);
        }
        return baseVal;
    }

    public static int GetDefaultSockets(Rarity r, bool isOffHand)
    {
        if (isOffHand) return 0; // 副手无孔，保证单双手属性预算公平
        return r switch
        {
            Rarity.Common or Rarity.Uncommon => 1,
            Rarity.Rare or Rarity.Epic       => 2,
            _                                => 3
        };
    }

    public static string GetArmorClassLabel(ArmorClass ac) => ac switch
    {
        ArmorClass.Heavy => "重甲",
        ArmorClass.Light => "轻甲",
        ArmorClass.Cloth => "布甲",
        _                => ""
    };

    public static string GetClassReqLabel(ClassRequirement req) => req switch
    {
        ClassRequirement.SwordsmanOnly => "[剑士专属]",
        ClassRequirement.MageOnly      => "[法师专属]",
        _                              => "[全职业通用]"
    };

    public static bool CanClassWear(ItemInstance item, PlayerClass cls)
    {
        if (item.ClassReq == ClassRequirement.SwordsmanOnly && cls != PlayerClass.Swordsman) return false;
        if (item.ClassReq == ClassRequirement.MageOnly && cls != PlayerClass.Mage) return false;
        if (item.Slot == EquipSlot.Weapon)
        {
            if (item.Category == WeaponCategory.Banner) return true;
            if (cls == PlayerClass.Swordsman)
                return item.Category is WeaponCategory.Sword or WeaponCategory.Greatsword or WeaponCategory.DualBlades or WeaponCategory.Shield or WeaponCategory.Dagger or WeaponCategory.Axe;
            if (cls == PlayerClass.Mage)
                return item.Category is WeaponCategory.Wand or WeaponCategory.Staff or WeaponCategory.Scythe or WeaponCategory.Tome or WeaponCategory.OrbFocus;
        }
        if (item.ArmorClass == ArmorClass.Heavy && cls != PlayerClass.Swordsman) return false;
        if (item.ArmorClass == ArmorClass.Cloth && cls != PlayerClass.Mage) return false;
        return true;
    }

    // ─── Concrete 65-Item Naming Helpers ────────────────────────────────────────
    public static string GetWeaponName(WeaponCategory cat, Rarity r)
    {
        int tier = GetRarityRank(r);
        return cat switch
        {
            WeaponCategory.Sword      => new[] { "生锈铁短剑", "翡翠钢剑", "飞翼圣骑士剑", "黑曜紫晶符文剑", "圣剑·艾斯卡利伯" }[tier],
            WeaponCategory.Greatsword => new[] { "粗铁大剑", "重锻青革巨剑", "霜纹屠龙巨剑", "魔晶暗紫巨剑", "凤凰烈焰巨剑" }[tier],
            WeaponCategory.DualBlades => new[] { "简易铁质双匕", "绿钢狩猎双刃", "风暴蓝晶双太刀", "血月黑曜双刃", "烈阳神曦双圣刃" }[tier],
            WeaponCategory.Wand       => new[] { "枯木短魔杖", "翠叶灵木杖", "寒冰蓝晶魔杖", "紫曜奥术权杖", "星辰圣辉魔杖" }[tier],
            WeaponCategory.Staff      => new[] { "粗糙木法杖", "翡翠藤蔓长杖", "霜月秘法长杖", "暗焰龙晶长杖", "炽阳凤凰神杖" }[tier],
            WeaponCategory.Scythe     => new[] { "铁制农镰", "冷钢弯镰", "寒铁月牙镰", "幽影星界魔镰", "冥月日蚀神镰" }[tier],
            WeaponCategory.Shield     => new[] { "木板圆盾", "铁箍绿钢盾", "飞翼骑士盾", "黑曜紫龙塔盾", "圣光狮心王盾" }[tier],
            WeaponCategory.Tome       => new[] { "破旧皮面笔记", "翡翠草药魔典", "寒冰蓝晶法典", "星界紫曜禁书", "炽阳永恒法典" }[tier],
            WeaponCategory.OrbFocus   => new[] { "微光玻璃法珠", "翡翠灵泉宝珠", "寒星蓝晶灵珠", "虚空紫曜魂珠", "天穹星核神珠" }[tier],
            WeaponCategory.Banner     => new[] { "麻布小战旗", "狼纹绿钢猎旗", "蔚蓝银鹰战旗", "幽影龙兽战旗", "帝王金翼圣旗" }[tier],
            WeaponCategory.Dagger     => new[] { "生锈短匕", "翡翠猎牙匕", "寒霜月影匕", "暗曜血纹匕", "暗夜星陨神匕" }[tier],
            WeaponCategory.Axe        => new[] { "粗铁柴斧", "绿钢伐木战斧", "霜铁狂狮重斧", "黑曜裂地魔斧", "裂空龙皇神斧" }[tier],
            _                         => "冒险武器"
        };
    }

    public static string GetArmorName(EquipSlot slot, ArmorClass ac, Rarity r)
    {
        int tier = GetRarityRank(r);
        if (ac == ArmorClass.Heavy)
        {
            return slot switch
            {
                EquipSlot.Helmet => new[] { "铆钉铁半盔", "绿钢护面盔", "蓝羽骑士盔", "紫晶龙角战盔", "金翼女武神冠盔" }[tier],
                EquipSlot.Armor  => new[] { "粗制铁皮甲", "翡翠锁链重甲", "钴蓝圣骑板甲", "暗紫龙刺魔甲", "圣光金羽神甲" }[tier],
                EquipSlot.Cape   => new[] { "粗麻旅人披风", "林地卫士披风", "蔚蓝银边披风", "暗影星纹披风", "赤金炽焰披风" }[tier],
                _                => new[] { "磨损铁头靴", "绿钢护胫靴", "银翼骑士战靴", "龙鳍紫晶魔靴", "双金羽神速圣靴" }[tier],
            };
        }
        if (ac == ArmorClass.Cloth)
        {
            return slot switch
            {
                EquipSlot.Helmet => new[] { "破旧学徒尖帽", "翠叶德鲁伊帽", "冰晶霜语法帽", "紫曜魔角法帽", "炽阳凤凰冠帽" }[tier],
                EquipSlot.Armor  => new[] { "粗麻学徒法袍", "翡翠铭文法袍", "霜蓝秘法长袍", "星空紫曜魔袍", "赤金圣日贤者袍" }[tier],
                EquipSlot.Cape   => new[] { "粗麻肩披", "翠叶秘法披风", "冰晶霜纹披肩", "星海虚空披风", "炽焰凤凰法披" }[tier],
                _                => new[] { "缠布学徒鞋", "翠绿软皮法靴", "寒冰蓝晶法靴", "紫曜绒面魔靴", "金翼圣日丝靴" }[tier],
            };
        }
        // Light armor (universal)
        return slot switch
        {
            EquipSlot.Helmet => new[] { "粗布绑带头巾", "翠绿猎人兜帽", "疾风羽翼兜帽", "血影魔角兜帽", "帝王金狼战盔" }[tier],
            EquipSlot.Armor  => new[] { "缝制皮马甲", "翡翠镶钉轻甲", "蔚蓝疾风劲装", "血影黑曜皮甲", "圣曦金翼轻甲" }[tier],
            EquipSlot.Cape   => new[] { "破旧旅行围巾", "叶纹游侠短披", "疾风半肩披风", "血影暗红围巾", "炽羽游侠披风" }[tier],
            _                => new[] { "草绳布凉鞋", "绿皮追踪短靴", "疾风银翼轻靴", "黑曜红爪影靴", "金翼迅风神靴" }[tier],
        };
    }

    private static readonly (string Prefix, float AtkPct, float MagPct, float Crit, float Spd, float LifeSteal, float DefPct)[] Prefixes =
    {
        ("疾风之", 0f,    0f,    0.02f, 0.06f, 0f,    0f),
        ("嗜血之", 0.05f, 0f,    0.02f, 0f,    0.03f, 0f),
        ("破军之", 0.12f, 0f,    0.03f, 0f,    0f,    0f),
        ("秘法之", 0f,    0.12f, 0.03f, 0f,    0f,    0f),
        ("坚壁之", 0f,    0f,    0f,    0f,    0f,    0.16f),
    };

    private static readonly (string Suffix, float BonusHp, float BonusMp, float Crit, float MoveSpd)[] Suffixes =
    {
        ("之暴击", 0f,  0f,  0.03f, 0f),
        ("之坚韧", 55f, 0f,  0f,    0f),
        ("之魔泉", 0f,  35f, 0f,    0f),
        ("之迅捷", 0f,  0f,  0f,    0.05f),
    };

    private static (string PassiveId, string PassiveDesc) GetGodPassive(WeaponCategory cat) => cat switch
    {
        WeaponCategory.Sword      => ("holy_wave",    "每3次普攻释放一道穿透圣光剑气"),
        WeaponCategory.Greatsword => ("dragon_flame", "重斩附带烈焰冲击并常驻-15%受击减伤"),
        WeaponCategory.DualBlades => ("shadow_rend",  "暴击触发流血撕裂并回复3%生命"),
        WeaponCategory.Wand       => ("star_burst",   "施法概率免费追加一枚追踪星辉弹"),
        WeaponCategory.Staff      => ("phoenix_nova", "技能命中引爆炽阳火环造成范围灼烧"),
        WeaponCategory.Scythe     => ("eclipse_siph", "挥砍收割目标并回复5%生命与法力"),
        WeaponCategory.Dagger     => ("nightfall_fang", "暴击或每3次命中触发星陨影袭，附加26%破甲伤害并回复2%生命"),
        WeaponCategory.Axe        => ("dragon_cleave", "重击或每2次命中触发裂空震击，造成34%范围破甲震波并削甲"),
        WeaponCategory.Shield     => ("aegis_counter", "受击或格挡触发圣光反震，造成180%防御范围伤并回复4%生命(冷却3秒)"),
        WeaponCategory.Tome       => ("eternal_codex", "释放法师技能返还25%法力并缩减输出技能冷却0.45秒(冷却2.5秒)"),
        WeaponCategory.OrbFocus   => ("astral_orb", "释放输出技能激发天穹星核，免费齐射2枚星核追弹并回复8%法力(冷却2.5秒)"),
        WeaponCategory.Banner     => ("imperial_banner", "攻击命中鼓舞全队与精灵：附加15%伤害并回复精灵5%生命(冷却3秒)"),
        _                         => ("god_aura",     "每3次攻击触发神兵圣辉，附加18%额外伤害")
    };

    public static ItemInstance CreateDragonChargeStaff(int chapterScale = 6, DeterministicRng? rng = null)
    {
        var it = CreateWeapon(WeaponCategory.Staff, Rarity.Legend, Math.Max(chapterScale, 6), rng, customName: "苍龙蓄能法杖");
        it.TemplateId = "wp_staff_dragon_t4";
        it.GodPassiveId = "dragon_charge_rush";
        it.GodPassiveDesc = "长按普攻头顶蓄力(受击打断)，满蓄闪烁后松手召唤冰蓝龙头冲锋3/4视野，击退非霸体敌人至边缘";
        it.Mag = MathF.Round(it.Mag * 1.08f);
        return it;
    }

    public static ItemInstance CreateWeapon(WeaponCategory cat, Rarity r, int chapterScale = 1, DeterministicRng? rng = null, string? customName = null, bool addAffixes = true)
    {
        bool is2H = cat is WeaponCategory.Greatsword or WeaponCategory.DualBlades or WeaponCategory.Axe or WeaponCategory.Staff or WeaponCategory.Scythe;
        bool isOff = cat is WeaponCategory.Shield or WeaponCategory.Tome or WeaponCategory.OrbFocus or WeaponCategory.Banner;
        ClassRequirement clsReq = cat switch
        {
            WeaponCategory.Sword or WeaponCategory.Greatsword or WeaponCategory.DualBlades or WeaponCategory.Shield or WeaponCategory.Dagger or WeaponCategory.Axe => ClassRequirement.SwordsmanOnly,
            WeaponCategory.Wand or WeaponCategory.Staff or WeaponCategory.Scythe or WeaponCategory.Tome or WeaponCategory.OrbFocus => ClassRequirement.MageOnly,
            _ => ClassRequirement.Any
        };

        int tier = GetRarityRank(r);
        float rMult = tier switch { 4 => 1.95f, 3 => 1.48f, 2 => 1.22f, 1 => 1.05f, _ => 0.88f };
        float scale = (1f + Math.Max(0, chapterScale - 1) * 0.18f) * rMult;
        // Two-hand compensation: 1.5x offensive budget
        float handMult = is2H ? 1.50f : 1.0f;

        var it = new ItemInstance
        {
            TemplateId = $"wp_{cat.ToString().ToLowerInvariant()}_t{tier}",
            Name = customName ?? GetWeaponName(cat, r),
            Slot = EquipSlot.Weapon,
            HandType = is2H ? HandType.TwoHand : HandType.OneHand,
            Category = cat,
            Rarity = r,
            ClassReq = clsReq,
            LevelReq = GetLevelReqForRarity(r),
            MaxSockets = GetDefaultSockets(r, isOff),
            InfuseLevel = 1
        };

        switch (cat)
        {
            case WeaponCategory.Sword:
                it.Atk = MathF.Round(24f * scale);
                it.Crit = 0.05f + tier * 0.015f;
                it.AttackSpeed = 1.20f;
                break;
            case WeaponCategory.Greatsword:
                it.Atk = MathF.Round(28f * scale * handMult);
                it.Crit = 0.07f + tier * 0.02f;
                it.AttackSpeed = 0.90f;
                it.BonusHp = MathF.Round(30f * scale);
                break;
            case WeaponCategory.DualBlades:
                it.Atk = MathF.Round(20.5f * scale * handMult);
                it.Crit = 0.08f + tier * 0.02f;
                it.AttackSpeed = 1.38f;
                it.MoveSpeedBonus = 0.04f;
                break;
            case WeaponCategory.Dagger:
                it.Atk = MathF.Round(19f * scale);
                it.Crit = 0.10f + tier * 0.02f;
                it.AttackSpeed = 1.42f;
                it.MoveSpeedBonus = 0.03f;
                break;
            case WeaponCategory.Axe:
                it.Atk = MathF.Round(30.5f * scale * handMult);
                it.Crit = 0.07f + tier * 0.02f;
                it.AttackSpeed = 0.88f;
                it.BonusHp = MathF.Round(34f * scale);
                break;
            case WeaponCategory.Wand:
                it.Mag = MathF.Round(25f * scale);
                it.Crit = 0.05f + tier * 0.015f;
                it.AttackSpeed = 1.24f;
                break;
            case WeaponCategory.Staff:
                it.Mag = MathF.Round(27f * scale * handMult);
                it.Crit = 0.08f + tier * 0.02f;
                it.AttackSpeed = 0.96f;
                it.BonusMp = MathF.Round(28f * scale);
                break;
            case WeaponCategory.Scythe:
                it.Atk = MathF.Round(6f * scale * handMult);
                it.Mag = MathF.Round(26.0f * scale * handMult);
                it.Crit = 0.08f + tier * 0.02f;
                it.AttackSpeed = 1.05f;
                it.LifeSteal = 0.03f + tier * 0.01f;
                break;
            case WeaponCategory.Shield:
                it.Atk = MathF.Round(6f * scale);
                it.Def = MathF.Round(16f * scale);
                it.BlockChance = 0.18f + tier * 0.04f;
                it.BonusHp = MathF.Round(36f * scale);
                break;
            case WeaponCategory.Tome:
                it.Mag = MathF.Round(14f * scale);
                it.Def = MathF.Round(7f * scale);
                it.BonusMp = MathF.Round(34f * scale);
                break;
            case WeaponCategory.OrbFocus:
                it.Mag = MathF.Round(16f * scale);
                it.Crit = 0.04f + tier * 0.015f;
                it.BonusMp = MathF.Round(22f * scale);
                break;
            case WeaponCategory.Banner:
                it.Atk = MathF.Round(9f * scale);
                it.Mag = MathF.Round(9f * scale);
                it.Crit = 0.04f + tier * 0.01f;
                it.MoveSpeedBonus = 0.04f + tier * 0.01f;
                break;
        }

        if (tier >= 4)
        {
            var gp = GetGodPassive(cat);
            it.GodPassiveId = gp.PassiveId;
            it.GodPassiveDesc = gp.PassiveDesc;
        }

        if (addAffixes && rng != null && tier >= 1)
            ApplyRandomAffixes(it, rng, is2H, isOff);

        return it;
    }

    public static ItemInstance CreateArmor(EquipSlot slot, ArmorClass ac, Rarity r, int chapterScale = 1, DeterministicRng? rng = null, string? setId = null)
    {
        int tier = GetRarityRank(r);
        float rMult = tier switch { 4 => 1.85f, 3 => 1.42f, 2 => 1.18f, 1 => 1.02f, _ => 0.86f };
        float scale = (1f + Math.Max(0, chapterScale - 1) * 0.18f) * rMult;

        ClassRequirement clsReq = ac switch
        {
            ArmorClass.Heavy => ClassRequirement.SwordsmanOnly,
            ArmorClass.Cloth => ClassRequirement.MageOnly,
            _                => ClassRequirement.Any
        };
        if (setId != null)
        {
            var sb = GetSet(setId);
            if (sb != null) clsReq = sb.ClassReq;
        }

        string baseName = GetArmorName(slot, ac, r);
        if (setId != null)
        {
            var sb = GetSet(setId);
            if (sb != null)
            {
                string part = slot switch { EquipSlot.Helmet => "头盔", EquipSlot.Armor => "战甲", EquipSlot.Cape => "披风", _ => "战靴" };
                baseName = $"{sb.Name.Replace("套", "")}·{part}";
            }
        }

        var it = new ItemInstance
        {
            TemplateId = $"ar_{ac.ToString().ToLowerInvariant()}_{slot.ToString().ToLowerInvariant()}_t{tier}",
            Name = baseName,
            Slot = slot,
            ArmorClass = ac,
            ClassReq = clsReq,
            Rarity = r,
            LevelReq = GetLevelReqForRarity(r),
            MaxSockets = GetDefaultSockets(r, false),
            SetId = setId
        };

        float slotWeight = slot switch { EquipSlot.Armor => 1.35f, EquipSlot.Helmet => 1.0f, EquipSlot.Boots => 0.92f, _ => 0.85f };
        if (ac == ArmorClass.Heavy)
        {
            it.Def = MathF.Round(13f * scale * slotWeight);
            it.BonusHp = MathF.Round(55f * scale * slotWeight);
            if (slot == EquipSlot.Boots) it.MoveSpeedBonus = 0.03f + tier * 0.01f;
        }
        else if (ac == ArmorClass.Cloth)
        {
            it.Def = MathF.Round(8f * scale * slotWeight);
            it.Mag = MathF.Round(7f * scale * slotWeight);
            it.BonusMp = MathF.Round(42f * scale * slotWeight);
            if (slot == EquipSlot.Boots) it.MoveSpeedBonus = 0.04f + tier * 0.01f;
        }
        else // Light (universal)
        {
            it.Def = MathF.Round(10f * scale * slotWeight);
            it.Crit = 0.025f + tier * 0.01f;
            it.BonusHp = MathF.Round(34f * scale * slotWeight);
            it.MoveSpeedBonus = (slot == EquipSlot.Boots ? 0.06f : 0.02f) + tier * 0.01f;
        }

        if (rng != null && tier >= 1)
            ApplyRandomAffixes(it, rng, is2H: false, isOff: false);

        return it;
    }

    public static ItemInstance CreateAccessory(EquipSlot slot, Rarity r, int chapterScale = 1, DeterministicRng? rng = null, string? bossName = null)
    {
        int tier = GetRarityRank(r);
        float rMult = tier switch { 4 => 1.85f, 3 => 1.42f, 2 => 1.18f, 1 => 1.02f, _ => 0.86f };
        float scale = (1f + Math.Max(0, chapterScale - 1) * 0.18f) * rMult;

        string name = slot switch
        {
            EquipSlot.Necklace => new[] { "麻绳护颈链", "翠玉吊坠", "蓝晶守护项链", "紫曜星辉项链", "圣光永恒项坠" }[tier],
            EquipSlot.Talisman => bossName != null ? $"{bossName}·魔纹勋章" : new[] { "冒险木徽章", "猎手铜勋章", "骑士银勋章", "领主紫晶护符", "神兵王者圣徽" }[tier],
            _                  => new[] { "铁质指环", "翡翠旅人戒", "疾风银戒", "暗影魔晶戒", "神兵至尊圣戒" }[tier]
        };

        var it = new ItemInstance
        {
            TemplateId = $"acc_{slot.ToString().ToLowerInvariant()}_t{tier}",
            Name = name,
            Slot = slot,
            ClassReq = ClassRequirement.Any,
            Rarity = r,
            LevelReq = GetLevelReqForRarity(r),
            MaxSockets = GetDefaultSockets(r, false)
        };

        if (slot == EquipSlot.Necklace)
        {
            it.BonusHp = MathF.Round(48f * scale);
            it.BonusMp = MathF.Round(30f * scale);
            it.Def = MathF.Round(6f * scale);
        }
        else if (slot == EquipSlot.Talisman)
        {
            it.Atk = MathF.Round(10f * scale);
            it.Mag = MathF.Round(10f * scale);
            it.Crit = 0.04f + tier * 0.015f;
            it.LifeSteal = 0.02f + tier * 0.008f;
            it.MoveSpeedBonus = 0.04f;
        }
        else // Ring
        {
            it.Atk = MathF.Round(9f * scale);
            it.Mag = MathF.Round(9f * scale);
            it.Crit = 0.035f + tier * 0.015f;
        }

        if (rng != null && tier >= 1)
            ApplyRandomAffixes(it, rng, is2H: false, isOff: false);

        return it;
    }

    public static void ApplyRandomAffixesForItem(ItemInstance it, DeterministicRng rng)
    {
        if (it == null || rng == null || it.Affixes.Count > 0 || GetRarityRank(it.Rarity) < 1) return;
        bool is2H = it.Slot == EquipSlot.Weapon && it.HandType == HandType.TwoHand;
        bool isOff = it.Slot == EquipSlot.Weapon && it.IsOffHandOnly;
        ApplyRandomAffixes(it, rng, is2H, isOff);
    }

    private static void ApplyRandomAffixes(ItemInstance it, DeterministicRng rng, bool is2H, bool isOff)
    {
        int tier = GetRarityRank(it.Rarity);
        float w = is2H ? 1.45f : (isOff ? 0.65f : 1.0f);
        int maxAffix = isOff ? Math.Min(2, tier) : Math.Min(4, tier);
        if (maxAffix <= 0) return;

        var p = Prefixes[rng.RangeInt(0, Prefixes.Length)];
        it.Affixes.Add($"{p.Prefix}词缀");
        if (p.AtkPct > 0) it.Atk += MathF.Round(MathF.Max(3f, it.Atk * p.AtkPct) * w);
        if (p.MagPct > 0) it.Mag += MathF.Round(MathF.Max(3f, it.Mag * p.MagPct) * w);
        if (p.DefPct > 0) it.Def += MathF.Round(MathF.Max(2f, it.Def * p.DefPct) * w);
        if (p.Crit > 0) it.Crit += p.Crit * w;
        if (p.Spd > 0) it.MoveSpeedBonus += p.Spd * 0.5f;
        if (p.LifeSteal > 0) it.LifeSteal += p.LifeSteal * w;

        if (maxAffix >= 2)
        {
            var s = Suffixes[rng.RangeInt(0, Suffixes.Length)];
            it.Affixes.Add($"{s.Suffix}词缀");
            if (s.BonusHp > 0) it.BonusHp += MathF.Round(s.BonusHp * w);
            if (s.BonusMp > 0) it.BonusMp += MathF.Round(s.BonusMp * w);
            if (s.Crit > 0) it.Crit += s.Crit * w;
            if (s.MoveSpd > 0) it.MoveSpeedBonus += s.MoveSpd;
        }
        if (maxAffix >= 3)
        {
            var p2 = Prefixes[rng.RangeInt(0, Prefixes.Length)];
            it.Affixes.Add($"精铸·{p2.Prefix}");
            if (p2.AtkPct > 0) it.Atk += MathF.Round(MathF.Max(2f, it.Atk * p2.AtkPct * 0.6f) * w);
            if (p2.MagPct > 0) it.Mag += MathF.Round(MathF.Max(2f, it.Mag * p2.MagPct * 0.6f) * w);
            if (p2.DefPct > 0) it.Def += MathF.Round(MathF.Max(2f, it.Def * p2.DefPct * 0.6f) * w);
            if (p2.Crit > 0) it.Crit += p2.Crit * 0.6f * w;
        }
        if (maxAffix >= 4)
        {
            var s2 = Suffixes[rng.RangeInt(0, Suffixes.Length)];
            it.Affixes.Add($"神铸·{s2.Suffix}");
            if (s2.BonusHp > 0) it.BonusHp += MathF.Round(s2.BonusHp * 0.7f * w);
            if (s2.BonusMp > 0) it.BonusMp += MathF.Round(s2.BonusMp * 0.7f * w);
            if (s2.Crit > 0) it.Crit += s2.Crit * 0.7f * w;
            if (s2.MoveSpd > 0) it.MoveSpeedBonus += s2.MoveSpd * 0.7f;
        }
    }

    // ─── Unified Equipment & God-Weapon Shop Catalog ────────────────────────────
    // Price invariant: Off-Hand (0.70x) < 1H Main-Hand (1.00x) < 2H Weapon (1.45x) < 1H + Off-Hand (1.70x)
    // Scale anchored directly to each offer's actual itemScale (eliminating Town vs Stage price arbitrage).
    public static List<ShopOffer> BuildShopOffers(int progressChapter)
    {
        int sc = progressChapter == 12 ? 3 : Math.Clamp(progressChapter, 1, 11);
        int uScale = Math.Min(sc, 4);
        int rScale = Math.Clamp(sc, 2, 7);
        int sScale = Math.Max(sc, 4);
        int gScale = Math.Max(sc, 6);
        static int P(int baseGold, int itemScale) =>
            (int)(MathF.Round((baseGold * (1f + (itemScale - 1) * 0.08f)) / 10f) * 10f);

        var list = new List<ShopOffer>
        {
            // Tab 0: 基础军备 (纯金币 · 强化晶石与武器防具; 全部 19 种药水归入专属 Tab 3「药水秘药」按角色等级限购!)
            new("shop_lc", 0, "低级强化晶石 ×2", "用于 +1~+3 强化", 160, 0, ClassRequirement.Any, Rarity.Uncommon, "low_crystal"),
            new("shop_mc", 0, "中级强化晶石 ×2", "用于 +4~+7 强化", 560, 0, ClassRequirement.Any, Rarity.Rare, "mid_crystal"),
            new("shop_hc", 0, "高级强化晶石 ×2", "用于 +8~+10 强化", 1280, 0, ClassRequirement.Any, Rarity.Epic, "high_crystal"),
            new("shop_lg", 0, "幸运宝石 ×1", "强化成功率+25% (失败保级叠祝福)", 480, 0, ClassRequirement.Any, Rarity.Epic, "lucky_gem"),
            new("shop_w_sw_g", 0, "翡翠钢剑", "精良单手剑 · 剑士", P(340, uScale), 0, ClassRequirement.SwordsmanOnly, Rarity.Uncommon, "equip",
                () => CreateWeapon(WeaponCategory.Sword, Rarity.Uncommon, uScale)),
            new("shop_w_gs_g", 0, "重锻青革巨剑", "精良双手巨剑 · 剑士", P(500, uScale), 0, ClassRequirement.SwordsmanOnly, Rarity.Uncommon, "equip",
                () => CreateWeapon(WeaponCategory.Greatsword, Rarity.Uncommon, uScale)),
            new("shop_w_db_g", 0, "绿钢狩猎双刃", "精良双手双刃 · 高攻速", P(500, uScale), 0, ClassRequirement.SwordsmanOnly, Rarity.Uncommon, "equip",
                () => CreateWeapon(WeaponCategory.DualBlades, Rarity.Uncommon, uScale)),
            new("shop_w_wd_g", 0, "翠叶灵木杖", "精良单手魔杖 · 法师", P(340, uScale), 0, ClassRequirement.MageOnly, Rarity.Uncommon, "equip",
                () => CreateWeapon(WeaponCategory.Wand, Rarity.Uncommon, uScale)),
            new("shop_w_st_g", 0, "翡翠藤蔓长杖", "精良双手长杖 · 法师", P(500, uScale), 0, ClassRequirement.MageOnly, Rarity.Uncommon, "equip",
                () => CreateWeapon(WeaponCategory.Staff, Rarity.Uncommon, uScale)),
            new("shop_w_sc_g", 0, "冷钢弯镰", "精良双手魔镰 · 法师", P(500, uScale), 0, ClassRequirement.MageOnly, Rarity.Uncommon, "equip",
                () => CreateWeapon(WeaponCategory.Scythe, Rarity.Uncommon, uScale)),
            new("shop_o_sh_g", 0, "铁箍绿钢盾", "精良副手盾 · 剑士", P(240, uScale), 0, ClassRequirement.SwordsmanOnly, Rarity.Uncommon, "equip",
                () => CreateWeapon(WeaponCategory.Shield, Rarity.Uncommon, uScale)),
            new("shop_o_tm_g", 0, "翡翠草药魔典", "精良副手魔典 · 法师", P(240, uScale), 0, ClassRequirement.MageOnly, Rarity.Uncommon, "equip",
                () => CreateWeapon(WeaponCategory.Tome, Rarity.Uncommon, uScale)),
            new("shop_w_dg_g", 0, "翡翠猎影匕首", "精良单手匕首 · 固穿高暴", P(340, uScale), 0, ClassRequirement.SwordsmanOnly, Rarity.Uncommon, "equip",
                () => CreateWeapon(WeaponCategory.Dagger, Rarity.Uncommon, uScale)),
            new("shop_w_ax_g", 0, "青钢破甲重斧", "精良双手战斧 · 18%破甲", P(500, uScale), 0, ClassRequirement.SwordsmanOnly, Rarity.Uncommon, "equip",
                () => CreateWeapon(WeaponCategory.Axe, Rarity.Uncommon, uScale)),
            new("shop_o_ob_g", 0, "翠灵凝魔宝珠", "精良副手法珠 · 回蓝减CD", P(240, uScale), 0, ClassRequirement.MageOnly, Rarity.Uncommon, "equip",
                () => CreateWeapon(WeaponCategory.OrbFocus, Rarity.Uncommon, uScale)),
            new("shop_o_bn_g", 0, "狼纹绿钢猎旗", "精良副手战旗 · 通用", P(240, uScale), 0, ClassRequirement.Any, Rarity.Uncommon, "equip",
                () => CreateWeapon(WeaponCategory.Banner, Rarity.Uncommon, uScale)),

            // Tab 1: 套装与进阶 (金币 + 灵能组合 · 稀有单/双手差异化 + 套装部位权重定价)
            new("shop_r_sw", 1, "飞翼圣骑士剑", "稀有单手剑 · 2孔", P(780, rScale), 45, ClassRequirement.SwordsmanOnly, Rarity.Rare, "equip",
                () => CreateWeapon(WeaponCategory.Sword, Rarity.Rare, rScale), MinChapter: 2),
            new("shop_r_dg", 1, "疾风寒影短匕", "稀有单手匕首 · 固穿高攻速", P(780, rScale), 45, ClassRequirement.SwordsmanOnly, Rarity.Rare, "equip",
                () => CreateWeapon(WeaponCategory.Dagger, Rarity.Rare, rScale), MinChapter: 2),
            new("shop_r_wd", 1, "寒冰蓝晶魔杖", "稀有单手魔杖 · 2孔", P(780, rScale), 45, ClassRequirement.MageOnly, Rarity.Rare, "equip",
                () => CreateWeapon(WeaponCategory.Wand, Rarity.Rare, rScale), MinChapter: 2),
            new("shop_r_db", 1, "风暴蓝晶双太刀", "稀有双手双刃 · 高暴击", P(1120, rScale), 65, ClassRequirement.SwordsmanOnly, Rarity.Rare, "equip",
                () => CreateWeapon(WeaponCategory.DualBlades, Rarity.Rare, rScale), MinChapter: 2),
            new("shop_r_ax", 1, "裂冰重装战斧", "稀有双手战斧 · 18%破甲", P(1120, rScale), 65, ClassRequirement.SwordsmanOnly, Rarity.Rare, "equip",
                () => CreateWeapon(WeaponCategory.Axe, Rarity.Rare, rScale), MinChapter: 2),
            new("shop_r_sc", 1, "寒铁月牙镰", "稀有双手魔镰 · 吸血", P(1120, rScale), 65, ClassRequirement.MageOnly, Rarity.Rare, "equip",
                () => CreateWeapon(WeaponCategory.Scythe, Rarity.Rare, rScale), MinChapter: 2),
            new("shop_r_ob", 1, "冰魄星芒法珠", "稀有副手法珠 · 法师", P(560, rScale), 35, ClassRequirement.MageOnly, Rarity.Rare, "equip",
                () => CreateWeapon(WeaponCategory.OrbFocus, Rarity.Rare, rScale), MinChapter: 2),
            new("shop_r_bn", 1, "蔚蓝银鹰战旗", "稀有通用副手 · 光环", P(560, rScale), 35, ClassRequirement.Any, Rarity.Rare, "equip",
                () => CreateWeapon(WeaponCategory.Banner, Rarity.Rare, rScale), MinChapter: 2),
            // 1. 苍穹骑士套（重甲·剑士，按部位属性权重差异化定价）
            new("shop_s_sk_h", 1, "苍穹骑士·头盔", "史诗重甲套装 · 剑士", P(1050, sScale), 100, ClassRequirement.SwordsmanOnly, Rarity.Epic, "equip",
                () => CreateArmor(EquipSlot.Helmet, ArmorClass.Heavy, Rarity.Epic, sScale, setId: "sky_knight"), MinChapter: 4),
            new("shop_s_sk_a", 1, "苍穹骑士·战甲", "史诗重甲套装 · 剑士", P(1350, sScale), 120, ClassRequirement.SwordsmanOnly, Rarity.Epic, "equip",
                () => CreateArmor(EquipSlot.Armor, ArmorClass.Heavy, Rarity.Epic, sScale, setId: "sky_knight"), MinChapter: 4),
            new("shop_s_sk_c", 1, "苍穹骑士·披风", "史诗重甲套装 · 剑士", P(900, sScale), 90, ClassRequirement.SwordsmanOnly, Rarity.Epic, "equip",
                () => CreateArmor(EquipSlot.Cape, ArmorClass.Heavy, Rarity.Epic, sScale, setId: "sky_knight"), MinChapter: 4),
            new("shop_s_sk_b", 1, "苍穹骑士·战靴", "史诗重甲套装 · 剑士", P(980, sScale), 94, ClassRequirement.SwordsmanOnly, Rarity.Epic, "equip",
                () => CreateArmor(EquipSlot.Boots, ArmorClass.Heavy, Rarity.Epic, sScale, setId: "sky_knight"), MinChapter: 4),
            // 2. 炽焰魔导套（布甲·法师）
            new("shop_s_bm_h", 1, "炽焰魔导·法帽", "史诗布甲套装 · 法师", P(1050, sScale), 100, ClassRequirement.MageOnly, Rarity.Epic, "equip",
                () => CreateArmor(EquipSlot.Helmet, ArmorClass.Cloth, Rarity.Epic, sScale, setId: "blazing_mage"), MinChapter: 4),
            new("shop_s_bm_a", 1, "炽焰魔导·法袍", "史诗布甲套装 · 法师", P(1350, sScale), 120, ClassRequirement.MageOnly, Rarity.Epic, "equip",
                () => CreateArmor(EquipSlot.Armor, ArmorClass.Cloth, Rarity.Epic, sScale, setId: "blazing_mage"), MinChapter: 4),
            new("shop_s_bm_c", 1, "炽焰魔导·披风", "史诗布甲套装 · 法师", P(900, sScale), 90, ClassRequirement.MageOnly, Rarity.Epic, "equip",
                () => CreateArmor(EquipSlot.Cape, ArmorClass.Cloth, Rarity.Epic, sScale, setId: "blazing_mage"), MinChapter: 4),
            new("shop_s_bm_b", 1, "炽焰魔导·法靴", "史诗布甲套装 · 法师", P(980, sScale), 94, ClassRequirement.MageOnly, Rarity.Epic, "equip",
                () => CreateArmor(EquipSlot.Boots, ArmorClass.Cloth, Rarity.Epic, sScale, setId: "blazing_mage"), MinChapter: 4),
            // 3. 狂血影刃套（轻甲·剑士）
            new("shop_s_bs_h", 1, "狂血影刃·兜帽", "史诗轻甲套装 · 剑士", P(1050, sScale), 100, ClassRequirement.SwordsmanOnly, Rarity.Epic, "equip",
                () => CreateArmor(EquipSlot.Helmet, ArmorClass.Light, Rarity.Epic, sScale, setId: "blood_shadow"), MinChapter: 4),
            new("shop_s_bs_a", 1, "狂血影刃·轻甲", "史诗轻甲套装 · 剑士", P(1350, sScale), 120, ClassRequirement.SwordsmanOnly, Rarity.Epic, "equip",
                () => CreateArmor(EquipSlot.Armor, ArmorClass.Light, Rarity.Epic, sScale, setId: "blood_shadow"), MinChapter: 4),
            new("shop_s_bs_c", 1, "狂血影刃·披风", "史诗轻甲套装 · 剑士", P(900, sScale), 90, ClassRequirement.SwordsmanOnly, Rarity.Epic, "equip",
                () => CreateArmor(EquipSlot.Cape, ArmorClass.Light, Rarity.Epic, sScale, setId: "blood_shadow"), MinChapter: 4),
            new("shop_s_bs_b", 1, "狂血影刃·战靴", "史诗轻甲套装 · 剑士", P(980, sScale), 94, ClassRequirement.SwordsmanOnly, Rarity.Epic, "equip",
                () => CreateArmor(EquipSlot.Boots, ArmorClass.Light, Rarity.Epic, sScale, setId: "blood_shadow"), MinChapter: 4),
            // 4. 极冰秘法套（布甲·法师）
            new("shop_s_fm_h", 1, "极冰秘法·法帽", "史诗布甲套装 · 法师", P(1050, sScale), 100, ClassRequirement.MageOnly, Rarity.Epic, "equip",
                () => CreateArmor(EquipSlot.Helmet, ArmorClass.Cloth, Rarity.Epic, sScale, setId: "frost_mystic"), MinChapter: 4),
            new("shop_s_fm_a", 1, "极冰秘法·法袍", "史诗布甲套装 · 法师", P(1350, sScale), 120, ClassRequirement.MageOnly, Rarity.Epic, "equip",
                () => CreateArmor(EquipSlot.Armor, ArmorClass.Cloth, Rarity.Epic, sScale, setId: "frost_mystic"), MinChapter: 4),
            new("shop_s_fm_c", 1, "极冰秘法·披风", "史诗布甲套装 · 法师", P(900, sScale), 90, ClassRequirement.MageOnly, Rarity.Epic, "equip",
                () => CreateArmor(EquipSlot.Cape, ArmorClass.Cloth, Rarity.Epic, sScale, setId: "frost_mystic"), MinChapter: 4),
            new("shop_s_fm_b", 1, "极冰秘法·法靴", "史诗布甲套装 · 法师", P(980, sScale), 94, ClassRequirement.MageOnly, Rarity.Epic, "equip",
                () => CreateArmor(EquipSlot.Boots, ArmorClass.Cloth, Rarity.Epic, sScale, setId: "frost_mystic"), MinChapter: 4),
            // 5. 驭兽王权套（轻甲·全职业通用）
            new("shop_s_bv_h", 1, "驭兽王权·头盔", "史诗轻甲套装 · 全职业", P(1050, sScale), 100, ClassRequirement.Any, Rarity.Epic, "equip",
                () => CreateArmor(EquipSlot.Helmet, ArmorClass.Light, Rarity.Epic, sScale, setId: "beast_sovereign"), MinChapter: 4),
            new("shop_s_bv_a", 1, "驭兽王权·轻甲", "史诗轻甲套装 · 全职业", P(1350, sScale), 120, ClassRequirement.Any, Rarity.Epic, "equip",
                () => CreateArmor(EquipSlot.Armor, ArmorClass.Light, Rarity.Epic, sScale, setId: "beast_sovereign"), MinChapter: 4),
            new("shop_s_bv_c", 1, "驭兽王权·披风", "史诗轻甲套装 · 全职业", P(900, sScale), 90, ClassRequirement.Any, Rarity.Epic, "equip",
                () => CreateArmor(EquipSlot.Cape, ArmorClass.Light, Rarity.Epic, sScale, setId: "beast_sovereign"), MinChapter: 4),
            new("shop_s_bv_b", 1, "驭兽王权·战靴", "史诗轻甲套装 · 全职业", P(980, sScale), 94, ClassRequirement.Any, Rarity.Epic, "equip",
                () => CreateArmor(EquipSlot.Boots, ArmorClass.Light, Rarity.Epic, sScale, setId: "beast_sovereign"), MinChapter: 4),

            // Tab 2: 神兵秘库 (副手 2600/300E < 单手 3800/420E < 双手 5500~5800/600~620E)
            new("shop_g_sw", 2, "圣剑·艾斯卡利伯", "橙金神兵 · 单手圣剑", P(3800, gScale), 420, ClassRequirement.SwordsmanOnly, Rarity.Legend, "equip",
                () => CreateWeapon(WeaponCategory.Sword, Rarity.Legend, gScale), MinChapter: 5),
            new("shop_g_gs", 2, "凤凰烈焰巨剑", "橙金神兵 · 双手巨剑", P(5500, gScale), 600, ClassRequirement.SwordsmanOnly, Rarity.Legend, "equip",
                () => CreateWeapon(WeaponCategory.Greatsword, Rarity.Legend, gScale), MinChapter: 5),
            new("shop_g_dg", 2, "暗夜星陨神匕", "橙金神兵 · 单手极速破甲匕", P(3800, gScale), 420, ClassRequirement.SwordsmanOnly, Rarity.Legend, "equip",
                () => CreateWeapon(WeaponCategory.Dagger, Rarity.Legend, gScale), MinChapter: 5),
            new("shop_g_ax", 2, "裂空龙皇神斧", "橙金神兵 · 双手重型破甲斧", P(5500, gScale), 600, ClassRequirement.SwordsmanOnly, Rarity.Legend, "equip",
                () => CreateWeapon(WeaponCategory.Axe, Rarity.Legend, gScale), MinChapter: 5),
            new("shop_g_db", 2, "烈阳神曦双圣刃", "橙金神兵 · 双手极速双刃", P(5500, gScale), 600, ClassRequirement.SwordsmanOnly, Rarity.Legend, "equip",
                () => CreateWeapon(WeaponCategory.DualBlades, Rarity.Legend, gScale), MinChapter: 5),
            new("shop_g_wd", 2, "星辰圣辉魔杖", "橙金神兵 · 单手魔杖", P(3800, gScale), 420, ClassRequirement.MageOnly, Rarity.Legend, "equip",
                () => CreateWeapon(WeaponCategory.Wand, Rarity.Legend, gScale), MinChapter: 5),
            new("shop_g_st", 2, "炽阳凤凰神杖", "橙金神兵 · 双手长杖", P(5500, gScale), 600, ClassRequirement.MageOnly, Rarity.Legend, "equip",
                () => CreateWeapon(WeaponCategory.Staff, Rarity.Legend, gScale), MinChapter: 5),
            new("shop_g_drg", 2, "苍龙蓄能法杖", "橙金神兵 · 双手蓄力龙头冲锋", P(5800, gScale), 620, ClassRequirement.MageOnly, Rarity.Legend, "equip",
                () => CreateDragonChargeStaff(gScale), MinChapter: 5),
            new("shop_g_sc", 2, "冥月日蚀神镰", "橙金神兵 · 双手星界魔镰", P(5500, gScale), 600, ClassRequirement.MageOnly, Rarity.Legend, "equip",
                () => CreateWeapon(WeaponCategory.Scythe, Rarity.Legend, gScale), MinChapter: 5),
            new("shop_g_sh", 2, "圣光狮心王盾", "橙金神兵副手 · 圣光反震", P(2600, gScale), 300, ClassRequirement.SwordsmanOnly, Rarity.Legend, "equip",
                () => CreateWeapon(WeaponCategory.Shield, Rarity.Legend, gScale), MinChapter: 5),
            new("shop_g_tm", 2, "炽阳永恒法典", "橙金神兵副手 · 永恒回响", P(2600, gScale), 300, ClassRequirement.MageOnly, Rarity.Legend, "equip",
                () => CreateWeapon(WeaponCategory.Tome, Rarity.Legend, gScale), MinChapter: 5),
            new("shop_g_ob", 2, "天穹星核神珠", "橙金神兵副手 · 天穹星核", P(2600, gScale), 300, ClassRequirement.MageOnly, Rarity.Legend, "equip",
                () => CreateWeapon(WeaponCategory.OrbFocus, Rarity.Legend, gScale), MinChapter: 5),
            new("shop_g_bn", 2, "帝王金翼圣旗", "橙金神兵副手 · 帝王鼓舞", P(2600, gScale), 300, ClassRequirement.Any, Rarity.Legend, "equip",
                () => CreateWeapon(WeaponCategory.Banner, Rarity.Legend, gScale), MinChapter: 5),

            // Tab 4: 皇家灵宠 (商店限定双神宠 · 地图绝不掉落 · 购买后槽位恒定不锁，可重复购买用于升星或双人同带!)
            new("shop_pet_frost_dragon", 4, "霜鳞幼龙", "皇家飞行神宠 · 四阶天穹冰龙", 60000, 2000, ClassRequirement.Any, Rarity.Legend, "pet:frost_dragon"),
            new("shop_pet_flame_tiger",  4, "豆豆虎",   "皇家狂战神宠 · 四阶赤焰华虎", 60000, 2000, ClassRequirement.Any, Rarity.Legend, "pet:flame_tiger"),
        };
        // Tab 3: 药水秘药 (6大类共19款药水 · 纯金币购买 · 严格按采购角色等级 LevelReq 解锁!)
        for (int pi = 0; pi < PotionCatalog.All.Length; pi++)
        {
            var ps = PotionCatalog.All[pi];
            string dispName = ps.ShopPackCount > 1 ? $"{ps.Name} ×{ps.ShopPackCount}" : ps.Name;
            list.Add(new ShopOffer(
                $"shop_pot_{ps.Id}",
                3,
                dispName,
                ps.GetEffectSummary(),
                ps.BuyPackGold,
                0,
                ClassRequirement.Any,
                ps.Rarity,
                $"potion:{ps.Id}:{ps.ShopPackCount}",
                CreateEquip: null,
                MinChapter: 1,
                LevelReq: ps.LevelReq));
        }

        return list;
    }
}
