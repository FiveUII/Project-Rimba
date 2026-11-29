import json
import shutil
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage

ROOT = Path(r"c:\Users\favia\.gemini\antigravity\scratch\game-project")
SRC_TREE = ROOT / "Project Rimba" / "Assets" / "Project" / "Art" / "Environment" / "borneo_tree_v2.png"
OUT_FORGE = ROOT / "art_forge" / "giant_trees"
UNITY_ENV = ROOT / "Project Rimba" / "Assets" / "Project" / "Art" / "Environment"


def slice_widen_center_x(im: Image.Image, center_x0: int, center_x1: int, extra_px: int) -> Image.Image:
    """Widen horizontally by repeating center columns (zero edge distortion)."""
    left = im.crop((0, 0, center_x0, im.height))
    mid = im.crop((center_x0, 0, center_x1, im.height))
    right = im.crop((center_x1, 0, im.width, im.height))

    out = Image.new("RGBA", (im.width + extra_px, im.height), (0, 0, 0, 0))
    out.paste(left, (0, 0))
    mw = mid.width
    x = center_x0
    target_end = center_x1 + extra_px
    flip = False
    while x < target_end:
        piece = mid.transpose(Image.Transpose.FLIP_LEFT_RIGHT) if flip else mid
        remain = target_end - x
        if remain < mw:
            piece = piece.crop((0, 0, remain, im.height))
        out.paste(piece, (x, 0))
        x += piece.width
        flip = not flip
    out.paste(right, (target_end, 0))
    return out


def keep_largest_component(im: Image.Image) -> Image.Image:
    arr = np.array(im.convert("RGBA"))
    a = arr[:, :, 3] > 0
    labeled, num = ndimage.label(a, structure=np.ones((3, 3)))
    if num <= 1:
        return im
    sizes = ndimage.sum(a, labeled, range(1, num + 1))
    biggest = int(np.argmax(sizes)) + 1
    arr[labeled != biggest, 3] = 0
    return Image.fromarray(arr, "RGBA")


def detect_lime_wraps(im: Image.Image) -> list[dict]:
    arr = np.array(im.convert("RGBA"))
    a = arr[:, :, 3] > 0
    r, g, b = arr[:, :, 0].astype(int), arr[:, :, 1].astype(int), arr[:, :, 2].astype(int)
    lime = a & (g > 180) & (r > 150) & (b < 140)
    # Dilate by 4 px to merge 2 halves of the same cloth wrap into 1 anchor centroid
    merged_mask = ndimage.binary_dilation(lime, iterations=4)
    labeled, num = ndimage.label(merged_mask, structure=np.ones((3, 3)))
    clusters = []
    px_center = im.width * 0.5
    for idx in range(1, num + 1):
        actual = lime & (labeled == idx)
        ys, xs = np.where(actual)
        if len(xs) < 25:
            continue
        cx = float(xs.mean()) + 0.5
        cy = float(ys.mean()) + 0.5
        clusters.append({
            "px": int(len(xs)),
            "cx_px": round(cx, 2),
            "cy_px": round(cy, 2),
            "dx_units": round((cx - px_center) / 16.0, 3),
            "dy_units": round((im.height - cy) / 16.0, 3),
        })
    clusters.sort(key=lambda c: c["cx_px"])
    return clusters


def qa_check(im: Image.Image, allowed_rgb: set[tuple[int, int, int]]) -> dict:
    arr = np.array(im.convert("RGBA"))
    a = arr[:, :, 3]
    alpha_binary = bool(np.all((a == 0) | (a == 255)))
    opaque = arr[a > 0, :3]
    uniq = {tuple(map(int, rgb)) for rgb in np.unique(opaque, axis=0)}
    off_palette = len(uniq - allowed_rgb)
    r, g, b = opaque[:, 0].astype(int), opaque[:, 1].astype(int), opaque[:, 2].astype(int)
    key_px = int(np.sum((np.minimum(r, b) - g > 65) & (r > 150) & (b > 150)))
    return {
        "size": f"{im.width}x{im.height}",
        "unityUnits": f"{im.width / 16.0:.2f}x{im.height / 16.0:.2f}",
        "alphaBinary": alpha_binary,
        "offPaletteColors": off_palette,
        "opaque_key_px": key_px,
    }


def extract_clean_branch(src: Image.Image) -> Image.Image:
    """Extract only the connected left grapple branch + pale-lime wrap with zero floating vine specks."""
    crop = src.crop((0, 93, 66, 134)).copy()
    arr = np.array(crop)
    # Trim the dark leaf vine loop touching upper-right edge so largest connected component is pure branch
    for y in range(11):
        for x in range(24, crop.width):
            r, g, b = int(arr[y, x, 0]), int(arr[y, x, 1]), int(arr[y, x, 2])
            if arr[y, x, 3] > 0 and g > r + 8 and b < 80:
                arr[y, x, 3] = 0
    return keep_largest_component(Image.fromarray(arr, "RGBA"))


def build_tall_tree(src: Image.Image, abyss: bool = False) -> Image.Image:
    top = src.crop((0, 0, 144, 168))
    band = src.crop((0, 136, 144, 168))
    band_flip = band.transpose(Image.Transpose.FLIP_TOP_BOTTOM)

    if not abyss:
        bottom = src.crop((0, 168, 144, 224))
        out = Image.new("RGBA", (144, 288), (0, 0, 0, 0))
        out.paste(top, (0, 0))
        out.paste(band_flip, (0, 168))
        out.paste(band, (0, 200))
        out.paste(bottom, (0, 232))
        return out

    # Abyss variant (144x448 = 9 x 28 units): trunk continues straight to y=448 (no floating roots)
    out = Image.new("RGBA", (144, 448), (0, 0, 0, 0))
    out.paste(top, (0, 0))
    y = 168
    flip = True
    while y < 448:
        piece = band_flip if flip else band
        remain = 448 - y
        if remain < 32:
            piece = piece.crop((0, 0, 144, remain))
        out.paste(piece, (0, y))
        y += piece.height
        flip = not flip
    return out


def build_giant_tree(src: Image.Image, abyss: bool = False) -> Image.Image:
    w = 320
    h = 448 if abyss else 288
    cx = w // 2  # 160
    canvas = Image.new("RGBA", (w, h), (0, 0, 0, 0))

    # 1. Giant thickened trunk (+34 px widened trunk center)
    src_lower = src.crop((0, 136, 144, 224))
    wide_lower = slice_widen_center_x(src_lower, 66, 79, extra_px=34)  # 178 x 88
    wide_band = wide_lower.crop((0, 0, wide_lower.width, 32))
    wide_band_flip = wide_band.transpose(Image.Transpose.FLIP_TOP_BOTTOM)
    wide_roots = wide_lower.crop((0, 32, wide_lower.width, wide_lower.height))

    trunk_x = cx - wide_lower.width // 2
    if not abyss:
        canvas.alpha_composite(wide_roots, (trunk_x, 232))
        for y in (200, 136, 72):
            canvas.alpha_composite(wide_band_flip, (trunk_x, y))
        for y in (168, 104):
            canvas.alpha_composite(wide_band, (trunk_x, y))
    else:
        # Seamless trunk top-to-bottom down to y=448 (zero edge steps)
        y = 72
        flip_v = True
        while y < h:
            piece = wide_band_flip if flip_v else wide_band
            remain = h - y
            if remain < 32:
                piece = piece.crop((0, 0, piece.width, remain))
            canvas.alpha_composite(piece, (trunk_x, y))
            y += piece.height
            flip_v = not flip_v

    # 2. Three seamless branches (outer branches scaled 1.35x NEAREST so they join trunk cleanly without mid-cuts)
    branch_l = extract_clean_branch(src)
    branch_r = branch_l.transpose(Image.Transpose.FLIP_LEFT_RIGHT)

    big_l = branch_l.resize((int(round(branch_l.width * 1.35)), int(round(branch_l.height * 1.35))), Image.Resampling.NEAREST)
    big_r = big_l.transpose(Image.Transpose.FLIP_LEFT_RIGHT)

    # Trunk bark sits roughly x=132..190; attach outer branches directly into trunk sides!
    canvas.alpha_composite(big_l, (50, 106))
    canvas.alpha_composite(big_r, (182, 104))

    # 3. Massive 3-lobe layered canopy crown (y = 8..108)
    crown = keep_largest_component(src.crop((14, 24, 142, 92)))
    crown_flip = crown.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
    crown_big = crown.resize((164, 88), Image.Resampling.NEAREST)

    canvas.alpha_composite(crown, (18, 40))
    canvas.alpha_composite(crown_flip, (174, 38))
    canvas.alpha_composite(crown_big, (cx - crown_big.width // 2, 10))

    # Center-upper branch attached cleanly inside middle canopy fork
    canvas.alpha_composite(branch_r, (144, 92))
    return canvas


def main():
    OUT_FORGE.mkdir(parents=True, exist_ok=True)
    src = Image.open(SRC_TREE).convert("RGBA")
    src_arr = np.array(src)
    allowed_rgb = {tuple(map(int, rgb)) for rgb in np.unique(src_arr[src_arr[:, :, 3] > 0, :3], axis=0)}

    tall = build_tall_tree(src, abyss=False)
    tall_abyss = build_tall_tree(src, abyss=True)
    giant = build_giant_tree(src, abyss=False)
    giant_abyss = build_giant_tree(src, abyss=True)

    results = {}
    for fname, im in [
        ("borneo_tall_tree.png", tall),
        ("borneo_tall_tree_abyss.png", tall_abyss),
        ("borneo_giant_canopy_tree.png", giant),
        ("borneo_giant_canopy_tree_abyss.png", giant_abyss),
    ]:
        p_forge = OUT_FORGE / fname
        p_unity = UNITY_ENV / fname
        im.save(p_forge)
        shutil.copy2(p_forge, p_unity)
        results[fname] = {
            "qa": qa_check(im, allowed_rgb),
            "lime_wraps": detect_lime_wraps(im),
        }

    (OUT_FORGE / "giant_trees_manifest.json").write_text(json.dumps(results, indent=2), encoding="utf-8")
    print(json.dumps(results, indent=2))


if __name__ == "__main__":
    main()
