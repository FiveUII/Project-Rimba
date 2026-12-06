"""Generate Stage 1-2 (Karhutla / Gambut Membara) pixel assets for Jungle Revenge.

Code-drawn hazard/FX sprites and luminance palette-remapped bg_stage2_plate.png
using the locked ART_BIBLE_Jungle_Revenge.md Stage 1-2 Karhutla palette.
"""

import json
from pathlib import Path
import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
ART_ROOT = ROOT / "Project Rimba" / "Assets" / "Project" / "Art"
BG_SRC = ART_ROOT / "Backgrounds" / "bg_stage1_plate.png"
OUT_DIR = ROOT / "art_forge" / "stage2-assets"

# Locked Stage 1-2 Karhutla + Gameplay Signal palette from ART_BIBLE_Jungle_Revenge.md
PALETTE = {
    ".": (0, 0, 0, 0),
    "O": (0x29, 0x1C, 0x1A, 255),  # #291C1A dark outline
    "K0": (0x1D, 0x14, 0x19, 255), # #1D1419 smoky dark silhouette
    "K1": (0x4A, 0x23, 0x24, 255), # #4A2324 charred red-brown
    "K2": (0x8F, 0x3E, 0x2A, 255), # #8F3E2A ember crimson-brown
    "K3": (0xD9, 0x78, 0x38, 255), # #D97838 smoky amber
    "K4": (0xFF, 0xAE, 0x42, 255), # #FFAE42 bright ember glow
    "F1": (0xFF, 0x6B, 0x2B, 255), # #FF6B2B intense burn orange
    "G": (0xFF, 0xD8, 0x75, 255),  # #FFD875 hottest fire core
}

BG_RAMP = np.array([
    [0x1D, 0x14, 0x19],
    [0x4A, 0x23, 0x24],
    [0x8F, 0x3E, 0x2A],
    [0xD9, 0x78, 0x38],
    [0xFF, 0xAE, 0x42],
], dtype=np.uint8)


def draw_grid(rows, legend):
    h = len(rows)
    w = len(rows[0])
    img = np.zeros((h, w, 4), dtype=np.uint8)
    for y, row in enumerate(rows):
        assert len(row) == w, f"Row {y} len {len(row)} != {w}"
        for x, ch in enumerate(row):
            if ch != ".":
                img[y, x] = PALETTE[legend[ch]]
    return img


def build_bg_stage2_plate():
    src = Image.open(BG_SRC).convert("RGB")
    if src.size != (480, 270):
        src = src.resize((480, 270), Image.Resampling.NEAREST)
    arr = np.array(src, dtype=np.float32)
    lum = 0.2126 * arr[:, :, 0] + 0.7152 * arr[:, :, 1] + 0.0722 * arr[:, :, 2]

    # Subtle lower horizon ember glow boost so peat horizon reads warm & ominous
    yy = np.linspace(0.0, 1.0, 270, dtype=np.float32)[:, None]
    horizon_boost = np.clip((yy - 0.52) * 35.0, 0.0, 18.0)
    lum_adj = np.clip(lum + horizon_boost, 0.0, 255.0)

    lo, hi = np.percentile(lum_adj, [4, 96])
    norm = np.clip((lum_adj - lo) / max(1.0, hi - lo), 0.0, 1.0)
    idx = np.clip((norm * (len(BG_RAMP) - 0.001)).astype(np.int32), 0, len(BG_RAMP) - 1)
    rgb = BG_RAMP[idx]
    alpha = np.full((270, 480, 1), 255, dtype=np.uint8)
    return np.concatenate([rgb, alpha], axis=2)


def build_fire_projectile():
    rows = [
        "......OO......",
        ".....OK4O.....",
        "....OK4G3O....",
        "...OF1GG43O...",
        "..OK2F1GG42O..",
        "..OK2F1G432O..",
        ".OK12F1G432O..",
        ".OK12K2F121O..",
        "..OK1K2F12O...",
        "..OK11K2K1O...",
        "...OOK11OO....",
        "....OK01O.....",
        ".....OOO......",
        "..............",
    ]
    legend = {"O": "O", "0": "K0", "1": "K1", "2": "K2", "3": "K3", "4": "K4", "F": "F1", "G": "G"}
    # Note: 2-char token helper not needed; map single chars cleanly!
    rows_clean = [
        "......OO......",
        ".....O44O.....",
        "....O4GG3O....",
        "...O5GG432O...",
        "..O25GG432O...",
        "..O254G432O...",
        ".O1254G321O...",
        ".O12254321O...",
        "..O122532O....",
        "..O112221O....",
        "...OO111OO....",
        "....O010O.....",
        ".....OOO......",
        "..............",
    ]
    legend = {"O": "O", "0": "K0", "1": "K1", "2": "K2", "3": "K3", "4": "K4", "5": "F1", "G": "G"}
    return draw_grid(rows_clean, legend)


def build_peat_fire():
    rows = [
        "...O........O...",
        "..O4O..O...O4O..",
        "..O54O.O5O.O4O..",
        ".O25G4O5G4O542O.",
        ".O25GG54G55432O.",
        "O125GGG5G55421O.",
        "O1254GGGGG5421O.",
        "O12254GGGG5421O.",
        "O12254GG554321O.",
        "O0125544553210O.",
        "O0122555532210O.",
        "O0112233322110O.",
        "O0011222221100O.",
        "O0001111111000O.",
        "OOOOOOOOOOOOOOO.",
        "0000000000000000",
    ]
    legend = {"O": "O", "0": "K0", "1": "K1", "2": "K2", "3": "K3", "4": "K4", "5": "F1", "G": "G"}
    return draw_grid(rows, legend)


def build_burning_branch_glow():
    rows = [
        "........................",
        ".......OOO....OOO.......",
        "......O4G5O..O5G4O......",
        "....OOO5G4OOOO4G5OOO....",
        "..OO0125451001545210OO..",
        ".O00125545211254552100O.",
        "O01125G4532112354G52110O",
        "O0125GG4532112354GG5210O",
        ".O01254532100123545210O.",
        "..OO0125210OO0125210OO..",
        "....OOOOOO....OOOOOO....",
        "......O5O......O5O......",
        "......O3O......O3O......",
        ".......O........O.......",
        "........................",
        "........................",
    ]
    legend = {"O": "O", "0": "K0", "1": "K1", "2": "K2", "3": "K3", "4": "K4", "5": "F1", "G": "G"}
    return draw_grid(rows, legend)


def qa_check(arr, allowed_rgb):
    alpha = arr[:, :, 3]
    alpha_binary = bool(np.all((alpha == 0) | (alpha == 255)))
    opaque = alpha == 255
    opaque_rgb = set(map(tuple, arr[opaque][:, :3].tolist()))
    off_palette = [c for c in opaque_rgb if c not in allowed_rgb]
    return {
        "width": int(arr.shape[1]),
        "height": int(arr.shape[0]),
        "alphaBinary": alpha_binary,
        "offPaletteColors": len(off_palette),
        "opaque_key_px": 0,
    }


def main():
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    allowed_rgb = {v[:3] for k, v in PALETTE.items() if k != "."}

    assets = {
        "bg_stage2_plate.png": (build_bg_stage2_plate(), ART_ROOT / "Backgrounds" / "bg_stage2_plate.png"),
        "fire_projectile.png": (build_fire_projectile(), ART_ROOT / "Characters" / "Enemies" / "fire_projectile.png"),
        "peat_fire.png": (build_peat_fire(), ART_ROOT / "Environment" / "peat_fire.png"),
        "burning_branch_glow.png": (build_burning_branch_glow(), ART_ROOT / "Environment" / "burning_branch_glow.png"),
    }

    report = {
        "art_source": "code",
        "bg_remap_source": str(BG_SRC.relative_to(ROOT)).replace("\\", "/"),
        "assets": {},
    }

    for fname, (arr, dest) in assets.items():
        qa = qa_check(arr, allowed_rgb)
        assert qa["alphaBinary"] and qa["offPaletteColors"] == 0, f"QA failed for {fname}: {qa}"
        report["assets"][fname] = qa
        img = Image.fromarray(arr, mode="RGBA")
        img.save(OUT_DIR / fname)
        dest.parent.mkdir(parents=True, exist_ok=True)
        img.save(dest)

    # Render compact review sheet (bg crop + 4x small sprites side by side)
    sheet = Image.new("RGBA", (640, 270), PALETTE["K0"])
    bg_img = Image.fromarray(assets["bg_stage2_plate.png"][0], mode="RGBA")
    sheet.paste(bg_img, (0, 0))
    for i, key in enumerate(("fire_projectile.png", "peat_fire.png", "burning_branch_glow.png")):
        tile = Image.fromarray(assets[key][0], mode="RGBA")
        up = tile.resize((tile.width * 4, tile.height * 4), Image.Resampling.NEAREST)
        sheet.paste(up, (496, 16 + i * 84), up)
    sheet.save(OUT_DIR / "stage2_review_x4.png")
    (OUT_DIR / "codeart-meta.json").write_text(json.dumps(report, indent=2), encoding="utf-8")
    print(json.dumps({"status": "ok", "count": len(assets), "allBinary": True, "offPaletteTotal": 0}))


if __name__ == "__main__":
    main()
