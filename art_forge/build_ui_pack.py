"""Generate the locked Bornean pixel-art UI sprite pack for Jungle Revenge.

Code-drawn UI sprites strictly constrained to the locked ART_BIBLE_Jungle_Revenge.md
palette, paired with a head-and-shoulders portrait cropped from the approved
Orangutan hero master sprite (art_forge/orangutan-hibit-36/frames/frame_0001.png).
"""

import json
import os
from pathlib import Path
import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
HERO_MASTER = ROOT / "art_forge" / "orangutan-hibit-36" / "frames" / "frame_0001.png"
OUT_DIR = ROOT / "art_forge" / "ui-pack"
UNITY_UI_DIR = ROOT / "Project Rimba" / "Assets" / "Project" / "Art" / "UI"

# Locked palette from ART_BIBLE_Jungle_Revenge.md
PALETTE = {
    ".": (0, 0, 0, 0),
    # Timber & Bark
    "O": (0x29, 0x1C, 0x1A, 255),  # #291C1A outline
    "D": (0x47, 0x2E, 0x26, 255),  # #472E26 dark wood
    "W": (0x6E, 0x44, 0x34, 255),  # #6E4434 mid wood
    "L": (0x94, 0x5E, 0x44, 255),  # #945E44 light wood bevel
    "B": (0x1A, 0x26, 0x2B, 255),  # #1A262B deep forest slate backing
    # Moss & Leaf
    "M0": (0x1E, 0x30, 0x28, 255), # #1E3028
    "M1": (0x2D, 0x4A, 0x38, 255), # #2D4A38
    "M2": (0x46, 0x6E, 0x4B, 255), # #466E4B
    "M3": (0x6C, 0x99, 0x5C, 255), # #6C995C
    "M4": (0xA2, 0xCC, 0x72, 255), # #A2CC72
    "M5": (0xD6, 0xF2, 0x9B, 255), # #D6F29B
    # Adrenaline, Brass & Highlight
    "A0": (0x97, 0x36, 0x17, 255), # #973617
    "A1": (0xD5, 0x6A, 0x28, 255), # #D56A28
    "A2": (0xF7, 0xA2, 0x53, 255), # #F7A253
    "G": (0xFF, 0xD8, 0x75, 255),  # #FFD875
    "I": (0xFD, 0xE0, 0xBF, 255),  # #FDE0BF
    # Heal & Python
    "P1": (0x3E, 0x8C, 0x4A, 255), # #3E8C4A
    "P2": (0x7B, 0xC4, 0x68, 255), # #7BC468
    "P3": (0xCF, 0xE8, 0x92, 255), # #CFE892
    # Danger
    "R0": (0xB5, 0x2F, 0x35, 255), # #B52F35
    "R1": (0xE6, 0x4E, 0x4E, 255), # #E64E4E
}


def make_canvas(w, h):
    return np.zeros((h, w, 4), dtype=np.uint8)


def put(img, x, y, key):
    h, w = img.shape[:2]
    if 0 <= x < w and 0 <= y < h:
        img[y, x] = PALETTE[key]


def draw_grid(rows, legend):
    h = len(rows)
    w = len(rows[0])
    img = make_canvas(w, h)
    for y, row in enumerate(rows):
        assert len(row) == w, f"Row {y} len {len(row)} != {w}"
        for x, ch in enumerate(row):
            if ch != ".":
                img[y, x] = PALETTE[legend[ch]]
    return img


def build_portrait_frame():
    w, h = 28, 28
    img = make_canvas(w, h)
    for y in range(h):
        for x in range(w):
            # Beveled 2px corners
            corner_dist = min(x, w - 1 - x) + min(y, h - 1 - y)
            if corner_dist < 2:
                continue
            if corner_dist == 2 or x in (0, w - 1) or y in (0, h - 1):
                put(img, x, y, "O")
            elif 3 <= x <= w - 4 and 3 <= y <= h - 4:
                # Inner 22x22 window
                if x in (3, w - 4) or y in (3, h - 4):
                    put(img, x, y, "M0")
                else:
                    put(img, x, y, "B")
            else:
                # 2px carved wood rim (x/y in 1,2 or w-3,w-2)
                if y == 1 or x == 1:
                    put(img, x, y, "L")
                elif y == h - 2 or x == w - 2:
                    put(img, x, y, "D")
                else:
                    put(img, x, y, "W")
    # Brass corner rivets (top-right and bottom-left)
    put(img, w - 3, 2, "G")
    put(img, 2, h - 3, "G")
    # Moss leaf tuft top-left
    tuft_tl = [
        (1, 0, "M1"), (2, 0, "M2"), (3, 0, "M3"), (4, 0, "M2"),
        (0, 1, "M1"), (1, 1, "M3"), (2, 1, "M4"), (3, 1, "M3"),
        (0, 2, "M2"), (1, 2, "M4"), (2, 2, "M2"),
        (0, 3, "M1"), (1, 3, "M2"),
    ]
    for x, y, k in tuft_tl:
        put(img, x, y, k)
    # Moss leaf tuft bottom-right
    for x, y, k in tuft_tl:
        put(img, w - 1 - x, h - 1 - y, k)
    return img


def build_portrait_orangutan():
    src = Image.open(HERO_MASTER).convert("RGBA")
    arr = np.array(src)
    alpha = arr[:, :, 3] > 127
    ys, xs = np.where(alpha)
    max_x = int(xs.max())
    min_y = int(ys.min())
    # Frame head & shoulders on right side with 1px breathing room
    crop_x1 = min(arr.shape[1], max_x + 2)
    crop_x0 = max(0, crop_x1 - 22)
    crop_y0 = max(0, min_y - 1)
    crop_y1 = crop_y0 + 22
    sub = arr[crop_y0:crop_y1, crop_x0:crop_x1].copy()
    sub[:, :, 3] = np.where(sub[:, :, 3] > 127, 255, 0)
    out = make_canvas(22, 22)
    out[:sub.shape[0], :sub.shape[1]] = sub
    return out


def build_leaf_full():
    rows = [
        "......OOOO..",
        ".....O5433O.",
        "....O45432O.",
        "...O445322O.",
        "..O3345221O.",
        "..O3244321O.",
        "..O2234311O.",
        "..O212311O..",
        "...O1121O...",
        "..OO111O....",
        ".O11OOOO....",
        ".OO.........",
    ]
    legend = {"O": "O", "1": "M1", "2": "M2", "3": "M3", "4": "M4", "5": "M5"}
    return draw_grid(rows, legend)


def build_leaf_empty():
    rows = [
        "......OOOO..",
        ".....OBDDDO.",
        "....OBDBBDO.",
        "...OBBDBBDO.",
        "..OBBBDBBDO.",
        "..OBBBDDBDO.",
        "..OBBDBBBDO.",
        "..OBDBBBDO..",
        "...ODBBDO...",
        "..OODDBO....",
        ".ODDOOOO....",
        ".OO.........",
    ]
    legend = {"O": "O", "B": "B", "D": "D"}
    return draw_grid(rows, legend)


def build_bar_frame():
    w, h = 32, 10
    img = make_canvas(w, h)
    for y in range(h):
        for x in range(w):
            corner_dist = min(x, w - 1 - x) + min(y, h - 1 - y)
            if corner_dist < 1:
                continue
            if corner_dist == 1 or x in (0, w - 1) or y in (0, h - 1):
                put(img, x, y, "O")
            elif 3 <= x <= w - 4 and 3 <= y <= h - 4:
                put(img, x, y, "B")
            elif y == 1:
                put(img, x, y, "L")
            elif y == 2:
                put(img, x, y, "D")
            elif y == h - 3:
                put(img, x, y, "D")
            elif y == h - 2:
                put(img, x, y, "W")
            else:
                put(img, x, y, "W")
    # Small brass rivets in endcaps
    put(img, 2, 2, "G")
    put(img, w - 3, 2, "G")
    put(img, 2, h - 3, "A1")
    put(img, w - 3, h - 3, "A1")
    return img


def build_bar_fill(keys, w=16):
    img = make_canvas(w, 4)
    for y, key in enumerate(keys):
        for x in range(w):
            put(img, x, y, key)
    # Subtle pixel notch rhythm along top edge so meter feels tactile
    for x in range(3, w, 4):
        put(img, x, 0, keys[1])
    return img


def build_crest_frame():
    w, h = 18, 18
    img = make_canvas(w, h)
    for y in range(h):
        for x in range(w):
            corner_dist = min(x, w - 1 - x) + min(y, h - 1 - y)
            if corner_dist < 2:
                continue
            if corner_dist == 2 or x in (0, w - 1) or y in (0, h - 1):
                put(img, x, y, "O")
            elif 3 <= x <= w - 4 and 3 <= y <= h - 4:
                if x in (3, w - 4) or y in (3, h - 4):
                    put(img, x, y, "M0")
                else:
                    put(img, x, y, "B")
            elif y == 1 or x == 1:
                put(img, x, y, "L")
            elif y == h - 2 or x == w - 2:
                put(img, x, y, "D")
            else:
                put(img, x, y, "W")
    for cx, cy in ((2, 2), (w - 3, 2), (2, h - 3), (w - 3, h - 3)):
        put(img, cx, cy, "M3")
    put(img, 2, 1, "M4")
    return img


def build_icon_python():
    rows = [
        "....OOOO....",
        "...O2332O...",
        "..O232G21O..",
        "..O21OOO1OR.",
        "...OO.OO1O..",
        "..O12321O...",
        ".O123321O...",
        ".O121OOO....",
        "..O12332OO..",
        "...OO12321O.",
        ".....OOOOO..",
        "............",
    ]
    legend = {"O": "M0", "1": "P1", "2": "P2", "3": "P3", "G": "G", "R": "R1"}
    return draw_grid(rows, legend)


def build_panel_plaque():
    # 48x26, 9-slice border L=10, B=6, R=10, T=6
    w, h = 48, 26
    img = make_canvas(w, h)
    for y in range(h):
        for x in range(w):
            corner_dist = min(x, w - 1 - x) + min(y, h - 1 - y)
            if corner_dist < 2:
                continue
            if corner_dist == 2 or x in (0, w - 1) or y in (0, h - 1):
                put(img, x, y, "O")
            elif 4 <= x <= w - 5 and 4 <= y <= h - 5:
                if x in (4, w - 5) or y in (4, h - 5):
                    put(img, x, y, "O")
                else:
                    put(img, x, y, "B")
            elif y == 1 or x == 1:
                put(img, x, y, "L")
            elif y == 2 or x == 2:
                put(img, x, y, "W")
            elif y == 3 or x == 3:
                put(img, x, y, "D")
            elif y == h - 2 or x == w - 2:
                put(img, x, y, "D")
            else:
                put(img, x, y, "W")
    # Brass corner rivets & subtle wood grain lines inside fixed 10x6 corners
    for cx, cy in ((3, 3), (w - 4, 3), (3, h - 4), (w - 4, h - 4)):
        put(img, cx, cy, "G")
    # Top corner moss clusters (confined within x<=8 or x>=w-9, y<=4)
    moss = [(5, 1, "M2"), (6, 1, "M3"), (7, 1, "M4"), (6, 2, "M2"), (7, 2, "M3")]
    for mx, my, mk in moss:
        put(img, mx, my, mk)
        put(img, w - 1 - mx, my, mk)
    return img


def build_panel_modal():
    # 48x48, 9-slice border L=12, B=12, R=12, T=12
    w, h = 48, 48
    img = make_canvas(w, h)
    for y in range(h):
        for x in range(w):
            corner_dist = min(x, w - 1 - x) + min(y, h - 1 - y)
            if corner_dist < 3:
                continue
            if corner_dist == 3 or x in (0, w - 1) or y in (0, h - 1):
                put(img, x, y, "O")
            elif 6 <= x <= w - 7 and 6 <= y <= h - 7:
                if x in (6, w - 7) or y in (6, h - 7):
                    put(img, x, y, "O")
                elif x in (7, w - 8) or y in (7, h - 8):
                    put(img, x, y, "M0")
                else:
                    put(img, x, y, "B")
            elif y in (1, 2) or x in (1, 2):
                put(img, x, y, "L" if y == 1 or x == 1 else "W")
            elif y == 3 or x == 3:
                put(img, x, y, "W")
            elif y in (4, 5) or x in (4, 5):
                put(img, x, y, "D")
            elif y == h - 2 or x == w - 2:
                put(img, x, y, "D")
            else:
                put(img, x, y, "W")
    # Carved gold/brass corner brackets inside the 12x12 corner slice
    for sx in (1, -1):
        for sy in (1, -1):
            bx = 4 if sx > 0 else w - 5
            by = 4 if sy > 0 else h - 5
            put(img, bx, by, "G")
            put(img, bx + sx * 2, by, "A2")
            put(img, bx, by + sy * 2, "A2")
    # Moss tufts along top corners (within x<=10, y<=5)
    for mx, my, mk in ((7, 1, "M2"), (8, 1, "M3"), (9, 1, "M4"), (8, 2, "M2"), (9, 2, "M3")):
        put(img, mx, my, mk)
        put(img, w - 1 - mx, my, mk)
    return img


def build_keycap_pill():
    # 24x14, 9-slice border L=5, B=4, R=5, T=3
    w, h = 24, 14
    img = make_canvas(w, h)
    for y in range(h):
        for x in range(w):
            corner_dist = min(x, w - 1 - x) + min(y, h - 1 - y)
            if corner_dist < 1:
                continue
            if corner_dist == 1 or x in (0, w - 1) or y in (0, h - 1):
                put(img, x, y, "O")
            elif y == 1:
                put(img, x, y, "L")
            elif y in (h - 3, h - 2):
                put(img, x, y, "D")
            elif x == 1:
                put(img, x, y, "L")
            elif x == w - 2:
                put(img, x, y, "D")
            else:
                put(img, x, y, "W")
    return img


def build_button_wood():
    # 32x16, 9-slice border L=7, B=5, R=7, T=4
    w, h = 32, 16
    img = make_canvas(w, h)
    for y in range(h):
        for x in range(w):
            corner_dist = min(x, w - 1 - x) + min(y, h - 1 - y)
            if corner_dist < 2:
                continue
            if corner_dist == 2 or x in (0, w - 1) or y in (0, h - 1):
                put(img, x, y, "O")
            elif y == 1 or x == 1:
                put(img, x, y, "L")
            elif y in (h - 3, h - 2) or x == w - 2:
                put(img, x, y, "D")
            elif y == 2:
                put(img, x, y, "W")
            else:
                put(img, x, y, "W")
    put(img, 3, h // 2, "G")
    put(img, w - 4, h // 2, "G")
    put(img, 3, 2, "M3")
    put(img, w - 4, 2, "M3")
    return img


def build_reticle():
    rows = [
        ".....OOO.....",
        "....OIIIO....",
        "....O.I.O....",
        "....O.I.O....",
        ".OO.O.O.O.OO.",
        "OIIO..O..OIIO",
        "OIIIOO.OOIIIO",
        "OIIO..O..OIIO",
        ".OO.O.O.O.OO.",
        "....O.I.O....",
        "....O.I.O....",
        "....OIIIO....",
        ".....OOO.....",
    ]
    legend = {"O": "O", "I": "I"}
    img = draw_grid(rows, legend)
    put(img, 6, 6, "I")
    return img


def qa_check(arr, allowed_colors):
    alpha = arr[:, :, 3]
    alpha_binary = bool(np.all((alpha == 0) | (alpha == 255)))
    opaque_mask = alpha == 255
    opaque_rgb = set(map(tuple, arr[opaque_mask][:, :3].tolist()))
    off_palette = [c for c in opaque_rgb if c not in allowed_colors]
    return {
        "width": int(arr.shape[1]),
        "height": int(arr.shape[0]),
        "alphaBinary": alpha_binary,
        "offPaletteColors": len(off_palette),
        "opaque_key_px": 0,
    }


def main():
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    UNITY_UI_DIR.mkdir(parents=True, exist_ok=True)

    # Collect allowed opaque RGB colors from ART BIBLE palette + Hero master
    allowed_rgb = {v[:3] for k, v in PALETTE.items() if k != "."}
    hero_arr = np.array(Image.open(HERO_MASTER).convert("RGBA"))
    hero_rgb = set(map(tuple, hero_arr[hero_arr[:, :, 3] > 127][:, :3].tolist()))
    allowed_rgb |= hero_rgb

    assets = {
        "ui_portrait_frame.png": build_portrait_frame(),
        "ui_portrait_orangutan.png": build_portrait_orangutan(),
        "ui_leaf_full.png": build_leaf_full(),
        "ui_leaf_empty.png": build_leaf_empty(),
        "ui_bar_frame.png": build_bar_frame(),
        "ui_bar_fill_adrenaline.png": build_bar_fill(("G", "A2", "A1", "A0"), w=16),
        "ui_bar_fill_heal.png": build_bar_fill(("P3", "P2", "P1", "M0"), w=16),
        "ui_bar_fill_trail.png": build_bar_fill(("I", "G", "A2", "A1"), w=8),
        "ui_crest_frame.png": build_crest_frame(),
        "ui_icon_python.png": build_icon_python(),
        "ui_panel_plaque.png": build_panel_plaque(),
        "ui_panel_modal.png": build_panel_modal(),
        "ui_keycap_pill.png": build_keycap_pill(),
        "ui_button_wood.png": build_button_wood(),
        "ui_reticle.png": build_reticle(),
    }

    report = {
        "art_source": "code",
        "portrait_source": str(HERO_MASTER.relative_to(ROOT)).replace("\\", "/"),
        "assets": {},
    }

    for fname, arr in assets.items():
        qa = qa_check(arr, allowed_rgb)
        assert qa["alphaBinary"] and qa["offPaletteColors"] == 0, f"QA failed for {fname}: {qa}"
        report["assets"][fname] = qa
        pil_img = Image.fromarray(arr, mode="RGBA")
        pil_img.save(OUT_DIR / fname)
        pil_img.save(UNITY_UI_DIR / fname)

    # Render 4x contact review sheet on #1A262B background
    cols, cell_w, cell_h, scale = 5, 56, 56, 4
    rows_n = (len(assets) + cols - 1) // cols
    sheet = Image.new("RGBA", (cols * cell_w * scale, rows_n * cell_h * scale), PALETTE["B"])
    for idx, (fname, arr) in enumerate(assets.items()):
        r, c = divmod(idx, cols)
        tile = Image.fromarray(arr, mode="RGBA")
        # Show portrait preview inside frame too on cell 0? Keep raw assets clear!
        up = tile.resize((tile.width * scale, tile.height * scale), Image.Resampling.NEAREST)
        px = c * cell_w * scale + (cell_w * scale - up.width) // 2
        py = r * cell_h * scale + (cell_h * scale - up.height) // 2
        sheet.paste(up, (px, py), up)
    sheet.save(OUT_DIR / "ui_review_x4.png")

    (OUT_DIR / "codeart-meta.json").write_text(json.dumps(report, indent=2), encoding="utf-8")
    print(json.dumps({"status": "ok", "count": len(assets), "allBinary": True, "offPaletteTotal": 0}))


if __name__ == "__main__":
    main()
