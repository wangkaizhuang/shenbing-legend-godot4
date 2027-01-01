using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using ShenbingLegend.Core.Simulation;

namespace ShenbingLegend.Presentation.Godot;

public partial class MainGame
{
    // ─── V7 Royal Pet Armor Fusion (灵宠化铠) Hand-Painted Sprite Sheets & VFX Textures ───
    private Texture2D? _texSwLevitateBase;
    private Texture2D? _texMgLevitateBase;
    private Texture2D? _texArLevitateBase;
    private Image? _baseSwLevImg, _maskSwLevImg, _baseMgLevImg, _maskMgLevImg, _baseArLevImg, _maskArLevImg;
    private readonly Dictionary<int, Texture2D> _equippedLevitateCache = new();

    private readonly Texture2D?[] _sheetFusionSwDragon = new Texture2D?[2]; // [0]=Form3, [1]=Form4 (1536x256, 6 frames)
    private readonly Texture2D?[] _sheetFusionSwTiger  = new Texture2D?[2];
    private readonly Texture2D?[] _sheetFusionMgDragon = new Texture2D?[2];
    private readonly Texture2D?[] _sheetFusionMgTiger  = new Texture2D?[2];
    private readonly Texture2D?[] _sheetFusionArDragon = new Texture2D?[2];
    private readonly Texture2D?[] _sheetFusionArTiger  = new Texture2D?[2];

    private readonly Texture2D?[] _sheetFusionWingsDragon = new Texture2D?[2]; // 2040x320, 6 flap frames (340x320)
    private readonly Texture2D?[] _sheetFusionTailSw      = new Texture2D?[2]; // 2040x320, 6 pose frames (340x320)
    private readonly Texture2D?[] _sheetFusionTailMg      = new Texture2D?[2]; // 2040x320, 6 pose frames (340x320)

    private Texture2D? _vfxFusionPillarIceBack;
    private Texture2D? _vfxFusionPillarIceFront;
    private Texture2D? _vfxFusionPillarFireBack;
    private Texture2D? _vfxFusionPillarFireFront;
    private Texture2D? _vfxFusionRingIce;
    private Texture2D? _vfxFusionRingFire;
    private Texture2D? _vfxFusionFeatherGoldBack;
    private Texture2D? _vfxFusionFeatherIceFront;
    private Texture2D? _vfxFusionFeatherGoldFront;
    private Texture2D? _vfxFusionStarburstIce;
    private Texture2D? _vfxFusionStarburstGold;
    private Texture2D? _vfxFusionWispIce;
    private Texture2D? _vfxFusionWispGold;
    private Texture2D? _vfxFusionPuffIce1;
    private Texture2D? _vfxFusionPuffIce2;
    private Texture2D? _vfxFusionPuffFire2;
    private Texture2D? _vfxFusionFrostWheel;
    private Texture2D? _vfxFusionFrostSlash;
    private Texture2D? _texWpDragonSword, _texWpDragonDagger, _texWpDragonDualBlades, _texWpDragonGreatsword, _texWpDragonAxe, _texWpDragonShield;
    private Texture2D? _texWpDragonWand, _texWpDragonGrandStaff, _texWpDragonScythe, _texWpDragonTome, _texWpDragonOrbFocus, _texWpDragonBanner, _texWpDragonBow, _texWpDragonArrow;
    private Texture2D? _texWpTigerSword, _texWpTigerDagger, _texWpTigerDualBlades, _texWpTigerGreatsword, _texWpTigerAxe, _texWpTigerShield;
    private Texture2D? _texWpTigerWand, _texWpTigerGrandStaff, _texWpTigerScythe, _texWpTigerTome, _texWpTigerOrbFocus, _texWpTigerBanner, _texWpTigerBow, _texWpTigerArrow;
    private Texture2D? _vfxProjDragonWandSpear, _vfxProjDragonScytheWave, _vfxProjTigerWandFang, _vfxProjTigerScytheWave;

    private bool _fusionAuditMode = false;
    private int _fusionAuditTick = 0;

    private void LoadFusionAssets()
    {
        _texSwLevitateBase = LoadSprite("res://assets/sprites/hero_swordsman_levitate.png");
        _texMgLevitateBase = LoadSprite("res://assets/sprites/hero_mage_levitate.png");
        _texArLevitateBase = LoadSprite("res://assets/sprites/hero_archer_levitate.png");
        _baseSwLevImg = _texSwLevitateBase?.GetImage();
        _baseMgLevImg = _texMgLevitateBase?.GetImage();
        _baseArLevImg = _texArLevitateBase?.GetImage();
        _maskSwLevImg = LoadSprite("res://assets/sprites/hero_swordsman_levitate_mask.png")?.GetImage();
        _maskMgLevImg = LoadSprite("res://assets/sprites/hero_mage_levitate_mask.png")?.GetImage();
        _maskArLevImg = LoadSprite("res://assets/sprites/hero_archer_levitate_mask.png")?.GetImage();

        _sheetFusionSwDragon[0] = LoadHeroMipmappedSheet("res://assets/sprites/fusion_sw_dragon_f3_sheet.png", out _);
        _sheetFusionSwDragon[1] = LoadHeroMipmappedSheet("res://assets/sprites/fusion_sw_dragon_f4_sheet.png", out _) ?? _sheetFusionSwDragon[0];
        _sheetFusionSwTiger[0]  = LoadHeroMipmappedSheet("res://assets/sprites/fusion_sw_tiger_f3_sheet.png", out _);
        _sheetFusionSwTiger[1]  = LoadHeroMipmappedSheet("res://assets/sprites/fusion_sw_tiger_f4_sheet.png", out _)  ?? _sheetFusionSwTiger[0];
        _sheetFusionMgDragon[0] = LoadHeroMipmappedSheet("res://assets/sprites/fusion_mg_dragon_f3_sheet.png", out _);
        _sheetFusionMgDragon[1] = LoadHeroMipmappedSheet("res://assets/sprites/fusion_mg_dragon_f4_sheet.png", out _) ?? _sheetFusionMgDragon[0];
        _sheetFusionMgTiger[0]  = LoadHeroMipmappedSheet("res://assets/sprites/fusion_mg_tiger_f3_sheet.png", out _);
        _sheetFusionMgTiger[1]  = LoadHeroMipmappedSheet("res://assets/sprites/fusion_mg_tiger_f4_sheet.png", out _)  ?? _sheetFusionMgTiger[0];
        _sheetFusionArDragon[0] = LoadHeroMipmappedSheet("res://assets/sprites/fusion_ar_dragon_f3_sheet.png", out _);
        _sheetFusionArDragon[1] = LoadHeroMipmappedSheet("res://assets/sprites/fusion_ar_dragon_f4_sheet.png", out _) ?? _sheetFusionArDragon[0];
        _sheetFusionArTiger[0]  = LoadHeroMipmappedSheet("res://assets/sprites/fusion_ar_tiger_f3_sheet.png", out _);
        _sheetFusionArTiger[1]  = LoadHeroMipmappedSheet("res://assets/sprites/fusion_ar_tiger_f4_sheet.png", out _)  ?? _sheetFusionArTiger[0];

        _sheetFusionWingsDragon[0] = LoadSprite("res://assets/sprites/fusion_wings_dragon_f3_sheet.png");
        _sheetFusionWingsDragon[1] = LoadSprite("res://assets/sprites/fusion_wings_dragon_f4_sheet.png") ?? _sheetFusionWingsDragon[0];
        _sheetFusionTailSw[0]      = LoadSprite("res://assets/sprites/fusion_tail_sw_f3_sheet.png");
        _sheetFusionTailSw[1]      = LoadSprite("res://assets/sprites/fusion_tail_sw_f4_sheet.png")      ?? _sheetFusionTailSw[0];
        _sheetFusionTailMg[0]      = LoadSprite("res://assets/sprites/fusion_tail_mg_f3_sheet.png");
        _sheetFusionTailMg[1]      = LoadSprite("res://assets/sprites/fusion_tail_mg_f4_sheet.png")      ?? _sheetFusionTailMg[0];

        _vfxFusionPillarIceBack    = LoadSprite("res://assets/sprites/vfx_fusion_pillar_ice_back.png");
        _vfxFusionPillarIceFront   = LoadSprite("res://assets/sprites/vfx_fusion_pillar_ice_front.png");
        _vfxFusionPillarFireBack   = LoadSprite("res://assets/sprites/vfx_fusion_pillar_fire_back.png");
        _vfxFusionPillarFireFront  = LoadSprite("res://assets/sprites/vfx_fusion_pillar_fire_front.png");
        _vfxFusionRingIce          = LoadSprite("res://assets/sprites/vfx_fusion_ring_ice.png");
        _vfxFusionRingFire         = LoadSprite("res://assets/sprites/vfx_fusion_ring_fire.png");
        _vfxFusionFeatherGoldBack  = LoadSprite("res://assets/sprites/vfx_fusion_feather_gold_back.png");
        _vfxFusionFeatherIceFront  = LoadSprite("res://assets/sprites/vfx_fusion_feather_ice_front.png");
        _vfxFusionFeatherGoldFront = LoadSprite("res://assets/sprites/vfx_fusion_feather_gold_front.png");
        _vfxFusionStarburstIce     = LoadSprite("res://assets/sprites/vfx_fusion_starburst_ice.png");
        _vfxFusionStarburstGold    = LoadSprite("res://assets/sprites/vfx_fusion_starburst_gold.png");
        _vfxFusionWispIce          = LoadSprite("res://assets/sprites/vfx_fusion_wisp_ice.png");
        _vfxFusionWispGold         = LoadSprite("res://assets/sprites/vfx_fusion_wisp_gold.png");
        _vfxFusionPuffIce1         = LoadSprite("res://assets/sprites/vfx_fusion_puff_ice_1.png");
        _vfxFusionPuffIce2         = LoadSprite("res://assets/sprites/vfx_fusion_puff_ice_2.png");
        _vfxFusionPuffFire2        = LoadSprite("res://assets/sprites/vfx_fusion_puff_fire_2.png");
        _vfxFusionFrostWheel       = LoadSprite("res://assets/sprites/vfx_fusion_frost_wheel.png");
        _vfxFusionFrostSlash       = LoadSprite("res://assets/sprites/vfx_fusion_frost_slash.png");

        // 24 Bespoke Frost-Dragon & Flame-Tiger Transformed Weapon Sprites (all 12 WeaponCategory types x 2 Royal Pets!)
        _texWpDragonSword      = LoadSprite("res://assets/sprites/wp_dragon_sword.png");
        _texWpDragonDagger     = LoadSprite("res://assets/sprites/wp_dragon_dagger.png");
        _texWpDragonDualBlades = LoadSprite("res://assets/sprites/wp_dragon_dual_blades.png");
        _texWpDragonGreatsword = LoadSprite("res://assets/sprites/wp_dragon_greatsword.png");
        _texWpDragonAxe        = LoadSprite("res://assets/sprites/wp_dragon_axe.png");
        _texWpDragonShield     = LoadSprite("res://assets/sprites/wp_dragon_shield.png");
        _texWpDragonWand       = LoadSprite("res://assets/sprites/wp_dragon_wand.png");
        _texWpDragonGrandStaff = LoadSprite("res://assets/sprites/wp_dragon_grand_staff.png");
        _texWpDragonScythe     = LoadSprite("res://assets/sprites/wp_dragon_scythe.png");
        _texWpDragonTome       = LoadSprite("res://assets/sprites/wp_dragon_tome.png");
        _texWpDragonOrbFocus   = LoadSprite("res://assets/sprites/wp_dragon_orb_focus.png");
        _texWpDragonBanner     = LoadSprite("res://assets/sprites/wp_dragon_banner.png");

        _texWpTigerSword       = LoadSprite("res://assets/sprites/wp_tiger_sword.png");
        _texWpTigerDagger      = LoadSprite("res://assets/sprites/wp_tiger_dagger.png");
        _texWpTigerDualBlades  = LoadSprite("res://assets/sprites/wp_tiger_dual_blades.png");
        _texWpTigerGreatsword  = LoadSprite("res://assets/sprites/wp_tiger_greatsword.png");
        _texWpTigerAxe         = LoadSprite("res://assets/sprites/wp_tiger_axe.png");
        _texWpTigerShield      = LoadSprite("res://assets/sprites/wp_tiger_shield.png");
        _texWpTigerWand        = LoadSprite("res://assets/sprites/wp_tiger_wand.png");
        _texWpTigerGrandStaff  = LoadSprite("res://assets/sprites/wp_tiger_grand_staff.png");
        _texWpTigerScythe      = LoadSprite("res://assets/sprites/wp_tiger_scythe.png");
        _texWpTigerTome        = LoadSprite("res://assets/sprites/wp_tiger_tome.png");
        _texWpTigerOrbFocus    = LoadSprite("res://assets/sprites/wp_tiger_orb_focus.png");
        _texWpTigerBanner      = LoadSprite("res://assets/sprites/wp_tiger_banner.png");
        _texWpDragonBow        = LoadSprite("res://assets/sprites/wp_dragon_bow.png");
        _texWpDragonArrow      = LoadSprite("res://assets/sprites/wp_dragon_arrow.png");
        _texWpTigerBow         = LoadSprite("res://assets/sprites/wp_tiger_bow.png");
        _texWpTigerArrow       = LoadSprite("res://assets/sprites/wp_tiger_arrow.png");

        _vfxProjDragonWandSpear  = LoadSprite("res://assets/sprites/vfx_proj_dragon_wand_spear.png");
        _vfxProjDragonScytheWave = LoadSprite("res://assets/sprites/vfx_proj_dragon_scythe_wave.png");
        _vfxProjTigerWandFang    = LoadSprite("res://assets/sprites/vfx_proj_tiger_wand_fang.png");
        _vfxProjTigerScytheWave  = LoadSprite("res://assets/sprites/vfx_proj_tiger_scythe_wave.png");
    }

    private static float SmoothStep01(float edge0, float edge1, float x)
    {
        if (edge1 <= edge0 + 1e-5f) return x >= edge1 ? 1f : 0f;
        float t = Math.Clamp((x - edge0) / (edge1 - edge0), 0f, 1f);
        return t * t * (3f - 2f * t);
    }


    private Texture2D? GetFusionTransformedWeaponTexture(WeaponCategory cat, string fusionLineId)
    {
        if (fusionLineId == "frost_dragon")
        {
            return cat switch
            {
                WeaponCategory.Sword      => _texWpDragonSword,
                WeaponCategory.Dagger     => _texWpDragonDagger,
                WeaponCategory.DualBlades => _texWpDragonDualBlades,
                WeaponCategory.Greatsword => _texWpDragonGreatsword,
                WeaponCategory.Axe        => _texWpDragonAxe,
                WeaponCategory.Shield     => _texWpDragonShield,
                WeaponCategory.Wand       => _texWpDragonWand,
                WeaponCategory.Staff      => _texWpDragonGrandStaff,
                WeaponCategory.Scythe     => _texWpDragonScythe,
                WeaponCategory.Tome       => _texWpDragonTome,
                WeaponCategory.OrbFocus   => _texWpDragonOrbFocus,
                WeaponCategory.Banner     => _texWpDragonBanner,
                WeaponCategory.Bow        => _texWpDragonBow,
                WeaponCategory.Arrow      => _texWpDragonArrow,
                _                         => null
            };
        }
        if (fusionLineId == "flame_tiger")
        {
            return cat switch
            {
                WeaponCategory.Sword      => _texWpTigerSword,
                WeaponCategory.Dagger     => _texWpTigerDagger,
                WeaponCategory.DualBlades => _texWpTigerDualBlades,
                WeaponCategory.Greatsword => _texWpTigerGreatsword,
                WeaponCategory.Axe        => _texWpTigerAxe,
                WeaponCategory.Shield     => _texWpTigerShield,
                WeaponCategory.Wand       => _texWpTigerWand,
                WeaponCategory.Staff      => _texWpTigerGrandStaff,
                WeaponCategory.Scythe     => _texWpTigerScythe,
                WeaponCategory.Tome       => _texWpTigerTome,
                WeaponCategory.OrbFocus   => _texWpTigerOrbFocus,
                WeaponCategory.Banner     => _texWpTigerBanner,
                WeaponCategory.Bow        => _texWpTigerBow,
                WeaponCategory.Arrow      => _texWpTigerArrow,
                _                         => null
            };
        }
        return null;
    }

    private Texture2D? GetFusionArmorSheet(PlayerEntity p)
    {
        int fIdx = p.FusionEvoForm >= 4 ? 1 : 0;
        bool isDragon = p.FusionPetLineId == "frost_dragon";
        if (p.Class == PlayerClass.Mage)
            return isDragon ? _sheetFusionMgDragon[fIdx] : _sheetFusionMgTiger[fIdx];
        if (p.Class == PlayerClass.Archer)
            return isDragon ? _sheetFusionArDragon[fIdx] : _sheetFusionArTiger[fIdx];
        return isDragon ? _sheetFusionSwDragon[fIdx] : _sheetFusionSwTiger[fIdx];
    }

    /// <summary>
    /// Equipment-recolored 256x256 Legs-Together Base Levitation frame used during u = 0.03..0.50 of the 1.5s rising cast
    /// before the Royal Pet Fusion Armor materializes at u = 0.50.
    /// </summary>
    private Texture2D? GetEquippedBaseLevitateTexture(PlayerEntity p)
    {
        var fallback = p.Class == PlayerClass.Mage ? _texMgLevitateBase : (p.Class == PlayerClass.Archer ? _texArLevitateBase : _texSwLevitateBase);
        var baseImg = p.Class == PlayerClass.Mage ? _baseMgLevImg : (p.Class == PlayerClass.Archer ? _baseArLevImg : _baseSwLevImg);
        var maskImg = p.Class == PlayerClass.Mage ? _maskMgLevImg : (p.Class == PlayerClass.Archer ? _maskArLevImg : _maskSwLevImg);
        if (baseImg == null || maskImg == null) return fallback;

        var eqHelm  = GetEquippedSlotItem(p, EquipSlot.Helmet);
        var eqArmor = GetEquippedSlotItem(p, EquipSlot.Armor);
        var eqCape  = GetEquippedSlotItem(p, EquipSlot.Cape);
        var eqBoots = GetEquippedSlotItem(p, EquipSlot.Boots);

        int hKey = eqHelm != null ? (int)eqHelm.Rarity : -1;
        int aKey = eqArmor != null ? (int)eqArmor.Rarity : -1;
        int cKey = eqCape != null ? (int)eqCape.Rarity : -1;
        int bKey = eqBoots != null ? (int)eqBoots.Rarity : -1;
        if (hKey < 0 && aKey < 0 && cKey < 0 && bKey < 0)
            return fallback;

        int cacheKey = ((int)p.Class & 0x3) | ((hKey + 1) << 2) | ((aKey + 1) << 6) | ((cKey + 1) << 10) | ((bKey + 1) << 14);
        if (_equippedLevitateCache.TryGetValue(cacheKey, out var cached))
            return cached;

        var baked = (Image)baseImg.Duplicate();
        if (baked.GetFormat() != Image.Format.Rgba8)
            baked.Convert(Image.Format.Rgba8);

        int w = baked.GetWidth();
        int h = baked.GetHeight();
        var srcBytes = baked.GetData();
        byte[] mskBytes;
        if (maskImg.GetFormat() == Image.Format.Rgba8)
        {
            mskBytes = maskImg.GetData();
        }
        else
        {
            var mCopy = (Image)maskImg.Duplicate();
            mCopy.Convert(Image.Format.Rgba8);
            mskBytes = mCopy.GetData();
        }

        var hTint = hKey >= 0 ? GetPartRecolorTint((Rarity)hKey) : (1f, 1f, 1f, 1f);
        var aTint = aKey >= 0 ? GetPartRecolorTint((Rarity)aKey) : (1f, 1f, 1f, 1f);
        var cTint = cKey >= 0 ? GetPartRecolorTint((Rarity)cKey) : (1f, 1f, 1f, 1f);
        var bTint = bKey >= 0 ? GetPartRecolorTint((Rarity)bKey, isBoots: true) : (1f, 1f, 1f, 1f);

        int totalPx = Math.Min(w * h, mskBytes.Length / 4);
        for (int i = 0; i < totalPx; i++)
        {
            int o = i * 4;
            if (mskBytes[o + 3] < 128 || srcBytes[o + 3] < 20) continue;
            byte mr = mskBytes[o], mg = mskBytes[o + 1], mb = mskBytes[o + 2];
            bool apply = false;
            (float R, float G, float B, float Boost) tn = (1f, 1f, 1f, 1f);
            if (mr > 128 && mg > 128) { if (hKey >= 0) { apply = true; tn = hTint; } }
            else if (mr > 128)        { if (aKey >= 0) { apply = true; tn = aTint; } }
            else if (mg > 128)        { if (cKey >= 0) { apply = true; tn = cTint; } }
            else if (mb > 128)        { if (bKey >= 0) { apply = true; tn = bTint; } }
            if (!apply) continue;
            float lum = 0.299f * srcBytes[o] + 0.587f * srcBytes[o + 1] + 0.114f * srcBytes[o + 2];
            srcBytes[o]     = (byte)Math.Clamp((int)(lum * tn.R * tn.Boost), 0, 255);
            srcBytes[o + 1] = (byte)Math.Clamp((int)(lum * tn.G * tn.Boost), 0, 255);
            srcBytes[o + 2] = (byte)Math.Clamp((int)(lum * tn.B * tn.Boost), 0, 255);
        }

        if (p.Class == PlayerClass.Swordsman && hKey >= 0)
        {
            (Image? hImg, int hs, float xFrac, int yOff, float hr, float hg, float hb) = (Rarity)hKey switch
            {
                Rarity.Common   => (_pdHelmetT1Img, 104, 0.65f, -2,  1.00f, 1.00f, 1.00f),
                Rarity.Uncommon => (_pdHelmetT2Img ?? _pdHelmetT1Img, 126, 0.59f, -20, 0.92f, 1.00f, 0.94f),
                Rarity.Rare     => (_pdHelmetT2Img, 126, 0.59f, -20, 0.96f, 1.00f, 1.06f),
                Rarity.Epic     => (_pdHelmetT3Img, 136, 0.66f, -24, 1.00f, 1.00f, 1.00f),
                Rarity.Legend   => (_pdHelmetT4Img, 136, 0.69f, -24, 1.00f, 1.00f, 1.00f),
                Rarity.Mythic   => (_pdHelmetT4Img, 136, 0.69f, -24, 1.16f, 0.80f, 0.76f),
                _               => (_pdHelmetT2Img, 126, 0.59f, -20, 1.00f, 1.00f, 1.00f)
            };
            if (hImg != null)
            {
                int hw = Math.Max(1, (int)MathF.Round(hs * hImg.GetWidth() / (float)hImg.GetHeight()));
                var hRes = (Image)hImg.Duplicate();
                if (hRes.GetFormat() != Image.Format.Rgba8) hRes.Convert(Image.Format.Rgba8);
                hRes.Resize(hw, hs, Image.Interpolation.Lanczos);
                var hBytes = hRes.GetData();
                const int fcx = 144, htop = 20;
                int yLimit = Math.Min(h, htop + 52);
                int xMin = Math.Max(0, fcx - 48), xMax = Math.Min(255, fcx + 46);
                for (int py = 0; py < yLimit; py++)
                {
                    for (int px = xMin; px <= xMax; px++)
                    {
                        int o = (py * w + px) * 4;
                        if (srcBytes[o + 3] == 0) continue;
                        byte rr = srcBytes[o], gg = srcBytes[o + 1], bb = srcBytes[o + 2];
                        bool isSkin = rr > 175 && gg > 120 && bb > 90 && rr > gg && gg > bb;
                        bool isEyeWhite = rr > 200 && gg > 200 && bb > 200;
                        if (!isSkin && !isEyeWhite) srcBytes[o + 3] = 0;
                    }
                }
                int ox = (int)MathF.Round(fcx - hw * xFrac);
                int oy = htop + yOff;
                for (int hy = 0; hy < hs; hy++)
                {
                    int dy = oy + hy;
                    if (dy < 0 || dy >= h) continue;
                    for (int hx = 0; hx < hw; hx++)
                    {
                        int dx = ox + hx;
                        if (dx < 0 || dx >= 256) continue;
                        int ho = (hy * hw + hx) * 4;
                        byte ha = hBytes[ho + 3];
                        if (ha < 6) continue;
                        float sa = ha / 255f;
                        float sr = Math.Clamp(hBytes[ho] * hr, 0f, 255f);
                        float sg = Math.Clamp(hBytes[ho + 1] * hg, 0f, 255f);
                        float sb = Math.Clamp(hBytes[ho + 2] * hb, 0f, 255f);
                        int dIdx = (dy * w + dx) * 4;
                        float da = srcBytes[dIdx + 3] / 255f;
                        float outA = sa + da * (1f - sa);
                        if (outA > 0.001f)
                        {
                            srcBytes[dIdx]     = (byte)Math.Clamp((int)((sr * sa + srcBytes[dIdx]     * da * (1f - sa)) / outA), 0, 255);
                            srcBytes[dIdx + 1] = (byte)Math.Clamp((int)((sg * sa + srcBytes[dIdx + 1] * da * (1f - sa)) / outA), 0, 255);
                            srcBytes[dIdx + 2] = (byte)Math.Clamp((int)((sb * sa + srcBytes[dIdx + 2] * da * (1f - sa)) / outA), 0, 255);
                            srcBytes[dIdx + 3] = (byte)Math.Clamp((int)(outA * 255f), 0, 255);
                        }
                    }
                }
            }
        }

        baked.SetData(w, h, false, Image.Format.Rgba8, srcBytes);
        var tex = CreateMipmappedHeroTexture(baked);
        _equippedLevitateCache[cacheKey] = tex;
        return tex;
    }

    private Texture2D? ResolveHeroRenderSheet(PlayerEntity p, int desiredFrameIdx, out int renderFrameIdx, out int totalFrames, int locoFrame12 = -1)
    {
        if (p.IsFusionArmorVisible)
        {
            var fSheet = GetFusionArmorSheet(p);
            if (fSheet != null)
            {
                if (locoFrame12 >= 0)
                {
                    // Never pick Frame 2 (spread-arms jump pose on Mage) or rigid Frame 0 during ground locomotion!
                    if (p.Class == PlayerClass.Mage)
                        renderFrameIdx = 1;
                    else
                        renderFrameIdx = ((locoFrame12 % 6) is 0 or 3) ? 2 : 1;
                }
                else
                {
                    renderFrameIdx = Math.Clamp(desiredFrameIdx, 0, 5);
                }
                totalFrames = 6;
                return fSheet;
            }
        }
        if ((p.IsPetFusionCasting || (p.Class is PlayerClass.Mage or PlayerClass.Archer && _world.GetMageCastHoldTicks(p.PlayerIndex) > 0 && !p.OnGround)) && desiredFrameIdx == 5)
        {
            var levTex = GetEquippedBaseLevitateTexture(p);
            if (levTex != null)
            {
                renderFrameIdx = 0;
                totalFrames = 1;
                return levTex;
            }
        }
        if (locoFrame12 >= 0)
        {
            var locoSheet = GetEquippedHeroLocoSheet(p);
            if (locoSheet != null)
            {
                renderFrameIdx = Math.Clamp(locoFrame12, 0, 11);
                totalFrames = 12;
                return locoSheet;
            }
        }
        renderFrameIdx = Math.Clamp(desiredFrameIdx, 0, 4);
        totalFrames = 5;
        return GetEquippedHeroSheet(p);
    }

    private Color GetFusionHeroModulate(PlayerEntity p, Color baseInvulnTint)
    {
        if (p.IsPetFusionCasting)
        {
            float u = p.FusionCastProgress01;
            bool isDragon = p.FusionPetLineId == "frost_dragon";
            float flash = 0f;
            if (u >= 0.42f && u < 0.505f)
                flash = SmoothStep01(0.42f, 0.505f, u);
            else if (u >= 0.505f && u <= 0.68f)
                flash = 1f - SmoothStep01(0.505f, 0.68f, u);
            if (flash > 0.001f)
            {
                return isDragon
                    ? new Color(1f + flash * 0.95f, 1f + flash * 1.12f, 1f + flash * 1.25f, 1f)
                    : new Color(1f + flash * 1.22f, 1f + flash * 1.04f, 1f + flash * 0.78f, 1f);
            }
            return Colors.White;
        }
        if (p.IsPetFused && p.FusionActiveTicks <= 90)
        {
            float pulse = 0.5f + 0.5f * MathF.Sin(_simRenderSec * 14f);
            bool isDragon = p.FusionPetLineId == "frost_dragon";
            Color endGlow = isDragon
                ? new Color(1f + 0.22f * pulse, 1f + 0.28f * pulse, 1f + 0.34f * pulse, 1f)
                : new Color(1f + 0.32f * pulse, 1f + 0.22f * pulse, 1f + 0.10f * pulse, 1f);
            return new Color(baseInvulnTint.R * endGlow.R, baseInvulnTint.G * endGlow.G, baseInvulnTint.B * endGlow.B, baseInvulnTint.A);
        }
        if (p.FusionRevertShimmerTicks > 0)
        {
            float r = Math.Clamp(p.FusionRevertShimmerTicks / 22f, 0f, 1f);
            return new Color(1f + 0.35f * r, 1f + 0.34f * r, 1f + 0.30f * r, 1f);
        }
        return baseInvulnTint;
    }

    private static int GetDragonWingFlapCell(PlayerEntity p)
    {
        if (p.IsPetFusionCasting)
        {
            float u = p.FusionCastProgress01;
            if (u < 0.55f) return 3; // Unfurling from mid-downward into majestic upturned wings!
            if (u < 0.62f) return 2;
            return 0;
        }
        // Strict 1 jump = 1 single downward power-stroke & recovery (wings hold 0° proud upturned posture otherwise!)
        int ft = p.FusionWingFlapTicks;
        if (ft <= 0) return 0; // 0.0° upturned
        if (ft >= 14) return 1; // +8.0° quick intake lift
        if (ft >= 10) return 5; // -58.0° crisp downward power-stroke
        if (ft >= 7)  return 4; // -44.0°
        if (ft >= 4)  return 3; // -30.0°
        return 2;               // -16.0° -> settles back to 0.0°
    }

    /// <summary>
    /// Draws S-Curved Non-Fan Wyvern Wings (Frost-Dragon) or Seamless Waist-Anchored Tail & Shoulder Flames (Flame-Tiger)
    /// inside heroLocalXf BEFORE the hero body frame so attachment pivots have exact 0px seam!
    /// </summary>
    private void DrawFusionBackAttachmentLocal(PlayerEntity p, int heroFrameIdx, float drawW, float drawH, Color modulate)
    {
        if (!p.IsFusionArmorVisible) return;
        int fIdx = p.FusionEvoForm >= 4 ? 1 : 0;
        bool isMage = p.Class == PlayerClass.Mage;
        bool isDragon = p.FusionPetLineId == "frost_dragon";

        Texture2D? attachSheet;
        int cellIdx;
        if (isDragon)
        {
            attachSheet = _sheetFusionWingsDragon[fIdx];
            cellIdx = GetDragonWingFlapCell(p);
        }
        else
        {
            attachSheet = isMage ? _sheetFusionTailMg[fIdx] : _sheetFusionTailSw[fIdx];
            cellIdx = Math.Clamp(heroFrameIdx, 0, 5);
        }
        if (attachSheet == null) return;

        // CROP_BOX = (24, 18, 364, 338) -> 340x320 cell; hero bottom-center (244, 310) -> (220, 292) inside cell!
        float pxW = drawW / 256f;
        float pxH = drawH / 256f;
        float yBiasPx = ((p.Class is PlayerClass.Mage or PlayerClass.Archer) && isDragon) ? 4f : 0f;
        float unfurlScale = 1f;
        if (p.IsPetFusionCasting)
        {
            float u = p.FusionCastProgress01;
            unfurlScale = u < 0.50f ? 0.72f : (0.72f + 0.28f * EaseOutCubic(Math.Clamp((u - 0.50f) / 0.16f, 0f, 1f)));
        }

        Rect2 srcRect = new(cellIdx * 340f + 0.5f, 0f, 339f, 320f);
        Rect2 dstRect = new(
            -220f * pxW * unfurlScale,
            (-292f + yBiasPx) * pxH * unfurlScale,
            340f * pxW * unfurlScale,
            320f * pxH * unfurlScale);
        DrawTextureRectRegion(attachSheet, dstRect, srcRect, modulate);
    }

    private static Vector2 EvalCubicBezier(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
    {
        float u = 1f - t;
        float tt = t * t, uu = u * u;
        float uuu = uu * u, ttt = tt * t;
        return p0 * uuu + p1 * (3f * uu * t) + p2 * (3f * u * tt) + p3 * ttt;
    }

    /// <summary>
    /// 100% Hand-Painted V7 Ascension Transformation BACK VFX Layer (ZERO DrawArc/DrawCircle/DrawLine/DrawPolygon!).
    /// Mirrors v15_handpainted_fusion.py analytically at sc_r = drawH / 148.48f.
    /// </summary>
    private void DrawFusionCastBackVfx(PlayerEntity p, float cx, float curFootY, float groundSurfY, float drawH)
    {
        if (!p.IsPetFusionCasting) return;
        float u = p.FusionCastProgress01;
        bool isDragon = p.FusionPetLineId == "frost_dragon";
        float scR = drawH / 148.48f;
        float chestY = curFootY - 78f * scR;

        float auraAlpha = SmoothStep01(0.00f, 0.08f, u) * (1f - SmoothStep01(0.88f, 1.00f, u));
        float pillarAlpha = SmoothStep01(0.16f, 0.36f, u) * (1f - SmoothStep01(0.70f, 0.94f, u));
        float pillarWScale = 0.76f + 0.34f * EaseOutCubic(Math.Clamp((u - 0.16f) / 0.26f, 0f, 1f));
        float starAlpha = SmoothStep01(0.34f, 0.48f, u) * (1f - SmoothStep01(0.58f, 0.78f, u));

        // 1. Ground Hand-Painted Magic Rune Circle & Soft Light Pool
        if (auraAlpha > 0.02f)
        {
            float grow = 0.72f + 0.34f * EaseOutCubic(Math.Clamp(u / 0.65f, 0f, 1f));
            if (_texSoftRadialGlow != null)
            {
                Color poolCol = isDragon
                    ? new Color(0.44f, 0.88f, 1.0f, 0.38f * auraAlpha)
                    : new Color(1.0f, 0.78f, 0.31f, 0.38f * auraAlpha);
                DrawVfxCentered(_texSoftRadialGlow, new Vector2(cx, groundSurfY), 152f * grow * scR, 44f * grow * scR, false, poolCol);
            }
            var ringTex = isDragon ? _vfxFusionRingIce : _vfxFusionRingFire;
            if (ringTex != null)
            {
                float rw = 162f * grow * scR;
                float rh = 54f * grow * scR;
                DrawVfxCentered(ringTex, new Vector2(cx, groundSurfY - rh * 0.04f), rw, rh, false, new Color(1f, 1f, 1f, 0.95f * auraAlpha));
            }
        }

        // 2. Hand-Painted Spiraling Ascension Light Pillar (BACK half)
        var pilBack = isDragon ? _vfxFusionPillarIceBack : _vfxFusionPillarFireBack;
        if (pillarAlpha > 0.02f && pilBack != null)
        {
            float pw = 160f * pillarWScale * scR;
            float ph = 260f * scR;
            DrawSpriteAnchoredBottom(pilBack, new Vector2(cx, groundSurfY + 26f * scR), pw, ph, false, new Color(1f, 1f, 1f, 0.92f * pillarAlpha));
        }

        // 3. Twin Golden-Feather Invincible Ascension Wings (BACK layer)
        if (auraAlpha > 0.02f && _vfxFusionFeatherGoldBack != null)
        {
            float breathS = 1f + 0.06f * MathF.Sin(u * MathF.PI * 4f);
            float fw = 156f * breathS * scR;
            float fh = 122f * breathS * scR;
            DrawVfxCentered(_vfxFusionFeatherGoldBack, new Vector2(cx, chestY + fh * 0.04f), fw, fh, false, new Color(1f, 1f, 1f, 0.95f * auraAlpha));
        }

        // 4. Luminous Hand-Painted Scroll-Rune Starburst (BACK layer)
        var sbTex = isDragon ? _vfxFusionStarburstIce : _vfxFusionStarburstGold;
        if (starAlpha > 0.02f && sbTex != null)
        {
            float sbSz = 192f * (0.86f + 0.22f * starAlpha) * scR;
            float rotRad = u * 38f * (MathF.PI / 180f);
            DrawVfxCentered(sbTex, new Vector2(cx, chestY), sbSz, sbSz, false, new Color(1f, 1f, 1f, 0.94f * starAlpha), rotRad);
        }

        // 5. Touchdown Anti-Ambush Wind-Puff Shockwave (u >= 0.85)
        if (u >= 0.85f)
        {
            float pulseU = Math.Clamp((u - 0.85f) / 0.15f, 0f, 1f);
            float pulseAlpha = MathF.Sin(pulseU * MathF.PI * 0.82f) * (1f - 0.32f * pulseU);
            var puffTex = isDragon ? _vfxFusionPuffIce2 : _vfxFusionPuffFire2;
            if (pulseAlpha > 0.02f && puffTex != null)
            {
                float growP = 0.65f + 0.58f * EaseOutCubic(pulseU);
                float pwW = 192f * growP * scR;
                float phW = 66f * growP * scR;
                DrawVfxCentered(puffTex, new Vector2(cx, groundSurfY - phW * 0.06f), pwW, phW, false, new Color(1f, 1f, 1f, 0.88f * pulseAlpha));
            }
        }
    }

    /// <summary>
    /// 100% Hand-Painted V7 Ascension Transformation FRONT VFX Layer (hollow-cored over hero face/armor + pet-to-chest bezier wisp stream).
    /// </summary>
    private void DrawFusionCastFrontVfx(PlayerEntity p, float cx, float curFootY, float groundSurfY, float drawH)
    {
        if (!p.IsPetFusionCasting) return;
        float u = p.FusionCastProgress01;
        bool isDragon = p.FusionPetLineId == "frost_dragon";
        float scR = drawH / 148.48f;
        Vector2 chestPos = new(cx, curFootY - 78f * scR);

        float auraAlpha = SmoothStep01(0.00f, 0.08f, u) * (1f - SmoothStep01(0.88f, 1.00f, u));
        float pillarAlpha = SmoothStep01(0.16f, 0.36f, u) * (1f - SmoothStep01(0.70f, 0.94f, u));
        float pillarWScale = 0.76f + 0.34f * EaseOutCubic(Math.Clamp((u - 0.16f) / 0.26f, 0f, 1f));
        float starAlpha = SmoothStep01(0.34f, 0.48f, u) * (1f - SmoothStep01(0.58f, 0.78f, u));

        // 1. Hollow-Cored Spiraling Ascension Light Pillar (FRONT veil)
        var pilFront = isDragon ? _vfxFusionPillarIceFront : _vfxFusionPillarFireFront;
        if (pillarAlpha > 0.02f && pilFront != null)
        {
            float pw = 160f * pillarWScale * scR;
            float ph = 260f * scR;
            DrawSpriteAnchoredBottom(pilFront, new Vector2(cx, groundSurfY + 26f * scR), pw, ph, false, new Color(1f, 1f, 1f, 0.86f * pillarAlpha));
        }

        // 2. Faint Hollow Spherical Invincible Sheen + Front Feather Filigree
        if (auraAlpha > 0.02f)
        {
            float breathS = 1f + 0.06f * MathF.Sin(u * MathF.PI * 4f);
            if (_vfxPetWaterShield != null)
            {
                float swD = 136f * breathS * scR;
                Color shTint = isDragon
                    ? new Color(0.86f, 0.97f, 1.0f, 0.26f * auraAlpha)
                    : new Color(1.0f, 0.92f, 0.72f, 0.24f * auraAlpha);
                DrawVfxCentered(_vfxPetWaterShield, chestPos + new Vector2(0f, swD * 0.04f), swD, swD, false, shTint);
            }
            var featherFront = isDragon ? _vfxFusionFeatherIceFront : _vfxFusionFeatherGoldFront;
            if (featherFront != null)
            {
                float fw = 156f * breathS * scR;
                float fh = 122f * breathS * scR;
                DrawVfxCentered(featherFront, chestPos + new Vector2(0f, fh * 0.04f), fw, fh, false, new Color(1f, 1f, 1f, 0.88f * auraAlpha));
            }
        }

        // 3. Radiant Scroll-Rune Starburst Front Rim Glint
        if (starAlpha > 0.02f && _vfxFusionStarburstGold != null)
        {
            float sbSz = 192f * (0.86f + 0.22f * starAlpha) * scR;
            float rotRad = u * 38f * (MathF.PI / 180f);
            DrawVfxCentered(_vfxFusionStarburstGold, chestPos, sbSz, sbSz, false, new Color(1f, 1f, 1f, 0.48f * starAlpha), rotRad);
        }

        // 4. Active Form-3/4 Pet Spiraling Into Hero Chest Core Along Hand-Painted Holy-Wave Ribbons (u < 0.38)
        const float petEndU = 0.38f;
        if (u < petEndU)
        {
            float petU = Math.Clamp(u / petEndU, 0f, 1f);
            float petScale = 1f - 0.80f * MathF.Pow(petU, 1.35f);
            float petAlpha = 1f - SmoothStep01(0.75f, 1.00f, petU);
            Vector2 p0 = new(p.FusionPetOriginPos.X, p.FusionPetOriginPos.Y - 8f);
            if ((p0 - chestPos).LengthSquared() < 36f)
                p0 = chestPos + new Vector2(-p.Facing * 34f, 18f);
            Vector2 p1 = new(p0.X + (chestPos.X - p0.X) * 0.16f, p0.Y - 74f * scR);
            Vector2 p2 = new(p0.X + (chestPos.X - p0.X) * 0.64f, chestPos.Y - 62f * scR);
            Vector2 headPt = EvalCubicBezier(p0, p1, p2, chestPos, petU);

            float wispFade = (1f - SmoothStep01(0.82f, 1.00f, petU)) * SmoothStep01(0.00f, 0.10f, petU);
            var wispTex = isDragon ? _vfxFusionWispIce : _vfxFusionWispGold;
            if (wispFade > 0.02f && wispTex != null)
            {
                ReadOnlySpan<(float BackU, float SzMul, float AMul)> trailSpecs = stackalloc (float, float, float)[]
                {
                    (0.12f, 0.48f, 0.84f),
                    (0.32f, 0.38f, 0.54f)
                };
                for (int wi = 0; wi < trailSpecs.Length; wi++)
                {
                    var ts = trailSpecs[wi];
                    float tu = Math.Clamp(petU - ts.BackU, 0.02f, 0.98f);
                    Vector2 pt = EvalCubicBezier(p0, p1, p2, chestPos, tu);
                    Vector2 prv = EvalCubicBezier(p0, p1, p2, chestPos, Math.Max(0f, tu - 0.08f));
                    Vector2 nxt = EvalCubicBezier(p0, p1, p2, chestPos, Math.Min(1f, tu + 0.08f));
                    float angRad = MathF.Atan2(nxt.Y - prv.Y, nxt.X - prv.X) - 0.73f;
                    float wSz = MathF.Max(14f, 138f * ts.SzMul * scR);
                    DrawVfxCentered(wispTex, pt, wSz, wSz, false, new Color(1f, 1f, 1f, ts.AMul * wispFade), angRad);
                }
            }
            if (_texSoftRadialGlow != null && wispFade > 0.02f)
            {
                float haloSz = MathF.Max(16f, 66f * scR);
                Color haloCol = isDragon
                    ? new Color(0.57f, 0.93f, 1.0f, 0.55f * wispFade)
                    : new Color(1.0f, 0.81f, 0.36f, 0.55f * wispFade);
                DrawVfxCentered(_texSoftRadialGlow, headPt, haloSz, haloSz, false, haloCol);
            }
            if (petAlpha > 0.03f && petScale > 0.12f)
            {
                var petTex = GetPetFormTexture(p.FusionPetLineId, false, Math.Max(3, p.FusionEvoForm));
                if (petTex != null)
                {
                    float basePetSz = (p.FusionEvoForm >= 4 ? 54f : 48f) * petScale;
                    float glowBoost = 1f + MathF.Min(1.1f, petU * 1.35f);
                    Color pMod = isDragon
                        ? new Color(0.95f * glowBoost, 1.05f * glowBoost, 1.15f * glowBoost, petAlpha)
                        : new Color(1.15f * glowBoost, 1.02f * glowBoost, 0.84f * glowBoost, petAlpha);
                    DrawVfxCentered(petTex, headPt, basePetSz, basePetSz, p.FusionPetOriginFacing < 0, pMod);
                }
            }
        }
    }

    private void DrawActiveFusionAmbientVfx(PlayerEntity p, float cx, float footY, float sec)
    {
        if (p.FusionRevertShimmerTicks > 0)
        {
            float r = Math.Clamp(p.FusionRevertShimmerTicks / 22f, 0f, 1f);
            float env = MathF.Sin(r * MathF.PI);
            if (_texSoftRadialGlow != null)
                DrawVfxCentered(_texSoftRadialGlow, new Vector2(cx, footY - 30f), 64f, 68f, false, new Color(1f, 0.95f, 0.75f, 0.34f * env));
            if (_vfxFusionFeatherGoldFront != null)
                DrawVfxCentered(_vfxFusionFeatherGoldFront, new Vector2(cx, footY - 32f), 58f + (1f - r) * 14f, 44f + (1f - r) * 10f, false, new Color(1f, 1f, 1f, 0.52f * env));
            return;
        }
        if (!p.IsPetFused) return;

        bool isDragon = p.FusionPetLineId == "frost_dragon";
        float breath = 0.95f + 0.05f * MathF.Sin(sec * 3.0f);
        if (_texSoftRadialGlow != null)
        {
            Color gCol = isDragon
                ? new Color(0.45f, 0.90f, 1.0f, 0.20f)
                : new Color(1.0f, 0.48f, 0.16f, 0.20f);
            DrawVfxCentered(_texSoftRadialGlow, new Vector2(cx, footY), 46f * breath, 12f, false, gCol);
            for (int mi = 0; mi < 2; mi++)
            {
                float ph = (sec * 0.80f + mi * 0.5f) % 1f;
                float side = mi == 0 ? -1f : 1f;
                float mx = cx + side * 17f + MathF.Sin(sec * 2.6f + mi * 2.3f) * 3f;
                float my = footY - 6f - ph * 38f;
                float ma = MathF.Sin(ph * MathF.PI) * 0.48f;
                Color mCol = isDragon ? new Color(0.56f, 0.92f, 1f, ma) : new Color(1f, 0.56f, 0.18f, ma);
                DrawVfxCentered(_texSoftRadialGlow, new Vector2(mx, my), 7.5f, 7.5f, false, mCol);
                DrawFlashStar4(new Vector2(mx, my), 3.2f, 1.0f, mCol, new Color(1f, 1f, 1f, ma), sec * 1.8f + mi);
            }
        }
    }

    // ─── Single Source of Truth for Pet HUD Fusion Pill & Keybind 10-Row Layout ───
    private static Rect2 GetKeybindRowRect(int index, int totalSpecs)
    {
        int rowsPerCol = (totalSpecs + 1) / 2;
        int col = index / rowsPerCol;
        int row = index % rowsPerCol;
        float startY = rowsPerCol >= 10 ? 179f : 186f;
        float pitchY = rowsPerCol >= 10 ? 40f : 44f;
        float rowH   = rowsPerCol >= 10 ? 35f : 39f;
        return new Rect2(156f + col * 498f, startY + row * pitchY, 460f, rowH);
    }

    private static Rect2 GetKeybindRowBtnRectFromRow(Rect2 rowR)
        => new(rowR.Position.X + 324f, rowR.Position.Y + (rowR.Size.Y - 29f) * 0.5f, 120f, 29f);

    private static bool IsRoyalFusionCapableLine(string? lineId)
        => lineId is "frost_dragon" or "flame_tiger";

    private static Rect2 GetPetHudFusionButtonRect(int playerIndex, float sc)
    {
        float ox = playerIndex == 0 ? 10f : 324f;
        float panelY = 8f;
        float petX = ox + 38f * sc;
        float petY = panelY + 81.5f * sc;
        float petW = 304f * sc;
        float k = petW / 362f;
        float x = petX + 70f * k + 138f * sc;
        float endX = petX + 327.5f * k;
        return new Rect2(x, petY + 4.2f * k, MathF.Max(64f * sc, endX - x), 15.2f * sc);
    }

    private void DrawPetHudFusionPill(PlayerEntity p, SpiritInstance sp, float sc)
    {
        if (!IsRoyalFusionCapableLine(sp.LineId)) return;
        Rect2 btnR = GetPetHudFusionButtonRect(p.PlayerIndex, sc);
        bool hov = _mode == ScreenMode.Playing && !_settingsMenuOpen && btnR.HasPoint(_mousePos);
        bool isDragon = sp.LineId == "frost_dragon";
        string keyLbl = _input.GetKeyLabel(p.PlayerIndex == 0 ? "p1_pet_fuse" : "p2_pet_fuse");

        Color bgCol, rimCol, txtCol;
        string label;
        if (p.IsPetFusionCasting)
        {
            bgCol = isDragon ? new Color("#0c4a6e") : new Color("#7c2d12");
            rimCol = new Color("#fef08a");
            txtCol = new Color("#fef9c3");
            label = $"无敌 {p.FusionCastTicks / 60f:0.0}s";
        }
        else if (p.IsPetFused)
        {
            bgCol = isDragon ? new Color("#0369a1") : new Color("#9a3412");
            rimCol = isDragon ? new Color("#7dd3fc") : new Color("#fdba74");
            txtCol = Colors.White;
            label = $"{(isDragon ? "龙铠" : "虎铠")} {MathF.Ceiling(p.FusionActiveTicks / 60f):0}s";
        }
        else if (sp.EvolutionForm < 3)
        {
            bgCol = new Color(0.14f, 0.09f, 0.06f, 0.82f);
            rimCol = new Color(0.55f, 0.42f, 0.26f, 0.65f);
            txtCol = new Color("#94a3b8");
            label = "3阶化铠";
        }
        else if (sp.DownedTicks > 0)
        {
            bgCol = new Color(0.18f, 0.10f, 0.16f, 0.84f);
            rimCol = new Color("#7e22ce");
            txtCol = new Color("#d8b4fe");
            label = "充能禁铠";
        }
        else if (p.FusionCooldownTicks > 0)
        {
            bgCol = new Color(0.13f, 0.09f, 0.06f, 0.88f);
            rimCol = new Color("#785233");
            txtCol = new Color("#cbd5e1");
            label = $"冷却 {MathF.Ceiling(p.FusionCooldownTicks / 60f):0}s";
        }
        else
        {
            float pulse = 0.6f + 0.4f * MathF.Sin(Time.GetTicksMsec() * 0.008f);
            bgCol = hov
                ? (isDragon ? new Color("#0284c7") : new Color("#c2410c"))
                : (isDragon ? new Color("#075985") : new Color("#9a3412"));
            rimCol = isDragon
                ? new Color(0.55f + 0.35f * pulse, 0.90f, 1.0f, 0.96f)
                : new Color(1.0f, 0.78f + 0.18f * pulse, 0.28f, 0.96f);
            txtCol = new Color("#fef9c3");
            label = $"[{keyLbl}] 化铠";
        }

        DrawChamferedPlaque(btnR, 3.5f * sc, bgCol);
        if (p.FusionCooldownTicks > 0 && !p.IsPetFusionBusy && sp.EvolutionForm >= 3)
        {
            float cdProg = 1f - Math.Clamp(p.FusionCooldownTicks / (float)PlayerEntity.PetFusionCooldownDurationTicks, 0f, 1f);
            if (cdProg > 0.02f)
                DrawRect(new Rect2(btnR.Position.X + 1.5f, btnR.Position.Y + 1.5f, (btnR.Size.X - 3f) * cdProg, btnR.Size.Y - 3f),
                    isDragon ? new Color(0.22f, 0.74f, 0.97f, 0.22f) : new Color(0.98f, 0.48f, 0.12f, 0.22f));
        }
        DrawChamferedOutline(btnR, 3.5f * sc, rimCol, (p.IsPetFusionBusy || (sp.EvolutionForm >= 3 && p.FusionCooldownTicks <= 0)) ? 1.25f : 0.85f);
        DrawStringShadow(new Vector2(btnR.Position.X + 2f * sc, btnR.Position.Y + 11.2f * sc), label, sc < 0.95f ? 7 : 8, txtCol, HorizontalAlignment.Center, btnR.Size.X - 4f * sc);
    }

    // ─── Live Godot In-Engine V7 Fusion Visual & UI Verification Director (SHENBING_FUSION_AUDIT=1) ───
    private int _fusionRenderedDraws;
    private int _fusionAuditStage;

    private void InitFusionAuditIfEnabled()
    {
        if (System.Environment.GetEnvironmentVariable("SHENBING_UI_SNAPSHOT") == "1")
        {
            _fusionAuditMode = true;
            _combatAuditMode = true;
            _fusionAuditTick = 0;
            _fusionAuditStage = 100;
            _fusionRenderedDraws = 0;
            return;
        }
        if (System.Environment.GetEnvironmentVariable("SHENBING_FUSION_AUDIT") != "1") return;
        _fusionAuditMode = true;
        _combatAuditMode = true;
        _fusionAuditTick = 0;
        _fusionAuditStage = 0;
        _fusionRenderedDraws = 0;
        _selectedClass = PlayerClass.Swordsman;
        _coopMode = false;
        StartNewGame();
        _mode = ScreenMode.Playing;
        _world.IsPaused = false;
    }

    private SpiritInstance DeployMaxRoyalPetForAudit(int playerIndex, string lineId, int form)
    {
        var spec = PetCatalog.Get(lineId)!;
        var inst = PetCatalog.CreateInstance(spec);
        inst.Id = $"audit_{lineId}_{playerIndex}_{_fusionAuditTick}_{_fusionAuditStage}";
        inst.Level = 20;
        inst.Stage = 3;
        inst.StarLevel = form >= 4 ? 3 : 1;
        inst.MaxHp = 520f;
        inst.Hp = 520f;
        PetCatalog.SyncEvolutionIdentity(inst);
        _world.SharedOwnedSpirits.Add(inst);
        _world.DeploySharedSpirit(playerIndex, inst.Id);
        return _world.Players[playerIndex].ActiveSpirit!;
    }

    private void BeginAuditStageRender()
    {
        _fusionRenderedDraws = 0;
        QueueRedraw();
    }

    private void RunFusionVisualAuditTick()
    {
        _fusionAuditTick++;
        if (_fusionAuditTick < 40)
        {
            QueueRedraw();
            return;
        }
        if (_fusionAuditStage > 0 && _fusionRenderedDraws < 6)
        {
            QueueRedraw();
            return;
        }

        string capDir = System.Environment.GetEnvironmentVariable("SHENBING_CAPTURE_DIR")
            ?? "/working_dir/c_5237a371ff0dc7b4/artifacts/file_generation/ttl=63d/intermediate/v3_fusion_stage/live_godot_captures";
        System.IO.Directory.CreateDirectory(capDir);

        switch (_fusionAuditStage)
        {
            case 0:
            {
                // Stage 1 setup: Swordsman + Frost-Dragon (Form 4) Ready HUD [R] 化铠 -> Trigger 1.5s Rising Cast u ~= 0.22 (Base Legs-Together Levitate + Pet-to-Chest Bezier Wisp!)
                _selectedClass = PlayerClass.Swordsman;
                _coopMode = false;
                StartNewGame();
                _world.LoadChapter(1);
                var p = _world.Players[0];
                p.Level = 22; p.SkillLevels = new[] { 5, 5, 5, 5 };
                p.Pos = new Vec2(420f, SimulationWorld.GroundY - p.Height);
                p.Facing = 1;
                var gs = EquipmentCatalog.CreateWeapon(WeaponCategory.Greatsword, Rarity.Legend, 8, _world.Rng);
                gs.LevelReq = 1;
                _world.SharedInventory.Add(gs);
                _world.EquipFromSharedBag(0, gs.Uuid, EquipSlot.Weapon, false);
                var pet = DeployMaxRoyalPetForAudit(0, "frost_dragon", 4);
                pet.Pos = new Vec2(342f, SimulationWorld.GroundY - 58f);
                foreach (var e in _world.Enemies) e.Pos = new Vec2(820f, SimulationWorld.GroundY - e.Height);
                _world.StepTick(new InputFrame { PetFusionPressed = true }, default);
                for (int i = 0; i < 19; i++) _world.StepTick(default, default); // tick 20/90 (u ~= 0.22: base legs-together levitate + pet bezier wisp stream!)
                _camX = 0f;
                _fusionAuditStage = 1;
                BeginAuditStageRender();
                break;
            }
            case 1:
            {
                GetViewport().GetTexture().GetImage().SavePng($"{capDir}/live_01_sw_dragon_cast_u24_pet_stream.png");
                // Advance to u ~= 0.54 (Armored Legs-Together Levitate + Scroll-Rune Starburst + Hand-Painted Pillar!)
                for (int i = 0; i < 29; i++) _world.StepTick(default, default); // tick 49/90 (u ~= 0.54)
                _fusionAuditStage = 2;
                BeginAuditStageRender();
                break;
            }
            case 2:
            {
                GetViewport().GetTexture().GetImage().SavePng($"{capDir}/live_02_sw_dragon_cast_u54_armor_starburst.png");
                // Finish cast -> 3-Jump Aerial Flap + Frost Puff Air-Cushion + Frost Slash!
                while (_world.Players[0].IsPetFusionCasting) _world.StepTick(default, default);
                _world.Enemies[0].Pos = new Vec2(500f, SimulationWorld.GroundY - _world.Enemies[0].Height);
                _world.Enemies[0].Hp = _world.Enemies[0].MaxHp = 5000f;
                _world.StepTick(new InputFrame { JumpPressed = true, JumpHeld = true }, default);
                for (int i = 0; i < 10; i++) _world.StepTick(new InputFrame { JumpHeld = true }, default);
                _world.StepTick(new InputFrame { JumpPressed = true, JumpHeld = true, AttackPressed = true }, default);
                _world.StepTick(new InputFrame { JumpHeld = true }, default);
                ConsumeWorldEventsForAudit();
                _fusionAuditStage = 3;
                BeginAuditStageRender();
                break;
            }
            case 3:
            {
                GetViewport().GetTexture().GetImage().SavePng($"{capDir}/live_03_sw_dragon_multijump_flap_and_slash.png");
                // Stage 4 setup: Mage + Flame-Tiger (Form 4) Rising Cast at u ~= 0.54 (Chibi Valkyrie Tiger Armor + Legs-Together Levitate + Golden Pillar!)
                _selectedClass = PlayerClass.Mage;
                _coopMode = false;
                StartNewGame();
                _world.LoadChapter(6);
                var p = _world.Players[0];
                p.Level = 22; p.SkillLevels = new[] { 5, 5, 5, 5 };
                p.Pos = new Vec2(420f, SimulationWorld.GroundY - p.Height);
                p.Facing = 1;
                var staff = EquipmentCatalog.CreateWeapon(WeaponCategory.Staff, Rarity.Legend, 8, _world.Rng);
                staff.LevelReq = 1;
                _world.SharedInventory.Add(staff);
                _world.EquipFromSharedBag(0, staff.Uuid, EquipSlot.Weapon, false);
                var pet = DeployMaxRoyalPetForAudit(0, "flame_tiger", 4);
                pet.Pos = new Vec2(348f, SimulationWorld.GroundY - 20f);
                foreach (var e in _world.Enemies) e.Pos = new Vec2(900f, SimulationWorld.GroundY - e.Height);
                _world.StepTick(new InputFrame { PetFusionPressed = true }, default);
                for (int i = 0; i < 48; i++) _world.StepTick(default, default); // u ~= 0.54
                _camX = 0f;
                _fusionAuditStage = 4;
                BeginAuditStageRender();
                break;
            }
            case 4:
            {
                GetViewport().GetTexture().GetImage().SavePng($"{capDir}/live_04_mg_tiger_cast_u54_valkyrie.png");
                // Finish cast -> Cast Slot 4 星轮 (5 Blazing Flame-Wheels) + step 18 ticks so summon flash clears -> Fire basic Flame-Wheel!
                while (_world.Players[0].IsPetFusionCasting) _world.StepTick(default, default);
                var p = _world.Players[0];
                p.Mp = p.MaxMp;
                _bursts.Clear();
                _world.Enemies[0].Pos = new Vec2(620f, SimulationWorld.GroundY - _world.Enemies[0].Height);
                _world.Enemies[0].Hp = _world.Enemies[0].MaxHp = 15000f;
                _world.StepTick(new InputFrame { SkillSlotPressed = 4 }, default);
                for (int i = 0; i < 16; i++) _world.StepTick(default, default);
                _world.VisualEvents.Clear();
                _world.StepTick(new InputFrame { AttackPressed = true }, default);
                for (int i = 0; i < 6; i++) _world.StepTick(default, default);
                ConsumeWorldEventsForAudit();
                _fusionAuditStage = 5;
                BeginAuditStageRender();
                break;
            }
            case 5:
            {
                GetViewport().GetTexture().GetImage().SavePng($"{capDir}/live_05_mg_tiger_active_flame_wheels.png");
                // Stage 6 setup: 2P Co-op Dual Active Fusion (1P Flame-Tiger Swordsman + 2P Frost-Dragon Chibi Valkyrie Mage + Ready HUD preview on Pet!)
                _selectedClass = PlayerClass.Swordsman;
                _selectedP2Class = PlayerClass.Mage;
                _coopMode = true;
                StartNewGame();
                _world.LoadChapter(11);
                var p1 = _world.Players[0];
                var p2 = _world.Players[1];
                p1.Level = 24; p2.Level = 24;
                p1.SkillLevels = new[] { 5, 5, 5, 5 }; p2.SkillLevels = new[] { 5, 5, 5, 5 };
                p1.Pos = new Vec2(485f, SimulationWorld.GroundY - p1.Height); p1.Facing = 1;
                p2.Pos = new Vec2(330f, SimulationWorld.GroundY - p2.Height); p2.Facing = 1;
                var swWp = EquipmentCatalog.CreateWeapon(WeaponCategory.Sword, Rarity.Legend, 9, _world.Rng); swWp.LevelReq = 1;
                var mgWp = EquipmentCatalog.CreateWeapon(WeaponCategory.Wand, Rarity.Legend, 9, _world.Rng);  mgWp.LevelReq = 1;
                _world.SharedInventory.Add(swWp); _world.SharedInventory.Add(mgWp);
                _world.EquipFromSharedBag(0, swWp.Uuid, EquipSlot.Weapon, false);
                _world.EquipFromSharedBag(1, mgWp.Uuid, EquipSlot.Weapon, false);
                DeployMaxRoyalPetForAudit(0, "flame_tiger", 4);
                DeployMaxRoyalPetForAudit(1, "frost_dragon", 4);
                foreach (var e in _world.Enemies) e.Pos = new Vec2(960f, SimulationWorld.GroundY - e.Height);
                _world.Enemies[0].Pos = new Vec2(575f, SimulationWorld.GroundY - _world.Enemies[0].Height);
                _world.Enemies[0].Hp = _world.Enemies[0].MaxHp = 20000f;
                _world.StepTick(new InputFrame { PetFusionPressed = true }, new InputFrame { PetFusionPressed = true });
                while (p1.IsPetFusionCasting || p2.IsPetFusionCasting) _world.StepTick(default, default);
                _bursts.Clear();
                p1.Mp = p1.MaxMp; p2.Mp = p2.MaxMp;
                _world.StepTick(default, new InputFrame { SkillSlotPressed = 4 });
                for (int i = 0; i < 16; i++) _world.StepTick(default, default);
                _world.VisualEvents.Clear();
                p1.Pos = new Vec2(485f, SimulationWorld.GroundY - p1.Height);
                _world.Enemies[0].Pos = new Vec2(565f, SimulationWorld.GroundY - _world.Enemies[0].Height);
                _world.StepTick(new InputFrame { AttackPressed = true }, new InputFrame { AttackPressed = true });
                for (int i = 0; i < 4; i++) _world.StepTick(default, default);
                ConsumeWorldEventsForAudit();
                _camX = 0f;
                _fusionAuditStage = 6;
                BeginAuditStageRender();
                break;
            }
            case 6:
            {
                GetViewport().GetTexture().GetImage().SavePng($"{capDir}/live_06_coop_sw_tiger_and_mg_dragon_frost_wheels.png");
                // Stage 7 setup: Bag Modal Paper-Doll showing fused 2P Chibi Valkyrie Frost-Dragon Mage + upturned Wyvern Wings!
                _mode = ScreenMode.BagModal;
                _bagViewPlayer = 1;
                _fusionAuditStage = 7;
                BeginAuditStageRender();
                break;
            }
            case 7:
            {
                GetViewport().GetTexture().GetImage().SavePng($"{capDir}/live_07_bag_paperdoll_valkyrie_dragon.png");
                // Stage 8 setup: 10-row Keybind Modal
                OpenKeybindModal(ScreenMode.Playing);
                _keybindTab = 0;
                _fusionAuditStage = 8;
                BeginAuditStageRender();
                break;
            }
            case 8:
            {
                GetViewport().GetTexture().GetImage().SavePng($"{capDir}/live_08_keybind_10row_modal.png");
                GD.Print("[FUSION_VISUAL_AUDIT_DONE]");
                GetTree().Quit();
                break;
            }
            case 100:
            {
                _mode = ScreenMode.Title;
                _fusionAuditStage = 101;
                BeginAuditStageRender();
                break;
            }
            case 101:
            {
                GetViewport().GetTexture().GetImage().SavePng("/tmp/shenbing_latest_ui_screens/ui_01_title_screen.png");
                _selectedClass = PlayerClass.Swordsman;
                _selectedP2Class = PlayerClass.Mage;
                _coopMode = true;
                StartNewGame();
                _world.SharedGold = 188000;
                _world.SpiritEnergy = 6500;
                _world.LowCrystals = 45; _world.MidCrystals = 28; _world.HighCrystals = 16; _world.LuckyGems = 12;
                _world.SocketGemBag["atk_2"] = 4; _world.SocketGemBag["crit_3"] = 2; _world.SocketGemBag["mag_2"] = 3; _world.SocketGemBag["hp_2"] = 3;
                _world.AddSharedPotion("hp_2", 12); _world.AddSharedPotion("mp_2", 10); _world.AddSharedPotion("atk_2", 5); _world.AddSharedPotion("spd_2", 4); _world.AddSharedPotion("vamp_2", 3);
                _world.AssignPotionToPlayerBelt(0, "hp_2", 5); _world.AssignPotionToPlayerBelt(0, "mp_2", 5);
                var p1 = _world.Players[0]; var p2 = _world.Players[1];
                p1.Level = 22; p2.Level = 22; p1.SkillPoints = 2;
                for (int ch = 1; ch <= 8; ch++) _world.ClearedChapters.Add(ch);
                var godSw = EquipmentCatalog.CreateWeapon(WeaponCategory.Greatsword, Rarity.Legend, 10, _world.Rng); godSw.EnhanceLevel = 6; godSw.SocketedGems.Add("atk_2");
                var epSw  = EquipmentCatalog.CreateWeapon(WeaponCategory.Axe, Rarity.Epic, 8, _world.Rng); epSw.EnhanceLevel = 3;
                var ar1   = EquipmentCatalog.CreateArmor(EquipSlot.Armor, ArmorClass.Heavy, Rarity.Epic, 8, _world.Rng, "sky_knight");
                _world.SharedInventory.AddRange(new[] { godSw, epSw, ar1 });
                DeployMaxRoyalPetForAudit(0, "frost_dragon", 4);
                DeployMaxRoyalPetForAudit(1, "flame_tiger", 3);
                _world.TryUnlockSharedSpirit("water_fairy", false);
                _world.TryUnlockSharedSpirit("stone_golem", false);
                _world.LoadChapter(0);
                _mode = ScreenMode.Playing;
                _fusionAuditStage = 102;
                BeginAuditStageRender();
                break;
            }
            case 102:
            {
                GetViewport().GetTexture().GetImage().SavePng("/tmp/shenbing_latest_ui_screens/ui_02_safe_town_hud_2p.png");
                _settingsMenuOpen = true;
                _world.IsPaused = true;
                _fusionAuditStage = 103;
                BeginAuditStageRender();
                break;
            }
            case 103:
            {
                GetViewport().GetTexture().GetImage().SavePng("/tmp/shenbing_latest_ui_screens/ui_03_settings_pause_overlay.png");
                _settingsMenuOpen = false;
                _world.IsPaused = false;
                _mode = ScreenMode.WorldMapModal;
                _codexModalOpen = false;
                SendSyntheticMouseMove(new Vector2(640f, 340f));
                _fusionAuditStage = 104;
                BeginAuditStageRender();
                break;
            }
            case 104:
            {
                GetViewport().GetTexture().GetImage().SavePng("/tmp/shenbing_latest_ui_screens/ui_04_world_map_modal.png");
                _codexModalOpen = true;
                _fusionAuditStage = 105;
                BeginAuditStageRender();
                break;
            }
            case 105:
            {
                GetViewport().GetTexture().GetImage().SavePng("/tmp/shenbing_latest_ui_screens/ui_05_monster_codex_modal.png");
                _codexModalOpen = false;
                _mode = ScreenMode.BagModal;
                _bagTab = 0; _bagViewPlayer = 0;
                SendSyntheticMouseMove(BagToScreen(GetBagCellRect(0).GetCenter()));
                _fusionAuditStage = 106;
                BeginAuditStageRender();
                break;
            }
            case 106:
            {
                GetViewport().GetTexture().GetImage().SavePng("/tmp/shenbing_latest_ui_screens/ui_06_bag_equip_tooltip.png");
                _bagTab = 2;
                OpenPotionQuantityModal("hp_2", 0, 0, false);
                _fusionAuditStage = 107;
                BeginAuditStageRender();
                break;
            }
            case 107:
            {
                GetViewport().GetTexture().GetImage().SavePng("/tmp/shenbing_latest_ui_screens/ui_07_bag_potions_qty_modal.png");
                CloseAllBagSecondaryModals();
                _bagTab = 1;
                _bagMatSubTab = 1;
                _dismantleConfirmSummary = "即将拆解所选 2 件史诗装备，预计获得 +420 灵能 + 2 颗强化晶石，是否确认？";
                _dismantleConfirmOpen = true;
                _fusionAuditStage = 108;
                BeginAuditStageRender();
                break;
            }
            case 108:
            {
                GetViewport().GetTexture().GetImage().SavePng("/tmp/shenbing_latest_ui_screens/ui_08_bag_gems_dismantle_modal.png");
                _dismantleConfirmOpen = false;
                OpenShopModal(ScreenMode.Playing);
                _shopTab = 0;
                SendSyntheticMouseMove(GetShopCardRect(0).GetCenter());
                _fusionAuditStage = 109;
                BeginAuditStageRender();
                break;
            }
            case 109:
            {
                GetViewport().GetTexture().GetImage().SavePng("/tmp/shenbing_latest_ui_screens/ui_09_shop_weapons_tab.png");
                _shopTab = 2;
                _fusionAuditStage = 110;
                BeginAuditStageRender();
                break;
            }
            case 110:
            {
                GetViewport().GetTexture().GetImage().SavePng("/tmp/shenbing_latest_ui_screens/ui_10_shop_god_altar_tab.png");
                _shopTab = 4;
                _fusionAuditStage = 111;
                BeginAuditStageRender();
                break;
            }
            case 111:
            {
                GetViewport().GetTexture().GetImage().SavePng("/tmp/shenbing_latest_ui_screens/ui_11_shop_royal_pets_tab.png");
                _mode = ScreenMode.ForgeModal;
                _forgeTab = 0;
                _bagSelectedIdx = 0;
                _fusionAuditStage = 112;
                BeginAuditStageRender();
                break;
            }
            case 112:
            {
                GetViewport().GetTexture().GetImage().SavePng("/tmp/shenbing_latest_ui_screens/ui_12_forge_enhance_tab.png");
                _forgeTab = 1;
                _fusionAuditStage = 113;
                BeginAuditStageRender();
                break;
            }
            case 113:
            {
                GetViewport().GetTexture().GetImage().SavePng("/tmp/shenbing_latest_ui_screens/ui_13_forge_gem_socket_tab.png");
                _mode = ScreenMode.PetModal;
                _fusionAuditStage = 114;
                BeginAuditStageRender();
                break;
            }
            case 114:
            {
                GetViewport().GetTexture().GetImage().SavePng("/tmp/shenbing_latest_ui_screens/ui_14_pet_system_modal.png");
                _saveManager.SaveAtomic(_world.ExportSaveData("standard"), 1);
                OpenSaveLoadModal(ScreenMode.Playing);
                _fusionAuditStage = 115;
                BeginAuditStageRender();
                break;
            }
            case 115:
            {
                GetViewport().GetTexture().GetImage().SavePng("/tmp/shenbing_latest_ui_screens/ui_15_saveload_hall_modal.png");
                _mode = ScreenMode.Playing;
                _world.IsPaused = false;
                _world.LoadChapter(7);
                var boss = new EnemyEntity
                {
                    Id = 99901, Name = "狂暴巨猿王", IsBoss = true, BossKind = BossKind.MonkeyKing,
                    Pos = new Vec2(720f, SimulationWorld.GroundY - 84f), Width = 68f, Height = 84f,
                    Hp = 42000f, MaxHp = 50000f, Atk = 210f, Def = 45f
                };
                _world.Enemies.Add(boss);
                _fusionAuditStage = 116;
                BeginAuditStageRender();
                break;
            }
            case 116:
            {
                GetViewport().GetTexture().GetImage().SavePng("/tmp/shenbing_latest_ui_screens/ui_16_boss_combat_hud.png");
                OpenKeybindModal(ScreenMode.Playing);
                _fusionAuditStage = 117;
                BeginAuditStageRender();
                break;
            }
            case 117:
            {
                GetViewport().GetTexture().GetImage().SavePng("/tmp/shenbing_latest_ui_screens/ui_17_keybind_modal.png");
                GD.Print("[UI_SNAPSHOT_PACK_DONE]");
                GetTree().Quit();
                break;
            }
        }
    }

    private void ConsumeWorldEventsForAudit()
    {
        for (int i = 0; i < _world.Players.Count; i++)
        {
            var pl = _world.Players[i];
            if (pl.State == HfState.Attack)
            {
                _attackAnimMaxTicks[pl.PlayerIndex] = 16;
                _attackAnimTicks[pl.PlayerIndex] = 10;
            }
        }
        foreach (var ev in _world.VisualEvents)
        {
            if (ev.Kind is "fusion_frost_slash" or "fusion_tiger_slash" or "fusion_dragon_jump" or "fusion_touchdown" or "slash" or "heavy_slash")
            {
                _bursts.Add(new VfxBurst
                {
                    Kind = ev.Kind,
                    Pos = new Vector2(ev.X, ev.Y),
                    Radius = ev.Radius,
                    Facing = ev.Facing,
                    Ticks = 4,
                    MaxTicks = 18
                });
            }
        }
        _world.VisualEvents.Clear();
    }
}
