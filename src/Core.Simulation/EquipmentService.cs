namespace ShenbingLegend.Core.Simulation;

public sealed class EquipmentService
{
    public (bool Ok, string Message) EquipWeapon(PlayerEntity p, string itemUuid, bool toLeftHand)
    {
        var item = p.Inventory.FirstOrDefault(x => x.Uuid == itemUuid);
        if (item == null) return (false, "物品不存在");

        var lo = p.Loadouts[p.ActiveLoadoutIndex];
        if (item.HandType == HandType.TwoHand)
        {
            // Count non-equipped bag usage; if switching from dual-wield (2 items) to 2H (1 item), ensure bag capacity
            int unequippedCount = p.Inventory.Count(x => x.Uuid != lo.RightHandUuid && x.Uuid != lo.LeftHandUuid && x.Uuid != lo.TwoHandUuid);
            bool bothHandsOccupied = !lo.IsTwoHanded && lo.RightHandUuid != null && lo.LeftHandUuid != null;
            if (bothHandsOccupied && unequippedCount + 1 > p.MaxBagSlots)
                return (false, "背包空间不足，请先清理 1 格空间");

            lo.IsTwoHanded = true;
            lo.TwoHandUuid = item.Uuid;
            lo.RightHandUuid = null;
            lo.LeftHandUuid = null;
        }
        else
        {
            lo.IsTwoHanded = false;
            lo.TwoHandUuid = null;
            if (toLeftHand)
            {
                // Same-UUID swap guard: never allow duplicate UUID in both hands
                if (lo.RightHandUuid == item.Uuid)
                {
                    lo.RightHandUuid = lo.LeftHandUuid;
                    lo.LeftHandUuid = item.Uuid;
                }
                else
                {
                    lo.LeftHandUuid = item.Uuid;
                }
            }
            else
            {
                if (lo.LeftHandUuid == item.Uuid)
                {
                    lo.LeftHandUuid = lo.RightHandUuid;
                    lo.RightHandUuid = item.Uuid;
                }
                else
                {
                    lo.RightHandUuid = item.Uuid;
                }
            }
        }

        ClampVitalsAfterStatChange(p);
        return (true, "装备成功");
    }

    public bool TrySwapLoadout(PlayerEntity p)
    {
        if (p.SwapDebounceTicks > 0) return false;
        if (p.State is HfState.Hitstun or HfState.Knockdown or HfState.Dead or HfState.SkillCast)
            return false;

        p.ActiveLoadoutIndex = 1 - p.ActiveLoadoutIndex;
        p.SwapDebounceTicks = 15; // 15-tick debounce per SDD Ch5.1
        ClampVitalsAfterStatChange(p);
        return true;
    }

    private static void ClampVitalsAfterStatChange(PlayerEntity p)
    {
        var st = StatAggregator.Compute(p);
        p.MaxHp = st.MaxHp;
        p.MaxMp = st.MaxMp;
        p.Hp = Math.Clamp(p.Hp, p.Hp > 0 ? 1f : 0f, p.MaxHp);
        p.Mp = Math.Clamp(p.Mp, 0f, p.MaxMp);
    }
}
