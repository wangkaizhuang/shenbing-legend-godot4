using Godot;
using ShenbingLegend.Core.Simulation;

namespace ShenbingLegend.Presentation.Godot;

public partial class MainGame : Node2D
{
    private readonly SimulationWorld _world = new();
    private readonly InputRouter _input = new();

    public override void _Ready()
    {
        _world.AddPlayer(PlayerClass.Mage, "奥术法师");
        _world.SpawnEnemy("绿史莱姆", 520, 120);
        _world.SpawnEnemy("橙蘑菇", 760, 160);
        _world.SpawnEnemy("蘑菇王", 1080, 620, isBoss: true);
    }

    public override void _PhysicsProcess(double delta)
    {
        var p1 = _input.SampleP1();
        var p2 = _input.SampleP2();
        _world.StepTick(p1, p2);
        QueueRedraw();
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(0, 0, 2200, 720), new Color("#16213e"));
        DrawRect(new Rect2(0, SimulationWorld.GroundY, 2200, 180), new Color("#3b7a57"));

        foreach (var pl in _world.OneWayPlatforms)
            DrawRect(new Rect2(pl.X, pl.Y, pl.W, pl.H), new Color("#5c4033"));

        foreach (var e in _world.Enemies)
        {
            if (e.Dead) continue;
            var col = e.IsBoss ? new Color("#f97316") : new Color("#4ade80");
            DrawRect(new Rect2(e.Pos.X, e.Pos.Y, e.Width, e.Height), col);
        }

        foreach (var p in _world.Players)
            DrawRect(new Rect2(p.Pos.X, p.Pos.Y, p.Width, p.Height), p.Class == PlayerClass.Mage ? new Color("#a855f7") : new Color("#3b82f6"));

        foreach (var o in _world.Orbs.Pool)
        {
            if (!o.Active) continue;
            DrawCircle(new Vector2(o.Pos.X, o.Pos.Y), 9f, new Color("#c084fc"));
        }
    }
}
