import json
import os
import shutil
import subprocess
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

ROOT = Path(r"c:\Users\favia\.gemini\antigravity\scratch\game-project")
ARTIFACTS = Path(r"C:\Users\favia\.gemini\antigravity\brain\5bbca393-561b-447e-956a-26c235c6a8b5")
FORGE = ROOT / "art_forge"
WORK = FORGE / "batch2_work"
INBOX = FORGE / "batch2_inbox"
SKILLS = ROOT / ".agents" / "skills"
FINISH_SCRIPT = SKILLS / "video2dsprite" / "scripts" / "finish_frames.py"

UNITY_ART = ROOT / "Project Rimba" / "Assets" / "Project" / "Art"
UNITY_WH = UNITY_ART / "Environment" / "Warehouse"
UNITY_ENV = UNITY_ART / "Environment"
UNITY_PROPS = UNITY_ENV / "Props"
UNITY_MOBS = UNITY_ART / "Characters" / "Enemies"

RAW_SOURCES = {
    "ko": ARTIFACTS / "axe_logger_ko_raw_v3_1795951443749.jpg",
    "gimmicks": ARTIFACTS / "warehouse_gimmicks_raw_v2_1795951416299.jpg",
    "arch": ARTIFACTS / "warehouse_arch_raw_v3_1795951423384.jpg",
    "hut_v2": ARTIFACTS / "stilt_hut_v2_raw_final_1795951425651.jpg",
    "tree_v2": ARTIFACTS / "borneo_tree_v2_raw_1795951387696.jpg",
    "props": ARTIFACTS / "jungle_props_raw_1795951391603.jpg",
}


def chroma_key_magenta(im: Image.Image) -> Image.Image:
    arr = np.array(im.convert("RGBA"), dtype=np.int16)
    r, g, b = arr[:, :, 0], arr[:, :, 1], arr[:, :, 2]
    # Pure magenta and JPEG near-magenta edge pixels
    mag_strength = np.minimum(r, b) - g
    is_bg = (mag_strength > 52) & (r > 135) & (b > 135) & (np.abs(r - b) < 85)
    # Remove tiny isolated foreground speckles (< 64 px) from JPEG ringing inside magenta
    fg = ndimage.binary_opening(~is_bg, iterations=1)
    labeled, num_features = ndimage.label(fg)
    if num_features > 0:
        sizes = ndimage.sum(fg, labeled, range(1, num_features + 1))
        keep_ids = {i + 1 for i, sz in enumerate(sizes) if sz >= 64}
        fg = np.isin(labeled, list(keep_ids))
    arr[~fg, 3] = 0
    arr[fg, 3] = 255
    # Despill residual magenta fringe on outermost 1px foreground edge
    dilated_bg = ndimage.binary_dilation(~fg, iterations=2)
    fringe = fg & dilated_bg
    fringe_mag = (np.minimum(r, b) - g) > 18
    fix = fringe & fringe_mag
    arr[fix, 0] = np.clip(arr[fix, 0] - (mag_strength[fix] // 2), 0, 255)
    arr[fix, 2] = np.clip(arr[fix, 2] - (mag_strength[fix] // 2), 0, 255)
    arr[fix, 1] = np.clip(arr[fix, 1] + (mag_strength[fix] // 3), 0, 255)
    return Image.fromarray(arr.astype(np.uint8), "RGBA")


def trim_and_pad(im: Image.Image, pad: int = 8) -> Image.Image:
    bbox = im.getbbox()
    if bbox is None:
        return im
    cropped = im.crop(bbox)
    w, h = cropped.size
    out = Image.new("RGBA", (w + pad * 2, h + pad * 2), (0, 0, 0, 0))
    out.paste(cropped, (pad, pad))
    return out


def split_2x2(im: Image.Image, inner_margin: int = 0) -> list[Image.Image]:
    w, h = im.size
    hw, hh = w // 2, h // 2
    boxes = [
        (inner_margin, inner_margin, hw - inner_margin, hh - inner_margin),
        (hw + inner_margin, inner_margin, w - inner_margin, hh - inner_margin),
        (inner_margin, hh + inner_margin, hw - inner_margin, h - inner_margin),
        (hw + inner_margin, hh + inner_margin, w - inner_margin, h - inner_margin),
    ]
    return [im.crop(b) for b in boxes]


def split_horizontal_gaps(im: Image.Image, min_gap_px: int = 12) -> list[Image.Image]:
    arr = np.array(im)
    col_has_px = (arr[:, :, 3] > 20).any(axis=0)
    spans = []
    in_span = False
    start = 0
    for x, active in enumerate(col_has_px):
        if active and not in_span:
            in_span = True
            start = x
        elif not active and in_span:
            in_span = False
            if x - start > 4:
                spans.append((start, x))
    if in_span:
        spans.append((start, len(col_has_px)))
    merged = []
    for s, e in spans:
        if merged and s - merged[-1][1] < min_gap_px:
            merged[-1] = (merged[-1][0], e)
        else:
            merged.append((s, e))
    return [trim_and_pad(im.crop((s, 0, e, im.height))) for s, e in merged]


def split_vertical_gaps(im: Image.Image, min_gap_px: int = 10) -> list[Image.Image]:
    arr = np.array(im)
    row_has_px = (arr[:, :, 3] > 20).any(axis=1)
    spans = []
    in_span = False
    start = 0
    for y, active in enumerate(row_has_px):
        if active and not in_span:
            in_span = True
            start = y
        elif not active and in_span:
            in_span = False
            if y - start > 4:
                spans.append((start, y))
    if in_span:
        spans.append((start, len(row_has_px)))
    merged = []
    for s, e in spans:
        if merged and s - merged[-1][1] < min_gap_px:
            merged[-1] = (merged[-1][0], e)
        else:
            merged.append((s, e))
    return [trim_and_pad(im.crop((0, s, im.width, e))) for s, e in merged]


def run_hibit(frames_list: list[Image.Image], work_name: str, target_height: int,
              colors: int = 16, outline: str = "auto", palette_path: Path | None = None,
              coverage: float | None = None) -> tuple[list[Image.Image], dict]:
    in_dir = WORK / f"{work_name}_in"
    out_dir = WORK / f"{work_name}_out"
    for d in (in_dir, out_dir):
        if d.exists():
            shutil.rmtree(d)
    in_dir.mkdir(parents=True, exist_ok=True)
    for i, fr in enumerate(frames_list):
        fr.save(in_dir / f"frame_{i:04d}.png")

    cmd = [
        sys.executable, str(FINISH_SCRIPT), "hibit",
        "--frames", str(in_dir),
        "--output-dir", str(out_dir),
        "--target-height", str(target_height),
        "--no-area-norm",
        "--outline", outline,
    ]
    if palette_path is not None:
        cmd.extend(["--palette", str(palette_path)])
    else:
        cmd.extend(["--colors", str(colors)])
    if coverage is not None:
        cmd.extend(["--coverage", str(coverage)])

    res = subprocess.run(cmd, capture_output=True, text=True)
    if res.returncode not in (0, 4):
        raise RuntimeError(f"finish_frames hibit failed ({work_name}): {res.returncode}\n{res.stdout}\n{res.stderr}")
    meta = json.loads((out_dir / "finish.json").read_text(encoding="utf-8"))
    out_frames = []
    for p in sorted((out_dir / "frames").glob("*.png")):
        out_frames.append(Image.open(p).convert("RGBA"))
    return out_frames, meta


def place_in_canvas(im: Image.Image, target_w: int, target_h: int, anchor: str = "center", bottom_pad: int = 0) -> Image.Image:
    bbox = im.getbbox()
    cropped = im.crop(bbox) if bbox else im
    cw, ch = cropped.size
    if cw > target_w or ch > target_h:
        # Fit preserving exact nearest pixel integer if slightly wider/taller
        ratio = min(target_w / max(1, cw), target_h / max(1, ch))
        nw = max(1, int(round(cw * ratio)))
        nh = max(1, int(round(ch * ratio)))
        cropped = cropped.resize((nw, nh), Image.Resampling.NEAREST)
        cw, ch = cropped.size
    canvas = Image.new("RGBA", (target_w, target_h), (0, 0, 0, 0))
    px = (target_w - cw) // 2
    if anchor == "bottom":
        py = max(0, target_h - ch - bottom_pad)
    else:
        py = (target_h - ch) // 2
    canvas.paste(cropped, (px, py))
    return canvas


def qa_metrics(im: Image.Image, palette_hexes: set[str] | None = None) -> dict:
    arr = np.array(im.convert("RGBA"))
    a = arr[:, :, 3]
    alpha_binary = bool(np.all((a == 0) | (a == 255)))
    opaque = arr[a > 0]
    r, g, b = opaque[:, 0].astype(int), opaque[:, 1].astype(int), opaque[:, 2].astype(int)
    key_px = int(np.sum((np.minimum(r, b) - g > 65) & (r > 150) & (b > 150)))
    off_pal = 0
    if palette_hexes and len(opaque) > 0:
        uniq = np.unique(opaque[:, :3], axis=0)
        for rgb in uniq:
            hx = f"#{rgb[0]:02x}{rgb[1]:02x}{rgb[2]:02x}"
            if hx not in palette_hexes:
                off_pal += 1
    return {
        "size": f"{im.width}x{im.height}",
        "alphaBinary": alpha_binary,
        "opaque_key_px": key_px,
        "offPaletteColors": off_pal,
    }


def apply_skin_swap(im: Image.Image, swap_map: dict[str, str]) -> Image.Image:
    arr = np.array(im.convert("RGBA"))
    for src_hex, dst_hex in swap_map.items():
        sr, sg, sb = int(src_hex[1:3], 16), int(src_hex[3:5], 16), int(src_hex[5:7], 16)
        dr, dg, db = int(dst_hex[1:3], 16), int(dst_hex[3:5], 16), int(dst_hex[5:7], 16)
        mask = (arr[:, :, 3] > 0) & (arr[:, :, 0] == sr) & (arr[:, :, 1] == sg) & (arr[:, :, 2] == sb)
        arr[mask, 0] = dr
        arr[mask, 1] = dg
        arr[mask, 2] = db
    return Image.fromarray(arr, "RGBA")


def main():
    if WORK.exists():
        shutil.rmtree(WORK)
    WORK.mkdir(parents=True, exist_ok=True)
    INBOX.mkdir(parents=True, exist_ok=True)
    UNITY_WH.mkdir(parents=True, exist_ok=True)
    UNITY_PROPS.mkdir(parents=True, exist_ok=True)

    # Convert raw JPGs to inbox PNGs for traceability
    raw_imgs = {}
    for k, src in RAW_SOURCES.items():
        im = Image.open(src).convert("RGBA")
        im.save(INBOX / f"{k}_raw.png")
        raw_imgs[k] = im

    report = {}

    # =========================================================
    # 1. AXE LOGGER KO (4 frames -> 19-frame anim sheets for 3 variants)
    # =========================================================
    ko_quads = [trim_and_pad(chroma_key_magenta(q)) for q in split_2x2(raw_imgs["ko"], inner_margin=6)]
    base_pal_data = json.loads((FORGE / "axe_logger-hibit-52" / "palette.json").read_text(encoding="utf-8"))
    ko_pal = json.loads(json.dumps(base_pal_data))
    # Keep locked 16 body colors + outline, add 2 star accent colors for dizzy stars
    star_colors = [{"hex": "#ffd875"}, {"hex": "#fff3ba"}]
    outline_entry = [c for c in ko_pal["colors"] if c.get("name") == "outline"]
    body_entries = [c for c in ko_pal["colors"] if c.get("name") != "outline"]
    ko_pal["colors"] = body_entries + star_colors + outline_entry
    ko_pal_dir = FORGE / "axe_logger-ko"
    ko_pal_dir.mkdir(parents=True, exist_ok=True)
    ko_pal_path = ko_pal_dir / "ko_palette.json"
    ko_pal_path.write_text(json.dumps(ko_pal, indent=2), encoding="utf-8")
    ko_hex_set = {c["hex"].lower() for c in ko_pal["colors"]}

    fall_h = ko_quads[0].getbbox()[3] - ko_quads[0].getbbox()[1]
    lie_h = ko_quads[1].getbbox()[3] - ko_quads[1].getbbox()[1]
    max_lw = max(q.width for q in ko_quads[1:])
    max_lh = max(q.height for q in ko_quads[1:])
    ko_lie_aligned = [place_in_canvas(q, max_lw, max_lh, anchor="bottom", bottom_pad=8) for q in ko_quads[1:]]

    fall_frames, m_fall = run_hibit([ko_quads[0]], "ko_fall", target_height=42, palette_path=ko_pal_path, outline="#2f1002")
    lie_target_h = max(24, int(round(42 * (lie_h / max(1, fall_h)))))
    lie_frames, m_lie = run_hibit(ko_lie_aligned, "ko_lie", target_height=lie_target_h, palette_path=ko_pal_path, outline="#2f1002")

    ko_cells = [place_in_canvas(f, 64, 64, anchor="bottom", bottom_pad=3) for f in (fall_frames + lie_frames)]
    report["axe_logger_ko"] = [qa_metrics(c, ko_hex_set) for c in ko_cells]

    # Save 19-frame sheets (15 original frames + 4 KO frames)
    skin_charcoal = json.loads((FORGE / "axe_logger-skins" / "skin_charcoal.json").read_text(encoding="utf-8"))
    skin_bluemud = json.loads((FORGE / "axe_logger-skins" / "skin_bluemud.json").read_text(encoding="utf-8"))
    variants = [
        ("axe_logger_v1_anim.png", None),
        ("axe_logger_v2_charcoal_anim.png", skin_charcoal),
        ("axe_logger_v3_bluemud_anim.png", skin_bluemud),
    ]
    for fname, swap in variants:
        orig = Image.open(UNITY_MOBS / fname).convert("RGBA")
        # Keep first 15 frames idempotent (960x64)
        base_15 = orig.crop((0, 0, 15 * 64, 64))
        sheet_19 = Image.new("RGBA", (19 * 64, 64), (0, 0, 0, 0))
        sheet_19.paste(base_15, (0, 0))
        for idx, cell in enumerate(ko_cells):
            framed = apply_skin_swap(cell, swap) if swap else cell
            sheet_19.paste(framed, ((15 + idx) * 64, 0))
        sheet_19.save(UNITY_MOBS / fname)
        sheet_19.save(ko_pal_dir / fname)

    # =========================================================
    # 2. P0 WAREHOUSE GIMMICKS
    # =========================================================
    gim_quads = [chroma_key_magenta(q) for q in split_2x2(raw_imgs["gimmicks"], inner_margin=8)]
    roll_raw = trim_and_pad(gim_quads[0])
    stack_raw = trim_and_pad(gim_quads[1])
    saw_parts = split_vertical_gaps(gim_quads[2], min_gap_px=12)
    assert len(saw_parts) >= 2, f"Expected saw + rail, got {len(saw_parts)}"
    saw_raw, rail_raw = saw_parts[0], saw_parts[-1]

    small_parts = split_horizontal_gaps(gim_quads[3], min_gap_px=8)
    if len(small_parts) < 3:
        qw, qh = gim_quads[3].size
        small_parts = [
            trim_and_pad(gim_quads[3].crop((0, 0, int(qw * 0.44), qh))),
            trim_and_pad(gim_quads[3].crop((int(qw * 0.44), 0, int(qw * 0.78), qh))),
            trim_and_pad(gim_quads[3].crop((int(qw * 0.78), 0, qw, qh))),
        ]
    rafter_raw, lamp_raw, knot_raw = small_parts[0], small_parts[1], small_parts[-1]

    roll_px, _ = run_hibit([roll_raw], "wh_roll_log", target_height=30, colors=14, outline="auto")
    stack_px, _ = run_hibit([stack_raw], "wh_log_stack", target_height=30, colors=14, outline="auto")
    saw_px, _ = run_hibit([saw_raw], "wh_buzzsaw", target_height=28, colors=14, outline="auto")
    rail_px, _ = run_hibit([rail_raw], "wh_saw_rail", target_height=8, colors=10, outline="auto")
    rafter_px, _ = run_hibit([rafter_raw], "wh_rafter", target_height=28, colors=12, outline="auto")
    lamp_px, _ = run_hibit([lamp_raw], "wh_lamp", target_height=30, colors=12, outline="auto", coverage=0.25)
    knot_px, _ = run_hibit([knot_raw], "wh_knot", target_height=16, colors=10, outline="auto")

    wh_assets = {
        "roll_log.png": place_in_canvas(roll_px[0], 32, 32, "center"),
        "log_stack_crane.png": place_in_canvas(stack_px[0], 48, 32, "center"),
        "buzzsaw_blade.png": place_in_canvas(saw_px[0], 28, 28, "center"),
        "saw_rail.png": place_in_canvas(rail_px[0], 32, 12, "center"),
        "rafter_grapple_beam.png": place_in_canvas(rafter_px[0], 32, 32, "center"),
        "sawmill_lamp.png": place_in_canvas(lamp_px[0], 16, 32, "center"),
        "crane_pulley_knot.png": place_in_canvas(knot_px[0], 16, 16, "center"),
    }

    # =========================================================
    # 3. P0 WAREHOUSE ARCHITECTURE & BREAKABLES
    # =========================================================
    arch_quads = [trim_and_pad(chroma_key_magenta(q)) for q in split_2x2(raw_imgs["arch"], inner_margin=22)]
    rack_px, _ = run_hibit([arch_quads[0]], "wh_rack", target_height=48, colors=14, outline="auto")
    roof_px, _ = run_hibit([arch_quads[1]], "wh_roof", target_height=32, colors=14, outline="auto")
    door_px, _ = run_hibit([arch_quads[2]], "wh_door", target_height=48, colors=14, outline="auto")
    part_px, _ = run_hibit([arch_quads[3]], "wh_part", target_height=48, colors=14, outline="auto")

    wh_assets["warehouse_lumber_rack.png"] = place_in_canvas(rack_px[0], 64, 48, "bottom")
    wh_assets["warehouse_corrugated_truss.png"] = place_in_canvas(roof_px[0], 64, 32, "center")
    wh_assets["breakable_partition.png"] = place_in_canvas(part_px[0], 28, 48, "center")
    door_final = place_in_canvas(door_px[0], 28, 48, "center")
    door_final.save(UNITY_ENV / "breakable_door.png")
    report["breakable_door.png"] = qa_metrics(door_final)

    for name, im in wh_assets.items():
        im.save(UNITY_WH / name)
        report[f"Warehouse/{name}"] = qa_metrics(im)

    # =========================================================
    # 4. P1 STILT HUT v2, BORNEO TREE v2, & JUNGLE FLOOR PROPS
    # =========================================================
    hut_raw = trim_and_pad(chroma_key_magenta(raw_imgs["hut_v2"]))
    hut_px, _ = run_hibit([hut_raw], "p1_hut_v2", target_height=94, colors=16, outline="auto")
    hut_final = place_in_canvas(hut_px[0], 112, 96, "bottom")
    hut_final.save(UNITY_ENV / "stilt_hut_v2.png")
    report["stilt_hut_v2.png"] = qa_metrics(hut_final)

    tree_raw = trim_and_pad(chroma_key_magenta(raw_imgs["tree_v2"]))
    tree_px, _ = run_hibit([tree_raw], "p1_tree_v2", target_height=220, colors=16, outline="auto")
    tree_final = place_in_canvas(tree_px[0], 144, 224, "bottom")
    tree_final.save(UNITY_ENV / "borneo_tree_v2.png")
    report["borneo_tree_v2.png"] = qa_metrics(tree_final)

    # Detect exact grapple branch left-tie coordinates on borneo_tree_v2.png
    t_arr = np.array(tree_final)
    lime_mask = (t_arr[:, :, 3] > 0) & (t_arr[:, :, 1] > 180) & (t_arr[:, :, 0] > 150) & (t_arr[:, :, 2] < 180)
    if lime_mask.any():
        ys, xs = np.where(lime_mask)
        cx_px, cy_px = float(np.mean(xs)), float(np.mean(ys))
        # Pivot is (0.5, 0.0) in 144x224 @ 16 PPU
        off_x = (cx_px - tree_final.width * 0.5) / 16.0
        off_y = (tree_final.height - cy_px) / 16.0
        report["borneo_tree_v2_branch_offset"] = [round(off_x, 3), round(off_y, 3)]

    prop_quads = [trim_and_pad(chroma_key_magenta(q)) for q in split_2x2(raw_imgs["props"], inner_margin=8)]
    stump_px, _ = run_hibit([prop_quads[0]], "p1_stump", target_height=20, colors=14, outline="auto")
    fallen_px, _ = run_hibit([prop_quads[1]], "p1_fallen", target_height=18, colors=14, outline="auto")
    pile_px, _ = run_hibit([prop_quads[2]], "p1_pile", target_height=24, colors=14, outline="auto")
    crate_px, _ = run_hibit([prop_quads[3]], "p1_crate", target_height=24, colors=14, outline="auto")

    floor_props = {
        "prop_stump.png": place_in_canvas(stump_px[0], 32, 20, "bottom"),
        "prop_fallen_log.png": place_in_canvas(fallen_px[0], 48, 20, "bottom"),
        "prop_timber_pile.png": place_in_canvas(pile_px[0], 48, 26, "bottom"),
        "prop_logger_crate.png": place_in_canvas(crate_px[0], 26, 26, "bottom"),
    }
    for name, im in floor_props.items():
        im.save(UNITY_PROPS / name)
        report[f"Props/{name}"] = qa_metrics(im)

    # =========================================================
    # 5. BUILD 4x NEAREST REVIEW SHEET OVER DARK RIMBA & LIGHT BG
    # =========================================================
    review_items = (
        [(f"KO_{i}", ko_cells[i]) for i in range(4)]
        + [(k.replace(".png", ""), v) for k, v in wh_assets.items()]
        + [("door", door_final)]
        + [(k.replace(".png", ""), v) for k, v in floor_props.items()]
        + [("stilt_hut_v2", hut_final), ("tree_v2_half", tree_final.resize((72, 112), Image.Resampling.NEAREST))]
    )
    cols = 4
    cell_w, cell_h = 260, 260
    rows = (len(review_items) + cols - 1) // cols
    sheet = Image.new("RGBA", (cols * cell_w, rows * cell_h), (26, 38, 43, 255))
    draw = ImageDraw.Draw(sheet)
    for idx, (label, sp) in enumerate(review_items):
        c, r = idx % cols, idx // cols
        x0, y0 = c * cell_w, r * cell_h
        # Right half light background check strip for alpha edges
        draw.rectangle([x0 + cell_w // 2, y0, x0 + cell_w - 1, y0 + cell_h - 1], fill=(216, 228, 220, 255))
        draw.rectangle([x0, y0, x0 + cell_w - 1, y0 + cell_h - 1], outline=(70, 95, 85, 255))
        scale = 4 if max(sp.width, sp.height) * 4 <= 220 else (3 if max(sp.width, sp.height) * 3 <= 220 else 2)
        up = sp.resize((sp.width * scale, sp.height * scale), Image.Resampling.NEAREST)
        sheet.paste(up, (x0 + (cell_w - up.width) // 2, y0 + (cell_h - up.height) // 2 + 8), up)
        draw.text((x0 + 8, y0 + 6), f"{label} ({sp.width}x{sp.height} @{scale}x)", fill=(230, 242, 190, 255))

    sheet_path = FORGE / "batch2_review_sheet.png"
    sheet.save(sheet_path)
    (FORGE / "batch2_qa_report.json").write_text(json.dumps(report, indent=2), encoding="utf-8")
    print(json.dumps(report, indent=2))


if __name__ == "__main__":
    main()
