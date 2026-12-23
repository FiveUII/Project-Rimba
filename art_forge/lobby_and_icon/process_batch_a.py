import os
import sys
import numpy as np
from PIL import Image

sys.path.insert(0, os.path.join("art_forge", "animal_dialogue_assets"))
import process_assets as pa

OUT_BG = os.path.join("Project Rimba", "Assets", "Project", "Art", "Backgrounds", "bg_lobby_keyart.png")
OUT_LOGO = os.path.join("Project Rimba", "Assets", "Project", "Art", "UI", "ui_logo_jungle_revenge.png")
OUT_ICON = os.path.join("Project Rimba", "Assets", "Project", "Art", "UI", "app_icon_jungle_revenge.png")
PREVIEW_PATH = r"C:\Users\favia\.gemini\antigravity\brain\5bbca393-561b-447e-956a-26c235c6a8b5\batch_a_preview.png"

SRC_KEYART = r"C:\Users\favia\.gemini\antigravity\brain\5bbca393-561b-447e-956a-26c235c6a8b5\guardian_key_art_lineless_1797780936477.jpg"
SRC_LOGO = r"C:\Users\favia\.gemini\antigravity\brain\5bbca393-561b-447e-956a-26c235c6a8b5\jungle_revenge_logo_1797780902275.jpg"
SRC_ICON = r"C:\Users\favia\.gemini\antigravity\brain\5bbca393-561b-447e-956a-26c235c6a8b5\orangutan_game_icon_1797780938438.jpg"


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
    os.makedirs(os.path.dirname(OUT_BG), exist_ok=True)
    os.makedirs(os.path.dirname(OUT_LOGO), exist_ok=True)

    # 1. Lobby Key Art: exact 480x270 hi-bit (64 colors, no harsh dither)
    ka = center_crop_aspect(Image.open(SRC_KEYART).convert("RGB"), 480.0 / 270.0)
    ka = ka.resize((480, 270), Image.Resampling.LANCZOS)
    ka_q = ka.quantize(colors=64, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE).convert("RGB")
    ka_q.save(OUT_BG)
    print(f"Saved {OUT_BG} | size={ka_q.size}")

    # 2. Title Logo: chroma-key #FF00FF + despill + fit 240x80 + 1px #1A1416 outline
    logo_raw = Image.open(SRC_LOGO)
    logo_key = pa.chroma_key_magenta(logo_raw)
    logo_crop = pa.crop_to_alpha(logo_key, pad=4)
    logo_fit = pa.fit_and_quantize(logo_crop, (240, 80), max_colors=32)
    logo_final = pa.add_outline(logo_fit)
    logo_final.save(OUT_LOGO)
    print(f"Saved {OUT_LOGO} | size={logo_final.size}")

    # 3. App Icon (.exe): 64x64 quantized (32 colors) -> 256x256 NEAREST crisp pixel-art
    ic = center_crop_aspect(Image.open(SRC_ICON).convert("RGB"), 1.0)
    ic64 = ic.resize((64, 64), Image.Resampling.LANCZOS)
    ic64_q = ic64.quantize(colors=32, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE).convert("RGBA")
    ic256 = ic64_q.resize((256, 256), Image.Resampling.NEAREST)
    ic256.save(OUT_ICON)
    print(f"Saved {OUT_ICON} | size={ic256.size}")

    # 4. Composite preview sheet: key art (2x = 960x540) + logo (2x) overlaid right-upper + app icon bottom-right strip
    sheet = Image.new("RGBA", (960, 720), (22, 30, 34, 255))
    sheet.alpha_composite(ka_q.convert("RGBA").resize((960, 540), Image.Resampling.NEAREST), (0, 0))
    logo_2x = logo_final.resize((logo_final.width * 2, logo_final.height * 2), Image.Resampling.NEAREST)
    sheet.alpha_composite(logo_2x, (960 - logo_2x.width - 36, 36))

    # Bottom row: icon at 128, 64, 32 + logo on dark slate
    sheet.alpha_composite(ic256.resize((128, 128), Image.Resampling.NEAREST), (32, 566))
    sheet.alpha_composite(ic256.resize((64, 64), Image.Resampling.NEAREST), (184, 630))
    sheet.alpha_composite(ic256.resize((32, 32), Image.Resampling.NEAREST), (272, 662))
    logo_2x_b = logo_final.resize((logo_final.width * 2, logo_final.height * 2), Image.Resampling.NEAREST)
    sheet.alpha_composite(logo_2x_b, (340, 550))
    sheet.save(PREVIEW_PATH)
    print(f"Preview saved: {PREVIEW_PATH}")


if __name__ == "__main__":
    main()
