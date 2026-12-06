import json
import shutil
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

from revamp_architecture_and_hornbill import ALLOWED_RGB, PAL, draw_strut, p, qa_check, rect

ROOT = Path(r"C:\Users\favia\.gemini\antigravity\scratch\game-project")
OUT_FORGE = ROOT / "art_forge" / "karhutla-biome"
ART_DIR = ROOT / "Project Rimba" / "Assets" / "Project" / "Art"


def remap_ash_ground_and_moss(im: Image.Image, preserve_regions=None, is_tileset: bool = False) -> Image.Image:
    """Deterministic palette transform turning lush green grass/soil into Karhutla scorched ash & peat."""
    arr = np.array(im.convert("RGBA"), dtype=np.int16)
    h, w = arr.shape[:2]
    r, g, b, a = arr[:, :, 0], arr[:, :, 1], arr[:, :, 2], arr[:, :, 3]

    mask_allowed = np.ones((h, w), dtype=bool)
    if preserve_regions:
        for (x0, y0, x1, y1) in preserve_regions:
            mask_allowed[y0:y1, x0:x1] = False

    fg = (a > 0) & mask_allowed
    # Luminance for deterministic tone mapping
    lum = (0.299 * r + 0.587 * g + 0.114 * b)
    yy, xx = np.mgrid[0:h, 0:w]
    dither = ((xx * 17 + yy * 31) % 13) == 0
    ember_speck = ((xx * 29 + yy * 47) % 97) == 0

    # 1. Green vegetation (top moss, grass tufts, foliage highlights): g clearly exceeds r and b
    green = fg & (g > r + 4) & (g > b + 4)
    # Bright highlights -> pale volcanic ash (#8C8684); mid greens -> soot gray (#4A4244); dark moss -> charcoal (#2A2326)
    hi_g = green & (lum >= 120)
    mid_g = green & (lum >= 70) & (lum < 120)
    dark_g = green & (lum < 70)

    arr[hi_g, 0], arr[hi_g, 1], arr[hi_g, 2] = 138, 128, 120   # Pale wood-ash
    arr[mid_g, 0], arr[mid_g, 1], arr[mid_g, 2] = 78, 70, 68     # Scorched soot-gray
    arr[dark_g, 0], arr[dark_g, 1], arr[dark_g, 2] = 44, 36, 38  # Charred charcoal

    # Occasional warm scorched ochre / ember speck on ash crust
    ash_warm = green & dither & (lum >= 95)
    arr[ash_warm, 0], arr[ash_warm, 1], arr[ash_warm, 2] = 112, 94, 76
    if is_tileset:
        top_ember = green & ember_speck & (yy % 16 <= 5)
        arr[top_ember, 0], arr[top_ember, 1], arr[top_ember, 2] = 196, 98, 42

    # 2. Earth / soil / roots (non-green warm browns inside allowed terrain regions) -> scorched dark peat-charcoal
    brown = fg & (~green) & (r >= b) & (lum > 24)
    # Keep dark outlines deep (#1A1416), darken mid soil to charred peat umber with faint ash flecks
    arr[brown, 0] = np.clip((arr[brown, 0] * 0.62 + 10), 22, 130)
    arr[brown, 1] = np.clip((arr[brown, 1] * 0.56 + 10), 18, 114)
    arr[brown, 2] = np.clip((arr[brown, 2] * 0.62 + 12), 20, 116)

    soil_ash = brown & dither & (lum > 52)
    arr[soil_ash, 0], arr[soil_ash, 1], arr[soil_ash, 2] = 66, 58, 56

    arr[:, :, 3] = np.where(a > 127, 255, 0)
    return Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGBA")


def build_ash_tilesets() -> tuple[Image.Image, Image.Image]:
    """Build rimba_tileset_16x16_ash.png & rimba_foliage_16x16_ash.png preserving timber/house tiles."""
    ts_src = ART_DIR / "Tiles" / "rimba_tileset_16x16.png"
    ts_im = Image.open(ts_src).convert("RGBA")
    # Preserve row 3 (sawit_thorns & wood_deck) at PIL bottom y=48..63; transform rows 0..2 (y=0..47) earth/grass/slopes!
    preserve_ts = [(0, 48, 160, 64)]
    ash_ts = remap_ash_ground_and_moss(ts_im, preserve_regions=preserve_ts, is_tileset=True)

    fol_src = ART_DIR / "Tiles" / "rimba_foliage_16x16.png"
    fol_im = Image.open(fol_src).convert("RGBA")
    # rimba_foliage_16x16.png (160x48):
    # row 0 (PIL y=0..15) = grass/fern/moss/vines -> transform to withered ash!
    # row 1 (PIL y=16..31) = stilt_post, wood_wall, house_bg_wall/window, wood_stair_plank -> preserve!
    # row 2 (PIL y=32..47) = cliff_root_l/r/top_l/top_r -> transform green moss to ash!
    preserve_fol = [(0, 16, 160, 32)]
    ash_fol = remap_ash_ground_and_moss(fol_im, preserve_regions=preserve_fol, is_tileset=False)
    return ash_ts, ash_fol


def make_charred_tree(src_path: Path, has_grapple_branch: bool = False) -> Image.Image:
    """Transform a Borneo tree sprite into a burned charcoal-black tree with glowing bark embers & intact branch."""
    im = Image.open(src_path).convert("RGBA")
    arr = np.array(im, dtype=np.int16)
    h, w = arr.shape[:2]
    r, g, b, a = arr[:, :, 0], arr[:, :, 1], arr[:, :, 2], arr[:, :, 3]
    fg = a > 127
    lum = 0.299 * r + 0.587 * g + 0.114 * b
    yy, xx = np.mgrid[0:h, 0:w]

    # Pale grapple wrap band (cream/yellowish tie around branch: high luminance & yellow-green)
    tie_band = np.zeros((h, w), dtype=bool)
    if has_grapple_branch:
        tie_band = fg & (lum >= 165) & (r >= 150) & (g >= 155) & (b <= 175)

    # Leaf canopy / green moss pixels
    green = fg & (~tie_band) & (g > r + 4) & (g > b + 4)
    bark = fg & (~tie_band) & (~green)

    # Erode outer fragile bright canopy leaf tips slightly to give a ragged burned crown silhouette
    # Keep solid core and any bark untouched!
    if np.any(green):
        alpha_bin = fg.astype(np.uint8)
        # Count 4-neighbors
        up = np.roll(alpha_bin, -1, axis=0)
        dn = np.roll(alpha_bin, 1, axis=0)
        lf = np.roll(alpha_bin, -1, axis=1)
        rt = np.roll(alpha_bin, 1, axis=1)
        nbrs = up + dn + lf + rt
        scorch_drop = green & (lum > 105) & (nbrs < 4) & (((xx * 11 + yy * 23) % 5) == 0)
        arr[scorch_drop, 3] = 0
        fg = arr[:, :, 3] > 127
        green = fg & (~tie_band) & (g > r + 4) & (g > b + 4)

    # Burned charcoal canopy: deep soot-charcoal & dark smoky ash tufts (high contrast against amber sky)
    hi_leaf = green & (lum >= 112)
    mid_leaf = green & (lum >= 72) & (lum < 112)
    dk_leaf = green & (lum < 72)
    arr[hi_leaf, 0], arr[hi_leaf, 1], arr[hi_leaf, 2] = 74, 66, 68     # Withered ash-soot tip
    arr[mid_leaf, 0], arr[mid_leaf, 1], arr[mid_leaf, 2] = 44, 38, 40   # Scorched charcoal leaf
    arr[dk_leaf, 0], arr[dk_leaf, 1], arr[dk_leaf, 2] = 24, 20, 22      # Burned black shadow

    # Subtle glowing ember sparks along upper scorched canopy underside
    canopy_ember = mid_leaf & (((xx * 37 + yy * 53) % 101) == 0)
    arr[canopy_ember, 0], arr[canopy_ember, 1], arr[canopy_ember, 2] = 212, 92, 38

    # Blackened charred bark trunk & grapple branch (#161214 .. #483F44)
    dk_bark = bark & (lum < 55)
    md_bark = bark & (lum >= 55) & (lum < 95)
    lt_bark = bark & (lum >= 95)
    arr[dk_bark, 0], arr[dk_bark, 1], arr[dk_bark, 2] = 24, 20, 22
    arr[md_bark, 0], arr[md_bark, 1], arr[md_bark, 2] = 42, 36, 39
    arr[lt_bark, 0], arr[lt_bark, 1], arr[lt_bark, 2] = 68, 58, 62

    # Crisp glowing ember fissures vertically down trunk bark (storytelling: tree just survived arson!)
    fissure = md_bark & (((xx * 7 + yy // 3) % 31) == 0) & ((yy % 19) < 7) & (yy > h // 4)
    arr[fissure, 0], arr[fissure, 1], arr[fissure, 2] = 224, 120, 43
    fissure_hot = lt_bark & (((xx * 7 + yy // 3) % 43) == 0) & ((yy % 23) < 5) & (yy > h // 3)
    arr[fissure_hot, 0], arr[fissure_hot, 1], arr[fissure_hot, 2] = 255, 174, 66

    # Brighten grapple tie-band into crisp gold/ivory so grapple point pops cleanly on black bark
    if has_grapple_branch:
        arr[tie_band, 0], arr[tie_band, 1], arr[tie_band, 2] = 255, 216, 117

    arr[:, :, 3] = np.where(arr[:, :, 3] > 127, 255, 0)
    return Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGBA")


def make_charcoal_kiln_dome() -> Image.Image:
    """256x144 (16x9 tiles @16 PPU) domed brick Charcoal Kiln (Tungku Arang) with ember firebox & iron bands."""
    w, h = 256, 144
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    # Brick kiln silhouette: wide arched earthen/brick dome rising cleanly up to flat timber catwalk crown at y=17
    # Side masonry buttresses (left/right) + soot-blackened domed kiln body
    rect(d, 20, 44, 235, 143, "outline")
    rect(d, 34, 24, 221, 143, "outline")
    rect(d, 48, 14, 207, 143, "outline")

    # Main dome weathered dark brick & soot clay fill
    rect(d, 22, 46, 233, 142, "wood_dark")
    rect(d, 36, 26, 219, 142, "rust")
    rect(d, 50, 16, 205, 142, "rust")
    # Soot darkening gradient near top crown & firebox sides
    rect(d, 50, 16, 205, 34, "wood_xdark")
    rect(d, 36, 26, 219, 44, "wood_dark")

    # Alternating horizontal brick courses + vertical staggered brick joints
    for by in range(20, 140, 8):
        rect(d, 24 if by >= 46 else 38, by, 231 if by >= 46 else 217, by, "wood_xdark")
        offset = 8 if (by // 8) % 2 else 0
        x_lo = 26 if by >= 46 else 40
        x_hi = 228 if by >= 46 else 214
        for bx in range(x_lo + offset, x_hi, 16):
            rect(d, bx, by, bx, min(141, by + 7), "wood_xdark")
            if (bx + by) % 32 == 0 and by > 42:
                rect(d, bx + 2, by + 2, min(x_hi, bx + 11), min(141, by + 5), "wood_mid")

    # Stout stone/iron base plinth (y=130..143)
    rect(d, 16, 128, 239, 143, "outline")
    rect(d, 17, 129, 238, 142, "slate")
    rect(d, 17, 129, 238, 132, "iron_dark")

    # Two heavy riveted iron tension bands hugging the brick kiln against cracking heat
    for band_y in (58, 96):
        rect(d, 20, band_y, 235, band_y + 5, "outline")
        rect(d, 21, band_y + 1, 234, band_y + 4, "iron_dark")
        rect(d, 21, band_y + 1, 234, band_y + 2, "iron_light")
        for rx in range(28, 230, 14):
            p(d, rx, band_y + 2, "gold")

    # Twin iron ventilation dampers / soot vents upper left & upper right (glowing subtly)
    for vx in (58, 184):
        rect(d, vx, 34, vx + 13, 47, "outline")
        rect(d, vx + 1, 35, vx + 12, 46, "charcoal")
        rect(d, vx + 3, 38, vx + 10, 44, "ember")
        rect(d, vx + 4, 40, vx + 9, 43, "amber")
        rect(d, vx + 1, 35, vx + 12, 36, "iron_light")

    # Central Arched Firebox Mouth (x=102..153, y=68..141) glowing with charcoal embers
    rect(d, 98, 66, 157, 143, "outline")
    rect(d, 100, 68, 155, 142, "iron_dark")
    rect(d, 104, 72, 151, 142, "charcoal")
    # Glowing ember coal heap inside kiln throat
    rect(d, 108, 112, 147, 142, "crimson")
    rect(d, 112, 102, 143, 138, "ember")
    rect(d, 118, 114, 137, 136, "amber")
    rect(d, 122, 122, 133, 134, "gold")
    # Heavy hinged iron firebox grate bars & arch rivets
    for gx in range(109, 149, 8):
        rect(d, gx, 74, gx + 2, 140, "outline")
        rect(d, gx + 1, 74, gx + 1, 140, "iron_dark")
    for ry in (70, 82, 100, 118):
        p(d, 101, ry, "iron_light")
        p(d, 154, ry, "iron_light")

    # Flat timber crown beam top (y=12..18, supporting Kiln Crown OneWay catwalk above)
    rect(d, 44, 12, 211, 19, "outline")
    rect(d, 45, 13, 210, 18, "wood_dark")
    rect(d, 45, 13, 210, 15, "wood_mid")
    return im


def make_collapsed_roof_ruin() -> Image.Image:
    """96x64 (6x4 tiles @16 PPU) jagged collapsed corrugated zinc & charred rafters hanging into open sky."""
    w, h = 96, 64
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    # Diagonal hanging zinc slab & broken charred timber joists drooping down-right
    # Main tilted roof slab from (0,6) -> (78,42)
    for x in range(0, 78):
        y_top = 4 + (x * 36) // 78
        slab_h = 14 if x < 54 else max(6, 14 - (x - 54) // 2)
        rect(d, x, y_top, x, min(h - 1, y_top + slab_h), "outline")
        rect(d, x, y_top + 1, x, min(h - 1, y_top + min(5, slab_h - 2)), "zinc_light" if (x % 5) else "zinc_dark")
        if slab_h >= 9:
            rect(d, x, y_top + 6, x, min(h - 1, y_top + slab_h - 3), "zinc_mid" if (x % 5) else "zinc_dark")
        if (x // 7) % 3 == 1:
            rect(d, x, y_top + 2, x, min(h - 1, y_top + max(3, slab_h - 4)), "rust")

    # Hanging snapped timber rafters dangling underneath
    draw_strut(d, 2, 18, 84, 52, w, h, "wood_xdark", "wood_dark")
    draw_strut(d, 12, 24, 34, 58, w, h, "wood_xdark", "wood_mid")
    draw_strut(d, 46, 36, 66, 60, w, h, "wood_xdark", "ember")
    return im


def make_kiln_chimney_stack() -> Image.Image:
    """48x96 (3x6 tiles @16 PPU) soot-stained brick kiln chimney stack with iron straps & glowing ember vents."""
    w, h = 48, 96
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    # Chimney cap & flared soot crown (y=2..14)
    rect(d, 8, 2, 39, 14, "outline")
    rect(d, 9, 3, 38, 12, "charcoal")
    rect(d, 9, 3, 38, 6, "slate")
    rect(d, 10, 12, 37, 15, "iron_dark")

    # Brick stack shaft (x=11..36, y=15..95)
    rect(d, 11, 15, 36, 95, "outline")
    rect(d, 12, 15, 35, 95, "rust")
    rect(d, 12, 15, 35, 34, "wood_xdark")  # Top soot scorch gradient
    for by in range(18, 94, 7):
        rect(d, 12, by, 35, by, "wood_xdark")
        bx = 22 if (by // 7) % 2 else 17
        rect(d, bx, by, bx, min(94, by + 6), "wood_xdark")
        p(d, bx + 5, by + 3, "wood_dark")

    # Iron compression bands + ember vent slits
    for strap_y in (36, 64, 86):
        rect(d, 9, strap_y, 38, strap_y + 4, "outline")
        rect(d, 10, strap_y + 1, 37, strap_y + 3, "iron_dark")
        rect(d, 10, strap_y + 1, 37, strap_y + 1, "iron_light")
        p(d, 14, strap_y + 2, "gold")
        p(d, 33, strap_y + 2, "gold")

    for vy in (48, 74):
        rect(d, 19, vy, 28, vy + 7, "outline")
        rect(d, 20, vy + 1, 27, vy + 6, "ember")
        rect(d, 22, vy + 2, 25, vy + 5, "amber")
    return im


def main() -> None:
    OUT_FORGE.mkdir(parents=True, exist_ok=True)

    ash_ts, ash_fol = build_ash_tilesets()
    tree_specs = [
        ("borneo_tree_charred", ART_DIR / "Environment" / "borneo_tree.png", True),
        ("borneo_tree_v2_charred", ART_DIR / "Environment" / "borneo_tree_v2.png", False),
        ("borneo_tall_tree_abyss_charred", ART_DIR / "Environment" / "borneo_tall_tree_abyss.png", False),
        ("borneo_giant_canopy_tree_abyss_charred", ART_DIR / "Environment" / "borneo_giant_canopy_tree_abyss.png", False),
    ]

    outputs = {
        "rimba_tileset_16x16_ash": (ash_ts, ART_DIR / "Tiles" / "rimba_tileset_16x16_ash.png", False),
        "rimba_foliage_16x16_ash": (ash_fol, ART_DIR / "Tiles" / "rimba_foliage_16x16_ash.png", False),
        "charcoal_kiln_dome": (make_charcoal_kiln_dome(), ART_DIR / "Environment" / "Warehouse" / "charcoal_kiln_dome.png", True),
        "collapsed_roof_ruin": (make_collapsed_roof_ruin(), ART_DIR / "Environment" / "Warehouse" / "collapsed_roof_ruin.png", True),
        "kiln_chimney_stack": (make_kiln_chimney_stack(), ART_DIR / "Environment" / "Warehouse" / "kiln_chimney_stack.png", True),
    }
    for name, src, has_branch in tree_specs:
        outputs[name] = (make_charred_tree(src, has_grapple_branch=has_branch), ART_DIR / "Environment" / f"{name}.png", False)

    report = {}
    all_binary = True
    off_pal_kiln = 0
    for name, (im, dest, strict_pal) in outputs.items():
        forge_path = OUT_FORGE / f"{name}.png"
        im.save(forge_path)
        dest.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(forge_path, dest)
        st = qa_check(im)
        all_binary = all_binary and st["alphaBinary"]
        if strict_pal:
            off_pal_kiln += st["offPaletteColors"]
        report[name] = st

    # Contact sheet 1: Biome tiles & charred trees (6 items)
    bcell_w, bcell_h = 340, 460
    bsheet = Image.new("RGBA", (3 * bcell_w * 2, 2 * bcell_h * 2), (42, 34, 38, 255))
    biome_keys = [
        "rimba_tileset_16x16_ash", "rimba_foliage_16x16_ash", "borneo_tree_charred",
        "borneo_tree_v2_charred", "borneo_tall_tree_abyss_charred", "borneo_giant_canopy_tree_abyss_charred",
    ]
    for idx, k in enumerate(biome_keys):
        im = outputs[k][0]
        r, c = divmod(idx, 3)
        scale_f = 4 if im.width <= 160 and im.height <= 112 else 2
        up = im.resize((im.width * scale_f, im.height * scale_f), Image.Resampling.NEAREST)
        ox = c * bcell_w * 2 + (bcell_w * 2 - up.width) // 2
        oy = r * bcell_h * 2 + (bcell_h * 2 - up.height) // 2
        bsheet.paste(up, (ox, oy), up)
    bsheet.save(OUT_FORGE / "biome_review_x4.png")

    # Contact sheet 2: Kiln & Ruin architecture (3 items at 3x)
    kcell_w, kcell_h = 272, 160
    ksheet = Image.new("RGBA", (3 * kcell_w * 3, kcell_h * 3), (42, 34, 38, 255))
    for idx, k in enumerate(["charcoal_kiln_dome", "collapsed_roof_ruin", "kiln_chimney_stack"]):
        im = outputs[k][0]
        up = im.resize((im.width * 3, im.height * 3), Image.Resampling.NEAREST)
        ox = idx * kcell_w * 3 + (kcell_w * 3 - up.width) // 2
        oy = (kcell_h * 3 - up.height) // 2
        ksheet.paste(up, (ox, oy), up)
    ksheet.save(OUT_FORGE / "kiln_assets_review_x4.png")

    meta = {
        "provenance": "code-drawn & deterministic pixel palette transform, no image model (16 PPU)",
        "allBinary": all_binary,
        "kilnOffPaletteColors": off_pal_kiln,
        "assets": report,
    }
    with open(OUT_FORGE / "karhutla-meta.json", "w", encoding="utf-8") as f:
        json.dump(meta, f, indent=2)
    print(json.dumps(meta))
    assert all_binary and off_pal_kiln == 0, "QA failed!"


if __name__ == "__main__":
    main()
