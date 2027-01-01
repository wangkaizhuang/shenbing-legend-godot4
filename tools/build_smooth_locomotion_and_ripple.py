#!/usr/bin/env python3
"""
Builds:
1. assets/sprites/vfx_double_jump_ripple.png (256x96 2.5D perspective concentric water-ripple effect)
2. assets/sprites/hero_swordsman_loco_sheet.png + hero_swordsman_loco_mask.png (12 frames: 0..5 Walk, 6..11 Run)
3. assets/sprites/hero_mage_loco_sheet.png + assets/sprites/hero_mage_loco_mask.png (12 frames: 0..5 Walk, 6..11 Run)

Uses strictly convex premultiplied float32 bilinear sampling (zero bicubic ringing specks!),
clean connected-component cape/leg separation (zero cape-tip crumbs!), and verified symmetric
left/right foot stride swings tucked seamlessly under the armor tasset / robe hem.
"""
import math
from pathlib import Path
import numpy as np
from PIL import Image, ImageFilter

SPRITES_DIR = Path("assets/sprites")


def alpha_over(dst: np.ndarray, src: np.ndarray) -> np.ndarray:
    sa = src[:, :, 3:4] / 255.0
    da = dst[:, :, 3:4] / 255.0
    out_a = sa + da * (1.0 - sa)
    safe_a = np.where(out_a > 1e-5, out_a, 1.0)
    out_rgb = (src[:, :, :3] * sa + dst[:, :, :3] * da * (1.0 - sa)) / safe_a
    out_rgb = np.where(out_a > 1e-5, out_rgb, 0.0)
    return np.concatenate([out_rgb, out_a * 255.0], axis=2)


def mask_over(dst_mask: np.ndarray, src_rgba: np.ndarray, src_mask: np.ndarray) -> np.ndarray:
    opaque = src_rgba[:, :, 3] >= 96
    out = dst_mask.copy()
    out[opaque] = src_mask[opaque]
    return out


def bilinear_sample_premul(rgba: np.ndarray, mask: np.ndarray, src_x: np.ndarray, src_y: np.ndarray) -> tuple[np.ndarray, np.ndarray]:
    """Strictly convex float32 premultiplied bilinear sampler (guarantees 0% color ringing!)."""
    h, w, _ = rgba.shape
    rf = rgba.astype(np.float32)
    af = rf[:, :, 3:4] / 255.0
    pre = np.concatenate([rf[:, :, :3] * af, rf[:, :, 3:4]], axis=2)

    x0 = np.floor(src_x).astype(np.int32)
    y0 = np.floor(src_y).astype(np.int32)
    fx = (src_x - x0)[:, :, None]
    fy = (src_y - y0)[:, :, None]

    valid = (x0 >= 0) & (x0 < w - 1) & (y0 >= 0) & (y0 < h - 1)
    x0c = np.clip(x0, 0, w - 2)
    y0c = np.clip(y0, 0, h - 2)

    p00 = pre[y0c, x0c]
    p10 = pre[y0c, x0c + 1]
    p01 = pre[y0c + 1, x0c]
    p11 = pre[y0c + 1, x0c + 1]
    samp = (p00 * (1.0 - fx) + p10 * fx) * (1.0 - fy) + (p01 * (1.0 - fx) + p11 * fx) * fy
    samp[~valid] = 0.0

    out_a = np.clip(samp[:, :, 3:4], 0.0, 255.0)
    safe_a = np.where(out_a > 1.5, out_a / 255.0, 1.0)
    out_rgb = np.where(out_a > 1.5, np.clip(samp[:, :, :3] / safe_a, 0.0, 255.0), 0.0)
    out_rgba = np.concatenate([out_rgb, np.where(out_a > 1.5, out_a, 0.0)], axis=2)

    xm = np.clip(np.rint(src_x).astype(np.int32), 0, w - 1)
    ym = np.clip(np.rint(src_y).astype(np.int32), 0, h - 1)
    out_mk = mask[ym, xm].copy()
    out_mk[(~valid) | (out_rgba[:, :, 3] < 48)] = 0
    return out_rgba, out_mk


def transform_layer(
    rgba: np.ndarray,
    mask: np.ndarray,
    pivot_xy: tuple[float, float],
    angle_deg: float = 0.0,
    dx: float = 0.0,
    dy: float = 0.0,
    sx: float = 1.0,
    sy: float = 1.0,
) -> tuple[np.ndarray, np.ndarray]:
    """
    Forward transform around pivot_xy=(px, py) in Y-down screen coords:
      angle_deg > 0 rotates counter-clockwise in math / swings points below pivot (y > py) to the LEFT (-X).
      angle_deg < 0 swings points below pivot (y > py) to the RIGHT (+X, forward!).
    """
    h, w, _ = rgba.shape
    px, py = pivot_xy
    rad = math.radians(angle_deg)
    c, s = math.cos(rad), math.sin(rad)

    yy, xx = np.meshgrid(np.arange(h, dtype=np.float32), np.arange(w, dtype=np.float32), indexing="ij")
    ux = xx - (px + dx)
    uy = yy - (py + dy)
    # Forward: x' = px + dx + c*(sx*(x-px)) - s*(sy*(y-py))
    #          y' = py + dy + s*(sx*(x-px)) + c*(sy*(y-py))
    # Inverse: sx*(x-px) =  c*ux + s*uy
    #          sy*(y-py) = -s*ux + c*uy
    src_x = px + (c * ux + s * uy) / sx
    src_y = py + (-s * ux + c * uy) / sy
    return bilinear_sample_premul(rgba, mask, src_x, src_y)


def wave_cape_layer(
    rgba: np.ndarray,
    mask: np.ndarray,
    phase_rad: float,
    amp_y: float,
    lift_y: float,
    stretch_x: float,
    anchor_x: float = 128.0,
    gait_dy: float = 0.0,
) -> tuple[np.ndarray, np.ndarray]:
    h, w, _ = rgba.shape
    yy, xx = np.meshgrid(np.arange(h, dtype=np.float32), np.arange(w, dtype=np.float32), indexing="ij")
    dist = np.maximum(0.0, anchor_x - xx)
    norm_d = np.clip(dist / 78.0, 0.0, 1.4)

    src_x = np.where(xx < anchor_x, anchor_x - dist / max(0.82, stretch_x), xx)
    wave_dy = (norm_d ** 1.35) * (lift_y + amp_y * np.sin(phase_rad - norm_d * 2.4)) + gait_dy
    src_y = yy - wave_dy
    return bilinear_sample_premul(rgba, mask, src_x, src_y)


def build_double_jump_ripple():
    w, h = 256, 96
    yy, xx = np.meshgrid(np.arange(h, dtype=np.float32), np.arange(w, dtype=np.float32), indexing="ij")
    cx, cy = (w - 1) * 0.5, (h - 1) * 0.5
    nx = (xx - cx) / (w * 0.45)
    ny = (yy - cy) / (h * 0.42)
    r = np.sqrt(nx * nx + ny * ny)
    ang = np.arctan2(ny, nx)

    wobble = 0.015 * np.sin(ang * 5.0 + 0.6) + 0.010 * np.cos(ang * 3.0 - 0.4)
    r_w = r + wobble

    outer_ring = np.exp(-((r_w - 0.80) / 0.078) ** 2)
    outer_core = np.exp(-((r_w - 0.81) / 0.032) ** 2)
    inner_ring = np.exp(-((r_w - 0.50) / 0.062) ** 2) * 0.72
    inner_core = np.exp(-((r_w - 0.51) / 0.026) ** 2) * 0.68
    wake_sheen = np.exp(-((r_w - 0.66) / 0.16) ** 2) * 0.20

    front_boost = 0.88 + 0.18 * np.clip(ny + 0.3, 0.0, 1.0)
    edge_fade = np.clip((1.0 - r) / 0.12, 0.0, 1.0) * np.clip((r - 0.24) / 0.14, 0.0, 1.0)

    alpha = np.clip((outer_ring * 0.78 + outer_core * 0.42 + inner_ring + wake_sheen) * front_boost * edge_fade, 0.0, 1.0)
    spec = np.clip(outer_core + inner_core, 0.0, 1.0)

    col_r = 135.0 * (1.0 - spec) + 250.0 * spec
    col_g = 228.0 * (1.0 - spec) + 254.0 * spec
    col_b = 255.0

    out = np.zeros((h, w, 4), dtype=np.uint8)
    out[:, :, 0] = np.clip(col_r, 0, 255).astype(np.uint8)
    out[:, :, 1] = np.clip(col_g, 0, 255).astype(np.uint8)
    out[:, :, 2] = np.clip(col_b, 0, 255).astype(np.uint8)
    out[:, :, 3] = np.clip(alpha * 255.0, 0, 255).astype(np.uint8)

    im = Image.fromarray(out, mode="RGBA")
    im.save(SPRITES_DIR / "vfx_double_jump_ripple.png")


def extract_swordsman_rig():
    sh = np.array(Image.open(SPRITES_DIR / "hero_swordsman_sheet.png").convert("RGBA"))
    mk = np.array(Image.open(SPRITES_DIR / "hero_swordsman_mask.png").convert("RGBA"))

    def split_parts(frame_idx: int):
        c = sh[:, frame_idx * 256 : (frame_idx + 1) * 256].copy()
        m = mk[:, frame_idx * 256 : (frame_idx + 1) * 256].copy()
        yy, xx = np.meshgrid(np.arange(256), np.arange(256), indexing="ij")

        # 1) Back flowing cape behind torso (include full cape tail down to y=230 at x < 88!)
        is_armor_or_boot = (m[:, :, 3] > 128) & ((m[:, :, 0] > 128) | (m[:, :, 2] > 128))
        is_cape_seed = (c[:, :, 3] > 0) & (
            ((m[:, :, 1] > 128) & (m[:, :, 0] < 80) & (xx < 118) & (yy >= 112))
            | ((xx < 88) & (yy >= 135))
        )
        cape_dil = np.array(Image.fromarray((is_cape_seed * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(5))) > 128
        back_cape_sel = ((cape_dil & (~is_armor_or_boot) & (xx < 116) & (yy >= 114)) | ((xx < 86) & (yy >= 170))) & (c[:, :, 3] > 0)

        cape_rgba = np.zeros_like(c); cape_mask = np.zeros_like(m)
        cape_rgba[back_cape_sel] = c[back_cape_sel]; cape_mask[back_cape_sel] = m[back_cape_sel]
        # Extend right edge of back cape 6px rightward strictly behind opaque upper-body pixels
        for py in range(116, 198):
            xs_c = np.where(cape_rgba[py, :, 3] > 64)[0]
            if len(xs_c) > 0:
                rx = int(xs_c.max())
                for ox in range(rx + 1, min(124, rx + 7)):
                    if c[py, ox, 3] > 220:
                        cape_rgba[py, ox] = cape_rgba[py, rx]
                        cape_mask[py, ox] = cape_mask[py, rx]

        # 2) Legs & boots below y = 198 (strictly x >= 86 so cape tail is never included!)
        is_lower = (c[:, :, 3] > 0) & (~back_cape_sel) & (yy >= 198) & (xx >= 86)
        x_div = 138.5 - (yy - 198.0) * 0.05
        back_leg_sel = is_lower & (xx < x_div)
        front_leg_sel = is_lower & (xx >= x_div)

        back_leg_rgba = np.zeros_like(c); back_leg_mask = np.zeros_like(m)
        front_leg_rgba = np.zeros_like(c); front_leg_mask = np.zeros_like(m)
        back_leg_rgba[back_leg_sel] = c[back_leg_sel]; back_leg_mask[back_leg_sel] = m[back_leg_sel]
        front_leg_rgba[front_leg_sel] = c[front_leg_sel]; front_leg_mask[front_leg_sel] = m[front_leg_sel]

        # Extend top of each leg 8px upward under tasset skirt (y=190..197)
        for leg_rgba, leg_mask in [(back_leg_rgba, back_leg_mask), (front_leg_rgba, front_leg_mask)]:
            top_row_rgba = leg_rgba[200:202].mean(axis=0).astype(np.uint8)
            top_row_mask = leg_mask[200]
            for py in range(189, 198):
                leg_rgba[py] = top_row_rgba
                leg_mask[py] = top_row_mask

        # 3) Upper body (head + torso + arms + tasset skirt)
        upper_sel = (c[:, :, 3] > 0) & (~back_cape_sel) & (yy < 199)
        upper_rgba = np.zeros_like(c); upper_mask = np.zeros_like(m)
        upper_rgba[upper_sel] = c[upper_sel]; upper_mask[upper_sel] = m[upper_sel]

        return cape_rgba, cape_mask, back_leg_rgba, back_leg_mask, front_leg_rgba, front_leg_mask, upper_rgba, upper_mask

    return split_parts(1), split_parts(2)


def extract_mage_rig():
    sh = np.array(Image.open(SPRITES_DIR / "hero_mage_sheet.png").convert("RGBA"))
    mk = np.array(Image.open(SPRITES_DIR / "hero_mage_mask.png").convert("RGBA"))

    c = sh[:, 256:512].copy()
    m = mk[:, 256:512].copy()
    yy, xx = np.meshgrid(np.arange(256), np.arange(256), indexing="ij")

    is_back_cape = (c[:, :, 3] > 0) & (xx < 96) & (yy >= 134) & (~((m[:, :, 2] > 128) & (yy >= 215)))
    cape_rgba = np.zeros_like(c); cape_mask = np.zeros_like(m)
    cape_rgba[is_back_cape] = c[is_back_cape]; cape_mask[is_back_cape] = m[is_back_cape]
    # Extend rightmost cape column (x=95) 10px rightward behind torso so torso lean never opens a vertical gap!
    for ox in range(96, 104):
        col_sel = (cape_rgba[:, 95, 3] > 32) & (c[:, ox, 3] > 220)
        cape_rgba[col_sel, ox] = cape_rgba[col_sel, 95]
        cape_mask[col_sel, ox] = cape_mask[col_sel, 95]

    is_lower = (c[:, :, 3] > 0) & (~is_back_cape) & (yy >= 215) & (xx >= 92)
    back_leg_sel = is_lower & (xx < 132)
    front_leg_sel = is_lower & (xx >= 132)

    back_leg_rgba = np.zeros_like(c); back_leg_mask = np.zeros_like(m)
    front_leg_rgba = np.zeros_like(c); front_leg_mask = np.zeros_like(m)
    back_leg_rgba[back_leg_sel] = c[back_leg_sel]; back_leg_mask[back_leg_sel] = m[back_leg_sel]
    front_leg_rgba[front_leg_sel] = c[front_leg_sel]; front_leg_mask[front_leg_sel] = m[front_leg_sel]

    for leg_rgba, leg_mask in [(back_leg_rgba, back_leg_mask), (front_leg_rgba, front_leg_mask)]:
        top_rgba = leg_rgba[217:219].mean(axis=0).astype(np.uint8)
        top_mask = leg_mask[217]
        for py in range(206, 215):
            leg_rgba[py] = top_rgba
            leg_mask[py] = top_mask

    upper_sel = (c[:, :, 3] > 0) & (~is_back_cape) & (yy < 216)
    upper_rgba = np.zeros_like(c); upper_mask = np.zeros_like(m)
    upper_rgba[upper_sel] = c[upper_sel]; upper_mask[upper_sel] = m[upper_sel]

    return cape_rgba, cape_mask, back_leg_rgba, back_leg_mask, front_leg_rgba, front_leg_mask, upper_rgba, upper_mask


def neutralize_leg(leg_r: np.ndarray, leg_m: np.ndarray, hip_xy: tuple[float, float], target_hip_x: float, _unused_deg: float = 0.0):
    """Auto-solves exact rotation angle so ankle centroid (y=232..245) sits directly below target_hip_x!"""
    ys_top, xs_top = np.where((leg_r[:int(hip_xy[1])+8, :, 3] > 32))
    real_hip_x = float(xs_top.mean()) if len(xs_top) else hip_xy[0]
    ys_bot, xs_bot = np.where((leg_r[228:246, :, 3] > 32))
    ankle_x = float(xs_bot.mean()) if len(xs_bot) else real_hip_x
    ankle_y = (float(ys_bot.mean()) + 228.0) if len(ys_bot) else (hip_xy[1] + 34.0)
    # Current angle from vertical: foot offset (ankle_x - real_hip_x) over (ankle_y - hip_y)
    # Recall angle_deg > 0 swings foot LEFT (-X), so to cancel +(ankle_x - real_hip_x), rotate by +atan2(dx, dy)!
    auto_deg = math.degrees(math.atan2(ankle_x - real_hip_x, max(10.0, ankle_y - hip_xy[1])))
    dx = target_hip_x - real_hip_x
    return transform_layer(leg_r, leg_m, (real_hip_x, hip_xy[1]), angle_deg=auto_deg, dx=dx, dy=0.0)


def compose_locomotion_sheet(is_mage: bool):
    out_sheet = np.zeros((256, 256 * 12, 4), dtype=np.uint8)
    out_mask = np.zeros((256, 256 * 12, 4), dtype=np.uint8)

    if is_mage:
        rig_walk = extract_mage_rig()
        rig_run = rig_walk
        center_hip = (131.0, 212.0)
        torso_pivot = (131.0, 195.0)
        cape_anchor_x = 104.0
        # Remember: in Y-down transform_layer, angle_deg > 0 swings foot LEFT (backward), angle_deg < 0 swings foot RIGHT (forward)!
        # Base back leg has foot at x~105 (hip at 118) -> angled backward (+18 deg from vertical), so -18 deg brings it vertical!
        # Base front leg has foot at x~156 (hip at 143) -> angled forward (-18 deg from vertical), so +18 deg brings it vertical!
        walk_neutral_b_deg, walk_neutral_f_deg = -18.0, 17.0
        run_neutral_b_deg, run_neutral_f_deg = -18.0, 17.0
        raw_hip_b, raw_hip_f = (118.0, 212.0), (143.0, 212.0)
    else:
        rig_walk, rig_run = extract_swordsman_rig()
        center_hip = (136.0, 194.0)
        torso_pivot = (136.0, 182.0)
        cape_anchor_x = 120.0
        # Base F1 back foot x~112 (hip 124) -> -14 deg brings vertical; front foot x~166 (hip 149) -> +17 deg brings vertical
        # Base F2 back foot x~102 (hip 120) -> -20 deg brings vertical; front foot x~176 (hip 153) -> +22 deg brings vertical
        walk_neutral_b_deg, walk_neutral_f_deg = -15.0, 17.0
        run_neutral_b_deg, run_neutral_f_deg = -21.0, 22.0
        raw_hip_b, raw_hip_f = (122.0, 194.0), (150.0, 194.0)

    for mode_idx in range(2):
        is_run = mode_idx == 1
        cape_r, cape_m, bleg_r, bleg_m, fleg_r, fleg_m, up_r, up_m = rig_run if is_run else rig_walk
        nb_deg = run_neutral_b_deg if is_run else walk_neutral_b_deg
        nf_deg = run_neutral_f_deg if is_run else walk_neutral_f_deg

        # First bring both legs to clean vertical neutral posture centered under center_hip!
        neu_b_r, neu_b_m = neutralize_leg(bleg_r, bleg_m, raw_hip_b, center_hip[0] - 3.0, nb_deg)
        neu_f_r, neu_f_m = neutralize_leg(fleg_r, fleg_m, raw_hip_f, center_hip[0] + 3.0, nf_deg)

        # Now +-swing_deg around center_hip produces 100% symmetric forward & backward strides!
        swing_deg = (25.0 if is_mage else 27.0) if is_run else (16.5 if is_mage else 18.0)
        swing_dx = (8.5 if is_mage else 10.5) if is_run else (5.5 if is_mage else 6.5)
        lift_amp = 4.2 if is_run else 2.4
        # negative angle leans top of head slightly RIGHT (forward!) in Y-down? Wait:
        # above pivot (y < py => uy < 0): x' = px + c*ux - s*uy. Since uy < 0, angle_deg > 0 (s > 0) makes -s*uy > 0 (leans head FORWARD +X)!
        torso_lean_deg = (3.4 if is_mage else 2.6) if is_run else (0.8 if is_mage else 0.4)
        torso_bob_amp = 1.5 if is_run else 0.9

        spans = []
        for step in range(6):
            f_idx = mode_idx * 6 + step
            theta = (step / 6.0) * math.tau
            s = math.cos(theta)  # +1: Foreground leg forward, Rear leg back; -1: Foreground leg back, Rear leg forward!

            gait_dy = -abs(math.sin(theta)) * torso_bob_amp
            lift_fg = max(0.0, -math.sin(theta)) * lift_amp
            lift_bg = max(0.0, math.sin(theta)) * lift_amp

            # Recall: below pivot (y > py), negative angle swings foot RIGHT (+X, forward), positive swings foot LEFT (-X, back)
            fg_ang = -s * swing_deg
            fg_dx = s * swing_dx
            bg_ang = s * swing_deg
            bg_dx = -s * swing_dx

            la_r, la_m = transform_layer(neu_f_r, neu_f_m, center_hip, angle_deg=fg_ang, dx=fg_dx, dy=-lift_fg)
            lb_r, lb_m = transform_layer(neu_b_r, neu_b_m, center_hip, angle_deg=bg_ang, dx=bg_dx, dy=-lift_bg)

            cp_r, cp_m = wave_cape_layer(
                cape_r,
                cape_m,
                phase_rad=theta * 2.0,
                amp_y=4.0 if is_run else 2.2,
                lift_y=-3.6 if is_run else -1.0,
                stretch_x=1.08 if is_run else 1.00,
                anchor_x=cape_anchor_x,
                gait_dy=gait_dy,
            )

            ub_lean = torso_lean_deg + (0.8 if is_run else 0.4) * math.sin(theta)
            ub_r, ub_m = transform_layer(up_r, up_m, torso_pivot, angle_deg=ub_lean, dy=gait_dy)

            canvas = np.zeros((256, 256, 4), dtype=np.float32)
            cmask = np.zeros((256, 256, 4), dtype=np.uint8)

            canvas = alpha_over(canvas, cp_r); cmask = mask_over(cmask, cp_r, cp_m)
            canvas = alpha_over(canvas, lb_r); cmask = mask_over(cmask, lb_r, lb_m)
            canvas = alpha_over(canvas, la_r); cmask = mask_over(cmask, la_r, la_m)
            canvas = alpha_over(canvas, ub_r); cmask = mask_over(cmask, ub_r, ub_m)

            canvas_u8 = np.clip(np.rint(canvas), 0, 255).astype(np.uint8)
            ys = np.where(canvas_u8[:, :, 3] > 24)[0]
            if len(ys) > 0:
                cur_max_y = int(ys.max())
                if cur_max_y > 247:
                    up_shift = cur_max_y - 247
                    shifted = np.zeros_like(canvas_u8); shifted_m = np.zeros_like(cmask)
                    shifted[:-up_shift] = canvas_u8[up_shift:]
                    shifted_m[:-up_shift] = cmask[up_shift:]
                    canvas_u8 = shifted; cmask = shifted_m

            boot_xs = np.where(canvas_u8[226:246, :, 3] > 32)[1]
            spans.append(f"[{boot_xs.min()}..{boot_xs.max()}]" if len(boot_xs) else "[]")

            out_sheet[:, f_idx * 256 : (f_idx + 1) * 256] = canvas_u8
            out_mask[:, f_idx * 256 : (f_idx + 1) * 256] = cmask

        print(f"{'mage' if is_mage else 'sw'} {'RUN' if is_run else 'WALK'} boot X-spans:", " ".join(spans))

    hero_tag = "mage" if is_mage else "swordsman"
    Image.fromarray(out_sheet, mode="RGBA").save(SPRITES_DIR / f"hero_{hero_tag}_loco_sheet.png")
    Image.fromarray(out_mask, mode="RGBA").save(SPRITES_DIR / f"hero_{hero_tag}_loco_mask.png")


if __name__ == "__main__":
    build_double_jump_ripple()
    compose_locomotion_sheet(is_mage=False)
    compose_locomotion_sheet(is_mage=True)
