using System;
using Godot;
using ShenbingLegend.Core.Simulation;

namespace ShenbingLegend.Presentation.Godot;

public partial class MainGame
{
    private Texture2D? _vfxSwPhantomGreatsword;
    private Texture2D? _vfxSwMoltenSwordPillar;
    private Texture2D? _vfxSwDragonFrostGreatsword;
    private Texture2D? _vfxSwDragonFrostPillar;
    private Texture2D? _vfxSwTigerFlameGreatsword;
    private Texture2D? _vfxSwTigerFlamePillar;
    private Texture2D? _vfxSwDragonHeavySlash;
    private Texture2D? _vfxSwDragonWhirlwind;
    private Texture2D? _vfxSwDragonThrust;
    private Texture2D? _vfxSwTigerHeavySlash;
    private Texture2D? _vfxSwTigerWhirlwind;
    private Texture2D? _vfxSwTigerThrust;
    private Texture2D? _vfxMgDragonEarthSpike;
    private Texture2D? _vfxMgDragonFirePillar;
    private Texture2D? _vfxMgDragonBlink;
    private Texture2D? _vfxMgTigerEarthSpike;
    private Texture2D? _vfxMgTigerFirePillar;
    private Texture2D? _vfxMgTigerBlink;
    private Texture2D? _vfxMgDragonPillarTotem;
    private Texture2D? _vfxMgTigerPillarTotem;
    private Texture2D? _vfxMgTigerStarWheel;
    private Texture2D? _vfxMgBaseStarFireball;
    private Texture2D? _vfxMgBaseStarComet;
    private Texture2D? _vfxMgBaseStarImpact;
    private Texture2D? _vfxMgDragonStarOrb;
    private Texture2D? _vfxMgDragonStarComet;
    private Texture2D? _vfxMgDragonStarImpact;
    private Texture2D? _vfxMgTigerStarOrb;
    private Texture2D? _vfxMgTigerStarComet;
    private Texture2D? _vfxMgTigerStarImpact;

    private void LoadSwordsmanUltimateAssets()
    {
        _vfxSwPhantomGreatsword     = LoadHeroMipmappedSheet("res://assets/sprites/vfx_sw_phantom_greatsword.png", out _);
        _vfxSwMoltenSwordPillar     = LoadHeroMipmappedSheet("res://assets/sprites/vfx_sw_molten_sword_pillar.png", out _);
        _vfxSwDragonFrostGreatsword = LoadHeroMipmappedSheet("res://assets/sprites/vfx_sw_dragon_frost_greatsword.png", out _);
        _vfxSwDragonFrostPillar     = LoadHeroMipmappedSheet("res://assets/sprites/vfx_sw_dragon_frost_pillar.png", out _);
        _vfxSwTigerFlameGreatsword  = LoadHeroMipmappedSheet("res://assets/sprites/vfx_sw_tiger_flame_greatsword.png", out _);
        _vfxSwTigerFlamePillar      = LoadHeroMipmappedSheet("res://assets/sprites/vfx_sw_tiger_flame_pillar.png", out _);
        _vfxSwDragonHeavySlash      = LoadHeroMipmappedSheet("res://assets/sprites/vfx_sw_dragon_heavy_slash.png", out _);
        _vfxSwDragonWhirlwind       = LoadHeroMipmappedSheet("res://assets/sprites/vfx_sw_dragon_whirlwind.png", out _);
        _vfxSwDragonThrust          = LoadHeroMipmappedSheet("res://assets/sprites/vfx_sw_dragon_thrust.png", out _);
        _vfxSwTigerHeavySlash       = LoadHeroMipmappedSheet("res://assets/sprites/vfx_sw_tiger_heavy_slash.png", out _);
        _vfxSwTigerWhirlwind        = LoadHeroMipmappedSheet("res://assets/sprites/vfx_sw_tiger_whirlwind.png", out _);
        _vfxSwTigerThrust           = LoadHeroMipmappedSheet("res://assets/sprites/vfx_sw_tiger_thrust.png", out _);
        _vfxMgDragonEarthSpike      = LoadHeroMipmappedSheet("res://assets/sprites/vfx_mg_dragon_earth_spike.png", out _);
        _vfxMgDragonFirePillar      = LoadHeroMipmappedSheet("res://assets/sprites/vfx_mg_dragon_fire_pillar.png", out _);
        _vfxMgDragonBlink           = LoadHeroMipmappedSheet("res://assets/sprites/vfx_mg_dragon_blink.png", out _);
        _vfxMgTigerEarthSpike       = LoadHeroMipmappedSheet("res://assets/sprites/vfx_mg_tiger_earth_spike.png", out _);
        _vfxMgTigerFirePillar       = LoadHeroMipmappedSheet("res://assets/sprites/vfx_mg_tiger_fire_pillar.png", out _);
        _vfxMgTigerBlink            = LoadHeroMipmappedSheet("res://assets/sprites/vfx_mg_tiger_blink.png", out _);
        _vfxMgDragonPillarTotem     = LoadHeroMipmappedSheet("res://assets/sprites/vfx_mg_dragon_pillar_totem.png", out _);
        _vfxMgTigerPillarTotem      = LoadHeroMipmappedSheet("res://assets/sprites/vfx_mg_tiger_pillar_totem.png", out _);
        _vfxMgTigerStarWheel        = LoadHeroMipmappedSheet("res://assets/sprites/vfx_mg_tiger_star_wheel.png", out _);
        _vfxMgBaseStarFireball      = LoadHeroMipmappedSheet("res://assets/sprites/vfx_mg_base_star_fireball.png", out _);
        _vfxMgBaseStarComet         = LoadHeroMipmappedSheet("res://assets/sprites/vfx_mg_base_star_comet.png", out _);
        _vfxMgBaseStarImpact        = LoadHeroMipmappedSheet("res://assets/sprites/vfx_mg_base_star_impact.png", out _);
        _vfxMgDragonStarOrb         = LoadHeroMipmappedSheet("res://assets/sprites/vfx_mg_dragon_star_orb.png", out _);
        _vfxMgDragonStarComet       = LoadHeroMipmappedSheet("res://assets/sprites/vfx_mg_dragon_star_comet.png", out _);
        _vfxMgDragonStarImpact      = LoadHeroMipmappedSheet("res://assets/sprites/vfx_mg_dragon_star_impact.png", out _);
        _vfxMgTigerStarOrb          = LoadHeroMipmappedSheet("res://assets/sprites/vfx_mg_tiger_star_orb.png", out _);
        _vfxMgTigerStarComet        = LoadHeroMipmappedSheet("res://assets/sprites/vfx_mg_tiger_star_comet.png", out _);
        _vfxMgTigerStarImpact       = LoadHeroMipmappedSheet("res://assets/sprites/vfx_mg_tiger_star_impact.png", out _);
        _vfxFirePillar              = LoadHeroMipmappedSheet("res://assets/sprites/vfx_fire_pillar.png", out _) ?? _vfxFirePillar;
        _vfxStarWheel               = LoadHeroMipmappedSheet("res://assets/sprites/vfx_star_wheel.png", out _) ?? _vfxStarWheel;
        _vfxFusionFrostWheel        = LoadHeroMipmappedSheet("res://assets/sprites/vfx_fusion_frost_wheel.png", out _) ?? _vfxFusionFrostWheel;
    }

    private Texture2D? GetSwordsmanUltSwordTex(int theme) => theme switch
    {
        1 => _vfxSwDragonFrostGreatsword ?? _vfxSwPhantomGreatsword,
        2 => _vfxSwTigerFlameGreatsword ?? _vfxSwPhantomGreatsword,
        _ => _vfxSwPhantomGreatsword
    };

    private Texture2D? GetSwordsmanUltPillarTex(int theme) => theme switch
    {
        1 => _vfxSwDragonFrostPillar ?? _vfxSwMoltenSwordPillar,
        2 => _vfxSwTigerFlamePillar ?? _vfxSwMoltenSwordPillar,
        _ => _vfxSwMoltenSwordPillar
    };

    private static Color GetSwordsmanUltGlowColor(int theme, float alpha) => theme switch
    {
        1 => new Color(0.24f, 0.84f, 1.0f, alpha),
        2 => new Color(1.0f, 0.28f, 0.12f, alpha),
        _ => new Color(1.0f, 0.76f, 0.20f, alpha)
    };

    private static Color GetSwordsmanUltMoteColor(int theme, float alpha) => theme switch
    {
        1 => new Color(0.82f, 0.98f, 1.0f, alpha),
        2 => new Color(1.0f, 0.62f, 0.26f, alpha),
        _ => new Color(1.0f, 0.96f, 0.76f, alpha)
    };

    private void DrawSwordsmanUltimateHeroOverlay(PlayerEntity p, float cx, float footY, int dir, int esPhase)
    {
        if (esPhase <= 0) return;
        int theme = p.IsPetFused ? (p.FusionPetLineId == "frost_dragon" ? 1 : (p.FusionPetLineId == "flame_tiger" ? 2 : 0)) : 0;
        var swordTex = GetSwordsmanUltSwordTex(theme);
        if (swordTex == null) return;

        float aspect = MathF.Max(0.35f, swordTex.GetWidth() / (float)Math.Max(1, swordTex.GetHeight()));

        if (esPhase == 1)
        {
            int hang = _world.GetEarthShatterHang(p.PlayerIndex);
            float summon01 = hang > 0
                ? Math.Clamp(1f - (hang - 1) / 6f, 0.35f, 1.0f)
                : 0.42f;

            Vector2 bladeCenter = new(cx + dir * 16f, footY - 88f - summon01 * 12f);
            if (_texSoftRadialGlow != null)
            {
                DrawVfxCentered(_texSoftRadialGlow, bladeCenter, 128f * summon01, 144f * summon01, false,
                    GetSwordsmanUltGlowColor(theme, 0.36f * summon01));
                float convR = (1f - summon01) * 34f + 10f;
                for (int mi = 0; mi < 3; mi++)
                {
                    float ang = _simRenderSec * 12f + mi * (MathF.Tau / 3f);
                    Vector2 mp = bladeCenter + new Vector2(MathF.Cos(ang) * convR, MathF.Sin(ang) * convR * 0.75f);
                    DrawVfxCentered(_texSoftRadialGlow, mp, 15f, 15f, false, GetSwordsmanUltMoteColor(theme, 0.72f * summon01));
                }
            }

            float swordH = (theme > 0 ? 136f : 128f) + summon01 * 58f;
            float swordW = swordH * aspect;
            float tilt = -dir * 0.20f * (1f - summon01 * 0.60f);
            Color tint = summon01 > 0.80f
                ? new Color(1.24f, 1.20f, 1.12f, 0.98f)
                : new Color(1f, 0.98f, 0.94f, 0.56f + summon01 * 0.42f);
            DrawVfxCentered(swordTex, bladeCenter, swordW, swordH, dir < 0, tint, tilt);
        }
        else if (esPhase == 2)
        {
            Vector2 plungeCenter = new(cx + dir * 22f, footY - 70f);
            float swordH = theme > 0 ? 206f : 196f;
            float swordW = swordH * aspect;

            if (_texSoftRadialGlow != null)
            {
                for (int ti = 1; ti <= 3; ti++)
                {
                    Vector2 wakePos = plungeCenter + new Vector2(0f, -ti * 24f);
                    DrawVfxCentered(_texSoftRadialGlow, wakePos, 78f - ti * 12f, 114f - ti * 14f, false,
                        GetSwordsmanUltGlowColor(theme, 0.38f - ti * 0.09f));
                }
                DrawVfxCentered(_texSoftRadialGlow, plungeCenter, 134f, 206f, false, GetSwordsmanUltGlowColor(theme, 0.40f));
            }

            Color ghostTint = theme == 1
                ? new Color(0.55f, 0.92f, 1.20f, 0.46f)
                : (theme == 2 ? new Color(1.20f, 0.48f, 0.32f, 0.46f) : new Color(1.15f, 0.92f, 0.45f, 0.42f));
            DrawVfxCentered(swordTex, plungeCenter + new Vector2(0f, -32f), swordW * 0.94f, swordH * 0.94f, dir < 0, ghostTint);
            DrawVfxCentered(swordTex, plungeCenter, swordW, swordH, dir < 0, new Color(1.20f, 1.16f, 1.08f, 0.98f));
        }
    }

    private bool TryDrawSwordsmanUltimateBurst(VfxBurst b, float p, float ease)
    {
        int theme = b.Text == "frost" ? 1 : (b.Text == "tiger" ? 2 : 0);

        if (b.Kind == "sw_ult_condense")
        {
            float fade = 1f - p;
            if (_texSoftRadialGlow != null)
            {
                float sz = 82f + ease * 68f;
                DrawVfxCentered(_texSoftRadialGlow, b.Pos, sz, sz, false, GetSwordsmanUltGlowColor(theme, fade * 0.52f));
            }
            if (theme == 1 && _vfxFusionStarburstIce != null)
            {
                float sb = 54f + ease * 46f;
                DrawVfxCentered(_vfxFusionStarburstIce, b.Pos, sb, sb, false, new Color(0.88f, 0.98f, 1f, fade * 0.90f), p * 0.9f);
            }
            else if (theme == 2 && _vfxFusionStarburstGold != null)
            {
                float sb = 56f + ease * 48f;
                DrawVfxCentered(_vfxFusionStarburstGold, b.Pos, sb, sb, false, new Color(1.18f, 0.55f, 0.32f, fade * 0.90f), p * 0.9f);
            }
            if (_vfxGodStarBurst != null)
            {
                Color pfxCol = theme == 1
                    ? new Color(0.65f, 0.96f, 1.25f, fade * 0.88f)
                    : (theme == 2 ? new Color(1.25f, 0.56f, 0.36f, fade * 0.88f) : new Color(1.18f, 1.02f, 0.62f, fade * 0.88f));
                DrawPixelfxFrame(_vfxGodStarBurst, 208, 150, 5, 2, 16, p, b.Pos, 0.72f, b.Facing < 0, pfxCol, 0.50f, 0.55f);
            }
            return true;
        }

        if (b.Kind == "sw_ult_impact")
        {
            float fade = p < 0.64f ? 1f : (1f - (p - 0.64f) / 0.36f);
            float surfY = _world.GetSurfaceYBelow(b.Pos.X, b.Pos.Y - 6f);
            Vector2 gPos = new(b.Pos.X, MathF.Min(surfY, SimulationWorld.GroundY - 2f));

            if (_texSoftRadialGlow != null)
            {
                DrawVfxCentered(_texSoftRadialGlow, gPos + new Vector2(0f, -8f), 275f + ease * 80f, 44f, false,
                    GetSwordsmanUltGlowColor(theme, fade * 0.46f));
                DrawVfxCentered(_texSoftRadialGlow, gPos + new Vector2(0f, -68f), 156f, 188f, false,
                    GetSwordsmanUltGlowColor(theme, fade * 0.34f));
            }

            // Royal Fusion Expanding Ground Ring (Frost-Dragon Ice Rune Ring / Flame-Tiger Crimson Ring)
            if (theme == 1 && _vfxFusionRingIce != null)
            {
                DrawVfxCentered(_vfxFusionRingIce, gPos + new Vector2(0f, -4f), 150f + ease * 135f, 38f + ease * 22f, false,
                    new Color(0.86f, 0.98f, 1.08f, fade * 0.86f));
            }
            else if (theme == 2 && _vfxFusionRingFire != null)
            {
                DrawVfxCentered(_vfxFusionRingFire, gPos + new Vector2(0f, -4f), 155f + ease * 140f, 40f + ease * 24f, false,
                    new Color(1.16f, 0.62f, 0.42f, fade * 0.88f));
            }

            Color quakeTint = theme == 1
                ? new Color(0.55f, 0.94f, 1.25f, fade * 0.90f)
                : (theme == 2 ? new Color(1.25f, 0.56f, 0.38f, fade * 0.92f) : new Color(1.16f, 0.98f, 0.74f, fade * 0.90f));
            if (_vfxPfxQuake != null)
                DrawPixelfxFrame(_vfxPfxQuake, 288, 104, 4, 2, 20, p, gPos, 1.08f, b.Facing < 0, quakeTint, 0.50f, 0.95f);

            if (theme == 2 && _vfxGodDragonFlame != null)
                DrawPixelfxFrame(_vfxGodDragonFlame, 224, 128, 6, 4, 26, p, gPos + new Vector2(0f, 4f), 0.96f, b.Facing < 0,
                    new Color(1.15f, 0.82f, 0.72f, fade * 0.86f), 0.50f, 0.84f);
            else if (_vfxPfxGroundSlam != null)
                DrawPixelfxFrame(_vfxPfxGroundSlam, 288, 208, 5, 4, 24, p, gPos, 0.90f, b.Facing < 0, quakeTint, 0.50f, 0.90f);

            if (p < 0.48f)
            {
                float sp = p / 0.48f;
                float sFade = 1f - sp;
                var slashTex = (theme == 1 && _vfxFusionFrostSlash != null) ? _vfxFusionFrostSlash : _vfxHeavySlash;
                if (slashTex != null)
                {
                    Color slCol = theme == 1
                        ? new Color(0.84f, 0.98f, 1.15f, sFade * 0.92f)
                        : (theme == 2 ? new Color(1.25f, 0.62f, 0.45f, sFade * 0.92f) : new Color(1.20f, 1.08f, 0.84f, sFade * 0.88f));
                    DrawVfxCentered(slashTex, gPos + new Vector2(b.Facing * (20f + sp * 26f), -74f),
                        156f, 132f, b.Facing < 0, slCol, b.Facing >= 0 ? 0.22f : -0.22f);
                }
            }

            var swordTex = GetSwordsmanUltSwordTex(theme);
            if (swordTex != null)
            {
                float aspect = MathF.Max(0.35f, swordTex.GetWidth() / (float)Math.Max(1, swordTex.GetHeight()));
                float settle = p < 0.14f ? EaseOutCubic(p / 0.14f) : 1f;
                float swordAlpha = p < 0.58f ? 0.98f : Math.Clamp(1f - (p - 0.58f) / 0.42f, 0f, 1f) * 0.98f;
                float liftDissolve = p > 0.58f ? ((p - 0.58f) / 0.42f) * 18f : 0f;
                float swordH = (theme > 0 ? 214f : 204f) * (0.94f + 0.06f * settle);
                float swordW = swordH * aspect;
                Color bladeCol = p < 0.18f
                    ? new Color(1.36f, 1.30f, 1.18f, swordAlpha)
                    : new Color(1.06f, 1.04f, 1.0f, swordAlpha);
                DrawSpriteAnchoredBottom(swordTex, gPos + new Vector2(0f, 14f - liftDissolve),
                    swordW, swordH, b.Facing < 0, bladeCol);
            }

            if (theme == 1 && _vfxFusionPuffIce2 != null)
            {
                float travel = EaseOutCubic(Math.Min(1f, p * 1.45f));
                DrawVfxCentered(_vfxFusionPuffIce2, gPos + new Vector2(b.Facing * (36f + travel * 116f), -22f), 118f, 48f, b.Facing < 0,
                    new Color(0.88f, 0.98f, 1.08f, fade * 0.88f));
                DrawVfxCentered(_vfxFusionPuffIce2, gPos + new Vector2(-b.Facing * (28f + travel * 78f), -18f), 94f, 38f, b.Facing >= 0,
                    new Color(0.88f, 0.98f, 1.08f, fade * 0.72f));
            }
            else if (_vfxEarthShatter != null)
            {
                float travel = EaseOutCubic(Math.Min(1f, p * 1.45f));
                Color wCol = theme == 2 ? new Color(1.25f, 0.56f, 0.42f, fade * 0.92f) : new Color(1.12f, 1.02f, 0.88f, fade * 0.88f);
                DrawVfxCentered(_vfxEarthShatter, gPos + new Vector2(b.Facing * (36f + travel * 122f), -30f), 120f, 64f, b.Facing < 0, wCol);
                DrawVfxCentered(_vfxEarthShatter, gPos + new Vector2(-b.Facing * (26f + travel * 80f), -24f), 94f, 50f, b.Facing >= 0,
                    new Color(wCol.R, wCol.G, wCol.B, fade * 0.72f));
            }
            return true;
        }

        if (b.Kind == "sw_ult_pillar")
        {
            float scaleMult = Math.Clamp(b.Radius / 118f, 0.92f, 1.46f);
            float rise = p < 0.22f ? EaseOutBack(p / 0.22f) : 1.0f;
            float fade = p < 0.65f ? 1.0f : (1.0f - (p - 0.65f) / 0.35f);
            float surfY = _world.GetSurfaceYBelow(b.Pos.X, b.Pos.Y - 6f);
            Vector2 gPos = new(b.Pos.X, MathF.Min(surfY, SimulationWorld.GroundY - 2f));

            if (_texSoftRadialGlow != null)
            {
                DrawVfxCentered(_texSoftRadialGlow, gPos + new Vector2(0f, -8f), 166f * scaleMult, 34f, false,
                    GetSwordsmanUltGlowColor(theme, fade * 0.44f));
                DrawVfxCentered(_texSoftRadialGlow, gPos + new Vector2(0f, -66f * scaleMult), 122f * scaleMult, 152f * scaleMult * Math.Clamp(rise, 0.4f, 1.05f), false,
                    GetSwordsmanUltGlowColor(theme, fade * 0.32f));
            }

            if (_vfxPfxQuake != null)
            {
                Color qCol = theme == 1
                    ? new Color(0.56f, 0.94f, 1.25f, fade * 0.84f)
                    : (theme == 2 ? new Color(1.25f, 0.54f, 0.38f, fade * 0.86f) : new Color(1.16f, 0.96f, 0.72f, fade * 0.84f));
                DrawPixelfxFrame(_vfxPfxQuake, 288, 104, 4, 2, 16, p, gPos, 0.74f * scaleMult, b.Facing < 0, qCol, 0.50f, 0.95f);
            }

            var pillarTex = GetSwordsmanUltPillarTex(theme);
            if (pillarTex != null)
            {
                float aspect = MathF.Max(0.45f, pillarTex.GetWidth() / (float)Math.Max(1, pillarTex.GetHeight()));
                float pillarH = (theme > 0 ? 158f : 154f) * scaleMult * Math.Clamp(rise, 0.36f, 1.08f);
                float pillarW = pillarH * aspect * (1.06f - 0.06f * Math.Min(1f, rise));
                Color pCol = p < 0.16f
                    ? new Color(1.30f, 1.24f, 1.12f, fade)
                    : new Color(1.04f, 1.02f, 1.0f, fade);
                DrawSpriteAnchoredBottom(pillarTex, gPos + new Vector2(0f, 8f), pillarW, pillarH, b.Facing < 0, pCol);
            }
            return true;
        }

        return false;
    }
}
