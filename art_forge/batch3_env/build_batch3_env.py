"""Batch 3: Process bg_stage3_plate, stilt_hut_charred, checkpoint_totem, and checkpoint_flame via agent-sprite-forge."""
import json
import os
import shutil
import subprocess
import sys
from pathlib import Path
import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
ARTIFACT_DIR = Path(r"C:\Users\favia\.gemini\antigravity\brain\5bbca393-561b-447e-956a-26c235c6a8b5")
FORGE_DIR = Path(__file__).resolve().parent
RAW_DIR = FORGE_DIR / "raw"
ART_BG_DIR = ROOT / "Project Rimba" / "Assets" / "Project" / "Art" / "Backgrounds"
ART_ENV_DIR = ROOT / "Project Rimba" / "Assets" / "Project" / "Art" / "Environment"

MAP_SCRIPTS = ROOT / ".agents" / "skills" / "generate2dmap" / "scripts"
SPRITE_SCRIPTS = ROOT / ".agents" / "skills" / "generate2dsprite" / "scripts"
VIDEO_SCRIPTS = ROOT / ".agents" / "skills" / "video2dsprite" / "scripts"
PYTHON = sys.executable

RAW_SOURCES = {
    "bg_stage3_plate": ARTIFACT_DIR / "bg_stage3_inferno_raw_1797492152149.jpg",
    "stilt_hut_charred": ARTIFACT_DIR / "stilt_hut_charred_raw_1797492145064.jpg",
    "checkpoint_totem": ARTIFACT_DIR / "checkpoint_totem_raw_v2_1797492166709.jpg",
    "checkpoint_flame": ARTIFACT_DIR / "checkpoint_flame_raw_1797492144290.jpg",
}


def run_cmd(args, allow_exit4=True):
    env = os.environ.copy()
    env["PYTHONUTF8"] = "1"
    proc = subprocess.run([PYTHON, *args], cwd=str(ROOT), env=env, capture_output=True, text=True)
    if proc.returncode != 0 and not (allow_exit4 and proc.returncode == 4):
        print(f"CMD FAILED ({proc.returncode}): {' '.join(map(str, args))}")
        print(proc.stdout)
        print(proc.stderr)
        sys.exit(proc.returncode)
    return proc.returncode, proc.stdout.strip()


def clean_dir(path: Path):
    if path.exists():
        shutil.rmtree(path)


def check_binary_alpha(png_path: Path):
    with Image.open(png_path) as im:
        arr = np.array(im.convert("RGBA"))
    a = arr[:, :, 3]
    non_bin = int(np.sum((a != 0) & (a != 255)))
    return im.size[0], im.size[1], non_bin == 0, arr


def find_single_frame(folder: Path) -> Path:
    for p in sorted(folder.glob("*.png")):
        if not p.name.startswith("review"):
            return p
    raise FileNotFoundError(f"No output PNG found in {folder}")


def make_square_raw(src_jpg: Path, raw_png: Path, side: int):
    """Preserve aspect ratio inside a square border-sampled backdrop before process --mode single."""
    with Image.open(src_jpg) as im:
        im = im.convert("RGB")
        w, h = im.size
        arr = np.array(im)
        bg = tuple(int(v) for v in np.median(arr[:12, :12], axis=(0, 1)))
        scale = min((side - 32) / float(w), (side - 32) / float(h))
        nw, nh = max(1, round(w * scale)), max(1, round(h * scale))
        resized = im.resize((nw, nh), Image.Resampling.LANCZOS)
        canvas = Image.new("RGB", (side, side), bg)
        canvas.paste(resized, ((side - nw) // 2, (side - nh) // 2))
        canvas.save(raw_png)


def make_bg_wrap_check(plate_path: Path, wrap_path: Path):
    with Image.open(plate_path) as im:
        im = im.convert("RGBA")
        w, h = im.size
        wrap = Image.new("RGBA", (w * 2, h), (0, 0, 0, 255))
        wrap.paste(im, (0, 0))
        wrap.paste(im, (w, 0))
        wrap.save(wrap_path)


def make_seamless_bg_raw(src_jpg: Path, raw_png: Path, blend_px: int = 56):
    """Cross-fade left/right margins smoothly so hibit_plate wraps seamlessly at x=480."""
    with Image.open(src_jpg) as im:
        arr = np.array(im.convert("RGB"), dtype=np.float32)
    h, w, _ = arr.shape
    left = arr[:, :blend_px].copy()
    right = arr[:, w - blend_px:].copy()
    t = np.linspace(0.0, 1.0, blend_px, dtype=np.float32)[None, :, None]
    w_cos = 0.5 * (1.0 - np.cos(np.pi * t))
    # Seam sits between x=w-1 and x=0: match boundaries to exact 50/50 average at edges
    seam_val = 0.5 * (arr[:, :1] + arr[:, w - 1:w])
    arr[:, :blend_px] = seam_val * (1.0 - w_cos) + left * w_cos
    arr[:, w - blend_px:] = right * (1.0 - w_cos) + seam_val * w_cos
    Image.fromarray(np.clip(np.round(arr), 0, 255).astype(np.uint8), "RGB").save(raw_png)


def main():
    RAW_DIR.mkdir(parents=True, exist_ok=True)
    ART_BG_DIR.mkdir(parents=True, exist_ok=True)
    ART_ENV_DIR.mkdir(parents=True, exist_ok=True)
    qa_report = {}

    # 1. bg_stage3_plate (480x270) via hibit_plate.py
    plate_out_dir = FORGE_DIR / "bg_stage3_plate"
    clean_dir(plate_out_dir)
    bg_raw_png = RAW_DIR / "bg_stage3_plate_raw.png"
    make_seamless_bg_raw(RAW_SOURCES["bg_stage3_plate"], bg_raw_png)

    rc, plate_stdout = run_cmd([
        str(MAP_SCRIPTS / "hibit_plate.py"),
        "plate",
        "--input", str(bg_raw_png),
        "--output-dir", str(plate_out_dir),
        "--size", "480x270",
        "--colors", "14",
        "--smooth", "1",
    ])
    plate_src = plate_out_dir / "plate.png"
    plate_dst = ART_BG_DIR / "bg_stage3_plate.png"
    shutil.copy2(plate_src, plate_dst)
    make_bg_wrap_check(plate_dst, FORGE_DIR / "bg_stage3_wrap_check.png")
    plate_json = json.loads((plate_out_dir / "plate.json").read_text(encoding="utf-8"))
    qa_report["bg_stage3_plate"] = {
        "exitCode": rc,
        "size": plate_json.get("size"),
        "colors": len(plate_json.get("palette", [])),
        "warnings": plate_json.get("warnings", []),
        "stdout": plate_stdout,
    }
    print(f"OK bg_stage3_plate: {plate_json.get('size')} warnings={plate_json.get('warnings', [])}")

    # 2-4. Sprites (stilt_hut_charred, checkpoint_totem, checkpoint_flame)
    sprite_specs = [
        {
            "name": "stilt_hut_charred",
            "raw_side": 512,
            "single_size": 512,
            "key": "green",
            "align": "feet",
            "target_height": 96,
            "canvas": "160x104",
            "anchor": "feet",
            "outline": "#1d1419",
            "colors": 14,
            "dst": ART_ENV_DIR / "stilt_hut_charred.png",
        },
        {
            "name": "checkpoint_totem",
            "raw_side": 512,
            "single_size": 512,
            "key": "magenta",
            "align": "feet",
            "target_height": 45,
            "canvas": "32x48",
            "anchor": "feet",
            "outline": "#1d1419",
            "colors": 12,
            "dst": ART_ENV_DIR / "checkpoint_totem.png",
        },
        {
            "name": "checkpoint_flame",
            "raw_side": 256,
            "single_size": 256,
            "key": "magenta",
            "align": "center",
            "target_height": 12,
            "canvas": "16x16",
            "anchor": "center",
            "outline": "none",
            "colors": 8,
            "dst": ART_ENV_DIR / "checkpoint_flame.png",
        },
    ]

    review_items = []
    for sp in sprite_specs:
        name = sp["name"]
        raw_png = RAW_DIR / f"{name}_raw.png"
        make_square_raw(RAW_SOURCES[name], raw_png, sp["raw_side"])

        proc_dir = FORGE_DIR / f"{name}_proc"
        hibit_dir = FORGE_DIR / f"{name}_hibit"
        clean_dir(proc_dir)
        clean_dir(hibit_dir)

        _, proc_out = run_cmd([
            str(SPRITE_SCRIPTS / "generate2dsprite.py"),
            "process",
            "--input", str(raw_png),
            "--target", "asset",
            "--mode", "single",
            "--single-size", str(sp["single_size"]),
            "--key", sp["key"],
            "--key-quality", "soft",
            "--despill-radius", "1",
            "--align", sp["align"],
            "--output-dir", str(proc_dir),
            "--strict-qc",
        ])

        rc_fin, fin_out = run_cmd([
            str(VIDEO_SCRIPTS / "finish_frames.py"),
            "hibit",
            "--frames", str(proc_dir),
            "--pattern", "clean.png",
            "--output-dir", str(hibit_dir),
            "--target-height", str(sp["target_height"]),
            "--canvas", sp["canvas"],
            "--anchor", sp["anchor"],
            "--margin", "1",
            "--outline", sp["outline"],
            "--colors", str(sp["colors"]),
            "--loop-policy", "oneshot",
            "--clip", name,
        ])

        final_src = find_single_frame(hibit_dir / "frames")
        shutil.copy2(final_src, sp["dst"])
        w, h, alpha_bin, arr = check_binary_alpha(sp["dst"])
        pmeta = json.loads((proc_dir / "pipeline-meta.json").read_text(encoding="utf-8"))
        fmeta = json.loads((hibit_dir / "finish.json").read_text(encoding="utf-8"))

        measurements = {}
        ys, xs = np.nonzero(arr[:, :, 3] >= 128)
        if name == "stilt_hut_charred":
            bot_from_top = int(ys.max())
            top_from_top = int(ys.min())
            measurements["widthPx"] = int(xs.max() - xs.min() + 1)
            measurements["heightPx"] = int(ys.max() - ys.min() + 1)
            # Top roof edge in bottom-anchored world units (pivot y = 0)
            measurements["roofTopWorldY"] = round((h - top_from_top) / 16.0, 3)
        elif name == "checkpoint_totem":
            # Measure arched niche center (find darkest hollowed interior pocket in upper middle, or y ~ 36..44 from bottom)
            # Totem occupies bottom..top; stone ledge & arched opening sit near 45..70% height from bottom
            alpha_box = arr[:, :, 3] >= 128
            rgb = arr[:, :, :3].astype(np.float32)
            luma = 0.2126 * rgb[:, :, 0] + 0.7152 * rgb[:, :, 1] + 0.0722 * rgb[:, :, 2]
            dark_niche = alpha_box & (luma < 45)
            # Restrict to inner body columns (x within center 10..22) and middle-upper band (y_from_bot 16..34)
            yy = np.arange(h)[:, None]
            xx = np.arange(w)[None, :]
            y_from_bot = (h - 1) - yy
            niche_mask = dark_niche & (xx >= 11) & (xx <= 20) & (y_from_bot >= 18) & (y_from_bot <= 33)
            ny, nx = np.nonzero(niche_mask)
            niche_y_bot = float(np.median((h - 1) - ny)) if len(ny) else 25.0
            measurements["nicheCenterYPx"] = round(niche_y_bot, 2)
            measurements["flameLocalY"] = round(niche_y_bot / 16.0, 3)

        qa_report[name] = {
            "size": [w, h],
            "alphaBinary": alpha_bin,
            "finishExit": rc_fin,
            "matteQa": pmeta.get("matte", {}).get("qa"),
            "finishQa": fmeta.get("qa"),
            "measurements": measurements,
        }
        review_items.append((name, Image.fromarray(arr, "RGBA")))
        print(f"OK {name}: {w}x{h} alphaBinary={alpha_bin} matteQa={qa_report[name]['matteQa']} finishQa={fmeta.get('qa')} meas={measurements}")

    # Compose 4x zoomed visual review sheet on dark #1D1419 backdrop
    pad = 16
    totem_arr = np.array(review_items[1][1])
    flame_arr = np.array(review_items[2][1])
    # Also create a 4th panel showing Totem + Flame composited together at flameLocalY!
    flame_y_world = qa_report["checkpoint_totem"]["measurements"]["flameLocalY"]
    comp = Image.new("RGBA", (32, 48), (0, 0, 0, 0))
    comp.paste(Image.fromarray(totem_arr, "RGBA"), (0, 0))
    flame_im = Image.fromarray(flame_arr, "RGBA")
    fy_center_img = 48 - round(flame_y_world * 16)
    comp.paste(flame_im, (16 - 8, fy_center_img - 8), flame_im)
    review_items.append(("totem_with_flame", comp))

    max_h = max(im.height * 4 for _, im in review_items)
    total_w = sum(im.width * 4 + pad for _, im in review_items) + pad
    review = Image.new("RGBA", (total_w, max_h + pad * 2), (29, 20, 25, 255))
    cx = pad
    for _, im in review_items:
        up = im.resize((im.width * 4, im.height * 4), Image.Resampling.NEAREST)
        review.paste(up, (cx, pad + (max_h - up.height) // 2), up)
        cx += up.width + pad
    review.save(FORGE_DIR / "batch3_props_review_x4.png")
    (FORGE_DIR / "batch3_qa.json").write_text(json.dumps(qa_report, indent=2), encoding="utf-8")
    print("Saved batch3_props_review_x4.png and batch3_qa.json")


if __name__ == "__main__":
    main()
