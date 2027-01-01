using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Godot;
using ShenbingLegend.Core.Simulation;

namespace ShenbingLegend.Presentation.Godot;

/// <summary>
/// Configurable PhysicalKeycode input router (prevents Chinese IME interference).
/// Default layout (v2): 1P uses Arrow Keys + Numpad; 2P uses WASD + J/K/L + 1~6 + Q/E/C/V/R.
/// Supports full custom key rebinding for 1P, 2P, and global RPG system shortcuts (Shop, Bag, Map, Interact, Guide), persisted to JSON.
/// </summary>
public sealed class InputRouter
{
    public const int CurrentLayoutVersion = 2;
    private const string LayoutVersionKey = "_layout_version";

    public readonly record struct BindingSpec(string Id, string Label, Key DefaultKey);

    public static readonly BindingSpec[] P1Specs =
    {
        new("p1_left",      "向左移动",   Key.Left),
        new("p1_right",     "向右移动",   Key.Right),
        new("p1_up",        "向上/组合",  Key.Up),
        new("p1_down",      "向下/下穿",  Key.Down),
        new("p1_jump",      "跳跃",       Key.Kp2),
        new("p1_attack",    "普通攻击",   Key.Kp1),
        new("p1_combo",     "突刺/闪现",  Key.Kp3),
        new("p1_swap",      "切换武器",   Key.Kp0),
        new("p1_sk1",       "技能 1",     Key.Kp4),
        new("p1_sk2",       "技能 2",     Key.Kp5),
        new("p1_sk3",       "技能 3",     Key.Kp6),
        new("p1_sk4",       "技能 4",     Key.Kp7),
        new("p1_item1",     "物品栏 1",   Key.Kp8),
        new("p1_item2",     "物品栏 2",   Key.Kp9),
        new("p1_item3",     "物品栏 3",   Key.KpDivide),
        new("p1_item4",     "物品栏 4",   Key.KpMultiply),
        new("p1_sp_mode",   "宠物模式",   Key.KpPeriod),
        new("p1_sp_switch", "宠物背包",   Key.P),
        new("p1_pet_fuse",  "灵宠化铠",   Key.KpSubtract),
    };

    public static readonly BindingSpec[] P2Specs =
    {
        new("p2_left",      "向左移动",   Key.A),
        new("p2_right",     "向右移动",   Key.D),
        new("p2_up",        "向上/组合",  Key.W),
        new("p2_down",      "向下/下穿",  Key.S),
        new("p2_jump",      "跳跃",       Key.K),
        new("p2_attack",    "普通攻击",   Key.J),
        new("p2_combo",     "突刺/闪现",  Key.L),
        new("p2_swap",      "切换武器",   Key.C),
        new("p2_sk1",       "技能 1",     Key.Key1),
        new("p2_sk2",       "技能 2",     Key.Key2),
        new("p2_sk3",       "技能 3",     Key.Key3),
        new("p2_sk4",       "技能 4",     Key.Key4),
        new("p2_item1",     "物品栏 1",   Key.Q),
        new("p2_item2",     "物品栏 2",   Key.E),
        new("p2_item3",     "物品栏 3",   Key.Key5),
        new("p2_item4",     "物品栏 4",   Key.Key6),
        new("p2_sp_mode",   "宠物模式",   Key.V),
        new("p2_sp_switch", "宠物背包",   Key.Bracketright),
        new("p2_pet_fuse",  "灵宠化铠",   Key.R),
    };

    public static readonly BindingSpec[] SystemSpecs =
    {
        new("sys_shop",     "神兵商店",       Key.O),
        new("sys_bag",      "共享背包",       Key.B),
        new("sys_map",      "世界大地图",     Key.G),
        new("sys_interact", "建筑/铁匠交互",  Key.F),
        new("sys_guide",    "冒险操作指南",   Key.H),
    };

    public static readonly BindingSpec[] MenuTabSpecs =
    {
        new("sys_shop",     "神兵商店 (与背包同级)", Key.O),
        new("sys_bag",      "共享背包",             Key.B),
        new("p1_sp_switch", "1P 灵宠背包",          Key.P),
        new("p2_sp_switch", "2P 灵宠背包",          Key.Bracketright),
        new("sys_map",      "世界大地图",           Key.G),
        new("sys_interact", "场景建筑/铁匠交互",    Key.F),
        new("sys_guide",    "冒险操作指南",         Key.H),
    };

    private static readonly Dictionary<string, Key> LegacyV1Defaults = new()
    {
        ["p1_left"] = Key.A,
        ["p1_right"] = Key.D,
        ["p1_up"] = Key.W,
        ["p1_down"] = Key.S,
        ["p1_jump"] = Key.K,
        ["p1_attack"] = Key.J,
        ["p1_combo"] = Key.L,
        ["p1_swap"] = Key.C,
        ["p1_sk1"] = Key.Key1,
        ["p1_sk2"] = Key.Key2,
        ["p1_sk3"] = Key.Key3,
        ["p1_sk4"] = Key.Key4,
        ["p1_item1"] = Key.Q,
        ["p1_item2"] = Key.E,
        ["p1_item3"] = Key.Key5,
        ["p1_item4"] = Key.Key6,
        ["p1_sp_mode"] = Key.V,
        ["p1_sp_switch"] = Key.P,
        ["p1_pet_fuse"] = Key.R,
        ["p2_left"] = Key.Left,
        ["p2_right"] = Key.Right,
        ["p2_up"] = Key.Up,
        ["p2_down"] = Key.Down,
        ["p2_jump"] = Key.Kp2,
        ["p2_attack"] = Key.Kp1,
        ["p2_combo"] = Key.Kp3,
        ["p2_swap"] = Key.Kp0,
        ["p2_sk1"] = Key.Kp4,
        ["p2_sk2"] = Key.Kp5,
        ["p2_sk3"] = Key.Kp6,
        ["p2_sk4"] = Key.Kp7,
        ["p2_item1"] = Key.Kp8,
        ["p2_item2"] = Key.Kp9,
        ["p2_item3"] = Key.KpDivide,
        ["p2_item4"] = Key.KpMultiply,
        ["p2_sp_mode"] = Key.Slash,
        ["p2_sp_switch"] = Key.Bracketright,
        ["p2_pet_fuse"] = Key.KpSubtract,
    };

    private readonly Dictionary<string, Key> _keys = new();
    private readonly HashSet<Key> _latchedPresses = new();
    private bool _p1JumpPrev, _p1AtkPrev, _p1SwapPrev, _p1LPrev, _p1SpModePrev, _p1FusePrev;
    private bool _p1Sk1Prev, _p1Sk2Prev, _p1Sk3Prev, _p1Sk4Prev;
    private bool _p1It1Prev, _p1It2Prev, _p1It3Prev, _p1It4Prev;
    private bool _p2JumpPrev, _p2AtkPrev, _p2SwapPrev, _p2LPrev, _p2SpModePrev, _p2FusePrev;
    private bool _p2Sk1Prev, _p2Sk2Prev, _p2Sk3Prev, _p2Sk4Prev;
    private bool _p2It1Prev, _p2It2Prev, _p2It3Prev, _p2It4Prev;
    private int _p1PrevMx, _p1LastTapDir, _p2PrevMx, _p2LastTapDir;
    private ulong _p1PressMs, _p1ReleaseMs, _p2PressMs, _p2ReleaseMs;
    private bool _p1TapArmed, _p2TapArmed;
    private bool _p1Sprinting, _p2Sprinting;

    public InputRouter()
    {
        ResetDefaults();
    }

    private static string NormalizeId(string id) => id switch
    {
        "p1_pot_hp" => "p1_item1",
        "p1_pot_mp" => "p1_item2",
        "p2_pot_hp" => "p2_item1",
        "p2_pot_mp" => "p2_item2",
        _ => id
    };

    public void ResetDefaults()
    {
        _keys.Clear();
        foreach (var s in P1Specs) _keys[s.Id] = s.DefaultKey;
        foreach (var s in P2Specs) _keys[s.Id] = s.DefaultKey;
        foreach (var s in SystemSpecs) _keys[s.Id] = s.DefaultKey;
    }

    public Key GetKey(string id) => _keys.TryGetValue(NormalizeId(id), out var k) ? k : Key.None;

    public static bool IsReservedSystemKey(Key key) =>
        key is Key.F5 or Key.F8 or Key.F9 or Key.Escape or Key.Enter or Key.KpEnter or Key.Tab;

    public void ResetState()
    {
        bool live = Engine.GetMainLoop() != null;
        _p1JumpPrev = live && (Pressed("p1_jump") || (GetKey("p1_jump") == Key.Kp2 && Input.IsPhysicalKeyPressed(Key.M)));
        _p1AtkPrev = live && (Pressed("p1_attack") || (GetKey("p1_attack") == Key.Kp1 && Input.IsPhysicalKeyPressed(Key.N)));
        _p1SwapPrev = live && (Pressed("p1_swap") || (GetKey("p1_swap") == Key.Kp0 && Input.IsPhysicalKeyPressed(Key.Period)));
        _p1LPrev = live && (Pressed("p1_combo") || (GetKey("p1_combo") == Key.Kp3 && Input.IsPhysicalKeyPressed(Key.Comma)));
        _p1SpModePrev = live && (Pressed("p1_sp_mode") || (GetKey("p1_sp_mode") == Key.KpPeriod && Input.IsPhysicalKeyPressed(Key.Slash)));
        _p1FusePrev = live && (Pressed("p1_pet_fuse") || (GetKey("p1_pet_fuse") == Key.KpSubtract && Input.IsPhysicalKeyPressed(Key.Semicolon)));
        _p1Sk1Prev = live && (Pressed("p1_sk1") || (GetKey("p1_sk1") == Key.Kp4 && Input.IsPhysicalKeyPressed(Key.Key7)));
        _p1Sk2Prev = live && (Pressed("p1_sk2") || (GetKey("p1_sk2") == Key.Kp5 && Input.IsPhysicalKeyPressed(Key.Key8)));
        _p1Sk3Prev = live && (Pressed("p1_sk3") || (GetKey("p1_sk3") == Key.Kp6 && Input.IsPhysicalKeyPressed(Key.Key9)));
        _p1Sk4Prev = live && (Pressed("p1_sk4") || (GetKey("p1_sk4") == Key.Kp7 && (Input.IsPhysicalKeyPressed(Key.KpAdd) || Input.IsPhysicalKeyPressed(Key.Key0))));
        _p1It1Prev = live && (Pressed("p1_item1") || (GetKey("p1_item1") == Key.Kp8 && Input.IsPhysicalKeyPressed(Key.Minus)));
        _p1It2Prev = live && (Pressed("p1_item2") || (GetKey("p1_item2") == Key.Kp9 && Input.IsPhysicalKeyPressed(Key.Equal)));
        _p1It3Prev = live && (Pressed("p1_item3") || (GetKey("p1_item3") == Key.KpDivide && Input.IsPhysicalKeyPressed(Key.Bracketleft)));
        _p1It4Prev = live && (Pressed("p1_item4") || (GetKey("p1_item4") == Key.KpMultiply && Input.IsPhysicalKeyPressed(Key.Backslash)));

        _p2JumpPrev = live && (Pressed("p2_jump") || (GetKey("p2_jump") == Key.K && Input.IsPhysicalKeyPressed(Key.Space)));
        _p2AtkPrev = live && Pressed("p2_attack");
        _p2SwapPrev = live && Pressed("p2_swap");
        _p2LPrev = live && Pressed("p2_combo");
        _p2SpModePrev = live && Pressed("p2_sp_mode");
        _p2FusePrev = live && Pressed("p2_pet_fuse");
        _p2Sk1Prev = live && Pressed("p2_sk1");
        _p2Sk2Prev = live && Pressed("p2_sk2");
        _p2Sk3Prev = live && Pressed("p2_sk3");
        _p2Sk4Prev = live && Pressed("p2_sk4");
        _p2It1Prev = live && Pressed("p2_item1");
        _p2It2Prev = live && Pressed("p2_item2");
        _p2It3Prev = live && Pressed("p2_item3");
        _p2It4Prev = live && Pressed("p2_item4");

        _p1PrevMx = _p2PrevMx = 0;
        _p1LastTapDir = _p2LastTapDir = 0;
        _p1PressMs = _p1ReleaseMs = _p2PressMs = _p2ReleaseMs = 0;
        _p1TapArmed = _p2TapArmed = false;
        _p1Sprinting = _p2Sprinting = false;
        _latchedPresses.Clear();
    }

    public void NotifyKeyEvent(Key physicalKey, bool pressed)
    {
        if (pressed && physicalKey != Key.None)
            _latchedPresses.Add(physicalKey);
    }

    private bool ConsumeLatch(Key key) => key != Key.None && _latchedPresses.Remove(key);

    private void SampleBinding(string id, Key alt1, Key alt2, ref bool prevPhys, out bool now, out bool edge)
    {
        Key primary = GetKey(id);
        bool phys = (primary != Key.None && Input.IsPhysicalKeyPressed(primary))
            || (alt1 != Key.None && Input.IsPhysicalKeyPressed(alt1))
            || (alt2 != Key.None && Input.IsPhysicalKeyPressed(alt2));
        bool latched = ConsumeLatch(primary) | ConsumeLatch(alt1) | ConsumeLatch(alt2);
        now = phys || latched;
        edge = (phys && !prevPhys) || latched;
        prevPhys = phys;
    }

    public string? FindConflictLabel(string id, Key key)
    {
        string norm = NormalizeId(id);
        foreach (var s in P1Specs)
            if (s.Id != norm && GetKey(s.Id) == key) return $"1P {s.Label}";
        foreach (var s in P2Specs)
            if (s.Id != norm && GetKey(s.Id) == key) return $"2P {s.Label}";
        foreach (var s in SystemSpecs)
            if (s.Id != norm && GetKey(s.Id) == key) return $"系统 {s.Label}";
        string? p1Fb = key switch
        {
            Key.N when norm != "p1_attack" && GetKey("p1_attack") == Key.Kp1 => "1P 普通攻击(备用键N)",
            Key.M when norm != "p1_jump" && GetKey("p1_jump") == Key.Kp2 => "1P 跳跃(备用键M)",
            Key.Comma when norm != "p1_combo" && GetKey("p1_combo") == Key.Kp3 => "1P 突刺/闪现(备用键,)",
            Key.Period when norm != "p1_swap" && GetKey("p1_swap") == Key.Kp0 => "1P 切换武器(备用键.)",
            Key.Key7 when norm != "p1_sk1" && GetKey("p1_sk1") == Key.Kp4 => "1P 技能1(备用键7)",
            Key.Key8 when norm != "p1_sk2" && GetKey("p1_sk2") == Key.Kp5 => "1P 技能2(备用键8)",
            Key.Key9 when norm != "p1_sk3" && GetKey("p1_sk3") == Key.Kp6 => "1P 技能3(备用键9)",
            Key.Key0 when norm != "p1_sk4" && GetKey("p1_sk4") == Key.Kp7 => "1P 技能4(备用键0)",
            Key.Minus when norm != "p1_item1" && GetKey("p1_item1") == Key.Kp8 => "1P 物品栏1(备用键-)",
            Key.Equal when norm != "p1_item2" && GetKey("p1_item2") == Key.Kp9 => "1P 物品栏2(备用键=)",
            Key.Bracketleft when norm != "p1_item3" && GetKey("p1_item3") == Key.KpDivide => "1P 物品栏3(备用键[)",
            Key.Backslash when norm != "p1_item4" && GetKey("p1_item4") == Key.KpMultiply => "1P 物品栏4(备用键\\)",
            Key.KpAdd when norm != "p1_sk4" && GetKey("p1_sk4") == Key.Kp7 => "1P 技能4(小键盘备用键+)",
            Key.Slash when norm != "p1_sp_mode" && GetKey("p1_sp_mode") == Key.KpPeriod => "1P 宠物模式(备用键/)",
            Key.Semicolon when norm != "p1_pet_fuse" && GetKey("p1_pet_fuse") == Key.KpSubtract => "1P 灵宠化铠(备用键;)",
            _ => null
        };
        if (p1Fb != null) return p1Fb;
        if (norm != "p2_jump" && key == Key.Space && GetKey("p2_jump") == Key.K)
            return "2P 跳跃(备用键Space)";
        return null;
    }

    public string? SetKey(string id, Key key)
    {
        if (key == Key.None || key == Key.Escape) return null;
        string norm = NormalizeId(id);
        string? conflict = FindConflictLabel(norm, key);
        _keys[norm] = key;
        if (IsReservedSystemKey(key)) return $"注意：[{FormatKeyName(key)}] 为系统固定快捷键，可能触发面板";
        if (conflict != null) return $"注意：[{FormatKeyName(key)}] 与 {conflict} 重复绑定";
        return null;
    }

    public string GetKeyLabel(string id) => FormatKeyName(GetKey(id));

    public static string FormatKeyName(Key key) => key switch
    {
        Key.Space => "Space",
        Key.Left => "←",
        Key.Right => "→",
        Key.Up => "↑",
        Key.Down => "↓",
        Key.Key0 => "0",
        Key.Key1 => "1",
        Key.Key2 => "2",
        Key.Key3 => "3",
        Key.Key4 => "4",
        Key.Key5 => "5",
        Key.Key6 => "6",
        Key.Key7 => "7",
        Key.Key8 => "8",
        Key.Key9 => "9",
        Key.Kp0 => "Num0",
        Key.Kp1 => "Num1",
        Key.Kp2 => "Num2",
        Key.Kp3 => "Num3",
        Key.Kp4 => "Num4",
        Key.Kp5 => "Num5",
        Key.Kp6 => "Num6",
        Key.Kp7 => "Num7",
        Key.Kp8 => "Num8",
        Key.Kp9 => "Num9",
        Key.KpAdd => "Num+",
        Key.KpSubtract => "Num-",
        Key.KpMultiply => "Num*",
        Key.KpDivide => "Num/",
        Key.KpEnter => "Num↵",
        Key.KpPeriod => "Num.",
        Key.Backslash => "\\",
        Key.Quoteleft => "`",
        Key.Minus => "-",
        Key.Equal => "=",
        Key.Slash => "/",
        Key.Comma => ",",
        Key.Period => ".",
        Key.Bracketleft => "[",
        Key.Bracketright => "]",
        Key.Semicolon => ";",
        Key.Apostrophe => "'",
        Key.Shift => "Shift",
        Key.Ctrl => "Ctrl",
        Key.Alt => "Alt",
        _ => key.ToString()
    };

    public void SaveToFile(string path)
    {
        try
        {
            var dict = new Dictionary<string, int>
            {
                [LayoutVersionKey] = CurrentLayoutVersion
            };
            foreach (var kv in _keys) dict[kv.Key] = (int)kv.Value;
            string json = JsonSerializer.Serialize(dict, new JsonSerializerOptions { WriteIndented = true });
            Directory.CreateDirectory(Path.GetDirectoryName(path) ?? ".");
            File.WriteAllText(path, json);
        }
        catch { }
    }

    private static bool IsLegacyV1DefaultMap(Dictionary<string, int> dict)
    {
        bool sawAnyKnownKey = false;
        foreach (var kv in dict)
        {
            if (kv.Key == LayoutVersionKey) continue;
            string norm = NormalizeId(kv.Key);
            if (!LegacyV1Defaults.TryGetValue(norm, out Key expectedLegacy)) continue;
            sawAnyKnownKey = true;
            if ((Key)kv.Value != expectedLegacy)
                return false;
        }
        return sawAnyKnownKey;
    }

    public void LoadFromFile(string path)
    {
        if (!File.Exists(path)) return;
        try
        {
            var dict = JsonSerializer.Deserialize<Dictionary<string, int>>(File.ReadAllText(path));
            if (dict == null) return;

            int savedVersion = dict.TryGetValue(LayoutVersionKey, out int v) ? v : 1;
            if (savedVersion < CurrentLayoutVersion && IsLegacyV1DefaultMap(dict))
            {
                ResetDefaults();
                SaveToFile(path);
                return;
            }

            foreach (var kv in dict)
            {
                if (kv.Key == LayoutVersionKey) continue;
                string norm = NormalizeId(kv.Key);
                if (_keys.ContainsKey(norm) && kv.Value > 0)
                    _keys[norm] = (Key)kv.Value;
            }
        }
        catch { }
    }

    private bool Pressed(string id) => Input.IsPhysicalKeyPressed(GetKey(id));

    private static bool UpdateSprint(
        int mx,
        ref int prevMx,
        ref int lastDir,
        ref ulong pressMs,
        ref ulong releaseMs,
        ref bool tapArmed,
        ref bool sprinting)
    {
        ulong now = Time.GetTicksMsec();
        if (mx == 0)
        {
            if (prevMx != 0)
            {
                if (!sprinting)
                    tapArmed = (now - pressMs) <= 260;
                releaseMs = now;
            }
            // 75ms same-direction neutral grace prevents micro-release during jump/attack from dropping active sprint
            if (sprinting && (now - releaseMs) > 75)
                sprinting = false;
        }
        else if (mx != prevMx)
        {
            if (sprinting && mx == lastDir && (now - releaseMs) <= 75)
            {
                // Seamless same-direction sprint continuation across <=75ms finger micro-gap
            }
            else if (tapArmed && mx == lastDir && (now - releaseMs) <= 250)
            {
                sprinting = true;
                tapArmed = false;
            }
            else if (mx == lastDir && (now - pressMs) <= 250)
            {
                sprinting = true;
                tapArmed = false;
            }
            else
            {
                sprinting = false;
            }
            lastDir = mx;
            pressMs = now;
        }
        prevMx = mx;
        return sprinting && mx != 0;
    }

    public InputFrame SampleP1(PlayerClass p1Class = PlayerClass.Mage)
    {
        bool rightPhys = Pressed("p1_right"), leftPhys = Pressed("p1_left");
        bool rightTap = ConsumeLatch(GetKey("p1_right")), leftTap = ConsumeLatch(GetKey("p1_left"));
        int mx = ((rightPhys || (rightTap && !leftPhys)) ? 1 : 0) - ((leftPhys || (leftTap && !rightPhys)) ? 1 : 0);

        bool downPhys = Pressed("p1_down"), upPhys = Pressed("p1_up");
        bool downTap = ConsumeLatch(GetKey("p1_down")), upTap = ConsumeLatch(GetKey("p1_up"));
        int my = ((downPhys || (downTap && !upPhys)) ? 1 : 0) - ((upPhys || (upTap && !downPhys)) ? 1 : 0);

        SampleBinding("p1_attack", GetKey("p1_attack") == Key.Kp1 ? Key.N : Key.None, Key.None, ref _p1AtkPrev, out bool atkNow, out bool atkEdge);
        SampleBinding("p1_jump", GetKey("p1_jump") == Key.Kp2 ? Key.M : Key.None, Key.None, ref _p1JumpPrev, out bool jumpNow, out bool jumpEdge);
        SampleBinding("p1_combo", GetKey("p1_combo") == Key.Kp3 ? Key.Comma : Key.None, Key.None, ref _p1LPrev, out _, out bool lEdge);
        SampleBinding("p1_swap", GetKey("p1_swap") == Key.Kp0 ? Key.Period : Key.None, Key.None, ref _p1SwapPrev, out _, out bool swapEdge);
        SampleBinding("p1_sk1", GetKey("p1_sk1") == Key.Kp4 ? Key.Key7 : Key.None, Key.None, ref _p1Sk1Prev, out _, out bool sk1Edge);
        SampleBinding("p1_sk2", GetKey("p1_sk2") == Key.Kp5 ? Key.Key8 : Key.None, Key.None, ref _p1Sk2Prev, out _, out bool sk2Edge);
        SampleBinding("p1_sk3", GetKey("p1_sk3") == Key.Kp6 ? Key.Key9 : Key.None, Key.None, ref _p1Sk3Prev, out _, out bool sk3Edge);
        SampleBinding("p1_sk4", GetKey("p1_sk4") == Key.Kp7 ? Key.KpAdd : Key.None, GetKey("p1_sk4") == Key.Kp7 ? Key.Key0 : Key.None, ref _p1Sk4Prev, out _, out bool sk4Edge);
        SampleBinding("p1_item1", GetKey("p1_item1") == Key.Kp8 ? Key.Minus : Key.None, Key.None, ref _p1It1Prev, out _, out bool it1Edge);
        SampleBinding("p1_item2", GetKey("p1_item2") == Key.Kp9 ? Key.Equal : Key.None, Key.None, ref _p1It2Prev, out _, out bool it2Edge);
        SampleBinding("p1_item3", GetKey("p1_item3") == Key.KpDivide ? Key.Bracketleft : Key.None, Key.None, ref _p1It3Prev, out _, out bool it3Edge);
        SampleBinding("p1_item4", GetKey("p1_item4") == Key.KpMultiply ? Key.Backslash : Key.None, Key.None, ref _p1It4Prev, out _, out bool it4Edge);
        SampleBinding("p1_sp_mode", GetKey("p1_sp_mode") == Key.KpPeriod ? Key.Slash : Key.None, Key.None, ref _p1SpModePrev, out _, out bool spModeEdge);
        SampleBinding("p1_pet_fuse", GetKey("p1_pet_fuse") == Key.KpSubtract ? Key.Semicolon : Key.None, Key.None, ref _p1FusePrev, out _, out bool spFuseEdge);

        int skillSlot = 0;
        if (sk1Edge) skillSlot = 1;
        else if (sk2Edge) skillSlot = 2;
        else if (sk3Edge) skillSlot = 3;
        else if (sk4Edge) skillSlot = 4;
        else if (p1Class == PlayerClass.Swordsman)
        {
            if (atkEdge && my < 0) skillSlot = 1;
            else if (lEdge && my > 0) skillSlot = 4;
            else if (lEdge) skillSlot = 3;
        }
        else if (p1Class == PlayerClass.Archer)
        {
            if (atkEdge && my < 0) skillSlot = 1;
            else if (lEdge && my < 0) skillSlot = 2;
            else if (lEdge && my > 0) skillSlot = 4;
            else if (lEdge) skillSlot = 3;
        }
        else
        {
            if (atkEdge && my < 0) skillSlot = 2;
            else if (lEdge) skillSlot = 3;
            else if (atkEdge && my > 0) skillSlot = 4;
        }

        int itemSlot = 0;
        if (it1Edge) itemSlot = 1;
        else if (it2Edge) itemSlot = 2;
        else if (it3Edge) itemSlot = 3;
        else if (it4Edge) itemSlot = 4;

        return new InputFrame
        {
            MoveX = mx,
            MoveY = my,
            JumpPressed = jumpEdge,
            JumpHeld = jumpNow,
            AttackPressed = skillSlot == 0 && atkEdge,
            AttackHeld = atkNow,
            PickupPressed = downPhys || downTap,
            SwapLoadoutPressed = swapEdge,
            SkillSlotPressed = skillSlot,
            ItemSlotPressed = itemSlot,
            CycleSpiritModePressed = spModeEdge,
            PetFusionPressed = spFuseEdge,
            SprintHeld = UpdateSprint(mx, ref _p1PrevMx, ref _p1LastTapDir, ref _p1PressMs, ref _p1ReleaseMs, ref _p1TapArmed, ref _p1Sprinting)
        };
    }

    public InputFrame SampleP2(PlayerClass p2Class = PlayerClass.Swordsman)
    {
        bool rightPhys = Pressed("p2_right"), leftPhys = Pressed("p2_left");
        bool rightTap = ConsumeLatch(GetKey("p2_right")), leftTap = ConsumeLatch(GetKey("p2_left"));
        int mx = ((rightPhys || (rightTap && !leftPhys)) ? 1 : 0) - ((leftPhys || (leftTap && !rightPhys)) ? 1 : 0);

        bool downPhys = Pressed("p2_down"), upPhys = Pressed("p2_up");
        bool downTap = ConsumeLatch(GetKey("p2_down")), upTap = ConsumeLatch(GetKey("p2_up"));
        int my = ((downPhys || (downTap && !upPhys)) ? 1 : 0) - ((upPhys || (upTap && !downPhys)) ? 1 : 0);

        SampleBinding("p2_jump", GetKey("p2_jump") == Key.K ? Key.Space : Key.None, Key.None, ref _p2JumpPrev, out bool jumpNow, out bool jumpEdge);
        SampleBinding("p2_attack", Key.None, Key.None, ref _p2AtkPrev, out bool atkNow, out bool atkEdge);
        SampleBinding("p2_combo", Key.None, Key.None, ref _p2LPrev, out _, out bool lEdge);
        SampleBinding("p2_swap", Key.None, Key.None, ref _p2SwapPrev, out _, out bool swapEdge);
        SampleBinding("p2_sk1", Key.None, Key.None, ref _p2Sk1Prev, out _, out bool sk1Edge);
        SampleBinding("p2_sk2", Key.None, Key.None, ref _p2Sk2Prev, out _, out bool sk2Edge);
        SampleBinding("p2_sk3", Key.None, Key.None, ref _p2Sk3Prev, out _, out bool sk3Edge);
        SampleBinding("p2_sk4", Key.None, Key.None, ref _p2Sk4Prev, out _, out bool sk4Edge);
        SampleBinding("p2_item1", Key.None, Key.None, ref _p2It1Prev, out _, out bool it1Edge);
        SampleBinding("p2_item2", Key.None, Key.None, ref _p2It2Prev, out _, out bool it2Edge);
        SampleBinding("p2_item3", Key.None, Key.None, ref _p2It3Prev, out _, out bool it3Edge);
        SampleBinding("p2_item4", Key.None, Key.None, ref _p2It4Prev, out _, out bool it4Edge);
        SampleBinding("p2_sp_mode", Key.None, Key.None, ref _p2SpModePrev, out _, out bool spModeEdge);
        SampleBinding("p2_pet_fuse", Key.None, Key.None, ref _p2FusePrev, out _, out bool spFuseEdge);

        int skillSlot = 0;
        if (sk1Edge) skillSlot = 1;
        else if (sk2Edge) skillSlot = 2;
        else if (sk3Edge) skillSlot = 3;
        else if (sk4Edge) skillSlot = 4;
        else if (p2Class == PlayerClass.Swordsman)
        {
            if (atkEdge && my < 0) skillSlot = 1;
            else if (lEdge && my > 0) skillSlot = 4;
            else if (lEdge) skillSlot = 3;
        }
        else if (p2Class == PlayerClass.Archer)
        {
            if (atkEdge && my < 0) skillSlot = 1;
            else if (lEdge && my < 0) skillSlot = 2;
            else if (lEdge && my > 0) skillSlot = 4;
            else if (lEdge) skillSlot = 3;
        }
        else
        {
            if (atkEdge && my < 0) skillSlot = 2;
            else if (lEdge) skillSlot = 3;
            else if (atkEdge && my > 0) skillSlot = 4;
        }

        int itemSlot = 0;
        if (it1Edge) itemSlot = 1;
        else if (it2Edge) itemSlot = 2;
        else if (it3Edge) itemSlot = 3;
        else if (it4Edge) itemSlot = 4;

        return new InputFrame
        {
            MoveX = mx,
            MoveY = my,
            JumpPressed = jumpEdge,
            JumpHeld = jumpNow,
            AttackPressed = skillSlot == 0 && atkEdge,
            AttackHeld = atkNow,
            PickupPressed = downPhys || downTap,
            SwapLoadoutPressed = swapEdge,
            SkillSlotPressed = skillSlot,
            ItemSlotPressed = itemSlot,
            CycleSpiritModePressed = spModeEdge,
            PetFusionPressed = spFuseEdge,
            SprintHeld = UpdateSprint(mx, ref _p2PrevMx, ref _p2LastTapDir, ref _p2PressMs, ref _p2ReleaseMs, ref _p2TapArmed, ref _p2Sprinting)
        };
    }
}
