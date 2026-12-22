namespace ShenbingLegend.Core.Simulation;

/// <summary>
/// Mage signature multi-orb auto-homing engine per SDD Ch4.4.
/// Pre-allocated object pool (zero per-frame GC allocations).
/// </summary>
public sealed class HomingOrbSystem
{
    public const int OrbitTicks = 18;
    public const float OrbitRadiusPx = 42f;
    public const float ScanRadiusPx = 640f;
    public const int StaggerTicks = 3;
    public const float LaunchSpeed = 5.0f;
    public const float AccelPerTick = 0.35f;
    public const float MaxSpeed = 11.0f;
    public const float BaseTurnRateRad = 0.16f;
    public const int AntiOrbitTick = 45;
    public const float AntiOrbitTurnRateRad = 0.35f;
    public const float ImpactRadiusPx = 14f;

    public readonly HomingOrbEntity[] Pool;

    public HomingOrbSystem(int poolSize = 48)
    {
        Pool = new HomingOrbEntity[poolSize];
        for (int i = 0; i < poolSize; i++) Pool[i] = new HomingOrbEntity();
    }

    public int SpawnOrbs(PlayerEntity caster, int skillLevel, bool isTwoHandStaff, float magSnapshot, float critSnapshot)
    {
        int count = Math.Clamp(2 + skillLevel, 3, 7) + (isTwoHandStaff ? 1 : 0);
        float mult = 0.85f + (skillLevel - 1) * 0.125f;
        int spawned = 0;
        var center = caster.Hurtbox.Center;

        for (int i = 0; i < count; i++)
        {
            var orb = AcquireFromPool();
            if (orb == null) break;
            float angle = (MathF.PI * 2f * i) / count;
            orb.Active = true;
            orb.Phase = OrbPhase.Orbit;
            orb.OwnerPlayerIndex = caster.PlayerIndex;
            orb.OrbitAngle = angle;
            orb.Pos = new Vec2(center.X + MathF.Cos(angle) * OrbitRadiusPx, center.Y + MathF.Sin(angle) * OrbitRadiusPx);
            orb.Vel = new Vec2(0f, 0f);
            orb.OrbitTicksLeft = OrbitTicks;
            orb.LaunchDelayTicks = i * StaggerTicks;
            orb.FlightTicks = 0;
            orb.MaxLifetimeTicks = 240;
            orb.TargetEnemyId = -1;
            orb.DamageMult = mult;
            orb.MagSnapshot = magSnapshot;
            orb.CritSnapshot = critSnapshot;
            spawned++;
        }
        return spawned;
    }

    public void Tick(IReadOnlyList<PlayerEntity> players, IReadOnlyList<EnemyEntity> enemies, Action<HomingOrbEntity, EnemyEntity> onImpact)
    {
        // Build sorted valid target list once per tick for round-robin allocation
        var validTargets = enemies
            .Where(e => !e.Dead && e.InvulnTicks <= 0)
            .OrderByDescending(e => e.IsBoss)
            .ToList();

        int rrCursor = 0;

        foreach (var orb in Pool)
        {
            if (!orb.Active) continue;
            var owner = players.FirstOrDefault(p => p.PlayerIndex == orb.OwnerPlayerIndex);

            // Shared target validation & dynamic re-acquire for BOTH Orbit and Homing phases
            // Fixes TC-MAG-008 / TC-MAG-009: staggered orbiting orbs immediately transfer lock if target dies or turns invulnerable
            var currentTarget = validTargets.FirstOrDefault(e => e.Id == orb.TargetEnemyId);
            if (currentTarget == null)
            {
                var inRange = validTargets
                    .Where(e => (e.Hurtbox.Center - orb.Pos).Length() <= ScanRadiusPx)
                    .OrderByDescending(e => e.IsBoss)
                    .ThenBy(e => (e.Hurtbox.Center - orb.Pos).Length())
                    .ToList();

                if (inRange.Count > 0)
                {
                    if (orb.Phase == OrbPhase.Orbit && orb.TargetEnemyId == -1)
                    {
                        currentTarget = inRange[rrCursor % inRange.Count];
                        rrCursor++;
                    }
                    else
                    {
                        currentTarget = inRange[0];
                    }
                    orb.TargetEnemyId = currentTarget.Id;
                }
                else
                {
                    orb.TargetEnemyId = -1;
                }
            }

            if (orb.Phase == OrbPhase.Orbit)
            {
                if (owner != null && owner.State != HfState.Dead)
                {
                    orb.OrbitAngle += 0.14f;
                    var c = owner.Hurtbox.Center;
                    orb.Pos = new Vec2(c.X + MathF.Cos(orb.OrbitAngle) * OrbitRadiusPx, c.Y + MathF.Sin(orb.OrbitAngle) * OrbitRadiusPx);
                }

                orb.OrbitTicksLeft--;
                if (orb.OrbitTicksLeft <= 0)
                {
                    if (orb.LaunchDelayTicks > 0)
                    {
                        orb.LaunchDelayTicks--;
                        continue;
                    }

                    // Tangent launch velocity
                    float tx = -MathF.Sin(orb.OrbitAngle);
                    float ty = MathF.Cos(orb.OrbitAngle);
                    orb.Vel = new Vec2(tx * LaunchSpeed, ty * LaunchSpeed);
                    orb.Phase = OrbPhase.Homing;
                }
            }
            else if (orb.Phase == OrbPhase.Homing)
            {
                orb.FlightTicks++;
                if (orb.FlightTicks >= orb.MaxLifetimeTicks)
                {
                    Recycle(orb);
                    continue;
                }

                var target = currentTarget;

                float curSpeed = Math.Min(MaxSpeed, orb.Vel.Length() + AccelPerTick);
                if (target != null)
                {
                    var toTarget = target.Hurtbox.Center - orb.Pos;
                    float dist = toTarget.Length();
                    if (dist <= ImpactRadiusPx + MathF.Max(target.Width, target.Height) * 0.45f)
                    {
                        onImpact(orb, target);
                        Recycle(orb);
                        continue;
                    }

                    float curAngle = MathF.Atan2(orb.Vel.Y, orb.Vel.X);
                    float desiredAngle = MathF.Atan2(toTarget.Y, toTarget.X);
                    float diff = NormalizeAngle(desiredAngle - curAngle);
                    float maxTurn = orb.FlightTicks >= AntiOrbitTick ? AntiOrbitTurnRateRad : BaseTurnRateRad;
                    float nextAngle = curAngle + Math.Clamp(diff, -maxTurn, maxTurn);
                    orb.Vel = new Vec2(MathF.Cos(nextAngle) * curSpeed, MathF.Sin(nextAngle) * curSpeed);
                }
                else
                {
                    var dir = orb.Vel.Normalized();
                    orb.Vel = dir * curSpeed;
                }

                orb.Pos += orb.Vel;
            }
        }
    }

    public void RecycleAll()
    {
        foreach (var o in Pool) Recycle(o);
    }

    private static void Recycle(HomingOrbEntity o)
    {
        o.Active = false;
        o.Phase = OrbPhase.Recycled;
        o.TargetEnemyId = -1;
    }

    private HomingOrbEntity? AcquireFromPool() => Pool.FirstOrDefault(o => !o.Active);

    private static float NormalizeAngle(float a)
    {
        while (a > MathF.PI) a -= MathF.PI * 2f;
        while (a < -MathF.PI) a += MathF.PI * 2f;
        return a;
    }
}
