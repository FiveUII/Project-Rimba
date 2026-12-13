import json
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
BOSS_OUT = ROOT / "Project Rimba" / "Assets" / "Project" / "Art" / "Characters" / "Boss"

RAW_SOURCES = {
    "walk": (BRAIN / "arsonist_boss_walk_sheet_v2_1797150909880.jpg", ART_FORGE / "arsonist_boss-anim-raw" / "sheet_walk.jpg"),
    "attack": (BRAIN / "arsonist_boss_attack_sheet_v3_1797150955119.jpg", ART_FORGE / "arsonist_boss-anim-raw" / "sheet_attack.jpg"),
    "canopy_reload": (BRAIN / "arsonist_boss_phase2_canopy_reload_sheet_1797150886346.jpg", ART_FORGE / "arsonist_boss-anim-raw" / "sheet_canopy_reload.jpg"),
    "stagger_ko": (BRAIN / "arsonist_boss_hurt_ko_sheet_v3_1797150967803.jpg", ART_FORGE / "arsonist_boss-anim-raw" / "sheet_stagger_ko.jpg"),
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
    """Chroma-key JPEG #FF00FF magenta with border flood-fill, enclosed holes, and outer-ring despill."""
    rgba = np.array(img.convert("RGBA"), dtype=np.int16)
    r, g, b = rgba[:, :, 0], rgba[:, :, 1], rgba[:, :, 2]

    magenta_cand = (r > 135) & (b > 135) & ((np.minimum(r, b) - g) > 42)
    labeled, _ = ndimage.label(magenta_cand)
    edge_labels = set()
    edge_labels.update(np.unique(labeled[0, :]).tolist())
    edge_labels.update(np.unique(labeled[-1, :]).tolist())
    edge_labels.update(np.unique(labeled[:, 0]).tolist())
    edge_labels.update(np.unique(labeled[:, -1]).tolist())
    edge_labels.discard(0)

    bg_mask = np.isin(labeled, list(edge_labels))
    pure_holes = (r > 180) & (b > 180) & (g < 100) & ((np.minimum(r, b) - g) > 95)
    bg_mask = bg_mask | pure_holes

    fringe = ndimage.binary_dilation(bg_mask, iterations=1) & (~bg_mask) & ((np.minimum(r, b) - g) > 60) & (r > 140) & (b > 140)
    bg_mask = bg_mask | fringe
    alpha = np.where(bg_mask, 0, 255).astype(np.uint8)

    fg_labeled, num_fg = ndimage.label(alpha > 0)
    if num_fg > 1:
        sizes = np.bincount(fg_labeled.ravel())
        keep = sizes >= 24
        keep[0] = False
        alpha = np.where(keep[fg_labeled], 255, 0).astype(np.uint8)

    fg = alpha > 0
    outer_ring = fg & (~ndimage.binary_erosion(fg, iterations=2))
    out = rgba.copy()
    magenta_tinge = outer_ring & (out[:, :, 0] - out[:, :, 1] > 28) & (out[:, :, 2] - out[:, :, 1] > 28)
    mid_g = out[:, :, 1]
    out[:, :, 2] = np.where(magenta_tinge, np.minimum(out[:, :, 2], mid_g + 12), out[:, :, 2])
    out[:, :, 0] = np.where(magenta_tinge & (out[:, :, 0] > mid_g + 55), (out[:, :, 0] + mid_g) // 2, out[:, :, 0])
    out[:, :, 3] = alpha
    return Image.fromarray(np.clip(out, 0, 255).astype(np.uint8), "RGBA")


def slice_2x2(path: Path) -> list[Image.Image]:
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
    return bb if bb is not None else (0, 0, img.width, img.height)


def place_standing_frame(
    sprite_rgba: Image.Image,
    target_body_h: float,
    feet_y: float,
    stance_x: float,
    x_shift: float = 0.0,
    y_shift: float = 0.0,
    scale_mul: float = 1.0,
) -> Image.Image:
    bb = tight_bbox(sprite_rgba)
    cropped = sprite_rgba.crop(bb)
    cw, ch = cropped.size
    scale = (target_body_h / max(1, ch)) * scale_mul
    nw = max(1, int(round(cw * scale)))
    nh = max(1, int(round(ch * scale)))
    scaled = cropped.resize((nw, nh), Image.Resampling.LANCZOS)

    canvas = Image.new("RGBA", (1024, 1024), (0, 0, 0, 0))
    px = int(round(stance_x - nw * 0.5 + x_shift))
    py = int(round(feet_y - nh + y_shift))
    px = max(24, min(1024 - nw - 24, px))
    py = max(24, min(1024 - nh - 24, py))
    canvas.paste(scaled, (px, py), scaled)
    return canvas


def place_ko_ground_frame(
    sprite_rgba: Image.Image,
    target_width_px: float,
    feet_y: float,
    stance_x: float,
) -> Image.Image:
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


def build_clean_frames(raw_paths: dict[str, Path]) -> list[Path]:
    out_dir = ART_FORGE / "arsonist_boss-anim-clean"
    if out_dir.exists():
        shutil.rmtree(out_dir)
    out_dir.mkdir(parents=True, exist_ok=True)

    master_rgba = Image.open(ART_FORGE / "arsonist_boss-master" / "master_rgba.png").convert("RGBA")
    with open(ART_FORGE / "arsonist_boss-master" / "master.json", "r", encoding="utf-8") as f:
        mjson = json.load(f)
    body_h = float(mjson["framing"]["subject_height_px"])  # 728.0
    feet_y = float(mjson["framing"]["anchor"][1])           # 949.0
    stance_x = float(mjson["framing"]["anchor"][0])         # 607.5

    walk_q = slice_2x2(raw_paths["walk"])
    atk_q = slice_2x2(raw_paths["attack"])
    canopy_q = slice_2x2(raw_paths["canopy_reload"])
    ko_q = slice_2x2(raw_paths["stagger_ko"])

    # Idle 1: subtle 2.5% knee dip keeping boots planted at feet_y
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
        place_standing_frame(atk_q[0], body_h * 0.95, feet_y, stance_x, x_shift=10.0),                 # 06 JetTelegraph
        place_standing_frame(atk_q[1], body_h * 0.96, feet_y, stance_x, x_shift=-12.0),                # 07 JetActive
        place_standing_frame(atk_q[2], body_h * 1.02, feet_y, stance_x, x_shift=14.0),                 # 08 BombWindup
        place_standing_frame(atk_q[3], body_h * 0.97, feet_y, stance_x, x_shift=-14.0),                # 09 BombThrow
        place_standing_frame(canopy_q[0], body_h * 1.02, feet_y, stance_x),                            # 10 CanopyAimUp
        place_standing_frame(canopy_q[1], body_h * 1.00, feet_y, stance_x, x_shift=6.0),               # 11 CanopyFireUp
        place_standing_frame(canopy_q[2], body_h * 0.93, feet_y, stance_x),                            # 12 ReloadReach
        place_standing_frame(canopy_q[3], body_h * 0.95, feet_y, stance_x),                            # 13 ReloadShake
        place_standing_frame(ko_q[0], body_h * 1.05, feet_y, stance_x),                                # 14 Stagger/Hurt
        place_standing_frame(ko_q[1], body_h * 0.86, feet_y - 10.0, stance_x + 12.0),                  # 15 KO_Fall
        place_ko_ground_frame(ko_q[2], target_width_px=730.0, feet_y=feet_y, stance_x=stance_x - 30),  # 16 KO_Unconscious 0
        place_ko_ground_frame(ko_q[3], target_width_px=730.0, feet_y=feet_y, stance_x=stance_x - 30),  # 17 KO_Unconscious 1
    ]

    saved: list[Path] = []
    for idx, im in enumerate(frames):
        p = out_dir / f"frame_{idx:04d}.png"
        im.save(p)
        saved.append(p)
    return saved


def run_hibit_finish(clean_dir: Path, out_dir: Path) -> dict:
    if out_dir.exists():
        shutil.rmtree(out_dir)
    cmd = [
        sys.executable,
        str(FINISH_SCRIPT),
        "hibit",
        "--frames", str(clean_dir),
        "--output-dir", str(out_dir),
        "--target-height", "82",
        "--palette", str(ART_FORGE / "arsonist_boss-hibit-68" / "palette.json"),
        "--outline", "auto",
        "--character", "arsonist_boss",
        "--role", "boss",
    ]
    res = subprocess.run(cmd, capture_output=True, text=True, check=True)
    line = res.stdout.strip().splitlines()[-1]
    return json.loads(line)


def pack_strip_112x112(hibit_dir: Path, out_strip: Path, unity_dest: Path, expected_count: int) -> dict:
    with open(hibit_dir / "finish.json", "r", encoding="utf-8") as f:
        fjson = json.load(f)
    anchor_x, anchor_y = fjson["anchor"]
    frame_files = sorted((hibit_dir / "frames").glob("*.png"))
    if len(frame_files) != expected_count:
        raise RuntimeError(f"Expected {expected_count} frames in {hibit_dir}, got {len(frame_files)}")

    cell = 112
    target_ax = 56
    target_ay = 105  # Matches Unity pivot (0.5f, 7.0f / 112f) -> y = 105 from top

    strip = Image.new("RGBA", (cell * expected_count, cell), (0, 0, 0, 0))
    clamped = []
    for i, fp in enumerate(frame_files):
        fr = Image.open(fp).convert("RGBA")
        ox = int(round(target_ax - anchor_x))
        oy = int(round(target_ay - anchor_y))

        bb = fr.getbbox()
        if bb is not None:
            bx0, by0, bx1, by1 = bb
            if ox + bx0 < 0:
                ox = -bx0
                clamped.append(i)
            if ox + bx1 > cell:
                ox = cell - bx1
                clamped.append(i)
            if oy + by0 < 0:
                oy = -by0
                clamped.append(i)
            if oy + by1 > cell:
                oy = cell - by1
                clamped.append(i)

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
        "clampedIndices": sorted(set(clamped)),
    }


def clean_purple_fringe(strip_path: Path, unity_dest: Path) -> int:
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


def render_review_sheet(strip_path: Path, out_path: Path, frame_count: int) -> None:
    """Render 3x6 grid at 4x nearest zoom (cell 112*4 = 448px) with baseline guide at y=105*4."""
    src = Image.open(strip_path).convert("RGBA")
    cols, rows = 6, 3
    zoom = 4
    cw = 112 * zoom
    sheet = Image.new("RGBA", (cols * cw, rows * cw), (38, 30, 34, 255))
    draw = ImageDraw.Draw(sheet)
    for i in range(frame_count):
        r, c = divmod(i, cols)
        cell = src.crop((i * 112, 0, (i + 1) * 112, 112)).resize((cw, cw), Image.Resampling.NEAREST)
        sheet.paste(cell, (c * cw, r * cw), cell)
    for r in range(rows):
        y_line = r * cw + 105 * zoom
        draw.line([(0, y_line), (cols * cw, y_line)], fill=(120, 102, 88, 255), width=2)
    for c in range(1, cols):
        draw.line([(c * cw, 0), (c * cw, rows * cw)], fill=(70, 58, 62, 255), width=2)
    sheet.save(out_path)


def main() -> None:
    raw_paths = copy_raw_sheets()
    build_clean_frames(raw_paths)

    hibit_dir = ART_FORGE / "arsonist_boss-anim-hibit-82"
    finish_envelope = run_hibit_finish(ART_FORGE / "arsonist_boss-anim-clean", hibit_dir)
    with open(hibit_dir / "finish.json", "r", encoding="utf-8") as f:
        finish_json = json.load(f)

    out_strip = ART_FORGE / "arsonist_boss-anim-final" / "arsonist_boss_anim.png"
    unity_dest = BOSS_OUT / "arsonist_boss_anim.png"
    pack_info = pack_strip_112x112(hibit_dir, out_strip, unity_dest, expected_count=18)
    purple_fixed = clean_purple_fringe(out_strip, unity_dest)

    review_path = ART_FORGE / "boss_anim_review_82_x4.png"
    render_review_sheet(out_strip, review_path, frame_count=18)

    result = {
        "finish_cli": finish_envelope,
        "qa": finish_json.get("qa", {}),
        "warnings": finish_json.get("warnings", []),
        "pack": pack_info,
        "purpleFixed": purple_fixed,
        "reviewSheet": str(review_path),
        "provenance": {
            "master_route": "host-image_gen",
            "motion_route": "image-generator (4x 2x2 sheets) + finish_frames.py hibit",
            "palette": finish_json.get("palette", {}),
        },
    }
    print(json.dumps(result, indent=2))


if __name__ == "__main__":
    main()
