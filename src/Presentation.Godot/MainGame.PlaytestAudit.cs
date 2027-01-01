using System.IO;
using System.Linq;
using Godot;
using ShenbingLegend.Core.Simulation;

namespace ShenbingLegend.Presentation.Godot;

public partial class MainGame
{
    private bool _playtestAuditMode = false;
    private bool _bossFluidityAuditMode = false;
    private bool _bossGifRecordMode = false;
    private bool _swUltGifRecordMode = false;
    private bool _swFusionGifRecordMode = false;
    private bool _swSk123GifRecordMode = false;
    private bool _mgSk123GifRecordMode = false;
    private bool _mgS2S4GifRecordMode = false;
    private bool _mgBaseS4GifRecordMode = false;
    private bool _runAttackGifRecordMode = false;
    private bool _archerShowcaseGifRecordMode = false;
    private bool _useAuditP1Override = false;
    private InputFrame _auditP1Override = default;
    private int _playtestAuditTick = 0;
    private int _bossGifFrameIdx = 0;

    private void CheckInitPlaytestAudit()
    {
        if (System.Environment.GetEnvironmentVariable("SHENBING_PLAYTEST_AUDIT") == "1")
            _playtestAuditMode = true;
        if (System.Environment.GetEnvironmentVariable("SHENBING_BOSS_AUDIT") == "1")
            _bossFluidityAuditMode = true;
        if (System.Environment.GetEnvironmentVariable("SHENBING_BOSS_GIF_RECORD") == "1")
            _bossGifRecordMode = true;
        if (System.Environment.GetEnvironmentVariable("SHENBING_SW_ULT_GIF") == "1")
            _swUltGifRecordMode = true;
        if (System.Environment.GetEnvironmentVariable("SHENBING_SW_FUSION_GIF") == "1")
            _swFusionGifRecordMode = true;
        if (System.Environment.GetEnvironmentVariable("SHENBING_SW_SK123_GIF") == "1")
            _swSk123GifRecordMode = true;
        if (System.Environment.GetEnvironmentVariable("SHENBING_MG_SK123_GIF") == "1")
            _mgSk123GifRecordMode = true;
        if (System.Environment.GetEnvironmentVariable("SHENBING_MG_S2S4_GIF") == "1")
            _mgS2S4GifRecordMode = true;
        if (System.Environment.GetEnvironmentVariable("SHENBING_MG_BASE_S4_GIF") == "1")
            _mgBaseS4GifRecordMode = true;
        if (System.Environment.GetEnvironmentVariable("SHENBING_RUN_ATTACK_GIF") == "1")
            _runAttackGifRecordMode = true;
        if (System.Environment.GetEnvironmentVariable("SHENBING_ARCHER_SHOWCASE_GIF") == "1")
            _archerShowcaseGifRecordMode = true;
    }

    private void AuditClick(Vector2 canvasPos, MouseButton btn = MouseButton.Left, bool doubleClick = false)
    {
        var move = new InputEventMouseMotion { Position = canvasPos, GlobalPosition = canvasPos };
        _Input(move);
        var down = new InputEventMouseButton
        {
            Position = canvasPos,
            GlobalPosition = canvasPos,
            ButtonIndex = btn,
            Pressed = true,
            DoubleClick = doubleClick
        };
        _Input(down);
        var up = new InputEventMouseButton
        {
            Position = canvasPos,
            GlobalPosition = canvasPos,
            ButtonIndex = btn,
            Pressed = false
        };
        _Input(up);
    }

    private bool TickPlaytestAuditIfActive()
    {
        if (_archerShowcaseGifRecordMode)
            return TickArcherShowcaseGifRecorder();
        if (_runAttackGifRecordMode)
            return TickRunAttackGifRecorder();
        if (_mgBaseS4GifRecordMode)
            return TickMageBaseSkill4FireballGifRecorder();
        if (_mgS2S4GifRecordMode)
            return TickMageSkills2And4OverhaulGifRecorder();
        if (_mgSk123GifRecordMode)
            return TickMageSkills123FusionGifRecorder();
        if (_swSk123GifRecordMode)
            return TickSwordsmanSkills123FusionGifRecorder();
        if (_swFusionGifRecordMode)
            return TickSwordsmanFusionUltGifRecorder();
        if (_swUltGifRecordMode)
            return TickSwordsmanUltGifRecorder();
        if (_bossGifRecordMode)
            return TickBossLiveGifRecorder();
        if (_bossFluidityAuditMode)
            return TickBossFluidityVisualAudit();
        if (!_playtestAuditMode) return false;
        _playtestAuditTick++;
        string outDir = System.Environment.GetEnvironmentVariable("SHENBING_AUDIT_DIR") ?? "/tmp/verify_keybind_swap";
        Directory.CreateDirectory(outDir);

        if (_playtestAuditTick == 2)
        {
            int pass = 0, fail = 0;
            void Check(string name, bool cond, string detail = "")
            {
                if (cond) { pass++; GD.Print($"[UI_HITBOX_AUDIT][PASS] {name} {detail}"); }
                else      { fail++; GD.Print($"[UI_HITBOX_AUDIT][FAIL] {name} {detail}"); }
            }

            var freshRouter = new InputRouter();
            Check("00a_P1DefaultNumpadArrows",
                freshRouter.GetKey("p1_left") == Key.Left &&
                freshRouter.GetKey("p1_attack") == Key.Kp1 &&
                freshRouter.GetKey("p1_jump") == Key.Kp2 &&
                freshRouter.GetKey("p1_sk1") == Key.Kp4);

            Check("00b_P2DefaultWasdJkl",
                freshRouter.GetKey("p2_left") == Key.A &&
                freshRouter.GetKey("p2_attack") == Key.J &&
                freshRouter.GetKey("p2_jump") == Key.K &&
                freshRouter.GetKey("p2_sk1") == Key.Key1);

            GD.Print($"[UI_HITBOX_AUDIT_PART1] PASS={pass} FAIL={fail}");
            GetTree().Quit(0);
        }
        return true;
    }

    private bool TickBossLiveGifRecorder()
    {
        _playtestAuditTick++;
        string frameDir = System.Environment.GetEnvironmentVariable("SHENBING_GIF_FRAME_DIR") ?? "/tmp/boss_gif_frames";
        if (_playtestAuditTick == 1)
        {
            Directory.CreateDirectory(frameDir);
            _coopMode = false;
            _selectedClass = PlayerClass.Swordsman;
            StartNewGame(forcedSlot: 1);
            _onboardingHintDismissed = true;
            _toastTicks = 0;
            _bossPhase2BannerTicks = 0;
        }

        // Act 1 (Ticks 2..205): Ch.12 软云坡 — 精英软云石魔 Walking Stride -> Colossal Runic Megaboulder + Twin Sky-Crashing Crag Meteors -> Close Slam + Cascading Rock Spires!
        if (_playtestAuditTick == 2)
        {
            _world.LoadChapter(12);
            _world.Enemies.Clear();
            _world.Projectiles.Clear();
            _world.Meteors.Clear();
            _world.EarthSpikes.Clear();
            _world.Loots.Clear();
            _bursts.Clear();
            _particles.Clear();
            _floats.Clear();
            _bossAnimStates.Clear();
            _toastTicks = 0;
            _bossPhase2BannerTicks = 0;

            var p1 = _world.Players[0];
            p1.Level = 18;
            _world.RecalcAllPlayerVitals();
            p1.MaxHp = 99999f;
            p1.Hp = 99999f;
            p1.Pos = new Vec2(330f, SimulationWorld.GroundY - p1.Height);
            p1.Facing = 1;
            _camX = 0f;

            var sg = _world.SpawnEnemy("精英软云石魔", 820f, 4800f, true, BossKind.StoneGolem, MobVisualKind.Golem);
            sg.Pos = new Vec2(820f, SimulationWorld.GroundY - sg.Height);
            sg.Facing = -1;
            sg.BossPhase = 2;
            sg.Hp = sg.MaxHp * 0.46f;
            sg.BossSkillCdTicks = 24; // Walk 24 ticks with heavy titan stride & dust first, then cast Ranged Megaboulder + Twin Crag Rockfalls!
            sg.AttackCooldownTicks = 999;
        }
        else if (_playtestAuditTick == 108)
        {
            // Bring hero into close range so Stone Golem seamlessly chains into his Grounded 30-tick Dual-Fist Quake Slam + Bilateral Cascading Spires!
            var p1 = _world.Players[0];
            var sg = _world.Enemies.FirstOrDefault(e => e.IsBoss);
            if (sg != null)
            {
                p1.Pos = new Vec2(sg.Pos.X - 135f, SimulationWorld.GroundY - p1.Height);
                p1.Vel = default;
                p1.Facing = 1;
                sg.BossPostCastHoldTicks = 0;
                sg.BossSkillCdTicks = 2;
            }
        }
        // Act 2 (Ticks 206..375): Forest Swamp — 壮壮兔 Bounding Stride + Giant Spinning Spiked Carrot War-Clubs & 腹地红眼蛇 Coiled Neck Anticipation + Twin-Fang Venom Waves!
        else if (_playtestAuditTick == 206)
        {
            _world.LoadChapter(6);
            _world.Enemies.Clear();
            _world.Projectiles.Clear();
            _world.Meteors.Clear();
            _world.EarthSpikes.Clear();
            _world.PoisonClouds.Clear();
            _world.Loots.Clear();
            _bursts.Clear();
            _particles.Clear();
            _floats.Clear();
            _bossAnimStates.Clear();
            _toastTicks = 0;
            _bossPhase2BannerTicks = 0;
            _camX = 0f;

            var p1 = _world.Players[0];
            p1.MaxHp = 99999f;
            p1.Hp = 99999f;
            p1.Pos = new Vec2(210f, SimulationWorld.GroundY - p1.Height);
            p1.Vel = default;
            p1.Facing = 1;

            var rabbit = _world.SpawnEnemy("壮壮兔", 650f, 3600f, true, BossKind.StrongRabbit, MobVisualKind.Rabbit);
            rabbit.Pos = new Vec2(650f, SimulationWorld.GroundY - rabbit.Height);
            rabbit.Facing = -1;
            rabbit.BossPhase = 2;
            rabbit.Hp = rabbit.MaxHp * 0.48f;
            rabbit.BossSkillCdTicks = 18;
            rabbit.AttackCooldownTicks = 999;

            var snake = _world.SpawnEnemy("腹地红眼蛇", 960f, 4200f, true, BossKind.RedEyeSnake, MobVisualKind.Snake);
            snake.Pos = new Vec2(960f, SimulationWorld.GroundY - snake.Height);
            snake.Facing = -1;
            snake.BossPhase = 2;
            snake.Hp = snake.MaxHp * 0.45f;
            snake.BossSkillCdTicks = 48;
            snake.AttackCooldownTicks = 999;
        }
        // Act 3 (Ticks 376..544): Elemental Castle — 黑暗刺客 Shadow-Lock Blink + Phantom Cross-Chakrams & 元素领主 Sky-Splitting Abyssal Meteors + Glacial Frost-Nova Orbs!
        else if (_playtestAuditTick == 376)
        {
            _world.LoadChapter(11);
            _world.Enemies.Clear();
            _world.Projectiles.Clear();
            _world.Meteors.Clear();
            _world.EarthSpikes.Clear();
            _world.PoisonClouds.Clear();
            _world.Loots.Clear();
            _bursts.Clear();
            _particles.Clear();
            _floats.Clear();
            _bossAnimStates.Clear();
            _toastTicks = 0;
            _bossPhase2BannerTicks = 0;
            _camX = 0f;

            var p1 = _world.Players[0];
            p1.MaxHp = 99999f;
            p1.Hp = 99999f;
            p1.Pos = new Vec2(330f, SimulationWorld.GroundY - p1.Height);
            p1.Vel = default;
            p1.Facing = 1;

            var da = _world.SpawnEnemy("黑暗刺客", 740f, 5200f, true, BossKind.DarkAssassin, MobVisualKind.Shadow);
            da.Pos = new Vec2(740f, SimulationWorld.GroundY - da.Height);
            da.Facing = -1;
            da.BossPhase = 2;
            da.Hp = da.MaxHp * 0.44f;
            da.BossSkillCdTicks = 12;
            da.AttackCooldownTicks = 999;

            var el = _world.SpawnEnemy("元素领主", 980f, 6800f, true, BossKind.ElementalLord, MobVisualKind.Elemental);
            el.Pos = new Vec2(980f, SimulationWorld.GroundY - el.Height);
            el.Facing = -1;
            el.BossPhase = 2;
            el.Hp = el.MaxHp * 0.42f;
            el.BossLastSkillIdx = 0;
            el.BossSkillCdTicks = 24;
            el.AttackCooldownTicks = 999;
        }
        else if (_playtestAuditTick == 448)
        {
            // Trigger Elemental Lord's Glacial Frost-Nova Sphere volley right after his 3-Meteor Cataclysm!
            var el = _world.Enemies.FirstOrDefault(e => e.IsBoss && e.BossKind == BossKind.ElementalLord);
            if (el != null)
            {
                el.BossPostCastHoldTicks = 0;
                el.BossCastWindupTicks = 18;
                el.BossCastWindupMaxTicks = 18;
                el.BossPendingSkillCode = 92;
                el.BossSkillCdTicks = 120;
            }
        }

        // Keep camera locked cleanly at 0 so the entire 1280x720 arena stage stays framed steady!
        _world.CameraX = 0f;
        _camX = 0f;
        _prevCamX = 0f;
        _toastTicks = 0;
        _bossPhase2BannerTicks = 0;
        if (_world.Players.Count > 0)
        {
            _world.Players[0].Hp = _world.Players[0].MaxHp;
        }

        // Capture every 2 physics ticks (30 FPS real-time!) starting from tick 4 (after first rendered frame)
        if (_playtestAuditTick >= 4 && (_playtestAuditTick % 2 == 0))
        {
            string fPath = Path.Combine(frameDir, $"frame_{_bossGifFrameIdx:D4}.png");
            GetViewport().GetTexture().GetImage().SavePng(fPath);
            _bossGifFrameIdx++;
        }

        if (_playtestAuditTick >= 544)
        {
            GD.Print($"[BOSS_GIF_RECORD] Completed {_bossGifFrameIdx} frames @ 30fps.");
            GetTree().Quit(0);
            return true;
        }

        // Return false so MainGame._PhysicsProcess executes 100% of real live simulation, bursts, particles, shake & draw!
        return false;
    }

    private readonly System.Collections.Generic.HashSet<int> _walkUnderFireObservedFrames = new();

    private bool TickBossFluidityVisualAudit()
    {
        _playtestAuditTick++;
        string outDir = System.Environment.GetEnvironmentVariable("SHENBING_AUDIT_DIR") ?? "/tmp/verify_9boss_audit";
        Directory.CreateDirectory(outDir);

        if (_playtestAuditTick == 1)
        {
            _coopMode = false;
            _selectedClass = PlayerClass.Swordsman;
            StartNewGame(forcedSlot: 1);
            _onboardingHintDismissed = true;
            _toastTicks = 0;
            _bossPhase2BannerTicks = 0;
        }

        void SetupStage(int ch, float playerX, float playerY = -1f)
        {
            _world.LoadChapter(ch);
            _world.Enemies.Clear();
            _world.Projectiles.Clear();
            _world.Meteors.Clear();
            _world.EarthSpikes.Clear();
            _world.PoisonClouds.Clear();
            _world.Loots.Clear();
            _bursts.Clear();
            _particles.Clear();
            _floats.Clear();
            _bossAnimStates.Clear();
            _toastTicks = 0;
            _bossPhase2BannerTicks = 0;
            var p = _world.Players[0];
            p.MaxHp = 99999f; p.Hp = 99999f;
            p.Vel = default;
            p.Pos = new Vec2(playerX, (playerY > 0f ? playerY : SimulationWorld.GroundY) - p.Height);
            p.Facing = 1;
        }

        // 9-Boss Live Action & Stride Audit Timeline (50 ticks per Boss -> captures peak skill frame!)
        switch (_playtestAuditTick)
        {
            case 2: // 1. MushroomKing (Ch.1): Walking under continuous hits (ticks 2..28) -> Parabolic 3-Spore Royal Fan (ticks 29..52)!
                SetupStage(1, 260f);
                var b1 = _world.SpawnEnemy("蘑菇王", 760f, 3600f, true, BossKind.MushroomKing, MobVisualKind.Mushroom);
                b1.Pos = new Vec2(760f, SimulationWorld.GroundY - b1.Height);
                b1.BossPhase = 2; b1.BossSkillCdTicks = 26; b1.AttackCooldownTicks = 999;
                break;

            case 54: // 2. StrongRabbit (Ch.2): Agile Vault + Twin Spinning Spiked Carrot War-Clubs!
                SetupStage(2, 260f);
                var b2 = _world.SpawnEnemy("壮壮兔", 720f, 3600f, true, BossKind.StrongRabbit, MobVisualKind.Rabbit);
                b2.Pos = new Vec2(720f, SimulationWorld.GroundY - b2.Height);
                b2.BossPhase = 2; b2.BossSkillCdTicks = 2; b2.AttackCooldownTicks = 999;
                break;

            case 84: // 3. BaDaLu (Ch.4): Totem Heal Staff Aura + Elevated Sun-Totem Spheres!
                SetupStage(4, 300f);
                var b3 = _world.SpawnEnemy("吧嗒路", 720f, 3800f, true, BossKind.BaDaLu, MobVisualKind.Treant);
                b3.Pos = new Vec2(720f, SimulationWorld.GroundY - b3.Height);
                b3.BossPhase = 2; b3.Hp = b3.MaxHp * 0.45f;
                b3.BossLastSkillIdx = 1; // Trigger Sun-Totem Sphere volley first, then we also spawn a channeling clone or check!
                b3.BossSkillCdTicks = 2; b3.AttackCooldownTicks = 999;
                break;

            case 114: // 4. TreantKing (Ch.5): Claw-Locked Growing Abyssal Sphere -> Wide-Fan Twin Launch!
                SetupStage(5, 280f);
                var b4 = _world.SpawnEnemy("树妖王", 760f, 4200f, true, BossKind.TreantKing, MobVisualKind.Treant);
                b4.Pos = new Vec2(760f, SimulationWorld.GroundY - b4.Height);
                b4.BossPhase = 2; b4.BossSkillCdTicks = 2; b4.AttackCooldownTicks = 999;
                break;

            case 146: // 5. RedEyeSnake (Ch.6): Bubbling Poison Mist + Long-Range Twin-Fang Venom Crescent Wave!
                SetupStage(6, 240f);
                var b5 = _world.SpawnEnemy("腹地红眼蛇", 820f, 4200f, true, BossKind.RedEyeSnake, MobVisualKind.Snake);
                b5.Pos = new Vec2(820f, SimulationWorld.GroundY - b5.Height);
                b5.BossPhase = 2; b5.BossSkillCdTicks = 2; b5.AttackCooldownTicks = 999;
                break;

            case 182: // 6. MonkeyKing (Ch.7): Active Vaulting Golden-Cudgel Lunge-Smash (Frame 3 + Slash Arc)!
                SetupStage(7, 460f);
                var b6 = _world.SpawnEnemy("猴精壮壮", 720f, 4600f, true, BossKind.MonkeyKing, MobVisualKind.Monkey);
                b6.Pos = new Vec2(720f, SimulationWorld.GroundY - b6.Height);
                b6.BossPhase = 2; b6.BossEnrageTicks = 300; b6.BossEnragedOnce = true;
                b6.BossSkillCdTicks = 2; b6.AttackCooldownTicks = 999;
                break;

            case 214: // 7. StoneGolem (Ch.12): Runic Megaboulder + Twin Sky-Crashing Crag Meteors!
                SetupStage(12, 310f);
                var b7 = _world.SpawnEnemy("精英软云石魔", 800f, 5200f, true, BossKind.StoneGolem, MobVisualKind.Golem);
                b7.Pos = new Vec2(800f, SimulationWorld.GroundY - b7.Height);
                b7.BossPhase = 2; b7.BossSkillCdTicks = 2; b7.AttackCooldownTicks = 999;
                break;

            case 248: // 8. DarkAssassin (Ch.10): Wide-Fan 3-Blade Phantom Cross-Chakrams!
                SetupStage(10, 520f);
                var b8 = _world.SpawnEnemy("黑暗刺客", 690f, 5200f, true, BossKind.DarkAssassin, MobVisualKind.Shadow);
                b8.Pos = new Vec2(690f, SimulationWorld.GroundY - b8.Height);
                b8.BossPhase = 2; b8.BossSkillCdTicks = 2; b8.AttackCooldownTicks = 999;
                break;

            case 280: // 9. ElementalLord (Ch.11): 3-Meteor Abyssal Cataclysm + Twin Glacial Frost-Nova Orbs!
                SetupStage(11, 320f);
                var b9 = _world.SpawnEnemy("元素领主", 860f, 6800f, true, BossKind.ElementalLord, MobVisualKind.Elemental);
                b9.Pos = new Vec2(860f, SimulationWorld.GroundY - b9.Height);
                b9.BossPhase = 2; b9.BossLastSkillIdx = 0; b9.BossSkillCdTicks = 2; b9.AttackCooldownTicks = 999;
                break;

            case 304:
                var el9 = _world.Enemies.FirstOrDefault(e => e.IsBoss && e.BossKind == BossKind.ElementalLord);
                if (el9 != null)
                {
                    el9.BossPostCastHoldTicks = 0;
                    el9.BossCastWindupTicks = 2;
                    el9.BossCastWindupMaxTicks = 18;
                    el9.BossPendingSkillCode = 92;
                }
                break;
        }

        // During ticks 3..26 (MushroomKing walking with unbroken SuperArmor), simulate continuous multi-hit HurtRecoilTicks=14 every 4 ticks
        // and verify ActiveFrame cycles cleanly across 0 and 1 instead of locking onto hurtFrameIdx (4)!
        if (_playtestAuditTick >= 3 && _playtestAuditTick <= 26)
        {
            var mk = _world.Enemies.FirstOrDefault(e => e.IsBoss);
            if (mk != null)
            {
                if (_playtestAuditTick % 4 == 0)
                {
                    mk.HurtRecoilTicks = 14;
                    mk.HitFlashTicks = 3;
                }
                if (_bossAnimStates.TryGetValue(mk.Id, out var animSt))
                    _walkUnderFireObservedFrames.Add(animSt.ActiveFrame);
            }
        }

        _world.CameraX = 0f;
        _camX = 0f;
        _prevCamX = 0f;
        _toastTicks = 0;
        _bossPhase2BannerTicks = 0;

        (int captureTick, string shotName)[] shots =
        {
            (51,  "01_mushroom_king.png"),
            (80,  "02_strong_rabbit.png"),
            (110, "03_badalu.png"),
            (143, "04_treant_king.png"),
            (179, "05_red_eye_snake.png"),
            (211, "06_monkey_king.png"),
            (244, "07_stone_golem.png"),
            (277, "08_dark_assassin.png"),
            (315, "09_elemental_lord.png"),
        };
        foreach (var (ct, sName) in shots)
        {
            if (_playtestAuditTick == ct)
                GetViewport().GetTexture().GetImage().SavePng(Path.Combine(outDir, sName));
        }

        if (_playtestAuditTick >= 318)
        {
            bool cycledWalk = _walkUnderFireObservedFrames.Count >= 2 && !_walkUnderFireObservedFrames.Contains(9);
            GD.Print($"[9BOSS_AUDIT] SuperArmorWalkUnderFire_Frames=[{string.Join(",", _walkUnderFireObservedFrames)}] PASS={cycledWalk}");
            GetTree().Quit(cycledWalk ? 0 : 1);
            return true;
        }

        return false;
    }

    private bool TickSwordsmanUltGifRecorder()
    {
        _playtestAuditTick++;
        string frameDir = System.Environment.GetEnvironmentVariable("SHENBING_GIF_FRAME_DIR") ?? "/tmp/sw_ult_gif_frames";
        _useAuditP1Override = true;
        _auditP1Override = default;

        if (_playtestAuditTick == 1)
        {
            Directory.CreateDirectory(frameDir);
            _coopMode = false;
            _selectedClass = PlayerClass.Swordsman;
            StartNewGame(forcedSlot: 1);
            _onboardingHintDismissed = true;
            _toastTicks = 0;
            _bossPhase2BannerTicks = 0;

            var p1 = _world.Players[0];
            p1.Level = 22;
            p1.SkillLevels[3] = 5;
            p1.SkillPoints = 0;
            var gs = EquipmentCatalog.CreateWeapon(WeaponCategory.Greatsword, Rarity.Legend, 18, addAffixes: false);
            _world.SharedInventory.Add(gs);
            _world.EquipFromSharedBag(0, gs.Uuid, EquipSlot.Weapon, false);
            _world.RecalcAllPlayerVitals();
            p1.MaxHp = 99999f; p1.Hp = 99999f;
            p1.MaxMp = 9999f;  p1.Mp = 9999f;
        }

        // Act 1 (Ticks 2..112): Sunlit Meadow — Ground Cast Low Power-Vault (right under floating platform without snagging!) + 5 Cascading Molten-Gold Sword-Qi Pillars!
        if (_playtestAuditTick == 2)
        {
            _world.LoadChapter(1);
            _world.Enemies.Clear();
            _world.Projectiles.Clear();
            _world.SwordQiPillars.Clear();
            _world.Loots.Clear();
            _bursts.Clear(); _particles.Clear(); _floats.Clear(); _ghosts.Clear();
            _world.OneWayPlatforms.Clear();
            _world.OneWayPlatforms.Add(new Rect2D(250f, 412f, 230f, 14f));
            _world.OneWayPlatforms.Add(new Rect2D(770f, 385f, 250f, 14f));

            var p1 = _world.Players[0];
            p1.Pos = new Vec2(205f, SimulationWorld.GroundY - p1.Height);
            p1.Vel = default; p1.OnGround = true; p1.Facing = 1;
            p1.SkillCooldowns[3] = 0; p1.Mp = p1.MaxMp;

            var m1 = _world.SpawnEnemy("橙蘑菇", 390f, 9000f, false, BossKind.None, MobVisualKind.Mushroom);
            var m2 = _world.SpawnEnemy("狂暴野兔", 475f, 9000f, false, BossKind.None, MobVisualKind.Rabbit);
            var m3 = _world.SpawnEnemy("树精卫士", 565f, 9500f, false, BossKind.None, MobVisualKind.Treant);
            var b1 = _world.SpawnEnemy("蘑菇王", 680f, 22000f, true, BossKind.MushroomKing, MobVisualKind.Mushroom);
            m1.AttackCooldownTicks = 999; m2.AttackCooldownTicks = 999; m3.AttackCooldownTicks = 999;
            b1.BossSkillCdTicks = 999; b1.AttackCooldownTicks = 999;
        }
        else if (_playtestAuditTick >= 6 && _playtestAuditTick <= 16)
        {
            _auditP1Override = new InputFrame { MoveX = 1, SprintHeld = true };
        }
        else if (_playtestAuditTick == 17)
        {
            _world.Players[0].SkillCooldowns[3] = 0;
            _world.Players[0].Mp = _world.Players[0].MaxMp;
            _auditP1Override = new InputFrame { SkillSlotPressed = 4 };
        }

        // Act 2 (Ticks 114..234): Totem Canyon — Double-Jump Above Floating Platform -> Aerial Cast Lands ON Platform -> Pillars Erupt Across Platform & Cascade Down Onto Ground!
        else if (_playtestAuditTick == 114)
        {
            _world.LoadChapter(10);
            _world.Enemies.Clear();
            _world.Projectiles.Clear();
            _world.SwordQiPillars.Clear();
            _world.Loots.Clear();
            _bursts.Clear(); _particles.Clear(); _floats.Clear(); _ghosts.Clear();
            _world.OneWayPlatforms.Clear();
            _world.OneWayPlatforms.Add(new Rect2D(260f, 422f, 270f, 14f));
            _world.OneWayPlatforms.Add(new Rect2D(760f, 396f, 250f, 14f));

            var p1 = _world.Players[0];
            p1.Pos = new Vec2(250f, SimulationWorld.GroundY - p1.Height);
            p1.Vel = default; p1.OnGround = true; p1.Facing = 1;
            p1.SkillCooldowns[3] = 0; p1.Mp = p1.MaxMp;

            var pm1 = _world.SpawnEnemy("暗影伏兵", 405f, 9500f, false, BossKind.None, MobVisualKind.Shadow);
            pm1.Pos = new Vec2(405f, 422f - pm1.Height); pm1.AttackCooldownTicks = 999;
            var pm2 = _world.SpawnEnemy("暗影猎手", 475f, 9500f, false, BossKind.None, MobVisualKind.Shadow);
            pm2.Pos = new Vec2(475f, 422f - pm2.Height); pm2.AttackCooldownTicks = 999;

            var gm1 = _world.SpawnEnemy("荒原妖猴", 585f, 9800f, false, BossKind.None, MobVisualKind.Monkey);
            gm1.Pos = new Vec2(585f, SimulationWorld.GroundY - gm1.Height); gm1.AttackCooldownTicks = 999;
            var gm2 = _world.SpawnEnemy("巨岩守卫", 675f, 10500f, false, BossKind.None, MobVisualKind.Golem);
            gm2.Pos = new Vec2(675f, SimulationWorld.GroundY - gm2.Height); gm2.AttackCooldownTicks = 999;
        }
        else if (_playtestAuditTick == 120)
        {
            _auditP1Override = new InputFrame { MoveX = 1, JumpPressed = true, JumpHeld = true };
        }
        else if (_playtestAuditTick > 120 && _playtestAuditTick < 134)
        {
            _auditP1Override = new InputFrame { MoveX = 1, JumpHeld = true };
        }
        else if (_playtestAuditTick == 134)
        {
            _auditP1Override = new InputFrame { MoveX = 1, JumpPressed = true, JumpHeld = true };
        }
        else if (_playtestAuditTick > 134 && _playtestAuditTick < 146)
        {
            _auditP1Override = new InputFrame { MoveX = 1, JumpHeld = true };
        }
        else if (_playtestAuditTick == 146)
        {
            _world.Players[0].SkillCooldowns[3] = 0;
            _world.Players[0].Mp = _world.Players[0].MaxMp;
            _auditP1Override = new InputFrame { SkillSlotPressed = 4 };
        }

        // Act 3 (Ticks 236..342): Cathedral Boss Duel — Heavy Multi-Pillar Cleave Shattering Stone Golem Boss Poise (霸体击破!)
        else if (_playtestAuditTick == 236)
        {
            _world.LoadChapter(12);
            _world.Enemies.Clear();
            _world.Projectiles.Clear();
            _world.SwordQiPillars.Clear();
            _world.Loots.Clear();
            _bursts.Clear(); _particles.Clear(); _floats.Clear(); _ghosts.Clear();

            var p1 = _world.Players[0];
            p1.Pos = new Vec2(335f, SimulationWorld.GroundY - p1.Height);
            p1.Vel = default; p1.OnGround = true; p1.Facing = 1;
            p1.SkillCooldowns[3] = 0; p1.Mp = p1.MaxMp;

            var sg = _world.SpawnEnemy("精英软云石魔", 510f, 24000f, true, BossKind.StoneGolem, MobVisualKind.Golem);
            sg.Pos = new Vec2(510f, SimulationWorld.GroundY - sg.Height);
            sg.Facing = -1;
            sg.BossPoise = 65f;
            sg.BossSkillCdTicks = 999; sg.AttackCooldownTicks = 999;

            var add1 = _world.SpawnEnemy("元素魔灵", 675f, 9500f, false, BossKind.None, MobVisualKind.Elemental);
            add1.AttackCooldownTicks = 999;
        }
        else if (_playtestAuditTick == 246)
        {
            _world.Players[0].SkillCooldowns[3] = 0;
            _world.Players[0].Mp = _world.Players[0].MaxMp;
            _auditP1Override = new InputFrame { SkillSlotPressed = 4 };
        }

        _world.CameraX = 0f;
        _camX = 0f;
        _prevCamX = 0f;
        _toastTicks = 0;
        _bossPhase2BannerTicks = 0;
        if (_world.Players.Count > 0)
        {
            _world.Players[0].Hp = _world.Players[0].MaxHp;
            _world.Players[0].Mp = _world.Players[0].MaxMp;
        }

        foreach (var em in _world.Enemies)
        {
            if (em.HitstunTicks <= 0 && em.ArmorBreakTicks <= 0)
                em.Vel.X = 0f;
            em.MobRangedCdTicks = 999;
            em.AttackCooldownTicks = 999;
            if (em.IsBoss) em.BossSkillCdTicks = 999;
        }

        if (_playtestAuditTick >= 4 && (_playtestAuditTick % 2 == 0))
        {
            string fPath = Path.Combine(frameDir, $"frame_{_bossGifFrameIdx:D4}.png");
            GetViewport().GetTexture().GetImage().SavePng(fPath);
            _bossGifFrameIdx++;
        }

        if (_playtestAuditTick >= 342)
        {
            GD.Print($"[SW_ULT_GIF] Completed {_bossGifFrameIdx} frames @ 30fps.");
            GetTree().Quit(0);
            return true;
        }

        return false;
    }

    private bool TickSwordsmanFusionUltGifRecorder()
    {
        _playtestAuditTick++;
        string frameDir = System.Environment.GetEnvironmentVariable("SHENBING_GIF_FRAME_DIR") ?? "/tmp/sw_fusion_gif_frames";
        _useAuditP1Override = true;
        _auditP1Override = default;

        if (_playtestAuditTick == 1)
        {
            Directory.CreateDirectory(frameDir);
            _coopMode = false;
            _selectedClass = PlayerClass.Swordsman;
            StartNewGame(forcedSlot: 1);
            _onboardingHintDismissed = true;
            _toastTicks = 0;
            _bossPhase2BannerTicks = 0;

            var p1 = _world.Players[0];
            p1.Level = 25;
            p1.SkillLevels = new[] { 5, 5, 5, 5 };
            p1.SkillPoints = 0;
            var gs = EquipmentCatalog.CreateWeapon(WeaponCategory.Greatsword, Rarity.Legend, 22, addAffixes: false);
            _world.SharedInventory.Add(gs);
            _world.EquipFromSharedBag(0, gs.Uuid, EquipSlot.Weapon, false);
            _world.TryUnlockSharedSpirit("frost_dragon", emitBanner: false);
            _world.TryUnlockSharedSpirit("flame_tiger", emitBanner: false);
            foreach (var sp in _world.SharedOwnedSpirits)
            {
                sp.Level = 28; sp.Stage = 3; sp.StarLevel = 3;
                PetCatalog.SyncEvolutionIdentity(sp);
            }
            _world.RecalcAllPlayerVitals();
            p1.MaxHp = 99999f; p1.Hp = 99999f;
            p1.MaxMp = 9999f;  p1.Mp = 9999f;
        }

        // Act 1 (Ticks 2..132): 天穹冰霜龙皇化铠 — Frost Heavy Slash -> 凛冬龙皇裂地斩 (Ice-Wyvern Winged Glacial Greatsword + 6 Glacial Ice-Crystal Pillars + Mass Freeze!)
        if (_playtestAuditTick == 2)
        {
            _world.LoadChapter(6);
            _world.Enemies.Clear();
            _world.Projectiles.Clear();
            _world.SwordQiPillars.Clear();
            _world.Loots.Clear();
            _bursts.Clear(); _particles.Clear(); _floats.Clear(); _ghosts.Clear();

            var p1 = _world.Players[0];
            var drg = _world.SharedOwnedSpirits.First(x => x.LineId == "frost_dragon");
            _world.DeploySharedSpirit(0, drg.Id);
            p1.FusionCastTicks = 0;
            p1.FusionActiveTicks = 1100;
            p1.FusionPetLineId = "frost_dragon";
            p1.FusionEvoForm = 4;
            p1.FusionStarLevel = 3;
            p1.JumpsLeft = 3;
            p1.Pos = new Vec2(165f, SimulationWorld.GroundY - p1.Height);
            p1.Vel = default; p1.OnGround = true; p1.Facing = 1;
            for (int si = 0; si < 4; si++) p1.SkillCooldowns[si] = 0;

            var m1 = _world.SpawnEnemy("毒藤猎手", 320f, 18000f, false, BossKind.None, MobVisualKind.Snake);
            var m2 = _world.SpawnEnemy("沼泽狂猴", 425f, 18000f, false, BossKind.None, MobVisualKind.Monkey);
            var m3 = _world.SpawnEnemy("古林树魔", 535f, 18000f, false, BossKind.None, MobVisualKind.Treant);
            var m4 = _world.SpawnEnemy("暗影死士", 645f, 18000f, false, BossKind.None, MobVisualKind.Shadow);
            var b1 = _world.SpawnEnemy("腹地红眼蛇", 755f, 36000f, true, BossKind.RedEyeSnake, MobVisualKind.Snake);
            b1.BossPoise = 66f;
        }
        else if (_playtestAuditTick == 10)
        {
            // Quick Frost-Dragon Heavy Slash opener!
            _auditP1Override = new InputFrame { SkillSlotPressed = 1 };
        }
        else if (_playtestAuditTick >= 18 && _playtestAuditTick <= 25)
        {
            _auditP1Override = new InputFrame { MoveX = 1, SprintHeld = true };
        }
        else if (_playtestAuditTick == 26)
        {
            _world.Players[0].SkillCooldowns[3] = 0;
            _auditP1Override = new InputFrame { SkillSlotPressed = 4 };
        }

        // Act 2 (Ticks 134..266): 焚天炎皇虎化铠 — Crimson Firestorm Thrust -> 焚天虎皇裂地斩 (Roaring Tiger-Claw Crimson Greatsword + 6 Scarlet Inferno Sword Pillars + 3-Stack Tiger Burn!)
        else if (_playtestAuditTick == 134)
        {
            _world.LoadChapter(11);
            _world.Enemies.Clear();
            _world.Projectiles.Clear();
            _world.SwordQiPillars.Clear();
            _world.Loots.Clear();
            _bursts.Clear(); _particles.Clear(); _floats.Clear(); _ghosts.Clear();

            var p1 = _world.Players[0];
            var tig = _world.SharedOwnedSpirits.First(x => x.LineId == "flame_tiger");
            _world.DeploySharedSpirit(0, tig.Id);
            p1.FusionCastTicks = 0;
            p1.FusionActiveTicks = 1100;
            p1.FusionPetLineId = "flame_tiger";
            p1.FusionEvoForm = 4;
            p1.FusionStarLevel = 3;
            p1.Pos = new Vec2(160f, SimulationWorld.GroundY - p1.Height);
            p1.Vel = default; p1.OnGround = true; p1.Facing = 1;
            for (int si = 0; si < 4; si++) p1.SkillCooldowns[si] = 0;

            var t1 = _world.SpawnEnemy("暗影禁卫", 365f, 19000f, false, BossKind.None, MobVisualKind.Shadow);
            var t2 = _world.SpawnEnemy("奥术魔灵", 470f, 19000f, false, BossKind.None, MobVisualKind.Elemental);
            var t3 = _world.SpawnEnemy("圣殿巨像", 580f, 20000f, false, BossKind.None, MobVisualKind.Golem);
            var tb = _world.SpawnEnemy("元素领主", 710f, 42000f, true, BossKind.ElementalLord, MobVisualKind.Elemental);
            tb.BossPoise = 66f;
        }
        else if (_playtestAuditTick == 142)
        {
            // Quick Blazing Heavy Slash opener!
            _auditP1Override = new InputFrame { SkillSlotPressed = 1 };
        }
        else if (_playtestAuditTick >= 150 && _playtestAuditTick <= 157)
        {
            _auditP1Override = new InputFrame { MoveX = 1, SprintHeld = true };
        }
        else if (_playtestAuditTick == 158)
        {
            _world.Players[0].SkillCooldowns[3] = 0;
            _auditP1Override = new InputFrame { SkillSlotPressed = 4 };
        }

        _world.CameraX = 0f;
        _camX = 0f;
        _prevCamX = 0f;
        _toastTicks = 0;
        _bossPhase2BannerTicks = 0;
        if (_world.Players.Count > 0)
        {
            _world.Players[0].Hp = _world.Players[0].MaxHp;
            _world.Players[0].Mp = _world.Players[0].MaxMp;
        }

        foreach (var em in _world.Enemies)
        {
            if (em.HitstunTicks <= 0 && em.ArmorBreakTicks <= 0)
                em.Vel.X = 0f;
            em.MobRangedCdTicks = 999;
            em.AttackCooldownTicks = 999;
            if (em.IsBoss) em.BossSkillCdTicks = 999;
        }

        if (_playtestAuditTick >= 4 && (_playtestAuditTick % 2 == 0))
        {
            string fPath = Path.Combine(frameDir, $"frame_{_bossGifFrameIdx:D4}.png");
            GetViewport().GetTexture().GetImage().SavePng(fPath);
            _bossGifFrameIdx++;
        }

        if (_playtestAuditTick >= 266)
        {
            GD.Print($"[SW_FUSION_GIF] Completed {_bossGifFrameIdx} frames @ 30fps.");
            GetTree().Quit(0);
            return true;
        }

        return false;
    }

    private bool TickSwordsmanSkills123FusionGifRecorder()
    {
        _playtestAuditTick++;
        string frameDir = System.Environment.GetEnvironmentVariable("SHENBING_GIF_FRAME_DIR") ?? "/tmp/sw_sk123_gif_frames";
        _useAuditP1Override = true;
        _auditP1Override = default;

        if (_playtestAuditTick == 1)
        {
            Directory.CreateDirectory(frameDir);
            _coopMode = false;
            _selectedClass = PlayerClass.Swordsman;
            StartNewGame(forcedSlot: 1);
            _onboardingHintDismissed = true;
            _toastTicks = 0;
            _bossPhase2BannerTicks = 0;

            var p1 = _world.Players[0];
            p1.Level = 25;
            p1.SkillLevels = new[] { 5, 3, 5, 5 }; // Skill 2 Lv.3 (60 ticks = crisp 1.0s spin), Skill 1 & 3 Lv.5!
            p1.SkillPoints = 0;
            var gs = EquipmentCatalog.CreateWeapon(WeaponCategory.Greatsword, Rarity.Epic, 22, addAffixes: false);
            _world.SharedInventory.Add(gs);
            _world.EquipFromSharedBag(0, gs.Uuid, EquipSlot.Weapon, false);
            _world.TryUnlockSharedSpirit("frost_dragon", emitBanner: false);
            _world.TryUnlockSharedSpirit("flame_tiger", emitBanner: false);
            foreach (var sp in _world.SharedOwnedSpirits)
            {
                sp.Level = 28; sp.Stage = 3; sp.StarLevel = 3;
                PetCatalog.SyncEvolutionIdentity(sp);
            }
            _world.RecalcAllPlayerVitals();
            p1.MaxHp = 99999f; p1.Hp = 99999f;
            p1.MaxMp = 9999f;  p1.Mp = 9999f;
        }

        // Act 1 (Ticks 2..158): 天穹冰霜龙皇化铠 — 1技能《寒霜龙牙重斩》 -> 2技能《极寒冰岚旋风斩》 -> 3技能《冰龙破空突刺》!
        if (_playtestAuditTick == 2)
        {
            _world.LoadChapter(1);
            _world.Enemies.Clear();
            _world.Projectiles.Clear();
            _world.SwordQiPillars.Clear();
            _world.Loots.Clear();
            _bursts.Clear(); _particles.Clear(); _floats.Clear(); _ghosts.Clear();

            var p1 = _world.Players[0];
            var drg = _world.SharedOwnedSpirits.First(x => x.LineId == "frost_dragon");
            _world.DeploySharedSpirit(0, drg.Id);
            p1.FusionCastTicks = 0;
            p1.FusionActiveTicks = 1100;
            p1.FusionPetLineId = "frost_dragon";
            p1.FusionEvoForm = 4;
            p1.FusionStarLevel = 3;
            p1.Pos = new Vec2(215f, SimulationWorld.GroundY - p1.Height);
            p1.Vel = default; p1.OnGround = true; p1.Facing = 1;
            for (int si = 0; si < 4; si++) p1.SkillCooldowns[si] = 0;

            _world.SpawnEnemy("橙蘑菇", 335f, 35000f, false, BossKind.None, MobVisualKind.Mushroom);
            _world.SpawnEnemy("树精卫士", 450f, 35000f, false, BossKind.None, MobVisualKind.Treant);
            _world.SpawnEnemy("荒原妖猴", 620f, 35000f, false, BossKind.None, MobVisualKind.Monkey);
            _world.SpawnEnemy("蘑菇王", 790f, 55000f, true, BossKind.MushroomKing, MobVisualKind.Mushroom);
        }
        else if (_playtestAuditTick == 8)
        {
            // 1. Frost-Dragon Skill 1 (重斩)!
            _world.Players[0].SkillCooldowns[0] = 0;
            _auditP1Override = new InputFrame { SkillSlotPressed = 1 };
        }
        else if (_playtestAuditTick >= 32 && _playtestAuditTick <= 43)
        {
            // Step forward into monster cluster for Whirlwind
            _auditP1Override = new InputFrame { MoveX = 1, SprintHeld = true };
        }
        else if (_playtestAuditTick == 44)
        {
            // 2. Frost-Dragon Skill 2 (旋风斩)!
            _world.Players[0].SkillCooldowns[1] = 0;
            _auditP1Override = new InputFrame { SkillSlotPressed = 2 };
        }
        else if (_playtestAuditTick == 112)
        {
            // 3. Frost-Dragon Skill 3 (突刺 — Roaring Ice-Dragon Glacier Lance)!
            _world.Players[0].SkillCooldowns[2] = 0;
            _auditP1Override = new InputFrame { SkillSlotPressed = 3 };
        }

        // Act 2 (Ticks 160..324): 焚天炎皇虎化铠 — 1技能《赤焰虎爪重斩》 -> 跳跃空中悬停2技能《焚天炎岚旋风斩》 -> 3技能《猛虎爆炎突刺》!
        else if (_playtestAuditTick == 160)
        {
            _world.LoadChapter(11);
            _world.Enemies.Clear();
            _world.Projectiles.Clear();
            _world.SwordQiPillars.Clear();
            _world.Loots.Clear();
            _bursts.Clear(); _particles.Clear(); _floats.Clear(); _ghosts.Clear();

            var p1 = _world.Players[0];
            var tig = _world.SharedOwnedSpirits.First(x => x.LineId == "flame_tiger");
            _world.DeploySharedSpirit(0, tig.Id);
            p1.FusionCastTicks = 0;
            p1.FusionActiveTicks = 1100;
            p1.FusionPetLineId = "flame_tiger";
            p1.FusionEvoForm = 4;
            p1.FusionStarLevel = 3;
            p1.Pos = new Vec2(215f, SimulationWorld.GroundY - p1.Height);
            p1.Vel = default; p1.OnGround = true; p1.Facing = 1;
            for (int si = 0; si < 4; si++) p1.SkillCooldowns[si] = 0;

            _world.SpawnEnemy("暗影禁卫", 335f, 38000f, false, BossKind.None, MobVisualKind.Shadow);
            _world.SpawnEnemy("奥术魔灵", 460f, 38000f, false, BossKind.None, MobVisualKind.Elemental);
            _world.SpawnEnemy("圣殿巨像", 630f, 38000f, false, BossKind.None, MobVisualKind.Golem);
            _world.SpawnEnemy("元素领主", 805f, 65000f, true, BossKind.ElementalLord, MobVisualKind.Elemental);
        }
        else if (_playtestAuditTick == 166)
        {
            // 1. Flame-Tiger Skill 1 (重斩 — Triple Fire-Claw Crescent)!
            _world.Players[0].SkillCooldowns[0] = 0;
            _auditP1Override = new InputFrame { SkillSlotPressed = 1 };
        }
        else if (_playtestAuditTick == 194)
        {
            // Short hop into mid-air to show authentic mid-air stationary suspension Whirlwind!
            _auditP1Override = new InputFrame { MoveX = 1, JumpPressed = true, JumpHeld = true };
        }
        else if (_playtestAuditTick > 194 && _playtestAuditTick < 204)
        {
            _auditP1Override = new InputFrame { MoveX = 1 };
        }
        else if (_playtestAuditTick == 204)
        {
            // 2. Flame-Tiger Skill 2 in mid-air (焚天炎岚旋风斩 aerial hover spin)!
            _world.Players[0].SkillCooldowns[1] = 0;
            _auditP1Override = new InputFrame { SkillSlotPressed = 2 };
        }
        else if (_playtestAuditTick == 282)
        {
            // 3. Flame-Tiger Skill 3 (突刺 — Roaring Tiger-Head Blazing Lance)!
            _world.Players[0].SkillCooldowns[2] = 0;
            _auditP1Override = new InputFrame { SkillSlotPressed = 3 };
        }

        _world.CameraX = 0f;
        _camX = 0f;
        _prevCamX = 0f;
        _toastTicks = 0;
        _bossPhase2BannerTicks = 0;
        if (_world.Players.Count > 0)
        {
            _world.Players[0].Hp = _world.Players[0].MaxHp * 0.85f;
            _world.Players[0].Mp = _world.Players[0].MaxMp;
        }

        foreach (var em in _world.Enemies)
        {
            if (em.HitstunTicks <= 0 && em.ArmorBreakTicks <= 0)
                em.Vel.X = 0f;
            em.MobRangedCdTicks = 999;
            em.AttackCooldownTicks = 999;
            if (em.IsBoss) em.BossSkillCdTicks = 999;
        }

        if (_playtestAuditTick >= 4 && (_playtestAuditTick % 2 == 0))
        {
            string fPath = Path.Combine(frameDir, $"frame_{_bossGifFrameIdx:D4}.png");
            GetViewport().GetTexture().GetImage().SavePng(fPath);
            _bossGifFrameIdx++;
        }

        if (_playtestAuditTick >= 324)
        {
            GD.Print($"[SW_SK123_GIF] Completed {_bossGifFrameIdx} frames @ 30fps.");
            GetTree().Quit(0);
            return true;
        }

        return false;
    }

    private bool TickMageSkills123FusionGifRecorder()
    {
        _playtestAuditTick++;
        string frameDir = System.Environment.GetEnvironmentVariable("SHENBING_GIF_FRAME_DIR") ?? "/tmp/mg_sk123_gif_frames";
        _useAuditP1Override = true;
        _auditP1Override = default;

        if (_playtestAuditTick == 1)
        {
            Directory.CreateDirectory(frameDir);
            _coopMode = false;
            _selectedClass = PlayerClass.Mage;
            StartNewGame(forcedSlot: 1);
            _onboardingHintDismissed = true;
            _toastTicks = 0;
            _bossPhase2BannerTicks = 0;

            var p1 = _world.Players[0];
            p1.Level = 25;
            p1.SkillLevels = new[] { 5, 5, 5, 5 };
            p1.SkillPoints = 0;
            var wand = EquipmentCatalog.CreateWeapon(WeaponCategory.Wand, Rarity.Epic, 22, addAffixes: false);
            _world.SharedInventory.Add(wand);
            _world.EquipFromSharedBag(0, wand.Uuid, EquipSlot.Weapon, false);
            _world.TryUnlockSharedSpirit("frost_dragon", emitBanner: false);
            _world.TryUnlockSharedSpirit("flame_tiger", emitBanner: false);
            foreach (var sp in _world.SharedOwnedSpirits)
            {
                sp.Level = 28; sp.Stage = 3; sp.StarLevel = 3;
                PetCatalog.SyncEvolutionIdentity(sp);
            }
            _world.RecalcAllPlayerVitals();
            p1.MaxHp = 99999f; p1.Hp = 99999f;
            p1.MaxMp = 9999f;  p1.Mp = 9999f;
        }

        // Act 1 (Ticks 2..172): 天穹冰霜龙皇化铠法师 — 1技能《极寒冰晶龙牙突》(5连冰晶) -> 2技能《凛冬极光冰龙柱》 -> 3技能《冰龙极光折跃 + 寒鳞冰晶法盾》!
        if (_playtestAuditTick == 2)
        {
            _world.LoadChapter(1);
            _world.Enemies.Clear();
            _world.Projectiles.Clear();
            _world.EarthSpikes.Clear();
            _world.FirePillars.Clear();
            _world.Loots.Clear();
            _bursts.Clear(); _particles.Clear(); _floats.Clear(); _ghosts.Clear();

            var p1 = _world.Players[0];
            _world.ResetManaShieldForShowcase(0);
            var drg = _world.SharedOwnedSpirits.First(x => x.LineId == "frost_dragon");
            _world.DeploySharedSpirit(0, drg.Id);
            p1.FusionCastTicks = 0;
            p1.FusionActiveTicks = 1100;
            p1.FusionPetLineId = "frost_dragon";
            p1.FusionEvoForm = 4;
            p1.FusionStarLevel = 3;
            p1.Pos = new Vec2(205f, SimulationWorld.GroundY - p1.Height);
            p1.Vel = default; p1.OnGround = true; p1.Facing = 1;
            for (int si = 0; si < 4; si++) p1.SkillCooldowns[si] = 0;

            _world.SpawnEnemy("橙蘑菇", 300f, 35000f, false, BossKind.None, MobVisualKind.Mushroom);
            _world.SpawnEnemy("树精卫士", 392f, 35000f, false, BossKind.None, MobVisualKind.Treant);
            _world.SpawnEnemy("荒原妖猴", 458f, 35000f, false, BossKind.None, MobVisualKind.Monkey);
            _world.SpawnEnemy("蘑菇王", 725f, 55000f, true, BossKind.MushroomKing, MobVisualKind.Mushroom);
        }
        else if (_playtestAuditTick == 8)
        {
            // 1. Frost-Dragon Skill 1 (极寒冰晶龙牙突 — 5 cascading sapphire-cyan glacier crystal spires)!
            _world.Players[0].SkillCooldowns[0] = 0;
            _auditP1Override = new InputFrame { SkillSlotPressed = 1 };
        }
        else if (_playtestAuditTick >= 38 && _playtestAuditTick <= 52)
        {
            // Glide forward into frozen monster cluster for 4-column Blizzard Pillars
            _auditP1Override = new InputFrame { MoveX = 1, SprintHeld = true };
        }
        else if (_playtestAuditTick == 54)
        {
            // 2. Frost-Dragon Skill 2 (凛冬极光冰龙柱 — 4 spiraling arctic blizzard frost pillars)!
            _world.Players[0].SkillCooldowns[1] = 0;
            _auditP1Override = new InputFrame { SkillSlotPressed = 2 };
        }
        else if (_playtestAuditTick == 96)
        {
            // 3. Frost-Dragon Skill 3 (冰龙极光折跃 + 寒鳞冰晶镂空法盾)!
            _world.Players[0].SkillCooldowns[2] = 0;
            _auditP1Override = new InputFrame { MoveX = 1, SkillSlotPressed = 3 };
        }
        else if (_playtestAuditTick == 124)
        {
            // Fire a Frost-Dragon basic wheel while shielded so the rotating hollow Ice-Scale Mana Barrier is clearly showcased in action!
            _auditP1Override = new InputFrame { AttackPressed = true };
        }

        // Act 2 (Ticks 174..348): 焚天炎皇虎化铠法师 — 1技能《赤焰虎牙熔岩突》(5连熔岩虎牙) -> 跃起空中释放2技能《焚天猛虎烈焰柱》 -> 3技能《炎虎闪焰折跃 + 双虎赤焰镂空法盾》!
        else if (_playtestAuditTick == 174)
        {
            _world.LoadChapter(11);
            _world.Enemies.Clear();
            _world.Projectiles.Clear();
            _world.EarthSpikes.Clear();
            _world.FirePillars.Clear();
            _world.Loots.Clear();
            _bursts.Clear(); _particles.Clear(); _floats.Clear(); _ghosts.Clear();

            var p1 = _world.Players[0];
            _world.ResetManaShieldForShowcase(0);
            var tig = _world.SharedOwnedSpirits.First(x => x.LineId == "flame_tiger");
            _world.DeploySharedSpirit(0, tig.Id);
            p1.FusionCastTicks = 0;
            p1.FusionActiveTicks = 1100;
            p1.FusionPetLineId = "flame_tiger";
            p1.FusionEvoForm = 4;
            p1.FusionStarLevel = 3;
            p1.Pos = new Vec2(205f, SimulationWorld.GroundY - p1.Height);
            p1.Vel = default; p1.OnGround = true; p1.Facing = 1;
            for (int si = 0; si < 4; si++) p1.SkillCooldowns[si] = 0;

            _world.SpawnEnemy("暗影禁卫", 300f, 38000f, false, BossKind.None, MobVisualKind.Shadow);
            _world.SpawnEnemy("奥术魔灵", 395f, 38000f, false, BossKind.None, MobVisualKind.Elemental);
            _world.SpawnEnemy("圣殿巨像", 460f, 38000f, false, BossKind.None, MobVisualKind.Golem);
            _world.SpawnEnemy("元素领主", 735f, 65000f, true, BossKind.ElementalLord, MobVisualKind.Elemental);
        }
        else if (_playtestAuditTick == 180)
        {
            // 1. Flame-Tiger Skill 1 (赤焰虎牙熔岩突 — 5 cascading obsidian-lava tiger-fang spires)!
            _world.Players[0].SkillCooldowns[0] = 0;
            _auditP1Override = new InputFrame { SkillSlotPressed = 1 };
        }
        else if (_playtestAuditTick >= 210 && _playtestAuditTick <= 220)
        {
            // Advance & hop into mid-air to showcase jump-cast Inferno Pillars!
            _auditP1Override = new InputFrame
            {
                MoveX = 1,
                SprintHeld = true,
                JumpPressed = _playtestAuditTick == 216,
                JumpHeld = _playtestAuditTick >= 216
            };
        }
        else if (_playtestAuditTick == 224)
        {
            // 2. Flame-Tiger Skill 2 from mid-air (焚天猛虎烈焰柱 — 4 roaring crimson-inferno pillars)!
            _world.Players[0].SkillCooldowns[1] = 0;
            _auditP1Override = new InputFrame { SkillSlotPressed = 2 };
        }
        else if (_playtestAuditTick == 268)
        {
            // 3. Flame-Tiger Skill 3 (炎虎闪焰折跃 + 双虎赤焰符文镂空法盾)!
            _world.Players[0].SkillCooldowns[2] = 0;
            _auditP1Override = new InputFrame { MoveX = 1, SkillSlotPressed = 3 };
        }
        else if (_playtestAuditTick == 298)
        {
            // Fire a Flame-Tiger basic wheel while protected by the rotating Twin-Tiger Crimson Mana Barrier!
            _auditP1Override = new InputFrame { AttackPressed = true };
        }

        _world.CameraX = 0f;
        _camX = 0f;
        _prevCamX = 0f;
        _toastTicks = 0;
        _bossPhase2BannerTicks = 0;
        if (_world.Players.Count > 0)
        {
            _world.Players[0].Hp = _world.Players[0].MaxHp * 0.88f;
            _world.Players[0].Mp = _world.Players[0].MaxMp;
        }

        foreach (var em in _world.Enemies)
        {
            if (em.HitstunTicks <= 0 && em.ArmorBreakTicks <= 0)
                em.Vel.X = 0f;
            em.MobRangedCdTicks = 999;
            em.AttackCooldownTicks = 999;
            if (em.IsBoss) em.BossSkillCdTicks = 999;
        }

        if (_playtestAuditTick >= 4 && (_playtestAuditTick % 2 == 0))
        {
            string fPath = Path.Combine(frameDir, $"frame_{_bossGifFrameIdx:D4}.png");
            GetViewport().GetTexture().GetImage().SavePng(fPath);
            _bossGifFrameIdx++;
        }

        if (_playtestAuditTick >= 348)
        {
            GD.Print($"[MG_SK123_GIF] Completed {_bossGifFrameIdx} frames @ 30fps.");
            GetTree().Quit(0);
            return true;
        }

        return false;
    }

    private bool TickMageSkills2And4OverhaulGifRecorder()
    {
        _playtestAuditTick++;
        string frameDir = System.Environment.GetEnvironmentVariable("SHENBING_GIF_FRAME_DIR") ?? "/tmp/mg_s2s4_gif_frames";
        _useAuditP1Override = true;
        _auditP1Override = default;

        if (_playtestAuditTick == 1)
        {
            Directory.CreateDirectory(frameDir);
            _coopMode = false;
            _selectedClass = PlayerClass.Mage;
            StartNewGame(forcedSlot: 1);
            _onboardingHintDismissed = true;
            _toastTicks = 0;
            _bossPhase2BannerTicks = 0;

            var p1 = _world.Players[0];
            p1.Level = 25;
            p1.SkillLevels = new[] { 5, 5, 5, 5 };
            p1.SkillPoints = 0;
            var wand = EquipmentCatalog.CreateWeapon(WeaponCategory.Wand, Rarity.Epic, 22, addAffixes: false);
            _world.SharedInventory.Add(wand);
            _world.EquipFromSharedBag(0, wand.Uuid, EquipSlot.Weapon, false);
            _world.TryUnlockSharedSpirit("frost_dragon", emitBanner: false);
            _world.TryUnlockSharedSpirit("flame_tiger", emitBanner: false);
            foreach (var sp in _world.SharedOwnedSpirits)
            {
                sp.Level = 28; sp.Stage = 3; sp.StarLevel = 3;
                PetCatalog.SyncEvolutionIdentity(sp);
            }
            _world.RecalcAllPlayerVitals();
            p1.MaxHp = 99999f; p1.Hp = 99999f;
            p1.MaxMp = 9999f;  p1.Mp = 9999f;
        }

        // Act 1 (Ticks 2..136): 基础法师 — 跃起半空悬停释放2技能《豪火柱》 -> 跃起半空悬停凝聚并发散4技能《星轮》!
        if (_playtestAuditTick == 2)
        {
            _world.LoadChapter(1);
            _world.Enemies.Clear();
            _world.Projectiles.Clear();
            _world.FirePillars.Clear();
            _world.Orbs.RecycleAll();
            _world.Loots.Clear();
            _bursts.Clear(); _particles.Clear(); _floats.Clear(); _ghosts.Clear();

            var p1 = _world.Players[0];
            _world.RecallActiveSpirit(0);
            p1.FusionCastTicks = 0;
            p1.FusionActiveTicks = 0;
            p1.FusionPetLineId = "";
            p1.Pos = new Vec2(280f, SimulationWorld.GroundY - p1.Height);
            p1.Vel = default; p1.OnGround = true; p1.Facing = 1;
            for (int si = 0; si < 4; si++) p1.SkillCooldowns[si] = 0;

            _world.SpawnEnemy("绿史莱姆", 210f, 35000f, false, BossKind.None, MobVisualKind.Slime);
            _world.SpawnEnemy("橙蘑菇", 385f, 35000f, false, BossKind.None, MobVisualKind.Mushroom);
            _world.SpawnEnemy("树精卫士", 560f, 35000f, false, BossKind.None, MobVisualKind.Treant);
            _world.SpawnEnemy("蘑菇王", 740f, 55000f, true, BossKind.MushroomKing, MobVisualKind.Mushroom);
        }
        else if (_playtestAuditTick >= 6 && _playtestAuditTick <= 15)
        {
            _auditP1Override = new InputFrame { MoveX = 1, JumpPressed = _playtestAuditTick == 6, JumpHeld = true };
        }
        else if (_playtestAuditTick == 16)
        {
            // Mid-air Skill 2 (豪火柱): Mage freezes stationary in mid-air while 4 wide volcanic flame geysers erupt in V-wing formation!
            _world.Players[0].SkillCooldowns[1] = 0;
            _auditP1Override = new InputFrame { MoveX = 1, SkillSlotPressed = 2 };
        }
        else if (_playtestAuditTick > 16 && _playtestAuditTick <= 43)
        {
            // Keep MoveX held to prove Mage stays 100% locked stationary in mid-air until channel completes, then lands naturally!
            _auditP1Override = new InputFrame { MoveX = 1 };
        }
        else if (_playtestAuditTick >= 64 && _playtestAuditTick <= 74)
        {
            _auditP1Override = new InputFrame { MoveX = 1, JumpPressed = _playtestAuditTick == 64, JumpHeld = true };
        }
        else if (_playtestAuditTick == 75)
        {
            // Mid-air Skill 4 (星轮): Mage suspends in mid-air while 7 gold-amethyst Astral Star-Wheels spiral open, unlocking right after they scatter outward!
            _world.Players[0].SkillCooldowns[3] = 0;
            _auditP1Override = new InputFrame { MoveX = 1, SkillSlotPressed = 4 };
        }

        // Act 2 (Ticks 138..272): 天穹冰龙化铠法师 — 半空悬停2技能《凛冬极光冰龙柱》 -> 半空悬停凝聚发散4技能《极寒冰龙星轮》!
        else if (_playtestAuditTick == 138)
        {
            _world.LoadChapter(7);
            _world.Enemies.Clear();
            _world.Projectiles.Clear();
            _world.FirePillars.Clear();
            _world.Orbs.RecycleAll();
            _world.Loots.Clear();
            _bursts.Clear(); _particles.Clear(); _floats.Clear(); _ghosts.Clear();

            var p1 = _world.Players[0];
            var drg = _world.SharedOwnedSpirits.First(x => x.LineId == "frost_dragon");
            _world.DeploySharedSpirit(0, drg.Id);
            p1.FusionCastTicks = 0;
            p1.FusionActiveTicks = 1100;
            p1.FusionPetLineId = "frost_dragon";
            p1.FusionEvoForm = 4;
            p1.FusionStarLevel = 3;
            p1.Pos = new Vec2(280f, SimulationWorld.GroundY - p1.Height);
            p1.Vel = default; p1.OnGround = true; p1.Facing = 1;
            for (int si = 0; si < 4; si++) p1.SkillCooldowns[si] = 0;

            _world.SpawnEnemy("毒蛇卫", 205f, 38000f, false, BossKind.None, MobVisualKind.Snake);
            _world.SpawnEnemy("荒原妖猴", 385f, 38000f, false, BossKind.None, MobVisualKind.Monkey);
            _world.SpawnEnemy("岩晶魔像", 565f, 38000f, false, BossKind.None, MobVisualKind.Golem);
            _world.SpawnEnemy("石像巨魔", 755f, 65000f, true, BossKind.StoneGolem, MobVisualKind.Golem);
        }
        else if (_playtestAuditTick >= 142 && _playtestAuditTick <= 151)
        {
            _auditP1Override = new InputFrame { MoveX = 1, JumpPressed = _playtestAuditTick == 142, JumpHeld = true };
        }
        else if (_playtestAuditTick == 152)
        {
            _world.Players[0].SkillCooldowns[1] = 0;
            _auditP1Override = new InputFrame { SkillSlotPressed = 2 };
        }
        else if (_playtestAuditTick >= 200 && _playtestAuditTick <= 210)
        {
            _auditP1Override = new InputFrame { MoveX = 1, JumpPressed = _playtestAuditTick == 200, JumpHeld = true };
        }
        else if (_playtestAuditTick == 211)
        {
            _world.Players[0].SkillCooldowns[3] = 0;
            _auditP1Override = new InputFrame { SkillSlotPressed = 4 };
        }

        // Act 3 (Ticks 274..412): 赤焰华虎化铠法师 — 地面定身2技能《焚天猛虎烈焰柱》 -> 半空悬停凝聚发散4技能《赤焰猛虎星轮》!
        else if (_playtestAuditTick == 274)
        {
            _world.LoadChapter(11);
            _world.Enemies.Clear();
            _world.Projectiles.Clear();
            _world.FirePillars.Clear();
            _world.Orbs.RecycleAll();
            _world.Loots.Clear();
            _bursts.Clear(); _particles.Clear(); _floats.Clear(); _ghosts.Clear();

            var p1 = _world.Players[0];
            var tig = _world.SharedOwnedSpirits.First(x => x.LineId == "flame_tiger");
            _world.DeploySharedSpirit(0, tig.Id);
            p1.FusionCastTicks = 0;
            p1.FusionActiveTicks = 1100;
            p1.FusionPetLineId = "flame_tiger";
            p1.FusionEvoForm = 4;
            p1.FusionStarLevel = 3;
            p1.Pos = new Vec2(305f, SimulationWorld.GroundY - p1.Height);
            p1.Vel = default; p1.OnGround = true; p1.Facing = 1;
            for (int si = 0; si < 4; si++) p1.SkillCooldowns[si] = 0;

            _world.SpawnEnemy("暗影禁卫", 215f, 40000f, false, BossKind.None, MobVisualKind.Shadow);
            _world.SpawnEnemy("奥术魔灵", 405f, 40000f, false, BossKind.None, MobVisualKind.Elemental);
            _world.SpawnEnemy("圣殿巨像", 585f, 40000f, false, BossKind.None, MobVisualKind.Golem);
            _world.SpawnEnemy("元素领主", 770f, 75000f, true, BossKind.ElementalLord, MobVisualKind.Elemental);
        }
        else if (_playtestAuditTick == 280)
        {
            _world.Players[0].SkillCooldowns[1] = 0;
            _auditP1Override = new InputFrame { MoveX = 1, SkillSlotPressed = 2 };
        }
        else if (_playtestAuditTick > 280 && _playtestAuditTick <= 306)
        {
            _auditP1Override = new InputFrame { MoveX = 1 };
        }
        else if (_playtestAuditTick >= 334 && _playtestAuditTick <= 345)
        {
            _auditP1Override = new InputFrame { MoveX = 1, JumpPressed = _playtestAuditTick == 334, JumpHeld = true };
        }
        else if (_playtestAuditTick == 346)
        {
            _world.Players[0].SkillCooldowns[3] = 0;
            _auditP1Override = new InputFrame { SkillSlotPressed = 4 };
        }

        _world.CameraX = 0f;
        _camX = 0f;
        _prevCamX = 0f;
        _toastTicks = 0;
        _bossPhase2BannerTicks = 0;
        if (_world.Players.Count > 0)
        {
            _world.Players[0].Hp = _world.Players[0].MaxHp * 0.90f;
            _world.Players[0].Mp = _world.Players[0].MaxMp;
        }

        foreach (var em in _world.Enemies)
        {
            if (em.HitstunTicks <= 0 && em.ArmorBreakTicks <= 0)
                em.Vel.X = 0f;
            em.MobRangedCdTicks = 999;
            em.AttackCooldownTicks = 999;
            if (em.IsBoss) em.BossSkillCdTicks = 999;
        }

        if (_playtestAuditTick >= 4 && (_playtestAuditTick % 2 == 0))
        {
            string fPath = Path.Combine(frameDir, $"frame_{_bossGifFrameIdx:D4}.png");
            GetViewport().GetTexture().GetImage().SavePng(fPath);
            _bossGifFrameIdx++;
        }

        if (_playtestAuditTick >= 412)
        {
            GD.Print($"[MG_S2S4_GIF] Completed {_bossGifFrameIdx} frames @ 30fps.");
            GetTree().Quit(0);
            return true;
        }

        return false;
    }

    private bool TickMageBaseSkill4FireballGifRecorder()
    {
        _playtestAuditTick++;
        string frameDir = System.Environment.GetEnvironmentVariable("SHENBING_GIF_FRAME_DIR") ?? "/tmp/mg_base_s4_frames";
        _useAuditP1Override = true;
        _auditP1Override = default;

        if (_playtestAuditTick == 1)
        {
            Directory.CreateDirectory(frameDir);
            _coopMode = false;
            _selectedClass = PlayerClass.Mage;
            StartNewGame(forcedSlot: 1);
            _onboardingHintDismissed = true;
            _toastTicks = 0;
            _bossPhase2BannerTicks = 0;

            var p1 = _world.Players[0];
            p1.Level = 25;
            p1.SkillLevels = new[] { 5, 5, 5, 5 };
            p1.SkillPoints = 0;
            var staff = EquipmentCatalog.CreateWeapon(WeaponCategory.Staff, Rarity.Epic, 22, addAffixes: false);
            _world.SharedInventory.Add(staff);
            _world.EquipFromSharedBag(0, staff.Uuid, EquipSlot.Weapon, false);
            _world.RecalcAllPlayerVitals();
            p1.MaxHp = 99999f; p1.Hp = 99999f;
            p1.MaxMp = 9999f;  p1.Mp = 9999f;
        }

        // Scene 1 (Ticks 2..126): 翠绿林地 (Ch.1) — 跃起半空悬停凝聚 8 枚曜金星炎火球 -> 360°绽放化作流光凤凰火彗星弧线追敌 -> 星炎莲华爆裂!
        if (_playtestAuditTick == 2)
        {
            _world.LoadChapter(1);
            _world.Enemies.Clear();
            _world.Projectiles.Clear();
            _world.Orbs.RecycleAll();
            _world.Loots.Clear();
            _bursts.Clear(); _particles.Clear(); _floats.Clear(); _ghosts.Clear(); _orbTrails.Clear();

            var p1 = _world.Players[0];
            p1.FusionCastTicks = 0; p1.FusionActiveTicks = 0; p1.FusionPetLineId = "";
            p1.Pos = new Vec2(330f, SimulationWorld.GroundY - p1.Height);
            p1.Vel = default; p1.OnGround = true; p1.Facing = 1;
            for (int si = 0; si < 4; si++) p1.SkillCooldowns[si] = 0;

            // Place enemies 280~540px ahead so all 8 Star-Fireball Comets carve dramatic wide overhand & underhand curved arcs across the sky!
            var platMob = _world.SpawnEnemy("浮台树精", 545f, 35000f, false, BossKind.None, MobVisualKind.Treant);
            if (_world.OneWayPlatforms.Count > 0)
                platMob.Pos = new Vec2(platMob.Pos.X, _world.OneWayPlatforms[0].Y - platMob.Height);
            _world.SpawnEnemy("橙蘑菇", 685f, 35000f, false, BossKind.None, MobVisualKind.Mushroom);
            _world.SpawnEnemy("蘑菇王", 845f, 65000f, true, BossKind.MushroomKing, MobVisualKind.Mushroom);
        }
        else if (_playtestAuditTick >= 8 && _playtestAuditTick <= 19)
        {
            _auditP1Override = new InputFrame { MoveX = 1, JumpPressed = _playtestAuditTick == 8, JumpHeld = true };
        }
        else if (_playtestAuditTick == 20)
        {
            _world.Players[0].SkillCooldowns[3] = 0;
            _auditP1Override = new InputFrame { SkillSlotPressed = 4 };
        }

        // Scene 2 (Ticks 140..276): 幽影晶窟 (Ch.7) — 天穹冰龙化铠法师半空悬停释放《极寒冰龙星陨》，8枚冰晶龙核沿大弧线曲线化作极光冰龙彗星漫天追敌!
        else if (_playtestAuditTick == 140)
        {
            _world.TryUnlockSharedSpirit("frost_dragon", emitBanner: false);
            _world.TryUnlockSharedSpirit("flame_tiger", emitBanner: false);
            foreach (var sp in _world.SharedOwnedSpirits)
            {
                sp.Level = 28; sp.Stage = 3; sp.StarLevel = 3;
                PetCatalog.SyncEvolutionIdentity(sp);
            }

            _world.LoadChapter(7);
            _world.Enemies.Clear();
            _world.Projectiles.Clear();
            _world.Orbs.RecycleAll();
            _world.Loots.Clear();
            _bursts.Clear(); _particles.Clear(); _floats.Clear(); _ghosts.Clear(); _orbTrails.Clear();

            var p1 = _world.Players[0];
            var drg = _world.SharedOwnedSpirits.First(x => x.LineId == "frost_dragon");
            _world.DeploySharedSpirit(0, drg.Id);
            p1.FusionCastTicks = 0; p1.FusionActiveTicks = 1100;
            p1.FusionPetLineId = "frost_dragon"; p1.FusionEvoForm = 4; p1.FusionStarLevel = 3;
            p1.Pos = new Vec2(280f, SimulationWorld.GroundY - p1.Height);
            p1.Vel = default; p1.OnGround = true; p1.Facing = 1;
            for (int si = 0; si < 4; si++) p1.SkillCooldowns[si] = 0;

            _world.SpawnEnemy("毒蛇卫", 585f, 40000f, false, BossKind.None, MobVisualKind.Snake);
            _world.SpawnEnemy("荒原妖猴", 715f, 40000f, false, BossKind.None, MobVisualKind.Monkey);
            _world.SpawnEnemy("石像巨魔", 865f, 75000f, true, BossKind.StoneGolem, MobVisualKind.Golem);
        }
        else if (_playtestAuditTick >= 144 && _playtestAuditTick <= 155)
        {
            _auditP1Override = new InputFrame { MoveX = 1, JumpPressed = _playtestAuditTick == 144, JumpHeld = true };
        }
        else if (_playtestAuditTick == 156)
        {
            _world.Players[0].SkillCooldowns[3] = 0;
            _auditP1Override = new InputFrame { SkillSlotPressed = 4 };
        }

        // Scene 3 (Ticks 278..416): 暗影圣殿 (Ch.11) — 赤焰华虎化铠法师高空悬停释放《焚天猛虎炎陨》，8枚虎魄炎核沿优美大弧线化作咆哮猛虎流星彗星轰击全场!
        else if (_playtestAuditTick == 278)
        {
            _world.LoadChapter(11);
            _world.Enemies.Clear();
            _world.Projectiles.Clear();
            _world.Orbs.RecycleAll();
            _world.Loots.Clear();
            _bursts.Clear(); _particles.Clear(); _floats.Clear(); _ghosts.Clear(); _orbTrails.Clear();

            var p1 = _world.Players[0];
            var tig = _world.SharedOwnedSpirits.First(x => x.LineId == "flame_tiger");
            _world.DeploySharedSpirit(0, tig.Id);
            p1.FusionCastTicks = 0; p1.FusionActiveTicks = 1100;
            p1.FusionPetLineId = "flame_tiger"; p1.FusionEvoForm = 4; p1.FusionStarLevel = 3;
            p1.Pos = new Vec2(280f, SimulationWorld.GroundY - p1.Height);
            p1.Vel = default; p1.OnGround = true; p1.Facing = 1;
            for (int si = 0; si < 4; si++) p1.SkillCooldowns[si] = 0;

            _world.SpawnEnemy("暗影禁卫", 585f, 42000f, false, BossKind.None, MobVisualKind.Shadow);
            _world.SpawnEnemy("圣殿巨像", 720f, 42000f, false, BossKind.None, MobVisualKind.Golem);
            _world.SpawnEnemy("元素领主", 870f, 80000f, true, BossKind.ElementalLord, MobVisualKind.Elemental);
        }
        else if (_playtestAuditTick >= 282 && _playtestAuditTick <= 294)
        {
            _auditP1Override = new InputFrame
            {
                MoveX = 1,
                JumpPressed = (_playtestAuditTick == 282 || _playtestAuditTick == 290),
                JumpHeld = true
            };
        }
        else if (_playtestAuditTick == 295)
        {
            _world.Players[0].SkillCooldowns[3] = 0;
            _auditP1Override = new InputFrame { SkillSlotPressed = 4 };
        }

        _world.CameraX = 0f;
        _camX = 0f;
        _prevCamX = 0f;
        _toastTicks = 0;
        _bossPhase2BannerTicks = 0;
        if (_world.Players.Count > 0)
        {
            _world.Players[0].Hp = _world.Players[0].MaxHp;
            _world.Players[0].Mp = _world.Players[0].MaxMp;
        }

        foreach (var em in _world.Enemies)
        {
            if (em.HitstunTicks <= 0 && em.ArmorBreakTicks <= 0)
                em.Vel.X = 0f;
            em.MobRangedCdTicks = 999;
            em.AttackCooldownTicks = 999;
            if (em.IsBoss) em.BossSkillCdTicks = 999;
        }

        if (_playtestAuditTick >= 4 && (_playtestAuditTick % 2 == 0))
        {
            string fPath = Path.Combine(frameDir, $"frame_{_bossGifFrameIdx:D4}.png");
            GetViewport().GetTexture().GetImage().SavePng(fPath);
            _bossGifFrameIdx++;
        }

        if (_playtestAuditTick >= 416)
        {
            GD.Print($"[MG_BASE_S4_GIF] Completed {_bossGifFrameIdx} frames @ 30fps.");
            GetTree().Quit(0);
            return true;
        }

        return false;
    }

    private bool TickRunAttackGifRecorder()
    {
        _playtestAuditTick++;
        string frameDir = System.Environment.GetEnvironmentVariable("SHENBING_GIF_FRAME_DIR") ?? "/tmp/fusion_weapons_v1";
        _useAuditP1Override = true;
        _auditP1Override = default;

        void SetupWeaponScene(PlayerClass cls, string petLine, int chapter, WeaponCategory mainCat, WeaponCategory? offCat = null)
        {
            _coopMode = false;
            _selectedClass = cls;
            StartNewGame(forcedSlot: 1);
            _onboardingHintDismissed = true;
            _toastTicks = 0;
            _bossPhase2BannerTicks = 0;
            _world.LoadChapter(chapter);
            _world.Enemies.Clear(); _world.Projectiles.Clear(); _world.Loots.Clear();
            _bursts.Clear(); _particles.Clear(); _floats.Clear(); _ghosts.Clear();

            var p1 = _world.Players[0];
            p1.Level = 20;
            var mainWp = EquipmentCatalog.CreateWeapon(mainCat, Rarity.Epic, 18, _world.Rng, addAffixes: false);
            _world.SharedInventory.Add(mainWp);
            _world.EquipFromSharedBag(0, mainWp.Uuid, EquipSlot.Weapon, false);
            if (offCat.HasValue)
            {
                var offWp = EquipmentCatalog.CreateWeapon(offCat.Value, Rarity.Epic, 18, _world.Rng, addAffixes: false);
                _world.SharedInventory.Add(offWp);
                _world.EquipFromSharedBag(0, offWp.Uuid, EquipSlot.Weapon, toLeftHand: true);
            }
            p1.FusionCastTicks = 0;
            p1.FusionActiveTicks = 1200;
            p1.FusionPetLineId = petLine;
            p1.FusionEvoForm = 4;
            p1.FusionStarLevel = 3;
            p1.Pos = new Vec2(250f, SimulationWorld.GroundY - p1.Height);
            p1.Vel = default; p1.OnGround = true; p1.Facing = 1;

            if (cls == PlayerClass.Swordsman)
            {
                _world.SpawnEnemy("橙蘑菇", 325f, 18000f, false, BossKind.None, MobVisualKind.Mushroom);
                _world.SpawnEnemy("巨型绿史莱姆", 375f, 18000f, false, BossKind.None, MobVisualKind.Slime);
            }
            else
            {
                _world.SpawnEnemy("橙蘑菇", 450f, 18000f, false, BossKind.None, MobVisualKind.Mushroom);
                _world.SpawnEnemy("巨型绿史莱姆", 500f, 18000f, false, BossKind.None, MobVisualKind.Slime);
                _world.SpawnEnemy("森林史莱姆", 560f, 18000f, false, BossKind.None, MobVisualKind.Slime);
            }
        }

        // Act 1 (1..56): Frost-Dragon Swordsman — Sword + Shield (冰龙圣剑 + 冰龙圆盾)
        if (_playtestAuditTick == 1) { Directory.CreateDirectory(frameDir); SetupWeaponScene(PlayerClass.Swordsman, "frost_dragon", 4, WeaponCategory.Sword, WeaponCategory.Shield); }
        if (_playtestAuditTick == 10 || _playtestAuditTick == 24 || _playtestAuditTick == 38) _auditP1Override = new InputFrame { AttackPressed = true };

        // Act 2 (58..116): Frost-Dragon Swordsman — DualBlades (冰龙双刃 4连 + 终结十字冰斩)
        if (_playtestAuditTick == 58) SetupWeaponScene(PlayerClass.Swordsman, "frost_dragon", 4, WeaponCategory.DualBlades);
        if (_playtestAuditTick == 66 || _playtestAuditTick == 78 || _playtestAuditTick == 90 || _playtestAuditTick == 102) _auditP1Override = new InputFrame { AttackPressed = true };

        // Act 3 (118..172): Flame-Tiger Swordsman — Colossal Greatsword (华虎焚天巨剑 2连 + 砸地震波)
        if (_playtestAuditTick == 118) SetupWeaponScene(PlayerClass.Swordsman, "flame_tiger", 9, WeaponCategory.Greatsword);
        if (_playtestAuditTick == 128 || _playtestAuditTick == 148) _auditP1Override = new InputFrame { AttackPressed = true };

        // Act 4 (174..228): Flame-Tiger Swordsman — Battleaxe (华虎双月战斧 2连 + 狂焰半月裂地)
        if (_playtestAuditTick == 174) SetupWeaponScene(PlayerClass.Swordsman, "flame_tiger", 9, WeaponCategory.Axe);
        if (_playtestAuditTick == 184 || _playtestAuditTick == 206) _auditP1Override = new InputFrame { AttackPressed = true };

        // Act 5 (230..284): Frost-Dragon Mage — Wand + Tome (冰龙短杖 + 冰龙魔典 -> 高频冰晶尖枪)
        if (_playtestAuditTick == 230) SetupWeaponScene(PlayerClass.Mage, "frost_dragon", 4, WeaponCategory.Wand, WeaponCategory.Tome);
        if (_playtestAuditTick == 240 || _playtestAuditTick == 256) _auditP1Override = new InputFrame { AttackPressed = true };

        // Act 6 (286..342): Frost-Dragon Mage — Grand Staff (冰龙大法杖 -> 重型冰轮 + 首中冰爆溅射)
        if (_playtestAuditTick == 286) SetupWeaponScene(PlayerClass.Mage, "frost_dragon", 4, WeaponCategory.Staff);
        if (_playtestAuditTick == 296 || _playtestAuditTick == 318) _auditP1Override = new InputFrame { AttackPressed = true };

        // Act 7 (344..400): Flame-Tiger Mage — War Scythe (华虎烈焰魔镰 -> 宽幅烈焰新月镰波 4连穿)
        if (_playtestAuditTick == 344) SetupWeaponScene(PlayerClass.Mage, "flame_tiger", 9, WeaponCategory.Scythe);
        if (_playtestAuditTick == 354 || _playtestAuditTick == 374) _auditP1Override = new InputFrame { AttackPressed = true };

        if (_playtestAuditTick >= 2 && _playtestAuditTick % 2 == 0)
        {
            int frameIdx = (_playtestAuditTick - 2) / 2;
            var img = GetViewport().GetTexture().GetImage();
            img.SavePng(Path.Combine(frameDir, $"frame_{frameIdx:D4}.png"));
        }

        if (_playtestAuditTick >= 400)
        {
            GD.Print($"[FUSION_WEAPONS_GIF] Completed {(_playtestAuditTick - 2) / 2} frames @ 30fps.");
            GetTree().Quit();
            return true;
        }
        return false;
    }

    private bool TickArcherShowcaseGifRecorder()
    {
        _playtestAuditTick++;
        string frameDir = System.Environment.GetEnvironmentVariable("SHENBING_GIF_FRAME_DIR") ?? "/tmp/archer_showcase_frames_v2";

        // Act 1 (Ticks 1..26): 3-Class Selection Screen with 追风神箭手 highlighted in center archway!
        if (_playtestAuditTick == 1)
        {
            Directory.CreateDirectory(frameDir);
            _coopMode = false;
            _selectedClass = PlayerClass.Archer;
            _mode = ScreenMode.Title;
            _useAuditP1Override = false;
            QueueRedraw();
        }
        // Act 2 (Ticks 28..88): Lv.1 Bowless Starter Arrow Dagger-Stab Combo + Running Double-Fist Ground Smash!
        else if (_playtestAuditTick == 28)
        {
            _selectedClass = PlayerClass.Archer;
            StartNewGame(forcedSlot: 1);
            _onboardingHintDismissed = true;
            _toastTicks = 0;
            _bossPhase2BannerTicks = 0;
            _useAuditP1Override = true;
            _auditP1Override = default;

            _world.LoadChapter(1);
            _world.Enemies.Clear(); _world.Loots.Clear(); _world.Projectiles.Clear();
            var p1 = _world.Players[0];
            p1.Pos = new Vec2(210f, SimulationWorld.GroundY - p1.Height);
            p1.Facing = 1; p1.OnGround = true; p1.Vel = default;
            _world.SpawnEnemy("绿史莱姆", 262f, 2500f, false, BossKind.None, MobVisualKind.Slime);
            _world.SpawnEnemy("橙蘑菇",   308f, 2500f, false, BossKind.None, MobVisualKind.Mushroom);
            _world.SpawnEnemy("跳跳兔",   455f, 3500f, false, BossKind.None, MobVisualKind.Rabbit);
        }
        else if (_playtestAuditTick >= 29 && _playtestAuditTick <= 88)
        {
            _useAuditP1Override = true;
            _auditP1Override = default;
            if (_playtestAuditTick is 31 or 51)
                _auditP1Override = new InputFrame { AttackPressed = true, AttackHeld = true };
            else if (_playtestAuditTick >= 71 && _playtestAuditTick <= 82)
                _auditP1Override = new InputFrame { MoveX = 1, SprintHeld = true, AttackPressed = _playtestAuditTick == 76, AttackHeld = _playtestAuditTick >= 76 };
        }
        // Act 3 (Ticks 90..168): Armed Left-Bow + Right-Arrow 4-Shot (+3 Pierce on 4th!) + Mid-Air Jump 3-Way Volley!
        else if (_playtestAuditTick == 90)
        {
            _mode = ScreenMode.Playing;
            _world.LoadChapter(2);
            _world.Enemies.Clear(); _world.Loots.Clear(); _world.Projectiles.Clear();
            _bursts.Clear(); _particles.Clear(); _floats.Clear();
            var p1 = _world.Players[0];
            p1.Level = 12; p1.SkillLevels = new[] { 3, 3, 3, 3 }; p1.SkillPoints = 0;
            var bow = EquipmentCatalog.CreateWeapon(WeaponCategory.Bow, Rarity.Epic, 6, addAffixes: false, explicitSubKind: 0);
            var arr = EquipmentCatalog.CreateWeapon(WeaponCategory.Arrow, Rarity.Epic, 6, addAffixes: false, explicitSubKind: 2);
            var quiv = EquipmentCatalog.CreateQuiverTalisman(Rarity.Epic, 6);
            bow.LevelReq = 1; arr.LevelReq = 1; quiv.LevelReq = 1;
            _world.SharedInventory.AddRange(new[] { bow, arr, quiv });
            _world.EquipFromSharedBag(0, bow.Uuid, EquipSlot.Weapon, true);
            _world.EquipFromSharedBag(0, arr.Uuid, EquipSlot.Weapon, false);
            _world.EquipFromSharedBag(0, quiv.Uuid, EquipSlot.Talisman, false);
            foreach (var sl in new[] { EquipSlot.Helmet, EquipSlot.Armor, EquipSlot.Cape, EquipSlot.Boots })
            {
                var arm = EquipmentCatalog.CreateArmor(sl, ArmorClass.Light, Rarity.Epic, 6, setId: "wind_hunter");
                arm.LevelReq = 1; _world.SharedInventory.Add(arm); _world.EquipFromSharedBag(0, arm.Uuid, sl, false);
            }
            _world.RecalcAllPlayerVitals();
            p1.MaxHp = p1.Hp = 9999f; p1.MaxMp = p1.Mp = 9999f;
            p1.Pos = new Vec2(190f, SimulationWorld.GroundY - p1.Height); p1.Facing = 1; p1.OnGround = true; p1.Vel = default;

            _world.SpawnEnemy("森林妖猴", 420f, 18000f, false, BossKind.None, MobVisualKind.Monkey);
            _world.SpawnEnemy("木锤树精", 495f, 18000f, false, BossKind.None, MobVisualKind.Treant);
            _world.SpawnEnemy("岩晶魔像", 575f, 18000f, false, BossKind.None, MobVisualKind.Golem);
            if (_world.OneWayPlatforms.Count > 1)
            {
                var pm = _world.SpawnEnemy("高台毒蛇", _world.OneWayPlatforms[1].X + 60f, 18000f, false, BossKind.None, MobVisualKind.Snake);
                pm.Pos = new Vec2(pm.Pos.X, _world.OneWayPlatforms[1].Y - pm.Height);
            }
        }
        else if (_playtestAuditTick >= 91 && _playtestAuditTick <= 168)
        {
            _useAuditP1Override = true;
            _auditP1Override = default;
            if (_playtestAuditTick is 94 or 107 or 120 or 133)
                _auditP1Override = new InputFrame { AttackPressed = true };
            else if (_playtestAuditTick >= 145 && _playtestAuditTick <= 153)
                _auditP1Override = new InputFrame { JumpPressed = _playtestAuditTick == 145, JumpHeld = true };
            else if (_playtestAuditTick == 152)
                _auditP1Override = new InputFrame { AttackPressed = true };
            else if (_playtestAuditTick >= 161 && _playtestAuditTick <= 168)
                _auditP1Override = new InputFrame { MoveX = 1, SprintHeld = true, AttackPressed = _playtestAuditTick == 165, AttackHeld = _playtestAuditTick >= 165 };
        }
        // Act 4 (Ticks 170..268): Skill 1 (穿云贯日箭) -> Skill 2 (聚风猎鹰矢 Tornado Vortex) -> Skill 3 (幻羽瞬步 Feather Mirage) + Brief Paper-Doll Bag View!
        else if (_playtestAuditTick == 170)
        {
            _world.Enemies.Clear(); _world.Projectiles.Clear(); _world.GaleVortices.Clear();
            var p1 = _world.Players[0];
            p1.Pos = new Vec2(200f, SimulationWorld.GroundY - p1.Height); p1.Facing = 1; p1.OnGround = true; p1.Vel = default;
            for (int si = 0; si < 4; si++) p1.SkillCooldowns[si] = 0;
            _world.SpawnEnemy("妖猴前锋", 420f, 35000f, false, BossKind.None, MobVisualKind.Monkey);
            _world.SpawnEnemy("岩石守卫", 510f, 35000f, false, BossKind.None, MobVisualKind.Golem);
            _world.SpawnEnemy("暗影禁卫", 600f, 35000f, false, BossKind.None, MobVisualKind.Shadow);
        }
        else if (_playtestAuditTick >= 171 && _playtestAuditTick <= 268)
        {
            _useAuditP1Override = true;
            _auditP1Override = default;
            if (_playtestAuditTick == 174) _auditP1Override = new InputFrame { SkillSlotPressed = 1 };
            else if (_playtestAuditTick == 196) _auditP1Override = new InputFrame { SkillSlotPressed = 2 };
            else if (_playtestAuditTick == 226) _auditP1Override = new InputFrame { MoveX = 1, SkillSlotPressed = 3 };
            else if (_playtestAuditTick == 250) { _mode = ScreenMode.BagModal; _bagTab = 0; _bagPage = 0; QueueRedraw(); }
            else if (_playtestAuditTick == 268) { _mode = ScreenMode.Playing; QueueRedraw(); }
        }
        // Act 5 (Ticks 270..346): Skill 4 万箭天穹落 Piercing Through OneWayPlatform hitting BOTH Platform Mobs & Ground Mobs!
        else if (_playtestAuditTick == 270)
        {
            _mode = ScreenMode.Playing;
            _world.LoadChapter(2);
            _world.Enemies.Clear(); _world.Projectiles.Clear(); _world.GaleVortices.Clear(); _world.ArrowRainStorms.Clear();
            var p1 = _world.Players[0];
            var plat = _world.OneWayPlatforms[1]; // (560, 395, 220, 14) centered right on screen!
            float platCx = plat.X + plat.W * 0.5f;
            p1.Pos = new Vec2(platCx - 235f, SimulationWorld.GroundY - p1.Height);
            p1.Facing = 1; p1.OnGround = true; p1.Vel = default;
            for (int si = 0; si < 4; si++) p1.SkillCooldowns[si] = 0;

            var pm1 = _world.SpawnEnemy("高台树精A", platCx - 48f, 45000f, false, BossKind.None, MobVisualKind.Treant);
            var pm2 = _world.SpawnEnemy("高台树精B", platCx + 22f, 45000f, false, BossKind.None, MobVisualKind.Treant);
            pm1.SuperArmor = true; pm2.SuperArmor = true;
            pm1.Pos = new Vec2(platCx - 48f, plat.Y - pm1.Height);
            pm2.Pos = new Vec2(platCx + 22f, plat.Y - pm2.Height);

            var gm1 = _world.SpawnEnemy("台下石魔", platCx - 30f, 55000f, false, BossKind.None, MobVisualKind.Golem);
            var gm2 = _world.SpawnEnemy("台下蘑菇王", platCx + 42f, 85000f, true, BossKind.MushroomKing, MobVisualKind.Mushroom);
            gm1.SuperArmor = true; gm2.SuperArmor = true;
        }
        else if (_playtestAuditTick >= 271 && _playtestAuditTick <= 346)
        {
            _useAuditP1Override = true;
            _auditP1Override = default;
            if (_playtestAuditTick >= 274 && _playtestAuditTick <= 281)
                _auditP1Override = new InputFrame { JumpPressed = _playtestAuditTick == 274, JumpHeld = true };
            else if (_playtestAuditTick == 282)
                _auditP1Override = new InputFrame { SkillSlotPressed = 4 };
        }
        // Act 6 (Ticks 348..456): Form-4 ★3 Frost-Dragon Fusion -> Flame-Tiger Fusion Spectacle!
        else if (_playtestAuditTick == 348)
        {
            _world.TryUnlockSharedSpirit("frost_dragon", emitBanner: false);
            _world.TryUnlockSharedSpirit("flame_tiger", emitBanner: false);
            foreach (var sp in _world.SharedOwnedSpirits)
            {
                sp.Level = 25; sp.Stage = 3; sp.StarLevel = 3;
                PetCatalog.SyncEvolutionIdentity(sp);
            }
            _world.LoadChapter(7);
            _world.Enemies.Clear(); _world.Projectiles.Clear(); _world.GaleVortices.Clear(); _world.ArrowRainStorms.Clear();
            var p1 = _world.Players[0];
            var gBow = EquipmentCatalog.CreateWeapon(WeaponCategory.Bow, Rarity.Legend, 10, addAffixes: false, explicitSubKind: 0);
            var gArr = EquipmentCatalog.CreateWeapon(WeaponCategory.Arrow, Rarity.Legend, 10, addAffixes: false, explicitSubKind: 0);
            gBow.LevelReq = 1; gArr.LevelReq = 1; gBow.InfuseLevel = 5; gArr.InfuseLevel = 5;
            _world.SharedInventory.AddRange(new[] { gBow, gArr });
            _world.EquipFromSharedBag(0, gBow.Uuid, EquipSlot.Weapon, true);
            _world.EquipFromSharedBag(0, gArr.Uuid, EquipSlot.Weapon, false);

            var drg = _world.SharedOwnedSpirits.First(x => x.LineId == "frost_dragon");
            _world.DeploySharedSpirit(0, drg.Id);
            p1.FusionCastTicks = 0; p1.FusionActiveTicks = 1100;
            p1.FusionPetLineId = "frost_dragon"; p1.FusionEvoForm = 4; p1.FusionStarLevel = 3;
            p1.Pos = new Vec2(210f, SimulationWorld.GroundY - p1.Height); p1.Facing = 1; p1.OnGround = true; p1.Vel = default;
            for (int si = 0; si < 4; si++) p1.SkillCooldowns[si] = 0;
            _world.SpawnEnemy("晶窟毒蛇", 450f, 65000f, false, BossKind.None, MobVisualKind.Snake);
            _world.SpawnEnemy("晶窟巨魔", 580f, 95000f, true, BossKind.StoneGolem, MobVisualKind.Golem);
        }
        else if (_playtestAuditTick >= 349 && _playtestAuditTick <= 400)
        {
            _useAuditP1Override = true;
            _auditP1Override = default;
            if (_playtestAuditTick == 353) _auditP1Override = new InputFrame { SkillSlotPressed = 2 };
            else if (_playtestAuditTick is 366 or 378 or 390) _auditP1Override = new InputFrame { AttackPressed = true };
        }
        else if (_playtestAuditTick == 402)
        {
            _world.Projectiles.Clear(); _world.GaleVortices.Clear(); _world.ArrowRainStorms.Clear();
            _bursts.Clear(); _particles.Clear();
            var p1 = _world.Players[0];
            var tig = _world.SharedOwnedSpirits.First(x => x.LineId == "flame_tiger");
            _world.DeploySharedSpirit(0, tig.Id);
            p1.FusionCastTicks = 0; p1.FusionActiveTicks = 1100;
            p1.FusionPetLineId = "flame_tiger"; p1.FusionEvoForm = 4; p1.FusionStarLevel = 3;
            p1.Pos = new Vec2(210f, SimulationWorld.GroundY - p1.Height); p1.Facing = 1; p1.OnGround = true; p1.Vel = default;
            for (int si = 0; si < 4; si++) p1.SkillCooldowns[si] = 0;
        }
        else if (_playtestAuditTick >= 403 && _playtestAuditTick <= 456)
        {
            _useAuditP1Override = true;
            _auditP1Override = default;
            if (_playtestAuditTick == 406) _auditP1Override = new InputFrame { SkillSlotPressed = 1 };
            else if (_playtestAuditTick == 420) _auditP1Override = new InputFrame { SkillSlotPressed = 4 };
        }

        if (_mode == ScreenMode.Playing && _world.Players.Count > 0)
        {
            _world.CameraX = 0f;
            _camX = 0f;
            _prevCamX = 0f;
            _toastTicks = 0;
            _bossPhase2BannerTicks = 0;
            _world.Players[0].Hp = _world.Players[0].MaxHp;
            _world.Players[0].Mp = _world.Players[0].MaxMp;

            foreach (var em in _world.Enemies)
            {
                if (em.HitstunTicks <= 0 && em.ArmorBreakTicks <= 0)
                    em.Vel.X = 0f;
                em.MobRangedCdTicks = 999;
                em.AttackCooldownTicks = 999;
                if (em.IsBoss) em.BossSkillCdTicks = 999;
            }
        }

        if (_playtestAuditTick >= 2 && _playtestAuditTick % 2 == 0)
        {
            int frameIdx = (_playtestAuditTick - 2) / 2;
            var img = GetViewport().GetTexture().GetImage();
            img.SavePng(Path.Combine(frameDir, $"frame_{frameIdx:D4}.png"));
        }

        if (_playtestAuditTick >= 456)
        {
            GD.Print($"[ARCHER_SHOWCASE_GIF] Completed {(_playtestAuditTick - 2) / 2} frames @ 30fps.");
            GetTree().Quit(0);
            return true;
        }
        return false;
    }
}
