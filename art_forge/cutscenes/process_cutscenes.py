import os
import sys
from PIL import Image

sys.path.insert(0, os.path.join("art_forge", "animal_dialogue_assets"))
import process_assets as pa

OUT_RES = os.path.join("Project Rimba", "Assets", "Project", "Resources", "Cutscenes")
OUT_UI = os.path.join("Project Rimba", "Assets", "Project", "Art", "UI")
PREVIEW_PATH = r"C:\Users\favia\.gemini\antigravity\brain\5bbca393-561b-447e-956a-26c235c6a8b5\batch_b_cutscenes_preview.png"

SLIDES = [
    ("cutscene_open_01_tv", r"C:\Users\favia\.gemini\antigravity\brain\5bbca393-561b-447e-956a-26c235c6a8b5\cutscene_tv_tekka_island_1797815857969.jpg"),
    ("cutscene_open_02_peace", r"C:\Users\favia\.gemini\antigravity\brain\5bbca393-561b-447e-956a-26c235c6a8b5\tekka_island_intro_canopy_1797815862086.jpg"),
    ("cutscene_open_03_invasion", r"C:\Users\favia\.gemini\antigravity\brain\5bbca393-561b-447e-956a-26c235c6a8b5\rainforest_invasion_cutscene_1797815858095.jpg"),
    ("cutscene_open_04_vow", r"C:\Users\favia\.gemini\antigravity\brain\5bbca393-561b-447e-956a-26c235c6a8b5\orangutan_wildfire_cliff_celshaded_1797815886093.jpg"),
    ("cutscene_end_01_rain", r"C:\Users\favia\.gemini\antigravity\brain\5bbca393-561b-447e-956a-26c235c6a8b5\orangutan_monsoon_victory_1797815902570.jpg"),
    ("cutscene_end_02_reunion", r"C:\Users\favia\.gemini\antigravity\brain\5bbca393-561b-447e-956a-26c235c6a8b5\tekka_island_sunrise_epilogue_1797815911708.jpg"),
    ("cutscene_end_03_mine_teaser", r"C:\Users\favia\.gemini\antigravity\brain\5bbca393-561b-447e-956a-26c235c6a8b5\chapter2_mine_teaser_1797815906181.jpg"),
]
BOSS_PORTRAIT_SRC = r"C:\Users\favia\.gemini\antigravity\brain\5bbca393-561b-447e-956a-26c235c6a8b5\mandor_kaleng_api_bust_final_1797815955536.jpg"


def center_crop_aspect(img: Image.Image, target_ratio: float) -> Image.Image:
    w, h = img.size
    cur = w / h
    if cur > target_ratio:
        nw = int(round(h * target_ratio))
        x0 = (w - nw) // 2
        return img.crop((x0, 0, x0 + nw, h))
    elif cur < target_ratio:
        nh = int(round(w / target_ratio))
        y0 = (h - nh) // 2
        return img.crop((0, y0, w, y0 + nh))
    return img


def main():
    os.makedirs(OUT_RES, exist_ok=True)
    os.makedirs(OUT_UI, exist_ok=True)

    processed_slides = []
    for name, src in SLIDES:
        im = center_crop_aspect(Image.open(src).convert("RGB"), 480.0 / 270.0)
        im = im.resize((480, 270), Image.Resampling.LANCZOS)
        q = im.quantize(colors=64, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE).convert("RGB")
        dst = os.path.join(OUT_RES, f"{name}.png")
        q.save(dst)
        processed_slides.append((name, q))
        print(f"Saved {dst} | size={q.size}")

    # Boss portrait: 96x96 hi-bit with chroma-key #FF00FF + despill + 1px #1A1416 outline
    bp_raw = Image.open(BOSS_PORTRAIT_SRC)
    bp_key = pa.chroma_key_magenta(bp_raw)
    bp_crop = pa.crop_to_alpha(bp_key, pad=2)
    bp_fit = pa.fit_and_quantize(bp_crop, (96, 96), max_colors=24)
    bp_final = pa.add_outline(bp_fit)
    bp_final.save(os.path.join(OUT_RES, "portrait_boss.png"))
    bp_final.save(os.path.join(OUT_UI, "portrait_boss.png"))
    print(f"Saved portrait_boss.png (96x96) to Resources/Cutscenes & Art/UI")

    # 2x4 contact sheet (each cell 480x270)
    pad = 12
    cw, ch = 480, 270
    sheet = Image.new("RGBA", (cw * 4 + pad * 5, ch * 2 + pad * 3), (18, 26, 30, 255))
    for i, (name, q) in enumerate(processed_slides):
        col = i % 4
        row = i // 4
        sheet.alpha_composite(q.convert("RGBA"), (pad + col * (cw + pad), pad + row * (ch + pad)))

    # Slot 8 (row 1, col 3): Boss portrait centered at 2x (192x192) on dark slate card
    bp_2x = bp_final.resize((192, 192), Image.Resampling.NEAREST)
    sx = pad + 3 * (cw + pad) + (cw - 192) // 2
    sy = pad + 1 * (ch + pad) + (ch - 192) // 2
    sheet.alpha_composite(bp_2x, (sx, sy))

    sheet.save(PREVIEW_PATH)
    print(f"Preview saved: {PREVIEW_PATH} | size={sheet.size}")


if __name__ == "__main__":
    main()
