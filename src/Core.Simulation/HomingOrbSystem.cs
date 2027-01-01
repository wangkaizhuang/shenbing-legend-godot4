namespace ShenbingLegend.Core.Simulation;

/// <summary>
/// Pre-allocated pooling homing orb system for Mage Skill 4 (星轮) with zero per-tick LINQ/GC allocations.
/// </summary>
public sealed class HomingOrbSystem
{
    public readonly HomingOrbEntity[] Pool;
    private readonly List<EnemyEntity> _validTargets = new(32);

    public HomingOrbSystem(int capacity = 48)
    {
        Pool = new HomingOrbEntity[capacity];
        for (int i = 0; i < capacity; i++) Pool[i] = new HomingOrbEntity();
    }

    public int ActiveCount
    {
        get
        {
            int c = 0;
            for (int i = 0; i < Pool.Length; i++) if (Pool[i].Active) c++;
            return c;
        }
    }

    public void RecycleAll()
    {
        for (int i = 0; i < Pool.Length; i++)
        {
            Pool[i].Active = false;
            Pool[i].Phase = OrbPhase.Recycled;
            Pool[i].TargetEnemyId = -1;
            Pool[i].FusionTheme = 0;
        }
    }

    public void RecycleForOwner(int ownerPlayerIndex)
    {
        for (int i = 0; i < Pool.Length; i++)
        {
            if (Pool[i].Active && Pool[i].OwnerPlayerIndex == ownerPlayerIndex)
            {
                Pool[i].Active = false;
                Pool[i].Phase = OrbPhase.Recycled;
                Pool[i].TargetEnemyId = -1;
                Pool[i].FusionTheme = 0;
            }
        }
    }

    public bool SpawnSingleStarOrb(PlayerEntity owner, float magSnapshot, float critSnapshot)
    {
        for (int i = 0; i < Pool.Length; i++)
        {
            var orb = Pool[i];
            if (orb.Active) continue;
            orb.Active = true;
            orb.Phase = OrbPhase.Orbit;
            orb.OwnerPlayerIndex = owner.PlayerIndex;
            orb.SpawnOrdinal = 0;
            orb.OrbitAngle = 0f;
            orb.OrbitTicksLeft = 8;
            orb.LaunchDelayTicks = 0;
            orb.FlightTicks = 0;
            orb.MaxLifetimeTicks = 220;
            orb.DamageMult = 1f;
            orb.MagSnapshot = magSnapshot * 0.72f;
            orb.CritSnapshot = critSnapshot;
            orb.AllowGearProc = false;
            int fTheme = owner.IsPetFused ? (owner.FusionPetLineId == "frost_dragon" ? 1 : (owner.FusionPetLineId == "flame_tiger" ? 2 : 0)) : 0;
            orb.FusionTheme = fTheme;
            orb.FusionEvoForm = fTheme > 0 ? owner.FusionEvoForm : 0;
            orb.FusionStarLevel = fTheme > 0 ? owner.FusionStarLevel : 0;
            orb.Pos = new Vec2(owner.Pos.X + owner.Width * 0.5f, owner.Pos.Y + owner.Height * 0.4f);
            orb.Vel = new Vec2(0f, 0f);
            orb.CurveSign = (i % 2 == 0) ? -0.95f : 0.95f;
            orb.TargetEnemyId = -1;
            return true;
        }
        return false;
    }

    public int SpawnOrbs(PlayerEntity owner, int skillLevel, bool isTwoHanded, float magSnapshot, float critSnapshot)
    {
        int count = Math.Clamp(2 + skillLevel + (isTwoHanded ? 1 : 0), 3, 8);
        int spawned = 0;
        for (int i = 0; i < Pool.Length && spawned < count; i++)
        {
            var orb = Pool[i];
            if (orb.Active) continue;
            orb.Active = true;
            orb.Phase = OrbPhase.Orbit;
            orb.OwnerPlayerIndex = owner.PlayerIndex;
            orb.SpawnOrdinal = spawned;
            orb.OrbitAngle = spawned * (MathF.Tau / count);
            orb.OrbitTicksLeft = 16;
            orb.LaunchDelayTicks = spawned % 2; // Simultaneous burst-scatter right after the spin!
            orb.FlightTicks = 0;
            orb.MaxLifetimeTicks = 240;
            orb.TargetEnemyId = -1;
            orb.DamageMult = 0.68f + skillLevel * 0.04f;
            orb.MagSnapshot = magSnapshot;
            orb.CritSnapshot = critSnapshot;
            orb.AllowGearProc = spawned == 0;
            int fTheme = owner.IsPetFused ? (owner.FusionPetLineId == "frost_dragon" ? 1 : (owner.FusionPetLineId == "flame_tiger" ? 2 : 0)) : 0;
            orb.FusionTheme = fTheme;
            orb.FusionEvoForm = fTheme > 0 ? owner.FusionEvoForm : 0;
            orb.FusionStarLevel = fTheme > 0 ? owner.FusionStarLevel : 0;
            orb.Pos = owner.Hurtbox.Center + new Vec2(MathF.Cos(orb.OrbitAngle) * 44f, MathF.Sin(orb.OrbitAngle) * 44f);
            orb.Vel = new Vec2(owner.Facing * 4f, 0f);
            spawned++;
        }
        return spawned;
    }

    private EnemyEntity? FindTargetById(int id)
    {
        for (int i = 0; i < _validTargets.Count; i++)
            if (_validTargets[i].Id == id) return _validTargets[i];
        return null;
    }

    private EnemyEntity? PickBestTarget(Vec2 fromPos, int slotBias)
    {
        if (_validTargets.Count == 0) return null;
        // Prefer boss if present, otherwise round-robin across nearby enemies using SpawnOrdinal
        EnemyEntity? best = null;
        float bestScore = float.MaxValue;
        int cnt = _validTargets.Count;
        for (int i = 0; i < cnt; i++)
        {
            var e = _validTargets[i];
            float d = (e.Hurtbox.Center - fromPos).Length();
            if (d > 680f) continue;
            float score = d - (e.IsBoss ? 140f : 0f) + ((i + slotBias) % cnt) * 26f;
            if (score < bestScore) { bestScore = score; best = e; }
        }
        return best;
    }

    public void Tick(IReadOnlyList<PlayerEntity> players, IReadOnlyList<EnemyEntity> enemies, Action<HomingOrbEntity, EnemyEntity> onHit)
    {
        _validTargets.Clear();
        bool anyLivingEnemy = false;
        for (int i = 0; i < enemies.Count; i++)
        {
            var e = enemies[i];
            if (!e.Dead)
            {
                anyLivingEnemy = true;
                if (e.InvulnTicks <= 0) _validTargets.Add(e);
            }
        }

        for (int i = 0; i < Pool.Length; i++)
        {
            var orb = Pool[i];
            if (!orb.Active) continue;

            PlayerEntity? owner = (orb.OwnerPlayerIndex >= 0 && orb.OwnerPlayerIndex < players.Count)
                ? players[orb.OwnerPlayerIndex] : null;
            if (owner == null || owner.State == HfState.Dead)
            {
                orb.Active = false;
                orb.Phase = OrbPhase.Recycled;
                orb.TargetEnemyId = -1;
                continue;
            }

            if (orb.Phase == OrbPhase.Orbit)
            {
                orb.OrbitAngle += 0.24f;
                // Smooth spiral expansion from Mage core (16px -> 50x38px) during initial conjure before radial scatter!
                float cx = owner.Hurtbox.Center.X;
                float cy = MathF.Min(owner.Hurtbox.Center.Y - 6f, SimulationWorld.GroundY - 46f);
                float expand = orb.FlightTicks == 0
                    ? Math.Clamp(1f - (orb.OrbitTicksLeft / 16f) * 0.45f, 0.55f, 1.0f)
                    : 1.0f;
                orb.Pos = new Vec2(cx + MathF.Cos(orb.OrbitAngle) * (60f * expand), cy + MathF.Sin(orb.OrbitAngle) * (44f * expand));
                if (orb.TargetEnemyId < 0 || FindTargetById(orb.TargetEnemyId) == null)
                {
                    var t = PickBestTarget(orb.Pos, orb.SpawnOrdinal);
                    orb.TargetEnemyId = t?.Id ?? -1;
                }
                if (orb.OrbitTicksLeft > 0) orb.OrbitTicksLeft--;
                else if (orb.LaunchDelayTicks > 0) orb.LaunchDelayTicks--;
                else
                {
                    orb.Phase = OrbPhase.Homing;
                    // Graceful petal-arc outward bloom with tangential swirl so comets float outward smoothly before curving in!
                    float swirl = (orb.SpawnOrdinal % 2 == 0) ? 0.28f : -0.28f;
                    float launchAng = orb.OrbitAngle + swirl;
                    orb.Vel = new Vec2(MathF.Cos(launchAng) * 6.6f, MathF.Sin(launchAng) * 5.6f);
                    if (orb.TargetEnemyId < 0 || FindTargetById(orb.TargetEnemyId) == null)
                    {
                        var t = PickBestTarget(orb.Pos, orb.SpawnOrdinal);
                        orb.TargetEnemyId = t?.Id ?? -1;
                    }
                    var initTarget = orb.TargetEnemyId >= 0 ? FindTargetById(orb.TargetEnemyId) : null;
                    float tier = 0.86f + (orb.SpawnOrdinal % 3) * 0.20f; // Concentric layered curve fan (0.86 / 1.06 / 1.26)
                    if (initTarget != null)
                    {
                        Vec2 initLos = (initTarget.Hurtbox.Center - orb.Pos).Normalized();
                        float cross = initLos.X * orb.Vel.Y - initLos.Y * orb.Vel.X;
                        if (MathF.Abs(cross) > 2.2f)
                            orb.CurveSign = MathF.Sign(cross) * tier;
                        else
                            orb.CurveSign = ((orb.SpawnOrdinal % 2 == 0) ? -1f : 1f) * (0.96f + (orb.SpawnOrdinal % 3) * 0.16f);
                    }
                    else
                    {
                        orb.CurveSign = ((orb.SpawnOrdinal % 2 == 0) ? -1f : 1f) * tier;
                    }
                }
                continue;
            }

            orb.FlightTicks++;
            if (orb.FlightTicks > orb.MaxLifetimeTicks)
            {
                orb.Active = false;
                orb.Phase = OrbPhase.Recycled;
                orb.TargetEnemyId = -1;
                continue;
            }

            var target = orb.TargetEnemyId >= 0 ? FindTargetById(orb.TargetEnemyId) : null;
            if (target == null)
            {
                target = PickBestTarget(orb.Pos, orb.SpawnOrdinal);
                orb.TargetEnemyId = target?.Id ?? -1;
            }

            if (target != null)
            {
                var toTarget = target.Hurtbox.Center - orb.Pos;
                float dist = toTarget.Length();
                var losDir = dist > 1e-4f ? toTarget * (1f / dist) : new Vec2(1f, 0f);

                // Graceful curved-arc guidance: unhurried sweeping petal-arcs (~6.5->9.5 px/tick) with crisp terminal dive onto target!
                float timeArc = Math.Clamp(1f - (orb.FlightTicks - 4f) / 34f, 0f, 1f);
                float distArc = Math.Clamp((dist - 40f) / 160f, 0f, 1f);
                float theta = orb.CurveSign * 0.94f * timeArc * distArc;
                float cosT = MathF.Cos(theta);
                float sinT = MathF.Sin(theta);
                var aimDir = new Vec2(losDir.X * cosT - losDir.Y * sinT, losDir.X * sinT + losDir.Y * cosT);

                // Keep low-swooping underhand curves skimming cleanly above the floor
                if (orb.Pos.Y >= SimulationWorld.GroundY - 54f && aimDir.Y > 0.06f)
                    aimDir = new Vec2(aimDir.X, MathF.Min(aimDir.Y, 0.02f)).Normalized();

                float ramp = Math.Clamp(orb.FlightTicks / 56f, 0f, 1f);
                float closeLock = Math.Clamp(1f - (dist - 36f) / 115f, 0f, 1f);
                float spd = 6.5f + ramp * 2.8f + closeLock * 1.4f;
                float turn = 0.088f + ramp * 0.17f + closeLock * 0.16f;
                var desired = aimDir * spd;
                orb.Vel = new Vec2(orb.Vel.X + (desired.X - orb.Vel.X) * turn, orb.Vel.Y + (desired.Y - orb.Vel.Y) * turn);
                // Prevent 180-degree U-turn lerp from stalling orb velocity through zero
                float vLen = orb.Vel.Length();
                float minTurnSpd = spd * 0.80f;
                if (vLen > 1e-4f && vLen < minTurnSpd)
                    orb.Vel = orb.Vel * (minTurnSpd / vLen);
                else if (vLen <= 1e-4f)
                    orb.Vel = desired;

                orb.Pos += orb.Vel;
                if (orb.Pos.Y > SimulationWorld.GroundY - 16f)
                {
                    orb.Pos = new Vec2(orb.Pos.X, SimulationWorld.GroundY - 16f);
                    if (orb.Vel.Y > 0f) orb.Vel = new Vec2(orb.Vel.X, -orb.Vel.Y * 0.35f);
                }

                if ((target.Hurtbox.Center - orb.Pos).Length() <= target.Width * 0.55f + 13f)
                {
                    onHit(orb, target);
                    orb.Active = false;
                    orb.Phase = OrbPhase.Recycled;
                    orb.TargetEnemyId = -1;
                }
            }
            else
            {
                // 无可锁定目标时返回宿主短暂环绕（若场上仍有处于短暂无敌帧的存活敌人则温和计步，不瞬间自毁）
                orb.FlightTicks += anyLivingEnemy ? 2 : 8;
                if (orb.FlightTicks >= orb.MaxLifetimeTicks)
                {
                    orb.Active = false;
                    orb.Phase = OrbPhase.Recycled;
                    orb.TargetEnemyId = -1;
                }
                else
                {
                    orb.Phase = OrbPhase.Orbit;
                    orb.OrbitTicksLeft = 10;
                    orb.Vel = new Vec2(0f, 0f);
                }
            }
        }
    }
}
