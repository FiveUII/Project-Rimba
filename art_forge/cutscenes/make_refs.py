import os
import shutil
import numpy as np
from PIL import Image

REF_DIR = os.path.join("art_forge", "cutscenes", "refs")
os.makedirs(REF_DIR, exist_ok=True)

LOBBY_SRC = r"C:\Users\favia\.gemini\antigravity\brain\5bbca393-561b-447e-956a-26c235c6a8b5\.user_uploaded\media_1797782740531_a8cb141e.jpg"
PY_SRC = r"C:\Users\favia\.gemini\antigravity\brain\5bbca393-561b-447e-956a-26c235c6a8b5\portrait_python_raw_1797778561314.jpg"
HB_SRC = r"C:\Users\favia\.gemini\antigravity\brain\5bbca393-561b-447e-956a-26c235c6a8b5\hornbill_portrait_1797778599335.jpg"

AXE_SHEET = os.path.join("Project Rimba", "Assets", "Project", "Art", "Characters", "Enemies", "axe_logger_v1_anim.png")
SAW_SHEET = os.path.join("Project Rimba", "Assets", "Project", "Art", "Characters", "Enemies", "chainsaw_logger_anim.png")
TORCH_SHEET = os.path.join("Project Rimba", "Assets", "Project", "Art", "Characters", "Enemies", "torch_logger_anim.png")
BOSS_SHEET = os.path.join("Project Rimba", "Assets", "Project", "Art", "Characters", "Boss", "arsonist_boss_anim.png")


def crop_frame(sheet_path: str, cols: int, rows: int, col: int, row: int) -> Image.Image:
    im = Image.open(sheet_path).convert("RGBA")
    cw = im.width // cols
    ch = im.height // rows
    cell = im.crop((col * cw, row * ch, (col + 1) * cw, (row + 1) * ch))
    a = np.array(cell)[..., 3]
    ys, xs = np.where(a > 10)
    if len(ys) > 0:
        cell = cell.crop((max(0, int(xs.min()) - 2), max(0, int(ys.min()) - 2),
                          min(cell.width, int(xs.max()) + 3), min(cell.height, int(ys.max()) + 3)))
    return cell


def inspect_and_make():
    # 1. Orangutan identity ref
    shutil.copy2(LOBBY_SRC, os.path.join(REF_DIR, "ref_orangutan_lobby.png"))

    # 2. Check sheet dimensions
    for p in (AXE_SHEET, SAW_SHEET, TORCH_SHEET, BOSS_SHEET):
        im = Image.open(p)
        print(os.path.basename(p), im.size)

    # 3. Enemies cast (axe, chainsaw, torch) — inspect standard horizontal/grid layout
    axe = crop_frame(AXE_SHEET, 6, 1, 0, 0) if Image.open(AXE_SHEET).height < 120 else crop_frame(AXE_SHEET, 4, 2, 0, 0)
    saw = crop_frame(SAW_SHEET, 6, 1, 0, 0) if Image.open(SAW_SHEET).height < 120 else crop_frame(SAW_SHEET, 4, 2, 0, 0)
    torch = crop_frame(TORCH_SHEET, 6, 1, 0, 0) if Image.open(TORCH_SHEET).height < 120 else crop_frame(TORCH_SHEET, 4, 2, 0, 0)

    scale = 6
    frames = [axe.resize((axe.width * scale, axe.height * scale), Image.Resampling.NEAREST),
              saw.resize((saw.width * scale, saw.height * scale), Image.Resampling.NEAREST),
              torch.resize((torch.width * scale, torch.height * scale), Image.Resampling.NEAREST)]
    cw = sum(f.width for f in frames) + 120
    ch = max(f.height for f in frames) + 60
    cast_bg = Image.new("RGBA", (cw, ch), (226, 228, 230, 255))
    x = 30
    for f in frames:
        cast_bg.alpha_composite(f, (x, ch - 24 - f.height))
        x += f.width + 30
    cast_bg.save(os.path.join(REF_DIR, "ref_enemies_cast.png"))

    # 4. Boss sprite ref (copy clean resized sheet crop)
    boss_im = Image.open(BOSS_SHEET).convert("RGBA")
    cols_b = 4 if boss_im.width >= 400 else 1
    rows_b = 3 if boss_im.height >= 260 else (2 if boss_im.height >= 160 else 1)
    b0 = crop_frame(BOSS_SHEET, cols_b, rows_b, 0, 0)
    b1 = crop_frame(BOSS_SHEET, cols_b, rows_b, min(1, cols_b - 1), min(1, rows_b - 1))
    bscale = 5
    bf0 = b0.resize((b0.width * bscale, b0.height * bscale), Image.Resampling.NEAREST)
    bf1 = b1.resize((b1.width * bscale, b1.height * bscale), Image.Resampling.NEAREST)
    bbg = Image.new("RGBA", (bf0.width + bf1.width + 90, max(bf0.height, bf1.height) + 60), (226, 228, 230, 255))
    bbg.alpha_composite(bf0, (30, bbg.height - 24 - bf0.height))
    bbg.alpha_composite(bf1, (60 + bf0.width, bbg.height - 24 - bf1.height))
    bbg.save(os.path.join(REF_DIR, "ref_boss_sprite.png"))

    # 5. Animals cast ref
    py = Image.open(PY_SRC).convert("RGB").resize((512, 512), Image.Resampling.LANCZOS)
    hb = Image.open(HB_SRC).convert("RGB").resize((512, 512), Image.Resampling.LANCZOS)
    abg = Image.new("RGB", (1024, 512), (255, 0, 255))
    abg.paste(py, (0, 0))
    abg.paste(hb, (512, 0))
    abg.save(os.path.join(REF_DIR, "ref_animals_cast.png"))
    print("Refs built in", REF_DIR)


if __name__ == "__main__":
    inspect_and_make()
