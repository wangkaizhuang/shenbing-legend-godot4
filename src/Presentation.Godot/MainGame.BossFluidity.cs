using System;
using System.Collections.Generic;
using Godot;
using ShenbingLegend.Core.Simulation;

namespace ShenbingLegend.Presentation.Godot;

public partial class MainGame
{
    private Texture2D? _vfxBossRunicBoulder;
    private Texture2D? _vfxBossCarrotClub;
    private Texture2D? _vfxBossVenomFang;
    private Texture2D? _vfxBossRoyalSpore;
    private Texture2D? _vfxBossTotemSunOrb;
    private Texture2D? _vfxBossAbyssMeteor;
    private Texture2D? _vfxBossShadowChakram;
    private Texture2D? _vfxBossGlacialOrb;

    private sealed class BossVisualAnimState
    {
        public int ActiveFrame;
        public int StrikeGhostFrame = -1;
        public float StrikeGhostTimer;
        public float LastSimSec;
        public float SmoothedLungeX;
        public float SmoothedBobY;
        public float SmoothedSquashW = 1f;
        public float SmoothedSquashH = 1f;
        public float SmoothedTiltRad;
        public int LastStepHalf = -1;
        public int LastHoldMaxTicks = 18;
        public bool WasGroundSlamRelease;
    }

    private readonly Dictionary<int, BossVisualAnimState> _bossAnimStates = new();

    private void LoadBossFluidityAssets()
    {
        // Upgrade all 9 Boss sheets & 9 Mob sheets to true mipmapped Rgba8 textures to eliminate subpixel downscale shimmer
        _sheetSlime           = LoadHeroMipmappedSheet("res://assets/sprites/enemy_slime_sheet.png", out _) ?? _sheetSlime;
        _sheetMushroom        = LoadHeroMipmappedSheet("res://assets/sprites/enemy_mushroom_sheet.png", out _) ?? _sheetMushroom;
        _sheetRabbit          = LoadHeroMipmappedSheet("res://assets/sprites/enemy_rabbit_sheet.png", out _) ?? _sheetRabbit;
        _sheetTreant          = LoadHeroMipmappedSheet("res://assets/sprites/enemy_treant_sheet.png", out _) ?? _sheetTreant;
        _sheetSnake           = LoadHeroMipmappedSheet("res://assets/sprites/enemy_snake_sheet.png", out _) ?? _sheetSnake;
        _sheetMonkey          = LoadHeroMipmappedSheet("res://assets/sprites/enemy_monkey_sheet.png", out _) ?? _sheetMonkey;
        _sheetGolem           = LoadHeroMipmappedSheet("res://assets/sprites/enemy_golem_sheet.png", out _) ?? _sheetGolem;
        _sheetShadow          = LoadHeroMipmappedSheet("res://assets/sprites/enemy_shadow_sheet.png", out _) ?? _sheetShadow;
        _sheetElemental       = LoadHeroMipmappedSheet("res://assets/sprites/enemy_elemental_sheet.png", out _) ?? _sheetElemental;

        _sheetBossMushroom      = LoadHeroMipmappedSheet("res://assets/sprites/boss_mushroom_king_sheet.png", out _) ?? _sheetBossMushroom;
        _sheetBossStrongRabbit  = LoadHeroMipmappedSheet("res://assets/sprites/boss_strong_rabbit_sheet.png", out _) ?? _sheetBossStrongRabbit;
        _sheetBossBaDaLu        = LoadHeroMipmappedSheet("res://assets/sprites/boss_badalu_sheet.png", out _) ?? _sheetBossBaDaLu;
        _sheetBossTreantKing    = LoadHeroMipmappedSheet("res://assets/sprites/boss_treant_king_sheet.png", out _) ?? _sheetBossTreantKing;
        _sheetBossRedEyeSnake   = LoadHeroMipmappedSheet("res://assets/sprites/boss_red_eye_snake_sheet.png", out _) ?? _sheetBossRedEyeSnake;
        _sheetBossMonkeyKing    = LoadHeroMipmappedSheet("res://assets/sprites/boss_monkey_king_sheet.png", out _) ?? _sheetBossMonkeyKing;
        _sheetBossStoneGolem    = LoadHeroMipmappedSheet("res://assets/sprites/boss_stone_golem_sheet.png", out _) ?? _sheetBossStoneGolem;
        _sheetBossDarkAssassin  = LoadHeroMipmappedSheet("res://assets/sprites/boss_dark_assassin_sheet.png", out _) ?? _sheetBossDarkAssassin;
        _sheetBossElementalLord = LoadHeroMipmappedSheet("res://assets/sprites/boss_elemental_lord_sheet.png", out _) ?? _sheetBossElementalLord;

        // Load 8 bespoke hand-painted Adventure King Boss skill VFX textures with mipmaps
        _vfxBossRunicBoulder  = LoadHeroMipmappedSheet("res://assets/sprites/vfx_boss_runic_boulder.png", out _);
        _vfxBossCarrotClub    = LoadHeroMipmappedSheet("res://assets/sprites/vfx_boss_carrot_club.png", out _);
        _vfxBossVenomFang     = LoadHeroMipmappedSheet("res://assets/sprites/vfx_boss_venom_fang.png", out _);
        _vfxBossRoyalSpore    = LoadHeroMipmappedSheet("res://assets/sprites/vfx_boss_royal_spore.png", out _);
        _vfxBossTotemSunOrb   = LoadHeroMipmappedSheet("res://assets/sprites/vfx_boss_totem_sun_orb.png", out _);
        _vfxBossAbyssMeteor   = LoadHeroMipmappedSheet("res://assets/sprites/vfx_boss_abyss_meteor.png", out _);
        _vfxBossShadowChakram = LoadHeroMipmappedSheet("res://assets/sprites/vfx_boss_shadow_chakram.png", out _);
        _vfxBossGlacialOrb    = LoadHeroMipmappedSheet("res://assets/sprites/vfx_boss_glacial_orb.png", out _);
    }

    private static float SmoothStep01(float x)
    {
        float t = Math.Clamp(x, 0f, 1f);
        return t * t * (3f - 2f * t);
    }

    private void DrawFluidBossSpriteAndActing(
        EnemyEntity e,
        Texture2D sheet,
        int totalFrames,
        int hurtFrameIdx,
        bool showEnemyHurtPose,
        bool bossInWindup,
        bool bossInRelease,
        float cx,
        float footY,
        float groundShadowY,
        float drawSize,
        float hurtShakeX,
        float recoilShiftX,
        float recoil01,
        float enemyHurtTiltRad,
        float blinkFadeAlpha,
        Color baseMod,
        out float outDrawW,
        out float outDrawH)
    {
        if (!_bossAnimStates.TryGetValue(e.Id, out var st))
        {
            st = new BossVisualAnimState { LastSimSec = _simRenderSec };
            _bossAnimStates[e.Id] = st;
        }

        float dt = _simRenderSec - st.LastSimSec;
        if (dt < 0f || dt > 0.25f) dt = 1f / 60f;
        st.LastSimSec = _simRenderSec;

        bool bossAirborne = MathF.Abs(e.Vel.Y) > 0.35f || e.Pos.Y + e.Height < _world.GetSurfaceYBelow(cx, footY) - 4f;
        bool bossWalking = MathF.Abs(e.Vel.X) > 0.22f && !bossAirborne && !bossInWindup && !bossInRelease;

        if (e.BossSlamWarnTicks > 0)
            st.WasGroundSlamRelease = true;
        else if (e.BossCastWindupTicks > 0 || e.BossBlinkWarnTicks > 0 || e.MobAttackWindupTicks > 0)
            st.WasGroundSlamRelease = false;

        if (e.BossPostCastHoldTicks > st.LastHoldMaxTicks || (bossInWindup && st.LastHoldMaxTicks < 14))
            st.LastHoldMaxTicks = Math.Max(14, e.BossPostCastHoldTicks);
        if (!bossInRelease && e.BossPostCastHoldTicks <= 0)
            st.LastHoldMaxTicks = e.BossKind == BossKind.StoneGolem ? 24 : 18;

        // 10-frame upgraded Boss sheets:
        // 0 = Idle, 1..4 = 4-Step Walk/Slither/Stride cycle, 5 = Deep Gather Windup, 6 = Full Apex Windup,
        // 7 = Explosive Mid-Swing Transition, 8 = Full Impact Follow-Through, 9 = Clean Non->< Hurt Flinch!
        bool is10Frame = totalFrames >= 10;
        int braceFrame = is10Frame ? 5 : 1;
        int windupFrame = is10Frame ? 6 : (totalFrames >= 5 ? 2 : 1);
        int midSwingFrame = is10Frame ? 7 : (totalFrames >= 5 ? 3 : 2);
        int releaseFrame = is10Frame ? 8 : (totalFrames >= 5 ? 3 : 2);

        int targetFrame = 0;
        float targetLungeX = 0f;
        float targetBobY = 0f;
        float targetSqW = 1f;
        float targetSqH = 1f;
        float targetTilt = 0f;

        float windupProg = 0f;
        float releaseProg = 0f;

        if (showEnemyHurtPose)
        {
            targetFrame = hurtFrameIdx;
            float bsq = Math.Clamp((recoil01 - 0.35f) / 0.65f, 0f, 1f);
            targetSqW = 1f + 0.075f * bsq;
            targetSqH = 1f - 0.060f * bsq;
            targetTilt = enemyHurtTiltRad;
        }
        else if (bossInWindup)
        {
            if (e.BossSlamWarnTicks > 0)
                windupProg = 1f - Math.Clamp(e.BossSlamWarnTicks / MathF.Max(1f, e.BossSlamWarnMaxTicks), 0f, 1f);
            else if (e.BossCastWindupTicks > 0)
                windupProg = 1f - Math.Clamp(e.BossCastWindupTicks / MathF.Max(1f, e.BossCastWindupMaxTicks), 0f, 1f);
            else if (e.BossBlinkWarnTicks > 0)
                windupProg = 1f - Math.Clamp(e.BossBlinkWarnTicks / MathF.Max(1f, e.BossBlinkWarnMaxTicks), 0f, 1f);
            else if (e.MobAttackWindupTicks > 0)
                windupProg = 1f - Math.Clamp(e.MobAttackWindupTicks / MathF.Max(1f, e.MobAttackWindupMaxTicks), 0f, 1f);

            // Multi-Stage Anticipation Transition:
            // 5-frame Bosses step through Frame 1 (Brace crouch) for [0..0.22], then rise into Frame 2 (Raised Windup) [0.22..1.00];
            // 4-frame Bosses coil in their dedicated Frame 1 anticipation pose (forward lean / coiled neck / stealth crouch) before exploding into Frame 2 on release!
            if (is10Frame)
                targetFrame = windupProg < 0.14f ? 1 : (windupProg < 0.46f ? braceFrame : windupFrame);
            else
                targetFrame = (totalFrames >= 5 && windupProg < 0.22f) ? braceFrame : windupFrame;

            if (windupProg < 0.28f)
            {
                float u = SmoothStep01(windupProg / 0.28f);
                targetSqW = 1f + 0.075f * u;
                targetSqH = 1f - 0.070f * u;
                targetLungeX = -e.Facing * 6.5f * u;
                targetTilt = -e.Facing * 0.065f * u;
            }
            else if (windupProg < 0.85f)
            {
                float u = SmoothStep01((windupProg - 0.28f) / 0.57f);
                targetSqW = Mathf.Lerp(1.075f, 0.945f, u);
                targetSqH = Mathf.Lerp(0.930f, 1.070f, u);
                targetLungeX = -e.Facing * Mathf.Lerp(6.5f, 9.5f, u);
                targetTilt = -e.Facing * Mathf.Lerp(0.065f, 0.082f, u);
                if (!st.WasGroundSlamRelease && e.BossKind != BossKind.StoneGolem)
                    targetBobY = 2.6f * u;
            }
            else
            {
                float u = SmoothStep01((windupProg - 0.85f) / 0.15f);
                targetSqW = Mathf.Lerp(0.945f, 1.045f, u);
                targetSqH = Mathf.Lerp(1.070f, 0.955f, u);
                targetLungeX = Mathf.Lerp(-e.Facing * 9.5f, e.Facing * 4.5f, u);
                targetTilt = Mathf.Lerp(-e.Facing * 0.082f, e.Facing * 0.060f, u);
            }
        }
        else if (bossInRelease)
        {
            if (e.BossChannelTicks > 0)
            {
                targetFrame = releaseFrame;
                float chantWave = MathF.Sin(_simRenderSec * 8.5f);
                targetSqW = 1f - 0.03f * chantWave;
                targetSqH = 1f + 0.035f * chantWave;
                targetBobY = 2.0f + 2.0f * chantWave;
            }
            else if (e.BossSpinTicks > 0)
            {
                // High-speed hurricane spin (StrongRabbit Carrot Cyclone / MonkeyKing Cudgel Hurricane)
                int spinStep = ((int)MathF.Floor(_simRenderSec * 24f)) & 3;
                targetFrame = (spinStep & 1) == 0 ? midSwingFrame : releaseFrame;
                releaseProg = 0.15f;
                targetLungeX = e.Facing * 7.5f;
                targetSqW = 1.06f;
                targetSqH = 0.95f;
                targetTilt = e.Facing * 0.11f;
            }
            else if (e.BossLungeStrikeTicks > 0)
            {
                float lp = 1f - Math.Clamp(e.BossLungeStrikeTicks / 22f, 0f, 1f);
                targetFrame = lp < 0.36f ? midSwingFrame : releaseFrame;
                releaseProg = lp * 0.28f;
                targetLungeX = e.Facing * 9.5f;
                targetSqW = 1.045f;
                targetSqH = 0.965f;
                targetTilt = e.Facing * 0.095f;
            }
            else
            {
                float denom = MathF.Max(14f, st.LastHoldMaxTicks);
                releaseProg = 1f - Math.Clamp(e.BossPostCastHoldTicks / denom, 0f, 1f);
                // Smooth 4-stage strike & recovery: Mid-Swing (7) -> Full Impact (8) -> Brace (5) -> Step (1) -> Idle (0)!
                if (is10Frame)
                    targetFrame = releaseProg < 0.26f ? midSwingFrame : (releaseProg < 0.74f ? releaseFrame : (releaseProg < 0.90f ? braceFrame : 1));
                else
                    targetFrame = releaseProg < 0.72f ? releaseFrame : (releaseProg < 0.90f ? braceFrame : 0);

                if (st.WasGroundSlamRelease)
                {
                    if (releaseProg < 0.25f)
                    {
                        float u = SmoothStep01(releaseProg / 0.25f);
                        targetSqW = Mathf.Lerp(1.13f, 1.05f, u);
                        targetSqH = Mathf.Lerp(0.88f, 0.95f, u);
                        targetLungeX = e.Facing * 3.5f * (1f - u * 0.3f);
                        targetTilt = e.Facing * 0.055f;
                    }
                    else
                    {
                        float u = SmoothStep01((releaseProg - 0.25f) / 0.75f);
                        float elastic = MathF.Sin(u * MathF.PI) * 0.03f * (1f - u);
                        targetSqW = Mathf.Lerp(1.05f, 1f, u) - elastic;
                        targetSqH = Mathf.Lerp(0.95f, 1f, u) + elastic;
                        targetLungeX = e.Facing * 2.4f * (1f - u);
                        targetTilt = e.Facing * 0.055f * (1f - u);
                    }
                }
                else
                {
                    if (releaseProg < 0.24f)
                    {
                        float u = SmoothStep01(releaseProg / 0.24f);
                        targetLungeX = e.Facing * Mathf.Lerp(6.0f, 13.0f, u);
                        targetSqW = 1.065f;
                        targetSqH = 0.945f;
                        targetTilt = e.Facing * 0.092f;
                    }
                    else
                    {
                        float u = SmoothStep01((releaseProg - 0.24f) / 0.76f);
                        targetLungeX = e.Facing * 13.0f * (1f - u);
                        targetSqW = Mathf.Lerp(1.065f, 1f, u);
                        targetSqH = Mathf.Lerp(0.945f, 1f, u);
                        targetTilt = e.Facing * 0.092f * (1f - u);
                    }
                }
            }
        }
        else if (bossAirborne)
        {
            targetFrame = e.Vel.Y < -1.2f ? windupFrame : (e.Vel.Y < 1.8f ? midSwingFrame : releaseFrame);
            float airStretch = Math.Clamp(MathF.Abs(e.Vel.Y) / 11f, 0f, 0.085f);
            targetSqW = 1f - airStretch * 0.65f;
            targetSqH = 1f + airStretch;
            targetTilt = e.Facing * Math.Clamp(-e.Vel.Y * 0.010f, -0.08f, 0.08f);
        }
        else if (bossWalking)
        {
            bool heavyTitan = e.BossKind is BossKind.StoneGolem or BossKind.TreantKing;
            bool floatingOrSlither = e.BossKind is BossKind.ElementalLord or BossKind.RedEyeSnake or BossKind.BaDaLu;
            float strideFreq = heavyTitan ? 7.2f : (floatingOrSlither ? 8.6f : 10.4f);
            float phase = _simRenderSec * strideFreq + e.Id * 0.7f;
            float sSin = MathF.Sin(phase);
            float absSin = MathF.Abs(sSin);

            if (is10Frame)
            {
                // Continuous 4-frame locomotion cycle (Frames 1 -> 2 -> 3 -> 4) at 11..16 FPS!
                int walkStep4 = ((int)MathF.Floor((phase / MathF.Tau) * 4f) % 4 + 4) % 4;
                targetFrame = 1 + walkStep4;
            }
            else
            {
                targetFrame = sSin >= 0f ? 1 : 0;
            }

            float bobAmp = heavyTitan ? 3.8f : (floatingOrSlither ? 4.6f : 6.4f);
            targetBobY = absSin * bobAmp;

            float plant = 1f - absSin;
            targetSqW = 1f + plant * (heavyTitan ? 0.046f : 0.035f) - absSin * 0.022f;
            targetSqH = 1f - plant * (heavyTitan ? 0.040f : 0.030f) + absSin * 0.026f;
            targetTilt = e.Facing * (floatingOrSlither ? 0.048f : 0.040f) + MathF.Cos(phase) * 0.022f * e.Facing;
            targetLungeX = e.Facing * (1.8f + absSin * 2.2f);

            int stepHalf = (int)MathF.Floor(phase / MathF.PI);
            if (heavyTitan && stepHalf != st.LastStepHalf)
            {
                st.LastStepHalf = stepHalf;
                if (_particles.Count < 140)
                {
                    for (int di = -1; di <= 1; di += 2)
                    {
                        _particles.Add(new VfxParticle
                        {
                            Pos = new Vector2(cx + di * 14f, MathF.Min(footY - 2f, SimulationWorld.GroundY - 3f)),
                            Vel = new Vector2(di * 1.4f - e.Facing * 0.6f, -1.6f),
                            Gravity = 0.05f,
                            Size = 3.2f,
                            Color = new Color(0.92f, 0.84f, 0.70f, 0.55f),
                            TicksLeft = 14,
                            MaxTicks = 14
                        });
                    }
                }
            }
        }
        else
        {
            targetFrame = 0;
            float breath = MathF.Sin(_simRenderSec * 3.2f + e.Id);
            targetSqW = 1f - 0.014f * breath;
            targetSqH = 1f + 0.018f * breath;
            targetTilt = MathF.Sin(_simRenderSec * 1.6f + e.Id) * 0.010f;
        }

        // Trigger a brief 65ms Flash-style speed-shadow ONLY when snapping from Windup -> Strike Release!
        if (targetFrame != st.ActiveFrame)
        {
            if ((targetFrame == midSwingFrame || targetFrame == releaseFrame) && (st.ActiveFrame == windupFrame || st.ActiveFrame == midSwingFrame))
            {
                st.StrikeGhostFrame = targetFrame;
                st.StrikeGhostTimer = 0.085f;
            }
            st.ActiveFrame = targetFrame;
        }
        if (st.StrikeGhostTimer > 0f)
            st.StrikeGhostTimer = MathF.Max(0f, st.StrikeGhostTimer - dt);

        float kLerp = 1f - MathF.Exp(-dt * 24f);
        st.SmoothedLungeX = Mathf.Lerp(st.SmoothedLungeX, targetLungeX, kLerp);
        st.SmoothedBobY = Mathf.Lerp(st.SmoothedBobY, targetBobY, kLerp);
        st.SmoothedSquashW = Mathf.Lerp(st.SmoothedSquashW, targetSqW, kLerp);
        st.SmoothedSquashH = Mathf.Lerp(st.SmoothedSquashH, targetSqH, kLerp);
        st.SmoothedTiltRad = Mathf.Lerp(st.SmoothedTiltRad, targetTilt + (!showEnemyHurtPose ? enemyHurtTiltRad * 0.55f : 0f), kLerp);

        float windupTremorX = bossInWindup ? (MathF.Sin(_simRenderSec * 38f + e.Id) * (0.6f + windupProg * 1.3f)) : 0f;
        outDrawW = drawSize * st.SmoothedSquashW;
        outDrawH = drawSize * st.SmoothedSquashH;

        Color auraTone = e.BossKind switch
        {
            BossKind.MushroomKing => e.BossPhase >= 2 ? new Color(0.96f, 0.24f, 0.78f, 1f) : new Color(1f, 0.34f, 0.58f, 1f),
            BossKind.StrongRabbit => new Color(1f, 0.64f, 0.20f, 1f),
            BossKind.BaDaLu => new Color(1f, 0.90f, 0.36f, 1f),
            BossKind.RedEyeSnake => new Color(0.32f, 0.96f, 0.42f, 1f),
            BossKind.DarkAssassin or BossKind.TreantKing => new Color(0.84f, 0.38f, 1f, 1f),
            BossKind.ElementalLord => new Color(0.45f, 0.86f, 1f, 1f),
            BossKind.StoneGolem => _world.CurrentChapter == 12
                ? new Color(0.96f, 0.80f, 0.38f, 1f)
                : (e.BossPhase >= 2 ? new Color(1f, 0.42f, 0.14f, 1f) : new Color(1f, 0.62f, 0.20f, 1f)),
            _ => new Color(1f, 0.62f, 0.20f, 1f)
        };

        // BaDaLu Totem Heal Channeling Aura (pulsing golden-emerald staff halo + rising vitality motes while interruptible!)
        if (e.BossChannelTicks > 0 && _texSoftRadialGlow != null)
        {
            float cPulse = 0.75f + 0.25f * MathF.Sin(_simRenderSec * 10.5f);
            Vector2 staffTop = new(cx + st.SmoothedLungeX + e.Facing * 16f, footY - 82f);
            DrawVfxCentered(_texSoftRadialGlow, staffTop, 66f * cPulse, 66f * cPulse, false, new Color(0.42f, 1.0f, 0.58f, 0.34f * cPulse));
            DrawVfxCentered(_texSoftRadialGlow, new Vector2(cx, groundShadowY - 2f), 124f * cPulse, 24f, false, new Color(0.42f, 1.0f, 0.54f, 0.28f * cPulse));
            for (int hi = 0; hi < 3; hi++)
            {
                float hPhase = (_simRenderSec * 1.35f + hi * 0.33f) % 1f;
                float hx = cx + MathF.Sin(_simRenderSec * 4.5f + hi * 2.1f) * 28f;
                float hy = footY - 12f - hPhase * 74f;
                DrawVfxCentered(_texSoftRadialGlow, new Vector2(hx, hy), 14f, 14f, false, new Color(0.55f, 1.0f, 0.62f, MathF.Sin(hPhase * MathF.PI) * 0.58f));
            }
        }

        // Converging Boss Windup Aura & Orbiting Elemental Motes
        if (bossInWindup && _texSoftRadialGlow != null)
        {
            Vector2 chargePos = new(cx + st.SmoothedLungeX + e.Facing * 18f, footY - (e.BossKind is BossKind.StoneGolem or BossKind.TreantKing ? 86f : 56f));
            float haloSz = 44f + windupProg * 38f;
            DrawVfxCentered(_texSoftRadialGlow, chargePos, haloSz, haloSz, false, new Color(auraTone.R, auraTone.G, auraTone.B, 0.26f + windupProg * 0.34f));
            DrawVfxCentered(_texSoftRadialGlow, new Vector2(cx, groundShadowY - 2f), 112f + windupProg * 42f, 22f, false, new Color(auraTone.R, auraTone.G, auraTone.B, 0.20f + windupProg * 0.24f));

            float convergeR = (1f - windupProg) * 34f + 8f;
            for (int mi = 0; mi < 3; mi++)
            {
                float ang = _simRenderSec * 8.5f + mi * (MathF.Tau / 3f);
                Vector2 mPt = chargePos + new Vector2(MathF.Cos(ang) * convergeR, MathF.Sin(ang) * convergeR * 0.72f);
                DrawVfxCentered(_texSoftRadialGlow, mPt, 13f, 13f, false, new Color(1f, 0.96f, 0.82f, 0.45f + windupProg * 0.40f));
            }
        }

        Vector2 anchor = new(cx + hurtShakeX + recoilShiftX + windupTremorX + st.SmoothedLungeX, footY - st.SmoothedBobY + 2f);
        bool spinMirror = e.BossSpinTicks > 0 && (((int)MathF.Floor(_simRenderSec * 24f)) & 1) == 1;
        bool flipH = spinMirror ? (e.Facing <= 0) : (e.Facing > 0);
        if (e.BossSpinTicks > 0 && _vfxWhirlwind != null)
        {
            Color spCol = e.BossKind == BossKind.StrongRabbit ? new Color(1f, 0.68f, 0.24f, 0.72f) : new Color(1f, 0.84f, 0.30f, 0.75f);
            DrawVfxCentered(_vfxWhirlwind, anchor + new Vector2(0f, -outDrawH * 0.42f), 132f, 58f, spinMirror, spCol);
        }

        // Same-pose Flash speed-afterimage trailing behind explosive strike lunge (ZERO double-weapon ghost!)
        if (st.StrikeGhostTimer > 0f && st.StrikeGhostFrame >= 0)
        {
            float gRatio = st.StrikeGhostTimer / 0.075f;
            Vector2 ghostOffset = new(-e.Facing * (7.5f * gRatio), 0f);
            Color ghostMod = new(auraTone.R * 1.15f, auraTone.G * 1.15f, auraTone.B * 1.15f, 0.26f * gRatio * blinkFadeAlpha);
            DrawSpriteFrameAnchoredBottom(sheet, st.StrikeGhostFrame, totalFrames, anchor + ghostOffset, outDrawW, outDrawH, flipH, ghostMod, st.SmoothedTiltRad * 0.8f);
        }

        DrawSpriteFrameAnchoredBottom(sheet, st.ActiveFrame, totalFrames, anchor, outDrawW, outDrawH, flipH, baseMod, st.SmoothedTiltRad);

        // Crisp Flash-style Weapon / Fist Strike Motion-Smear Arc during the first 28% of Boss release!
        if (bossInRelease && e.BossChannelTicks <= 0 && releaseProg < 0.30f)
        {
            float swipeFade = 1f - (releaseProg / 0.30f);
            Color swipeCol = new(auraTone.R, auraTone.G, auraTone.B, swipeFade * 0.62f);
            var arcTex = _texSoftSlashArc ?? _vfxHeavySlash;
            if (arcTex != null)
            {
                Vector2 arcPos = anchor + new Vector2(e.Facing * (24f + releaseProg * 18f), -outDrawH * (st.WasGroundSlamRelease ? 0.36f : 0.48f));
                float arcRot = st.WasGroundSlamRelease ? (e.Facing >= 0 ? 0.35f : -0.35f) : (e.Facing >= 0 ? -0.18f : 0.18f);
                DrawVfxCentered(arcTex, arcPos, 86f, 68f, e.Facing < 0, swipeCol, arcRot);
            }
        }
    }

    private bool TryDrawBossProjectile(ProjectileEntity pr, Vector2 pos)
    {
        if (!pr.IsEnemy) return false;

        Vector2 ev = new(pr.Vel.X, pr.Vel.Y);
        Vector2 back = ev.LengthSquared() > 0.05f ? -ev.Normalized() : Vector2.Left;
        float rot = ev.LengthSquared() > 0.01f ? MathF.Atan2(ev.Y, ev.X) : 0f;
        float dirSign = pr.Vel.X >= 0f ? 1f : -1f;

        if (pr.Style is "boss_runic_boulder" or "boss_boulder")
        {
            var rockTex = _vfxBossRunicBoulder ?? _vfxPfxBoulderRock ?? _texBoulderRock;
            if (rockTex == null) return false;
            float sz = pr.Style == "boss_runic_boulder" ? 76f : 70f;
            float spin = _simRenderSec * 9.5f * dirSign + pr.Id;
            if (_texSoftRadialGlow != null)
            {
                for (int ti = 1; ti <= 3; ti++)
                    DrawVfxCentered(_texSoftRadialGlow, pos + back * (ti * 13f), (42f - ti * 8f), (28f - ti * 5f), false, new Color(1f, 0.58f, 0.16f, 0.38f - ti * 0.09f), rot);
                DrawVfxCentered(_texSoftRadialGlow, pos, sz * 1.24f, sz * 1.24f, false, new Color(1f, 0.56f, 0.14f, 0.30f));
            }
            var puffTex = _vfxPotWindPuff1 ?? _vfxPotWindPuff2;
            if (puffTex != null)
                DrawVfxCentered(puffTex, pos + back * 20f + new Vector2(0f, 10f), 42f, 20f, pr.Vel.X < 0f, new Color(0.92f, 0.78f, 0.58f, 0.52f));
            DrawVfxCentered(rockTex, pos, sz, sz, false, Colors.White, spin);
            return true;
        }

        if (pr.Style == "boss_carrot" && _vfxBossCarrotClub != null)
        {
            float spin = _simRenderSec * 14.5f * dirSign + pr.Id;
            if (_texSoftRadialGlow != null)
            {
                for (int ti = 1; ti <= 3; ti++)
                    DrawVfxCentered(_texSoftRadialGlow, pos + back * (ti * 12f), 38f - ti * 7f, 24f - ti * 4f, false, new Color(1f, 0.64f, 0.18f, 0.36f - ti * 0.09f), rot);
                DrawVfxCentered(_texSoftRadialGlow, pos, 76f, 76f, false, new Color(1f, 0.68f, 0.20f, 0.26f));
            }
            DrawVfxCentered(_vfxBossCarrotClub, pos, 68f, 68f, false, Colors.White, spin);
            return true;
        }

        if (pr.Style == "boss_venom" && _vfxBossVenomFang != null)
        {
            bool flipLeft = pr.Vel.X < 0f;
            float localPitch = flipLeft ? MathF.Atan2(-ev.Y, MathF.Max(0.1f, -ev.X)) : rot;
            if (_texSoftRadialGlow != null)
            {
                for (int ti = 1; ti <= 3; ti++)
                    DrawVfxCentered(_texSoftRadialGlow, pos + back * (ti * 12f), 38f - ti * 7f, 24f - ti * 4f, false, new Color(0.24f, 0.96f, 0.42f, 0.38f - ti * 0.09f), rot);
                DrawVfxCentered(_texSoftRadialGlow, pos, 84f, 62f, false, new Color(0.22f, 0.95f, 0.38f, 0.26f), rot);
            }
            DrawVfxCentered(_vfxBossVenomFang, pos, 76f, 57f, flipLeft, Colors.White, flipLeft ? -localPitch : localPitch);
            return true;
        }

        if (pr.Style == "boss_spore" && _vfxBossRoyalSpore != null)
        {
            float wobble = MathF.Sin(_simRenderSec * 11f + pr.Id) * 0.26f;
            float pulse = 0.95f + 0.07f * MathF.Sin(_simRenderSec * 14f + pr.Id);
            if (_texSoftRadialGlow != null)
            {
                for (int ti = 1; ti <= 3; ti++)
                    DrawVfxCentered(_texSoftRadialGlow, pos + back * (ti * 10f), 30f - ti * 5f, 24f - ti * 4f, false, new Color(0.96f, 0.36f, 0.68f, 0.36f - ti * 0.09f));
                DrawVfxCentered(_texSoftRadialGlow, pos, 68f * pulse, 68f * pulse, false, new Color(0.96f, 0.34f, 0.66f, 0.28f));
            }
            DrawVfxCentered(_vfxBossRoyalSpore, pos, 56f * pulse, 56f * pulse, pr.Vel.X < 0f, Colors.White, wobble);
            return true;
        }

        if (pr.Style == "boss_light" && _vfxBossTotemSunOrb != null)
        {
            float spin = _simRenderSec * 7.5f * dirSign + pr.Id;
            float pulse = 0.95f + 0.07f * MathF.Sin(_simRenderSec * 16f + pr.Id);
            if (_texSoftRadialGlow != null)
            {
                for (int ti = 1; ti <= 3; ti++)
                    DrawVfxCentered(_texSoftRadialGlow, pos + back * (ti * 11f), 34f - ti * 6f, 24f - ti * 4f, false, new Color(1f, 0.80f, 0.22f, 0.42f - ti * 0.10f), rot);
                DrawVfxCentered(_texSoftRadialGlow, pos, 74f * pulse, 74f * pulse, false, new Color(1f, 0.78f, 0.20f, 0.32f));
            }
            DrawVfxCentered(_vfxBossTotemSunOrb, pos, 60f * pulse, 60f * pulse, false, Colors.White, spin);
            return true;
        }

        if (pr.Style == "boss_dark_orb" && _vfxBossAbyssMeteor != null)
        {
            if (pr.WindupHoldTicks > 0 && pr.HoldingBossId > 0 && _bossAnimStates.TryGetValue(pr.HoldingBossId, out var hSt))
                pos += new Vector2(hSt.SmoothedLungeX, -hSt.SmoothedBobY);
            float grow = pr.WindupHoldTicks > 0
                ? (0.48f + (1f - Math.Clamp(pr.WindupHoldTicks / 18f, 0f, 1f)) * 0.52f)
                : 1.0f;
            float sz = (pr.Radius >= 19f ? 70f : 62f) * grow;
            float spin = _simRenderSec * 8.2f * dirSign + pr.Id;
            if (_texSoftRadialGlow != null)
            {
                if (pr.WindupHoldTicks <= 0)
                {
                    for (int ti = 1; ti <= 3; ti++)
                        DrawVfxCentered(_texSoftRadialGlow, pos + back * (ti * 11f), (38f - ti * 7f) * grow, (28f - ti * 5f) * grow, false, new Color(0.86f, 0.26f, 0.96f, 0.40f - ti * 0.10f), rot);
                }
                DrawVfxCentered(_texSoftRadialGlow, pos, sz * 1.28f, sz * 1.28f, false, new Color(0.82f, 0.24f, 0.95f, 0.34f));
            }
            DrawVfxCentered(_vfxBossAbyssMeteor, pos, sz, sz, false, Colors.White, spin);
            return true;
        }

        if (pr.Style == "boss_shadow_star" && _vfxBossShadowChakram != null)
        {
            float spin = _simRenderSec * 18.0f * dirSign + pr.Id;
            if (_texSoftRadialGlow != null)
            {
                for (int ti = 1; ti <= 3; ti++)
                    DrawVfxCentered(_texSoftRadialGlow, pos + back * (ti * 10f), 32f - ti * 6f, 22f - ti * 4f, false, new Color(0.88f, 0.24f, 0.68f, 0.38f - ti * 0.09f), rot);
                DrawVfxCentered(_texSoftRadialGlow, pos, 66f, 66f, false, new Color(0.84f, 0.24f, 0.78f, 0.28f));
            }
            DrawVfxCentered(_vfxBossShadowChakram, pos, 56f, 56f, false, Colors.White, spin);
            return true;
        }

        if (pr.Style == "boss_ice_orb" && _vfxBossGlacialOrb != null)
        {
            float spin = _simRenderSec * 6.5f * dirSign + pr.Id;
            float pulse = 0.95f + 0.06f * MathF.Sin(_simRenderSec * 13f + pr.Id);
            if (_texSoftRadialGlow != null)
            {
                for (int ti = 1; ti <= 3; ti++)
                    DrawVfxCentered(_texSoftRadialGlow, pos + back * (ti * 11f), 36f - ti * 6f, 26f - ti * 4f, false, new Color(0.36f, 0.88f, 1.0f, 0.40f - ti * 0.10f), rot);
                DrawVfxCentered(_texSoftRadialGlow, pos, 82f * pulse, 82f * pulse, false, new Color(0.32f, 0.84f, 1.0f, 0.32f));
            }
            DrawVfxCentered(_vfxBossGlacialOrb, pos, 66f * pulse, 66f * pulse, false, Colors.White, spin);
            return true;
        }

        return false;
    }

    private void DrawBossMeteorWarning(MeteorWarning m, Vector2 gCenter, float prog)
    {
        bool hotFlash = prog >= 0.80f;
        float hitR = MathF.Max(82f, m.ImpactRadius);
        float outerW = hitR * 2.02f;
        if (m.MeteorStyle == 3)
        {
            // BaDaLu Tribal Golden Sun-Totem Sky Pillar Telegraph (scaled accurately to true hitR!)
            Color sunGlow = hotFlash ? new Color(1f, 0.96f, 0.68f, 0.58f) : new Color(1f, 0.78f, 0.18f, 0.26f + prog * 0.30f);
            if (_texSoftRadialGlow != null)
            {
                DrawVfxCentered(_texSoftRadialGlow, gCenter + new Vector2(0f, -3f), outerW, 30f, false, sunGlow);
                float beamW = MathF.Max(22f, (hitR * 0.88f) * (1.05f - prog * 0.55f));
                DrawVfxCentered(_texSoftRadialGlow, gCenter + new Vector2(0f, -95f), beamW, 196f, false, new Color(1f, 0.86f, 0.30f, 0.18f + prog * 0.26f));
            }
            if (_vfxPetWaterLotus != null)
                DrawSpriteAnchoredBottom(_vfxPetWaterLotus, gCenter + new Vector2(0f, 4f), (hitR * 1.12f) + prog * 28f, 38f + prog * 10f, false, new Color(1f, 0.85f, 0.28f, 0.45f + prog * 0.38f));
            if (_vfxBossTotemSunOrb != null)
            {
                Vector2 orbPos = gCenter + new Vector2(0f, -(1f - prog) * 210f - 26f);
                DrawVfxCentered(_vfxBossTotemSunOrb, orbPos, 68f * (0.85f + prog * 0.22f), 68f * (0.85f + prog * 0.22f), false, Colors.White, _simRenderSec * 8.5f);
            }
            return;
        }
        bool isStoneCrag = m.MeteorStyle == 1;
        if (!isStoneCrag && m.MeteorStyle == 0 && _vfxBossRunicBoulder != null)
        {
            for (int ei = 0; ei < _world.Enemies.Count; ei++)
            {
                var em = _world.Enemies[ei];
                if (em.IsBoss && !em.Dead && em.BossKind == BossKind.StoneGolem) { isStoneCrag = true; break; }
            }
        }

        Color groundGlow = isStoneCrag
            ? (hotFlash ? new Color(1f, 0.92f, 0.55f, 0.52f) : new Color(1f, 0.52f, 0.14f, 0.24f + prog * 0.28f))
            : (hotFlash ? new Color(1f, 0.82f, 0.96f, 0.52f) : new Color(0.88f, 0.24f, 0.72f, 0.24f + prog * 0.28f));

        if (_texSoftRadialGlow != null)
        {
            DrawVfxCentered(_texSoftRadialGlow, gCenter + new Vector2(0f, -4f), outerW, 34f, false, groundGlow);
            float innerW = MathF.Max(42f, (outerW * 0.96f) * (1.06f - prog * 0.72f));
            DrawVfxCentered(_texSoftRadialGlow, gCenter + new Vector2(0f, -3f), innerW, 22f, false,
                hotFlash ? new Color(1f, 0.98f, 0.82f, 0.55f) : new Color(groundGlow.R, groundGlow.G, groundGlow.B, 0.36f));
        }

        if (_vfxPfxQuake != null)
        {
            Color qCol = hotFlash
                ? new Color(1.28f, 1.14f, 0.82f, 0.96f)
                : (isStoneCrag ? new Color(1.15f, 0.78f, 0.46f, 0.62f + prog * 0.34f) : new Color(1.12f, 0.62f, 0.96f, 0.62f + prog * 0.34f));
            DrawPixelfxFrame(_vfxPfxQuake, 288, 104, 4, 2, 13, prog, gCenter, 0.76f, false, qCol, 0.50f, 0.95f);
        }

        float skyRem = 1f - prog;
        Vector2 fallOffset = new(skyRem * 82f, -skyRem * 246f - 28f);
        Vector2 boulderPos = gCenter + fallOffset;
        Vector2 trailDir = new Vector2(82f, -246f).Normalized();

        Color wakeCol = isStoneCrag ? new Color(1f, 0.58f, 0.16f, 1f) : new Color(0.92f, 0.28f, 0.88f, 1f);
        if (_texSoftRadialGlow != null)
        {
            for (int ti = 1; ti <= 5; ti++)
            {
                float u = ti / 5f;
                Vector2 tPos = boulderPos + trailDir * (ti * 18f);
                float tSz = (76f - ti * 10f) * (0.85f + prog * 0.20f);
                DrawVfxCentered(_texSoftRadialGlow, tPos, tSz, tSz * 1.15f, false, new Color(wakeCol.R, wakeCol.G, wakeCol.B, (0.46f - u * 0.34f)));
            }
            DrawVfxCentered(_texSoftRadialGlow, boulderPos, 122f, 122f, false, new Color(wakeCol.R, wakeCol.G, wakeCol.B, 0.38f));
        }

        var bodyTex = isStoneCrag
            ? (_vfxBossRunicBoulder ?? _vfxBossAbyssMeteor)
            : (_vfxBossAbyssMeteor ?? _vfxBossRunicBoulder);

        if (bodyTex != null)
        {
            float sz = (isStoneCrag ? 94f : 96f) * (0.88f + prog * 0.16f);
            float spin = _simRenderSec * (isStoneCrag ? -8.5f : -10.5f) + m.X * 0.02f;
            DrawVfxCentered(bodyTex, boulderPos, sz, sz, false, hotFlash ? new Color(1.18f, 1.12f, 1.02f, 1f) : Colors.White, spin);
        }
    }

    private bool TryDrawBossImpactBurst(VfxBurst b, float p, float ease)
    {
        if (b.Kind == "boss_crag_impact")
        {
            float fade = p < 0.65f ? 1f : (1f - (p - 0.65f) / 0.35f);
            float rise = EaseOutBack(Math.Min(1f, p * 3.4f));
            float surfY = _world.GetSurfaceYBelow(b.Pos.X, b.Pos.Y);
            Vector2 gPos = new(b.Pos.X, MathF.Min(surfY, SimulationWorld.GroundY - 2f));

            if (_texSoftRadialGlow != null)
                DrawVfxCentered(_texSoftRadialGlow, gPos + new Vector2(0f, -12f), 210f, 44f, false, new Color(1f, 0.62f, 0.16f, fade * 0.36f));

            if (_vfxPfxGroundSlam != null)
                DrawPixelfxFrame(_vfxPfxGroundSlam, 288, 208, 5, 4, 24, p, gPos, 0.78f, false, new Color(1.10f, 0.94f, 0.76f, fade * 0.85f), 0.50f, 0.90f);

            if (_vfxEarthSpike != null)
            {
                float spW = 88f * Math.Clamp(rise, 0.45f, 1.08f);
                float spH = 108f * rise;
                DrawVfxCentered(_vfxEarthSpike, gPos + new Vector2(0f, -spH * 0.46f), spW, spH, false, new Color(1f, 0.96f, 0.86f, fade * 0.92f));
            }
            if (_vfxEarthShatter != null)
            {
                float waveDist = 28f + ease * 78f;
                for (int dir = -1; dir <= 1; dir += 2)
                    DrawVfxCentered(_vfxEarthShatter, gPos + new Vector2(dir * waveDist, -22f), 76f, 44f, dir < 0, new Color(1f, 0.95f, 0.84f, fade * 0.82f));
            }
            return true;
        }

        if (b.Kind == "boss_arcane_impact")
        {
            float fade = p < 0.68f ? 1f : (1f - (p - 0.68f) / 0.32f);
            float surfY = _world.GetSurfaceYBelow(b.Pos.X, b.Pos.Y);
            Vector2 gPos = new(b.Pos.X, MathF.Min(surfY, SimulationWorld.GroundY - 2f));

            if (_texSoftRadialGlow != null)
                DrawVfxCentered(_texSoftRadialGlow, gPos + new Vector2(0f, -18f), 220f, 54f, false, new Color(0.92f, 0.28f, 0.88f, fade * 0.38f));
            if (_vfxPfxGroundSlam != null)
                DrawPixelfxFrame(_vfxPfxGroundSlam, 288, 208, 5, 4, 24, p, gPos, 0.78f, false, new Color(1.12f, 0.72f, 1.15f, fade * 0.82f), 0.50f, 0.90f);
            if (_vfxGodStarBurst != null)
                DrawPixelfxFrame(_vfxGodStarBurst, 208, 150, 5, 1, 18, p, gPos + new Vector2(0f, -10f), 1.05f, false, new Color(1.08f, 0.76f, 1.15f, fade * 0.94f), 0.50f, 0.78f);
            if (_vfxGodPhoenixNova != null && p < 0.75f)
                DrawPixelfxFrame(_vfxGodPhoenixNova, 216, 136, 4, 0, 8, p / 0.75f, gPos + new Vector2(0f, -16f), 0.92f, false, new Color(1.05f, 0.68f, 1.15f, fade * 0.88f), 0.39f, 0.72f);
            return true;
        }

        if (b.Kind == "boss_earth_spike")
        {
            float rise = EaseOutBack(Math.Min(1f, p * 3.4f));
            float fade = p < 0.66f ? 1f : (1f - (p - 0.66f) / 0.34f);
            float spSurfY = _world.GetSurfaceYBelow(b.Pos.X, b.Pos.Y);
            Vector2 gPos = new(b.Pos.X, MathF.Min(spSurfY, SimulationWorld.GroundY - 2f));

            if (_texSoftRadialGlow != null)
                DrawVfxCentered(_texSoftRadialGlow, gPos + new Vector2(0f, -4f), 88f * rise, 20f, false, new Color(1f, 0.58f, 0.14f, fade * 0.34f));
            if (_vfxPetStoneQuake != null)
                DrawSpriteAnchoredBottom(_vfxPetStoneQuake, gPos + new Vector2(0f, 2f), 74f * Math.Clamp(rise, 0.5f, 1.05f), 50f * rise, b.Facing < 0, new Color(1.12f, 0.82f, 0.58f, fade * 0.74f));
            if (_vfxEarthSpike != null)
            {
                float drawW = 74f * Math.Clamp(rise, 0.42f, 1.08f);
                float drawH = 96f * rise;
                DrawVfxCentered(_vfxEarthSpike, gPos + new Vector2(0f, -drawH * 0.46f), drawW, drawH, b.Facing < 0, new Color(1f, 0.95f, 0.86f, fade * 0.92f));
            }
            return true;
        }

        if (b.Kind == "boss_spore_burst")
        {
            float fade = p < 0.65f ? 1f : (1f - (p - 0.65f) / 0.35f);
            float surfY = _world.GetSurfaceYBelow(b.Pos.X, b.Pos.Y);
            Vector2 gPos = new(b.Pos.X, MathF.Min(surfY, SimulationWorld.GroundY - 2f));
            if (_texSoftRadialGlow != null)
                DrawVfxCentered(_texSoftRadialGlow, gPos + new Vector2(0f, -18f), 210f * (0.6f + ease * 0.5f), 54f, false, new Color(0.95f, 0.32f, 0.68f, fade * 0.42f));
            if (_vfxWhirlwind != null)
                DrawVfxCentered(_vfxWhirlwind, gPos + new Vector2(0f, -24f), 145f + ease * 72f, 52f + ease * 18f, b.Facing < 0, new Color(1.05f, 0.48f, 0.85f, fade * 0.82f));
            if (_vfxBossRoyalSpore != null)
            {
                for (int si = -2; si <= 2; si++)
                {
                    if (si == 0) continue;
                    Vector2 spPt = gPos + new Vector2(si * (24f + ease * 36f), -16f - MathF.Sin(p * MathF.PI) * (26f + MathF.Abs(si) * 8f));
                    DrawVfxCentered(_vfxBossRoyalSpore, spPt, 38f * (1.1f - p * 0.3f), 38f * (1.1f - p * 0.3f), si < 0, new Color(1f, 0.92f, 0.98f, fade * 0.90f), p * 5f * si);
                }
            }
            return true;
        }

        if (b.Kind == "boss_carrot_cyclone")
        {
            float fade = p < 0.68f ? 1f : (1f - (p - 0.68f) / 0.32f);
            Vector2 cPos = b.Pos + new Vector2(0f, -18f);
            if (_texSoftRadialGlow != null)
                DrawVfxCentered(_texSoftRadialGlow, cPos, 176f, 64f, false, new Color(1f, 0.62f, 0.18f, fade * 0.36f));
            if (_vfxWhirlwind != null)
                DrawVfxCentered(_vfxWhirlwind, cPos, 138f + ease * 58f, 64f + ease * 16f, ((int)(p * 12f) & 1) == 1, new Color(1.12f, 0.76f, 0.32f, fade * 0.88f));
            if (_vfxBossCarrotClub != null)
            {
                for (int ci = -1; ci <= 1; ci += 2)
                {
                    float ang = p * 11f + (ci > 0 ? 0f : MathF.PI);
                    Vector2 cp = cPos + new Vector2(MathF.Cos(ang) * (36f + ease * 28f), MathF.Sin(ang) * 16f);
                    DrawVfxCentered(_vfxBossCarrotClub, cp, 52f, 52f, false, new Color(1f, 1f, 1f, fade * 0.92f), ang * 1.8f);
                }
            }
            return true;
        }

        if (b.Kind == "boss_totem_impact")
        {
            float fade = p < 0.68f ? 1f : (1f - (p - 0.68f) / 0.32f);
            float rise = EaseOutBack(Math.Min(1f, p * 3.6f));
            float surfY = _world.GetSurfaceYBelow(b.Pos.X, b.Pos.Y);
            Vector2 gPos = new(b.Pos.X, MathF.Min(surfY, SimulationWorld.GroundY - 2f));
            if (_texSoftRadialGlow != null)
                DrawVfxCentered(_texSoftRadialGlow, gPos + new Vector2(0f, -14f), 190f, 44f, false, new Color(1f, 0.84f, 0.22f, fade * 0.42f));
            if (_vfxFirePillar != null)
                DrawSpriteAnchoredBottom(_vfxFirePillar, gPos + new Vector2(0f, 4f), 88f * Math.Clamp(rise, 0.5f, 1.08f), 178f * rise, false, new Color(1.15f, 1.02f, 0.48f, fade * 0.92f));
            if (_vfxBossTotemSunOrb != null)
                DrawVfxCentered(_vfxBossTotemSunOrb, gPos + new Vector2(0f, -54f * rise), 64f, 64f, false, new Color(1f, 1f, 0.92f, fade * 0.90f), p * 6.5f);
            return true;
        }

        if (b.Kind == "boss_vine_erupt")
        {
            float fade = p < 0.68f ? 1f : (1f - (p - 0.68f) / 0.32f);
            float rise = EaseOutBack(Math.Min(1f, p * 3.4f));
            float surfY = _world.GetSurfaceYBelow(b.Pos.X, b.Pos.Y);
            Vector2 gPos = new(b.Pos.X, MathF.Min(surfY, SimulationWorld.GroundY - 2f));
            if (_texSoftRadialGlow != null)
                DrawVfxCentered(_texSoftRadialGlow, gPos + new Vector2(0f, -12f), 210f, 42f, false, new Color(0.56f, 0.28f, 0.88f, fade * 0.38f));
            if (_vfxEarthSpike != null)
            {
                for (int vi = -1; vi <= 1; vi++)
                {
                    float sc = vi == 0 ? 1.05f : 0.82f;
                    float hSp = 98f * sc * rise;
                    DrawVfxCentered(_vfxEarthSpike, gPos + new Vector2(vi * (38f + ease * 18f), -hSp * 0.45f), 68f * sc, hSp, vi < 0, new Color(0.58f, 0.92f, 0.56f, fade * 0.92f), vi * 0.22f);
                }
            }
            if (_vfxHeavySlash != null)
                DrawVfxCentered(_vfxHeavySlash, gPos + new Vector2(b.Facing * (24f + ease * 42f), -34f), 124f, 68f, b.Facing < 0, new Color(0.76f, 0.42f, 1.05f, fade * 0.84f));
            return true;
        }

        if (b.Kind == "boss_viper_rush")
        {
            float fade = p < 0.66f ? 1f : (1f - (p - 0.66f) / 0.34f);
            if (_texSoftRadialGlow != null)
                DrawVfxCentered(_texSoftRadialGlow, b.Pos, 176f, 54f, false, new Color(0.24f, 0.96f, 0.44f, fade * 0.38f));
            if (_vfxThrust != null)
                DrawVfxCentered(_vfxThrust, b.Pos + new Vector2(b.Facing * ease * 36f, 0f), 148f, 58f, b.Facing < 0, new Color(0.45f, 1.12f, 0.58f, fade * 0.88f));
            if (_vfxBossVenomFang != null)
                DrawVfxCentered(_vfxBossVenomFang, b.Pos + new Vector2(b.Facing * (18f + ease * 44f), -4f), 88f, 64f, b.Facing < 0, new Color(1f, 1f, 1f, fade * 0.95f));
            return true;
        }

        if (b.Kind == "boss_cudgel_spin")
        {
            float fade = p < 0.70f ? 1f : (1f - (p - 0.70f) / 0.30f);
            if (_texSoftRadialGlow != null)
                DrawVfxCentered(_texSoftRadialGlow, b.Pos, 188f, 68f, false, new Color(1f, 0.74f, 0.18f, fade * 0.40f));
            if (_vfxWhirlwind != null)
                DrawVfxCentered(_vfxWhirlwind, b.Pos, 152f + ease * 56f, 66f + ease * 14f, ((int)(p * 14f) & 1) == 0, new Color(1.15f, 0.86f, 0.28f, fade * 0.90f));
            if (_vfxHeavySlash != null)
            {
                DrawVfxCentered(_vfxHeavySlash, b.Pos + new Vector2(b.Facing * 26f, -8f), 118f, 78f, b.Facing < 0, new Color(1.15f, 0.78f, 0.24f, fade * 0.86f));
                DrawVfxCentered(_vfxHeavySlash, b.Pos + new Vector2(-b.Facing * 22f, 6f), 106f, 72f, b.Facing >= 0, new Color(1.12f, 0.52f, 0.22f, fade * 0.76f));
            }
            return true;
        }

        return false;
    }
}
