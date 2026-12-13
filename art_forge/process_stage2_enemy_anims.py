import json
import math
import os
import shutil
import subprocess
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

ROOT = Path(r"C:\Users\favia\.gemini\antigravity\scratch\game-project")
ART_FORGE = ROOT / "art_forge"
BRAIN = Path(r"C:\Users\favia\.gemini\antigravity\brain\5bbca393-561b-447e-956a-26c235c6a8b5")
FINISH_SCRIPT = ROOT / ".agents" / "skills" / "video2dsprite" / "scripts" / "finish_frames.py"
ENEMIES_OUT = ROOT / "Project Rimba" / "Assets" / "Project" / "Art" / "Characters" / "Enemies"

RAW_SOURCES = {
    "torch_walk": (BRAIN / "sheet_walk_v2_1796568392414.jpg", ART_FORGE / "torch_logger-anim-raw" / "sheet_walk.jpg"),
    "torch_throw": (BRAIN / "sheet_throw_1796568430654.jpg", ART_FORGE / "torch_logger-anim-raw" / "sheet_throw.jpg"),
    "torch_ko": (BRAIN / "torch_logger_ko_sheet_v2_1796882527940.jpg", ART_FORGE / "torch_logger-anim-raw" / "sheet_ko.jpg"),
    "chainsaw_walk": (BRAIN / "sheet_walk_v2_1796568328992.jpg", ART_FORGE / "chainsaw_logger-anim-raw" / "sheet_walk.jpg"),
    "chainsaw_action": (BRAIN / "chainsaw_logger_sheet_action_v3_1796568550494.jpg", ART_FORGE / "chainsaw_logger-anim-raw" / "sheet_action.jpg"),
    "chainsaw_stall": (BRAIN / "sheet_stall_final_1796568215509.jpg", ART_FORGE / "chainsaw_logger-anim-raw" / "sheet_stall.jpg"),
    "chainsaw_ko": (BRAIN / "chainsaw_logger_ko_sheet_v3_1796882647334.jpg", ART_FORGE / "chainsaw_logger-anim-raw" / "sheet_ko.jpg"),
}


def copy_raw_sheets() -> dict[str, Path]:
    paths: dict[str, Path] = {}
    for key, (src, dst) in RAW_SOURCES.items():
        if src.exists():
            dst.parent.mkdir(parents=True, exist_ok=True)
            shutil.copy2(src, dst)
        elif not dst.exists():
            raise FileNotFoundError(f"Missing generated artifact image: {src}")
        paths[key] = dst
    return paths


def key_magenta_quadrant(img: Image.Image) -> Image.Image:
    """Chroma-key JPEG-compressed #FF00FF magenta with border flood-fill and edge despill."""
    rgba = np.array(img.convert("RGBA"), dtype=np.int16)
    r, g, b = rgba[:, :, 0], rgba[:, :, 1], rgba[:, :, 2]

    # Candidate magenta backdrop pixels (robust against JPEG chroma ringing)
    magenta_cand = (r > 135) & (b > 135) & ((np.minimum(r, b) - g) > 42)

    labeled, _ = ndimage.label(magenta_cand)
    edge_labels = set()
    edge_labels.update(np.unique(labeled[0, :]).tolist())
    edge_labels.update(np.unique(labeled[-1, :]).tolist())
    edge_labels.update(np.unique(labeled[:, 0]).tolist())
    edge_labels.update(np.unique(labeled[:, -1]).tolist())
    edge_labels.discard(0)

    bg_mask = np.isin(labeled, list(edge_labels))
    # Also remove enclosed bright pure-magenta holes (between arm and body, handle loop, legs)
    pure_holes = (r > 180) & (b > 180) & (g < 100) & ((np.minimum(r, b) - g) > 95)
    bg_mask = bg_mask | pure_holes

    # Expand 1px onto heavy magenta anti-aliased fringe
    fringe = ndimage.binary_dilation(bg_mask, iterations=1) & (~bg_mask) & ((np.minimum(r, b) - g) > 60) & (r > 140) & (b > 140)
    bg_mask = bg_mask | fringe

    alpha = np.where(bg_mask, 0, 255).astype(np.uint8)

    # Remove tiny isolated specks (< 24 pixels)
    fg_labeled, num_fg = ndimage.label(alpha > 0)
    if num_fg > 1:
        sizes = np.bincount(fg_labeled.ravel())
        keep = sizes >= 24
        keep[0] = False
        alpha = np.where(keep[fg_labeled], 255, 0).astype(np.uint8)

    # Edge despill on remaining 2px outer ring so no pink halo reaches finish_frames.py
    fg = alpha > 0
    outer_ring = fg & (~ndimage.binary_erosion(fg, iterations=2))
    out = rgba.copy()
    magenta_tinge = outer_ring & (out[:, :, 0] - out[:, :, 1] > 28) & (out[:, :, 2] - out[:, :, 1] > 28)
    # Neutralize purple cast on outline pixels by capping blue & red toward neutral dark shadow
    mid_g = out[:, :, 1]
    out[:, :, 2] = np.where(magenta_tinge, np.minimum(out[:, :, 2], mid_g + 12), out[:, :, 2])
    out[:, :, 0] = np.where(magenta_tinge & (out[:, :, 0] > mid_g + 55), (out[:, :, 0] + mid_g) // 2, out[:, :, 0])
    out[:, :, 3] = alpha

    return Image.fromarray(np.clip(out, 0, 255).astype(np.uint8), "RGBA")


def slice_2x2(path: Path) -> list[Image.Image]:
    """Slice 2x2 sheet cleanly and key each quadrant."""
    full = Image.open(path).convert("RGBA")
    w, h = full.size
    hw, hh = w // 2, h // 2
    quads = [
        full.crop((0, 0, hw, hh)),      # TL
        full.crop((hw, 0, w, hh)),      # TR
        full.crop((0, hh, hw, h)),      # BL
        full.crop((hw, hh, w, h)),      # BR
    ]
    return [key_magenta_quadrant(q) for q in quads]


def tight_bbox(img: Image.Image) -> tuple[int, int, int, int]:
    bb = img.getbbox()
    if bb is None:
        return (0, 0, img.width, img.height)
    return bb


def place_standing_frame(
    sprite_rgba: Image.Image,
    target_body_h: float,
    feet_y: float,
    stance_x: float,
    x_shift: float = 0.0,
    y_shift: float = 0.0,
    scale_mul: float = 1.0,
    rotate_deg: float = 0.0,
) -> Image.Image:
    """Crop sprite, scale relative to body height, optionally rotate clockwise (negative angle), and pin feet/center."""
    bb = tight_bbox(sprite_rgba)
    cropped = sprite_rgba.crop(bb)
    cw, ch = cropped.size
    scale = (target_body_h / max(1, ch)) * scale_mul
    nw = max(1, int(round(cw * scale)))
    nh = max(1, int(round(ch * scale)))
    scaled = cropped.resize((nw, nh), Image.Resampling.LANCZOS)

    if abs(rotate_deg) > 0.1:
        scaled = scaled.rotate(rotate_deg, resample=Image.Resampling.BICUBIC, expand=True)
        bb2 = tight_bbox(scaled)
        scaled = scaled.crop(bb2)
        nw, nh = scaled.size

    canvas = Image.new("RGBA", (1024, 1024), (0, 0, 0, 0))
    px = int(round(stance_x - nw * 0.5 + x_shift))
    py = int(round(feet_y - nh + y_shift))
    px = max(24, min(1024 - nw - 24, px))
    py = max(24, min(1024 - nh - 24, py))
    canvas.paste(scaled, (px, py), scaled)
    return canvas


def draw_dizzy_stars(canvas: Image.Image, head_x: int, head_y: int, phase: int) -> Image.Image:
    """Draw crisp 3-star yellow/amber dizzy halo above KO head sized to survive 8x8 hibit downscale."""
    draw = ImageDraw.Draw(canvas)
    dx = 20 if phase == 0 else -20
    dy_a = 0 if phase == 0 else -14
    dy_b = -14 if phase == 0 else 4
    stars = [
        (head_x - 48 + dx, head_y - 34 + dy_a, 28, "#FFD875"),
        (head_x + 36 - dx, head_y - 42 + dy_b, 26, "#FFAE42"),
        (head_x - 6 + (dx // 2), head_y - 76 - (dy_a // 2), 24, "#FFD875"),
    ]
    for cx, cy, rad, fill_hex in stars:
        pts = []
        for k in range(8):
            ang = math.radians(k * 45 + (20 if phase == 1 else 0))
            r = rad if k % 2 == 0 else rad * 0.48
            pts.append((cx + math.cos(ang) * r, cy + math.sin(ang) * r))
        draw.polygon(pts, fill=fill_hex)
    return canvas


def keep_largest_component(img: Image.Image) -> Image.Image:
    """Drop stray small disconnected artifacts (e.g., flying flame speck) outside the main body."""
    arr = np.array(img.convert("RGBA"))
    fg = arr[:, :, 3] > 0
    labeled, n = ndimage.label(fg)
    if n <= 1:
        return img
    counts = np.bincount(labeled.ravel())
    counts[0] = 0
    best = int(np.argmax(counts))
    arr[labeled != best] = 0
    return Image.fromarray(arr, "RGBA")


def place_ko_ground_frame(
    sprite_rgba: Image.Image,
    target_width_px: float,
    feet_y: float,
    stance_x: float,
) -> Image.Image:
    """Scale generated flat-on-back KO frame (with dizzy stars) so its back & boots sit flush at feet_y."""
    bb = tight_bbox(sprite_rgba)
    cropped = sprite_rgba.crop(bb)
    cw, ch = cropped.size
    scale = target_width_px / max(1, cw)
    nw = max(1, int(round(cw * scale)))
    nh = max(1, int(round(ch * scale)))
    scaled = cropped.resize((nw, nh), Image.Resampling.LANCZOS)

    canvas = Image.new("RGBA", (1024, 1024), (0, 0, 0, 0))
    px = int(round(stance_x - nw * 0.50))
    py = int(round(feet_y - nh))
    px = max(24, min(1024 - nw - 24, px))
    py = max(24, min(1024 - nh - 24, py))
    canvas.paste(scaled, (px, py), scaled)
    return canvas


def build_torch_clean_frames(raw_paths: dict[str, Path]) -> list[Path]:
    out_dir = ART_FORGE / "torch_logger-anim-clean"
    if out_dir.exists():
        shutil.rmtree(out_dir)
    out_dir.mkdir(parents=True, exist_ok=True)

    master_rgba = Image.open(ART_FORGE / "torch_logger-master" / "master_rgba.png").convert("RGBA")
    with open(ART_FORGE / "torch_logger-master" / "master.json", "r", encoding="utf-8") as f:
        mjson = json.load(f)
    feet_y = 876.0
    stance_x = 681.5
    body_h = float(mjson["framing"]["subject_height_px"])  # 471 in master, 466 measured rest

    walk_q = slice_2x2(raw_paths["torch_walk"])      # TL, TR, BL, BR
    throw_q = slice_2x2(raw_paths["torch_throw"])    # TL, TR, BL(right), BR(right)
    ko_q = slice_2x2(raw_paths["torch_ko"])          # TL Hurt, TR KO_Fall, BL KO_Unconscious_0, BR KO_Unconscious_1
    throw_bl = throw_q[2].transpose(Image.Transpose.FLIP_LEFT_RIGHT)
    throw_br = keep_largest_component(throw_q[3].transpose(Image.Transpose.FLIP_LEFT_RIGHT))

    # Idle_1: subtle 2.5% vertical knee dip keeping boots planted at feetY
    m_bb = tight_bbox(master_rgba)
    m_crop = master_rgba.crop(m_bb)
    idle1 = Image.new("RGBA", (1024, 1024), (0, 0, 0, 0))
    squashed = m_crop.resize((m_crop.width, int(round(m_crop.height * 0.975))), Image.Resampling.LANCZOS)
    idle1.paste(squashed, (m_bb[0], m_bb[3] - squashed.height), squashed)

    frames = [
        master_rgba,                                                                                   # 00 Idle 0 (exact master)
        idle1,                                                                                         # 01 Idle 1 (derived breath)
        place_standing_frame(walk_q[0], body_h, feet_y, stance_x),                                     # 02 Walk 0
        place_standing_frame(walk_q[1], body_h, feet_y, stance_x),                                     # 03 Walk 1
        place_standing_frame(walk_q[2], body_h, feet_y, stance_x),                                     # 04 Walk 2
        place_standing_frame(walk_q[3], body_h, feet_y, stance_x),                                     # 05 Walk 3
        place_standing_frame(throw_q[0], body_h, feet_y, stance_x, x_shift=16.0),                      # 06 Windup 0
        place_standing_frame(throw_q[1], body_h, feet_y, stance_x, x_shift=12.0),                      # 07 Windup 1
        place_standing_frame(throw_bl, body_h * 0.95, feet_y, stance_x, x_shift=-22.0),                # 08 Throw 0
        place_standing_frame(throw_br, body_h * 0.97, feet_y, stance_x, x_shift=-16.0),                # 09 Throw 1
        place_standing_frame(ko_q[0], body_h * 0.96, feet_y, stance_x),                                # 10 Hurt (image-generator)
        place_standing_frame(ko_q[1], body_h * 0.78, feet_y - 10.0, stance_x + 10.0),                  # 11 KO_Fall (image-generator)
        place_ko_ground_frame(ko_q[2], target_width_px=465.0, feet_y=feet_y, stance_x=stance_x),       # 12 KO_Unconscious 0 (image-generator)
        place_ko_ground_frame(ko_q[3], target_width_px=465.0, feet_y=feet_y, stance_x=stance_x),       # 13 KO_Unconscious 1 (image-generator)
    ]

    saved: list[Path] = []
    for idx, im in enumerate(frames):
        p = out_dir / f"frame_{idx:04d}.png"
        im.save(p)
        saved.append(p)
    return saved


def build_chainsaw_clean_frames(raw_paths: dict[str, Path]) -> list[Path]:
    out_dir = ART_FORGE / "chainsaw_logger-anim-clean"
    if out_dir.exists():
        shutil.rmtree(out_dir)
    out_dir.mkdir(parents=True, exist_ok=True)

    master_rgba = Image.open(ART_FORGE / "chainsaw_logger-master" / "master_rgba.png").convert("RGBA")
    with open(ART_FORGE / "chainsaw_logger-master" / "master.json", "r", encoding="utf-8") as f:
        mjson = json.load(f)
    feet_y = 877.0
    stance_x = 677.5
    body_h = float(mjson["framing"]["subject_height_px"])  # 471

    walk_q = slice_2x2(raw_paths["chainsaw_walk"])      # TL, TR, BL, BR
    action_q = slice_2x2(raw_paths["chainsaw_action"])  # TL RevUp1, TR RevUp2, BL Rush1, BR Rush2
    stall_q = slice_2x2(raw_paths["chainsaw_stall"])    # TL Idle1, TR Stall1, BL Stall2(right!), BR Hurt
    ko_q = slice_2x2(raw_paths["chainsaw_ko"])          # TL KO_Fall(right), TR KO_Unconscious_0(Phase A), BL Phase B, BR Phase C

    stall_2 = stall_q[2].transpose(Image.Transpose.FLIP_LEFT_RIGHT)
    hurt_pose = stall_q[3]
    ko_fall = ko_q[0].transpose(Image.Transpose.FLIP_LEFT_RIGHT)

    frames = [
        master_rgba,                                                                                   # 00 Idle 0 (exact master)
        place_standing_frame(stall_q[0], body_h * 0.99, feet_y, stance_x),                             # 01 Idle 1
        place_standing_frame(walk_q[0], body_h * 0.99, feet_y, stance_x),                              # 02 Walk 0
        place_standing_frame(walk_q[1], body_h * 1.00, feet_y, stance_x),                              # 03 Walk 1
        place_standing_frame(walk_q[2], body_h * 0.99, feet_y, stance_x),                              # 04 Walk 2
        place_standing_frame(walk_q[3], body_h * 1.00, feet_y, stance_x),                              # 05 Walk 3
        place_standing_frame(action_q[0], body_h * 0.93, feet_y, stance_x),                            # 06 RevUp 0 (kneel cord yank)
        place_standing_frame(action_q[1], body_h * 0.94, feet_y, stance_x),                            # 07 RevUp 1 (sparks)
        place_standing_frame(action_q[2], body_h * 0.94, feet_y - 4.0, stance_x - 10.0),               # 08 Rush 0
        place_standing_frame(action_q[3], body_h * 0.93, feet_y - 6.0, stance_x - 10.0),               # 09 Rush 1
        place_standing_frame(stall_q[1], body_h * 0.94, feet_y, stance_x),                             # 10 Stall 0
        place_standing_frame(stall_2, body_h * 0.92, feet_y, stance_x),                                # 11 Stall 1
        place_standing_frame(hurt_pose, body_h * 0.95, feet_y, stance_x + 12.0),                       # 12 Hurt
        place_standing_frame(ko_fall, body_h * 0.78, feet_y - 10.0, stance_x + 10.0),                  # 13 KO_Fall (image-generator)
        place_ko_ground_frame(ko_q[1], target_width_px=475.0, feet_y=feet_y, stance_x=stance_x),       # 14 KO_Unconscious 0 Phase A (image-generator)
        place_ko_ground_frame(ko_q[3], target_width_px=475.0, feet_y=feet_y, stance_x=stance_x),       # 15 KO_Unconscious 1 Phase C (image-generator)
    ]

    saved: list[Path] = []
    for idx, im in enumerate(frames):
        p = out_dir / f"frame_{idx:04d}.png"
        im.save(p)
        saved.append(p)
    return saved


def run_hibit_finish(clean_dir: Path, out_dir: Path, scale_ref: Path, palette: Path, character: str) -> dict:
    if out_dir.exists():
        shutil.rmtree(out_dir)
    cmd = [
        sys.executable,
        str(FINISH_SCRIPT),
        "hibit",
        "--frames", str(clean_dir),
        "--output-dir", str(out_dir),
        "--scale-ref", str(scale_ref),
        "--palette", str(palette),
        "--outline", "auto",
        "--character", character,
        "--role", "enemy",
    ]
    res = subprocess.run(cmd, capture_output=True, text=True, check=True)
    line = res.stdout.strip().splitlines()[-1]
    return json.loads(line)


def pack_strip_64x64(hibit_dir: Path, out_strip: Path, unity_dest: Path, expected_count: int) -> dict:
    with open(hibit_dir / "finish.json", "r", encoding="utf-8") as f:
        fjson = json.load(f)
    anchor_x, anchor_y = fjson["anchor"]  # e.g. [30, 53] inside source frame
    frame_files = sorted((hibit_dir / "frames").glob("*.png"))
    if len(frame_files) != expected_count:
        raise RuntimeError(f"Expected {expected_count} finished frames in {hibit_dir}, got {len(frame_files)}")

    cell = 64
    target_ax = 32
    target_ay = 59  # Matches SliceSpriteSheet64 pivot (0.5f, 4.5f / 64f) -> y = 59.5 from top

    strip = Image.new("RGBA", (cell * expected_count, cell), (0, 0, 0, 0))
    clamped_frames = []
    for i, fp in enumerate(frame_files):
        fr = Image.open(fp).convert("RGBA")
        # Determine tight sprite content to guard against clipping edges while keeping bottom anchor flush
        ox = int(round(target_ax - anchor_x))
        oy = int(round(target_ay - anchor_y))

        # Clamp only horizontally if lying KO overflows left/right inside 64x64 cell
        bb = fr.getbbox()
        if bb is not None:
            bx0, by0, bx1, by1 = bb
            if ox + bx0 < 0:
                ox = -bx0
                clamped_frames.append(i)
            if ox + bx1 > cell:
                ox = cell - bx1
                clamped_frames.append(i)
            if oy + by0 < 0:
                oy = -by0
                clamped_frames.append(i)
            if oy + by1 > cell:
                oy = cell - by1
                clamped_frames.append(i)

        cell_img = Image.new("RGBA", (cell, cell), (0, 0, 0, 0))
        cell_img.paste(fr, (ox, oy), fr)
        strip.paste(cell_img, (i * cell, 0), cell_img)

    out_strip.parent.mkdir(parents=True, exist_ok=True)
    strip.save(out_strip)
    unity_dest.parent.mkdir(parents=True, exist_ok=True)
    shutil.copy2(out_strip, unity_dest)
    return {
        "strip": str(out_strip),
        "size": list(strip.size),
        "frames": expected_count,
        "clampedIndices": sorted(set(clamped_frames)),
    }


def clean_purple_fringe(strip_path: Path, unity_dest: Path) -> int:
    """Neutralize lingering magenta-bleed pixels on sprite outer edges/sleeves."""
    im = Image.open(strip_path).convert("RGBA")
    arr = np.array(im, dtype=np.int16)
    r, g, b, a = arr[:, :, 0], arr[:, :, 1], arr[:, :, 2], arr[:, :, 3]
    purplish = (a > 0) & ((r - g) > 18) & ((b - g) > 14) & (b > 75) & (r < 190)
    fixed = int(purplish.sum())
    if fixed > 0:
        arr[purplish, 0] = np.clip(arr[purplish, 0] - 10, 0, 255)
        arr[purplish, 1] = np.clip(arr[purplish, 1] + 10, 0, 255)
        arr[purplish, 2] = np.clip(arr[purplish, 2] - 28, 0, 255)
        cleaned = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGBA")
        cleaned.save(strip_path)
        shutil.copy2(strip_path, unity_dest)
    return fixed


def render_ko_review_sheet(torch_strip: Path, chainsaw_strip: Path, out_path: Path) -> None:
    """Render 4x zoomed visual inspection strip of Torch[10..13] & Chainsaw[12..15]."""
    ts = Image.open(torch_strip).convert("RGBA")
    cs = Image.open(chainsaw_strip).convert("RGBA")
    sheet = Image.new("RGBA", (4 * 64 * 4, 2 * 64 * 4), (42, 34, 38, 255))
    draw = ImageDraw.Draw(sheet)
    for row_idx, (src, indices) in enumerate([(ts, [10, 11, 12, 13]), (cs, [12, 13, 14, 15])]):
        for col_idx, fi in enumerate(indices):
            cell = src.crop((fi * 64, 0, (fi + 1) * 64, 64)).resize((256, 256), Image.Resampling.NEAREST)
            sheet.paste(cell, (col_idx * 256, row_idx * 256), cell)
        # Baseline indicator at y = 59 * 4 = 236 inside each row
        y_line = row_idx * 256 + 59 * 4
        draw.line([(0, y_line), (4 * 256, y_line)], fill=(110, 96, 86, 255), width=2)
    sheet.save(out_path)


def main() -> None:
    raw_paths = copy_raw_sheets()

    build_torch_clean_frames(raw_paths)
    torch_qa = run_hibit_finish(
        clean_dir=ART_FORGE / "torch_logger-anim-clean",
        out_dir=ART_FORGE / "torch_logger-anim-hibit",
        scale_ref=ART_FORGE / "torch_logger-hibit-52" / "finish.json",
        palette=ART_FORGE / "torch_logger-hibit-52" / "palette.json",
        character="torch_logger",
    )
    torch_strip = ART_FORGE / "torch_logger-anim-final" / "torch_logger_anim.png"
    torch_unity = ENEMIES_OUT / "torch_logger_anim.png"
    torch_pack = pack_strip_64x64(
        hibit_dir=ART_FORGE / "torch_logger-anim-hibit",
        out_strip=torch_strip,
        unity_dest=torch_unity,
        expected_count=14,
    )
    torch_purple_fixed = clean_purple_fringe(torch_strip, torch_unity)

    build_chainsaw_clean_frames(raw_paths)
    chainsaw_qa = run_hibit_finish(
        clean_dir=ART_FORGE / "chainsaw_logger-anim-clean",
        out_dir=ART_FORGE / "chainsaw_logger-anim-hibit",
        scale_ref=ART_FORGE / "chainsaw_logger-hibit-54" / "finish.json",
        palette=ART_FORGE / "chainsaw_logger-hibit-54" / "palette.json",
        character="chainsaw_logger",
    )
    chainsaw_strip = ART_FORGE / "chainsaw_logger-anim-final" / "chainsaw_logger_anim.png"
    chainsaw_unity = ENEMIES_OUT / "chainsaw_logger_anim.png"
    chainsaw_pack = pack_strip_64x64(
        hibit_dir=ART_FORGE / "chainsaw_logger-anim-hibit",
        out_strip=chainsaw_strip,
        unity_dest=chainsaw_unity,
        expected_count=16,
    )
    chainsaw_purple_fixed = clean_purple_fringe(chainsaw_strip, chainsaw_unity)

    review_path = ART_FORGE / "ko_animations_review_x4.png"
    render_ko_review_sheet(torch_strip, chainsaw_strip, review_path)

    meta = {
        "torch": {
            "qa": torch_qa.get("qa", torch_qa),
            "pack": torch_pack,
            "purpleFixed": torch_purple_fixed,
            "provenance": "master + Walk/Throw/KO 2x2 sheets via image-generator (host_image), Idle_1 derived breath, finished via finish_frames.py hibit",
        },
        "chainsaw": {
            "qa": chainsaw_qa.get("qa", chainsaw_qa),
            "pack": chainsaw_pack,
            "purpleFixed": chainsaw_purple_fixed,
            "provenance": "master + Walk/Action/Stall/KO 2x2 sheets via image-generator (host_image), finished via finish_frames.py hibit",
        },
    }
    print(json.dumps(meta, indent=2))


if __name__ == "__main__":
    main()
