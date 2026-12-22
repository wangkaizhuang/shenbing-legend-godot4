using Godot;
using ShenbingLegend.Core.Simulation;

namespace ShenbingLegend.Presentation.Godot;

/// <summary>
/// Reads PhysicalKeycode directly to prevent Chinese IME interference per SDD Ch9.1.
/// </summary>
public sealed class InputRouter
{
    private bool _p1JumpPrev, _p1SwapPrev, _p1Skill1Prev;
    private bool _p2JumpPrev, _p2SwapPrev, _p2Skill1Prev;

    public InputFrame SampleP1()
    {
        int mx = (Input.IsPhysicalKeyPressed(Key.D) ? 1 : 0) - (Input.IsPhysicalKeyPressed(Key.A) ? 1 : 0);
        int my = (Input.IsPhysicalKeyPressed(Key.S) ? 1 : 0) - (Input.IsPhysicalKeyPressed(Key.W) ? 1 : 0);
        bool jumpNow = Input.IsPhysicalKeyPressed(Key.K) || Input.IsPhysicalKeyPressed(Key.Space);
        bool swapNow = Input.IsPhysicalKeyPressed(Key.C);
        bool sk1Now = Input.IsPhysicalKeyPressed(Key.Key1);

        var frame = new InputFrame
        {
            MoveX = mx,
            MoveY = my,
            JumpPressed = jumpNow && !_p1JumpPrev,
            JumpHeld = jumpNow,
            AttackHeld = Input.IsPhysicalKeyPressed(Key.J),
            SwapLoadoutPressed = swapNow && !_p1SwapPrev,
            SkillSlotPressed = (sk1Now && !_p1Skill1Prev) ? 1 : 0
        };
        _p1JumpPrev = jumpNow; _p1SwapPrev = swapNow; _p1Skill1Prev = sk1Now;
        return frame;
    }

    public InputFrame SampleP2()
    {
        int mx = (Input.IsPhysicalKeyPressed(Key.Right) ? 1 : 0) - (Input.IsPhysicalKeyPressed(Key.Left) ? 1 : 0);
        int my = (Input.IsPhysicalKeyPressed(Key.Down) ? 1 : 0) - (Input.IsPhysicalKeyPressed(Key.Up) ? 1 : 0);
        bool jumpNow = Input.IsPhysicalKeyPressed(Key.Kp2);
        bool swapNow = Input.IsPhysicalKeyPressed(Key.Kp0);
        bool sk1Now = Input.IsPhysicalKeyPressed(Key.Kp4);

        var frame = new InputFrame
        {
            MoveX = mx,
            MoveY = my,
            JumpPressed = jumpNow && !_p2JumpPrev,
            JumpHeld = jumpNow,
            AttackHeld = Input.IsPhysicalKeyPressed(Key.Kp1),
            SwapLoadoutPressed = swapNow && !_p2SwapPrev,
            SkillSlotPressed = (sk1Now && !_p2Skill1Prev) ? 1 : 0
        };
        _p2JumpPrev = jumpNow; _p2SwapPrev = swapNow; _p2Skill1Prev = sk1Now;
        return frame;
    }
}
