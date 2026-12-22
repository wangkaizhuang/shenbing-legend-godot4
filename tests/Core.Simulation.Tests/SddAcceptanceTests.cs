using ShenbingLegend.Core.Simulation;
using Xunit;

namespace ShenbingLegend.Tests;

public sealed class SddAcceptanceTests
{
    [Fact]
    public void TC_PHYS_001_DeterministicJumpIsBitIdenticalAcrossRuns()
    {
        var w1 = new SimulationWorld(12345UL);
        var w2 = new SimulationWorld(12345UL);
        var p1 = w1.AddPlayer(PlayerClass.Swordsman, "P1");
        var p2 = w2.AddPlayer(PlayerClass.Swordsman, "P1");

        for (int t = 0; t < 120; t++)
        {
            var inp = new InputFrame { MoveX = 1, JumpPressed = (t == 5 || t == 22), JumpHeld = (t >= 5 && t <= 35) };
            w1.StepTick(inp, default);
            w2.StepTick(inp, default);
        }

        Assert.Equal(p1.Pos.X, p2.Pos.X);
        Assert.Equal(p1.Pos.Y, p2.Pos.Y);
    }

    [Fact]
    public void TC_EQUIP_004_005_SameUuidSwapAndTwoHandMutexWorkCleanly()
    {
        var w = new SimulationWorld(42UL);
        var p = w.AddPlayer(PlayerClass.Swordsman, "Swordsman");
        var rightId = p.Loadouts[0].RightHandUuid!;
        var leftId = p.Loadouts[0].LeftHandUuid!;

        // Moving RightHand UUID into LeftHand swaps instead of duplicating
        var (okSwap, _) = w.Equipment.EquipWeapon(p, rightId, toLeftHand: true);
        Assert.True(okSwap);
        Assert.Equal(rightId, p.Loadouts[0].LeftHandUuid);
        Assert.Equal(leftId, p.Loadouts[0].RightHandUuid);

        // Equipping 2H clears both single hands
        var gsId = p.Loadouts[1].TwoHandUuid!;
        var (ok2h, _) = w.Equipment.EquipWeapon(p, gsId, toLeftHand: false);
        Assert.True(ok2h);
        Assert.True(p.Loadouts[0].IsTwoHanded);
        Assert.Null(p.Loadouts[0].RightHandUuid);
        Assert.Null(p.Loadouts[0].LeftHandUuid);
    }

    [Fact]
    public void TC_MAG_004_008_HomingOrbsRoundRobinAndMidFlightReacquire()
    {
        var w = new SimulationWorld(99UL);
        var mage = w.AddPlayer(PlayerClass.Mage, "Mage");
        mage.SkillLevels[0] = 3; // 5 orbs
        var e1 = w.SpawnEnemy("SlimeA", 420, 999);
        var e2 = w.SpawnEnemy("SlimeB", 540, 999);

        w.StepTick(new InputFrame { SkillSlotPressed = 1 }, default);
        Assert.Equal(5, w.Orbs.Pool.Count(o => o.Active));

        // Advance past 18-tick orbit + launch
        for (int t = 0; t < 26; t++) w.StepTick(default, default);

        // Kill e1 while later staggered orbs are still in Orbit and earlier orbs are in Homing;
        // ALL active orbs (both Orbit and Homing) must re-acquire e2 on the very next tick (TC-MAG-008)
        e1.Dead = true;
        w.StepTick(default, default);
        Assert.All(w.Orbs.Pool.Where(o => o.Active), o => Assert.Equal(e2.Id, o.TargetEnemyId));
    }

    [Fact]
    public void TC_MAG_009_BossInvulnTriggersImmediateReacquireAcrossOrbitAndHoming()
    {
        var w = new SimulationWorld(109UL);
        var mage = w.AddPlayer(PlayerClass.Mage, "Mage");
        mage.SkillLevels[0] = 3; // 5 orbs
        var boss = w.SpawnEnemy("Boss", 420, 9999);
        boss.IsBoss = true;
        var add = w.SpawnEnemy("Add", 520, 500);

        w.StepTick(new InputFrame { SkillSlotPressed = 1 }, default);
        for (int t = 0; t < 22; t++) w.StepTick(default, default);

        // Boss turns invulnerable during phase transition
        boss.InvulnTicks = 60;
        w.StepTick(default, default);
        Assert.All(w.Orbs.Pool.Where(o => o.Active), o => Assert.Equal(add.Id, o.TargetEnemyId));
    }

    [Fact]
    public void TC_ECON_003_LuckyGemGuarantees100PercentEnhanceToPlus10()
    {
        var w = new SimulationWorld(7UL);
        var item = new ItemInstance { Name = "斩龙巨剑", Atk = 50, EnhanceLevel = 5 };
        int gold = 50000, lucky = 5;

        for (int i = 0; i < 5; i++)
        {
            var (ok, _) = w.Forge.EnhanceWeapon(item, ref gold, ref lucky, useLuckyGem: true);
            Assert.True(ok);
        }
        Assert.Equal(10, item.EnhanceLevel);
        Assert.Equal(0, lucky);
    }

    [Fact]
    public void TC_COOP_008_AtomicSaveRollsBackToBackupOnCorruption()
    {
        string tmpDir = Path.Combine(Path.GetTempPath(), "shenbing_save_test_" + Guid.NewGuid().ToString("N"));
        try
        {
            var sm = new SaveManager(tmpDir);
            sm.SaveAtomic(new SaveDataV2 { Mode = "standard", SharedGold = 888, HighestUnlockedChapter = 3 }, 1);
            sm.SaveAtomic(new SaveDataV2 { Mode = "standard", SharedGold = 999, HighestUnlockedChapter = 4 }, 1);

            // Corrupt primary live save file
            File.WriteAllText(Path.Combine(tmpDir, "standard_save_slot_1.json"), "{ CORRUPTED_TRUNCATED");

            var (loaded, recovered) = sm.LoadWithRollback("standard", 1);
            Assert.NotNull(loaded);
            Assert.True(recovered);
            Assert.Equal(888, loaded!.SharedGold);
        }
        finally
        {
            if (Directory.Exists(tmpDir)) Directory.Delete(tmpDir, true);
        }
    }
}
