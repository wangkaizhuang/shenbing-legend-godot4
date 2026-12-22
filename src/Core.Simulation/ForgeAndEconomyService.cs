namespace ShenbingLegend.Core.Simulation;

public sealed class ForgeAndEconomyService
{
    private static readonly float[] SuccessRates = { 1f, 1f, 1f, 1f, 0.85f, 0.75f, 0.65f, 0.55f, 0.45f, 0.35f, 0.25f };
    private static readonly int[] GoldCosts = { 0, 50, 90, 140, 220, 320, 450, 620, 850, 1150, 1600 };

    private readonly DeterministicRng _rng;
    public ForgeAndEconomyService(DeterministicRng rng) => _rng = rng;

    public (bool Success, string Message) EnhanceWeapon(ItemInstance weapon, ref int sharedGold, ref int luckyGems, bool useLuckyGem, bool luckyModeOverride = false)
    {
        if (weapon.EnhanceLevel >= 10) return (false, "武器已强化至满级 +10");
        int nextLv = weapon.EnhanceLevel + 1;
        int cost = GoldCosts[nextLv];
        if (sharedGold < cost) return (false, "金币不足");
        if (useLuckyGem && !luckyModeOverride && luckyGems <= 0) return (false, "幸运宝石不足");

        sharedGold -= cost;
        if (useLuckyGem && !luckyModeOverride) luckyGems--;

        bool ok = luckyModeOverride || useLuckyGem || _rng.Chance(SuccessRates[nextLv]);
        if (ok)
        {
            weapon.EnhanceLevel = nextLv;
            weapon.Atk = MathF.Round(weapon.Atk * 1.12f) + 2f;
            weapon.Mag = MathF.Round(weapon.Mag * 1.12f) + 2f;
            weapon.Def = MathF.Round(weapon.Def * 1.08f) + 1f;
            return (true, $"强化成功！{weapon.Name} +{weapon.EnhanceLevel}");
        }
        return (false, "强化失败，装备保级未损坏");
    }
}
