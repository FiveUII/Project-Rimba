"""Batch 1: Convert & process 3 hi-bit animated Fire FX sheets via agent-sprite-forge Route B."""
import argparse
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
ART_FX_DIR = ROOT / "Project Rimba" / "Assets" / "Project" / "Art" / "FX"
PALETTE_PATH = FORGE_DIR / "karhutla_fire_palette.json"

SPRITE_SCRIPTS = ROOT / ".agents" / "skills" / "generate2dsprite" / "scripts"
PYTHON = sys.executable

SPECS = [
    {
        "name": "peat_fire_anim",
        "src_jpg": ARTIFACT_DIR / "peat_fire_2x2_1797488634115.jpg",
        "target_px": 24,
        "axis": "h",
        "anchor": "bottom",
        "align": "feet",
        "frame_ms": 90,
        "pad_square": False,
    },
    {
        "name": "wildfire_wall_anim",
        "src_jpg": ARTIFACT_DIR / "wildfire_wall_2x2_v3_1797488728244.jpg",
        "target_px": 76,
        "axis": "h",
        "anchor": "bottom",
        "align": "feet",
        "frame_ms": 90,
        "pad_square": False,
    },
    {
        "name": "flamethrower_jet_anim",
        "src_jpg": ARTIFACT_DIR / "flamethrower_jet_2x2_v3_1797489592652.jpg",
        "target_px": 142,
        "axis": "w",
        "anchor": "center",
        "align": "center",
        "frame_ms": 80,
        "pad_square": True,
    },
]


def run_cmd(args):
    env = os.environ.copy()
    env["PYTHONUTF8"] = "1"
    proc = subprocess.run([PYTHON, *args], cwd=str(ROOT), env=env, capture_output=True, text=True)
    if proc.returncode != 0:
        print(f"CMD FAILED ({proc.returncode}): {' '.join(map(str, args))}")
        print(proc.stdout)
        print(proc.stderr)
        sys.exit(proc.returncode)
    return proc.stdout.strip()


def clean_dir(path: Path):
    if path.exists():
        shutil.rmtree(path)


def measure_jet_nozzle(strip_path: Path, frame_count: int = 4) -> dict:
    with Image.open(strip_path) as im:
        arr = np.array(im.convert("RGBA"))
    h, total_w = arr.shape[:2]
    fw = total_w // frame_count
    tip_xs = []
    tip_ys = []
    max_ys = []
    for i in range(frame_count):
        cell = arr[:, i * fw:(i + 1) * fw]
        alpha = cell[:, :, 3] >= 128
        ys, xs = np.nonzero(alpha)
        if len(xs) == 0:
            continue
        x_min = int(xs.min())
        left_mask = xs <= (x_min + 7)
        tip_xs.append(x_min)
        tip_ys.append(float(np.median(ys[left_mask])))
        max_ys.append(int(ys.max()))
    avg_tip_x = float(np.mean(tip_xs))
    avg_tip_y = float(np.mean(tip_ys))
    pivot_x = avg_tip_x / float(fw)
    pivot_y = (float(h) - avg_tip_y) / float(h)
    drop_px = float(np.mean(max_ys)) - avg_tip_y
    return {
        "frameWidth": fw,
        "frameHeight": h,
        "tipX_px": round(avg_tip_x, 2),
        "tipY_img_px": round(avg_tip_y, 2),
        "pivotX": round(pivot_x, 5),
        "pivotY": round(pivot_y, 5),
        "downwardReachPx": round(drop_px, 2),
        "downwardReachWorld": round(drop_px / 16.0, 3),
        "lengthWorld": round(fw / 16.0, 3),
    }


def save_2x2_raw(spec: dict, raw_png: Path):
    with Image.open(spec["src_jpg"]) as im:
        im = im.convert("RGB")
        if spec.get("pad_square"):
            w, h = im.size
            cw, ch = w // 2, h // 2
            side = max(cw, ch)
            arr = np.array(im)
            bg = tuple(int(v) for v in np.median(arr[:10, :10], axis=(0, 1)))
            out = Image.new("RGB", (side * 2, side * 2), bg)
            pad_x = (side - cw) // 2
            pad_y = (side - ch) // 2
            for r in range(2):
                for c in range(2):
                    cell = im.crop((c * cw, r * ch, (c + 1) * cw, (r + 1) * ch))
                    out.paste(cell, (c * side + pad_x, r * side + pad_y))
            out.save(raw_png)
        else:
            im.resize((1024, 1024), Image.Resampling.LANCZOS).save(raw_png)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--only", help="Process only one spec name and keep others from existing QA/ART_FX.")
    args = parser.parse_args()

    RAW_DIR.mkdir(parents=True, exist_ok=True)
    ART_FX_DIR.mkdir(parents=True, exist_ok=True)

    qa_path = FORGE_DIR / "fire_fx_qa.json"
    existing_qa = json.loads(qa_path.read_text(encoding="utf-8")) if qa_path.exists() else {}

    palette_hexes = {c["hex"].lower() for c in json.loads(PALETTE_PATH.read_text(encoding="utf-8"))["colors"]}
    review_strips = []
    report = {}

    for spec in SPECS:
        name = spec["name"]
        if args.only and name != args.only:
            out_png = ART_FX_DIR / f"{name}.png"
            if out_png.exists() and name in existing_qa:
                with Image.open(out_png) as kept:
                    review_strips.append((name, kept.convert("RGBA").copy()))
                report[name] = existing_qa[name]
                continue

        raw_png = RAW_DIR / f"{name}_2x2.png"
        save_2x2_raw(spec, raw_png)

        spill_dir = FORGE_DIR / f"{name}_spill"
        proc_dir = FORGE_DIR / f"{name}_proc"
        hibit_dir = FORGE_DIR / f"{name}_hibit"
        clean_dir(spill_dir)
        clean_dir(proc_dir)
        clean_dir(hibit_dir)

        spill_out = run_cmd([
            str(SPRITE_SCRIPTS / "sheet_qc.py"),
            "spill",
            "--input", str(raw_png),
            "--rows", "2",
            "--cols", "2",
            "--key", "green",
            "--output-dir", str(spill_dir),
        ])

        proc_out = run_cmd([
            str(SPRITE_SCRIPTS / "generate2dsprite.py"),
            "process",
            "--input", str(raw_png),
            "--target", "asset",
            "--mode", "sheet",
            "--rows", "2",
            "--cols", "2",
            "--scale-strategy", "registered",
            "--cell-size", "512",
            "--key", "green",
            "--key-quality", "soft",
            "--despill-radius", "1",
            "--align", spec["align"],
            "--output-dir", str(proc_dir),
            "--strict-qc",
        ])

        hibit_out = run_cmd([
            str(SPRITE_SCRIPTS / "hibit_fx.py"),
            "pixelize",
            "--frames", str(proc_dir),
            "--output-dir", str(hibit_dir),
            "--target-px", str(spec["target_px"]),
            "--axis", spec["axis"],
            "--palette", str(PALETTE_PATH),
            "--anchor", spec["anchor"],
            "--frame-ms", str(spec.get("frame_ms", 90)),
            "--loop",
            "--name", name,
        ])

        # Verify pixel-exact palette, binary alpha, and uniform 4-frame strip dimensions
        frames = sorted((hibit_dir / "frames").glob("*.png"))
        with Image.open(frames[0]) as f0:
            fw, fh = f0.size
        strip = Image.new("RGBA", (fw * len(frames), fh), (0, 0, 0, 0))
        off_palette = 0
        non_binary = 0
        for idx, fp in enumerate(frames):
            with Image.open(fp) as fim:
                fim = fim.convert("RGBA")
                strip.paste(fim, (idx * fw, 0))
                for r, g, b, a in fim.getdata():
                    if a not in (0, 255):
                        non_binary += 1
                    if a == 255:
                        hx = f"#{r:02x}{g:02x}{b:02x}"
                        if hx not in palette_hexes:
                            off_palette += 1

        out_png = ART_FX_DIR / f"{name}.png"
        strip.save(out_png)
        review_strips.append((name, strip))

        meta = json.loads((proc_dir / "pipeline-meta.json").read_text(encoding="utf-8"))
        fx_meta = json.loads((hibit_dir / "fx.json").read_text(encoding="utf-8"))
        report[name] = {
            "frames": len(frames),
            "cellSize": [fw, fh],
            "stripSize": [strip.width, strip.height],
            "alphaBinary": non_binary == 0,
            "offPaletteColors": off_palette,
            "matteQa": meta.get("matte", {}).get("qa"),
            "fxMeta": {
                "size": fx_meta.get("canvasSize") or fx_meta.get("frameSize"),
                "warnings": fx_meta.get("warnings", []),
            },
            "spillSummary": spill_out.splitlines()[-1] if spill_out else "",
        }
        if name == "flamethrower_jet_anim":
            nozzle_info = measure_jet_nozzle(out_png, len(frames))
            report[name]["nozzle"] = nozzle_info
            print(f"NOZZLE {name}: {json.dumps(nozzle_info)}")
        print(f"OK {name}: {strip.width}x{strip.height} (cell {fw}x{fh}, {len(frames)}f) alphaBinary={non_binary==0} offPalette={off_palette} matteQa={report[name]['matteQa']}")
        print(f"SPILL {name}: {report[name]['spillSummary']}")

    # Save 4x zoomed visual review sheet on dark #1D1419 background
    pad = 16
    max_w = max(s.width * 4 for _, s in review_strips)
    total_h = sum(s.height * 4 + pad for _, s in review_strips) + pad
    review = Image.new("RGBA", (max_w + pad * 2, total_h), (29, 20, 25, 255))
    y = pad
    for _, st in review_strips:
        up = st.resize((st.width * 4, st.height * 4), Image.Resampling.NEAREST)
        review.paste(up, (pad, y), up)
        y += up.height + pad
    review_path = FORGE_DIR / "fire_fx_review_x4.png"
    review.save(review_path)
    qa_path.write_text(json.dumps(report, indent=2), encoding="utf-8")
    print(f"Review sheet: {review_path}")


if __name__ == "__main__":
    main()
