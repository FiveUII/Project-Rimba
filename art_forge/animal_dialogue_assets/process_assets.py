import os
import numpy as np
from PIL import Image

OUT_ART = os.path.join("Project Rimba", "Assets", "Project", "Art")
PREVIEW_PATH = r"C:\Users\favia\.gemini\antigravity\brain\5bbca393-561b-447e-956a-26c235c6a8b5\animal_dialogue_assets_preview.png"

SOURCES = {
    "portrait_python": (
        r"C:\Users\favia\.gemini\antigravity\brain\5bbca393-561b-447e-956a-26c235c6a8b5\portrait_python_raw_1797778561314.jpg",
        (96, 96),
        os.path.join(OUT_ART, "UI", "portrait_python.png"),
        28,
    ),
    "portrait_hornbill": (
        r"C:\Users\favia\.gemini\antigravity\brain\5bbca393-561b-447e-956a-26c235c6a8b5\hornbill_portrait_1797778599335.jpg",
        (96, 96),
        os.path.join(OUT_ART, "UI", "portrait_hornbill.png"),
        24,
    ),
    "borneo_hornbill": (
        r"C:\Users\favia\.gemini\antigravity\brain\5bbca393-561b-447e-956a-26c235c6a8b5\borneo_hornbill_raw_1797778557100.jpg",
        (40, 32),
        os.path.join(OUT_ART, "Environment", "borneo_hornbill.png"),
        20,
    ),
    "hornbill_cage": (
        r"C:\Users\favia\.gemini\antigravity\brain\5bbca393-561b-447e-956a-26c235c6a8b5\hornbill_cage_prop_1797778607761.jpg",
        (48, 56),
        os.path.join(OUT_ART, "Environment", "hornbill_cage.png"),
        24,
    ),
}

OUTLINE_RGB = np.array([0x1A, 0x14, 0x16], dtype=np.uint8)


def chroma_key_magenta(img: Image.Image) -> Image.Image:
    arr = np.array(img.convert("RGBA"), dtype=np.float32)
    r, g, b = arr[..., 0], arr[..., 1], arr[..., 2]
    # Magenta distance & JPEG fringe tolerance
    mag_excess = np.minimum(r, b) - g
    dist_mag = np.sqrt((r - 255.0) ** 2 + g ** 2 + (b - 255.0) ** 2)
    is_bg = (dist_mag < 118.0) | ((mag_excess > 72.0) & (r > 130.0) & (b > 120.0))
    arr[is_bg, 3] = 0.0

    # Despill residual magenta tint on edge pixels
    edge_mag = (~is_bg) & (mag_excess > 28.0)
    if np.any(edge_mag):
        avg_rb = 0.5 * (r[edge_mag] + b[edge_mag])
        clamp = np.maximum(g[edge_mag] + 18.0, 0.5 * (g[edge_mag] + avg_rb))
        ratio = np.clip(clamp / np.maximum(avg_rb, 1.0), 0.35, 1.0)
        arr[edge_mag, 0] *= ratio
        arr[edge_mag, 2] *= ratio
        # Drop very faint halo fringe
        arr[edge_mag & (mag_excess > 58.0), 3] = 0.0

    return Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGBA")


def crop_to_alpha(img: Image.Image, pad=2) -> Image.Image:
    arr = np.array(img)
    ys, xs = np.where(arr[..., 3] > 20)
    if len(ys) == 0:
        return img
    y0 = max(0, int(ys.min()) - pad)
    y1 = min(arr.shape[0], int(ys.max()) + 1 + pad)
    x0 = max(0, int(xs.min()) - pad)
    x1 = min(arr.shape[1], int(xs.max()) + 1 + pad)
    return img.crop((x0, y0, x1, y1))


def fit_and_quantize(img: Image.Image, target_wh, max_colors=24) -> Image.Image:
    tw, th = target_wh
    # Reserve 1px border for crisp exterior pixel outline
    inner_w, inner_h = max(1, tw - 2), max(1, th - 2)
    scale = min(inner_w / img.width, inner_h / img.height)
    nw = max(1, int(round(img.width * scale)))
    nh = max(1, int(round(img.height * scale)))
    resized = img.resize((nw, nh), Image.Resampling.LANCZOS)

    canvas = Image.new("RGBA", (tw, th), (0, 0, 0, 0))
    px = (tw - nw) // 2
    py = th - 1 - nh  # bottom-aligned so feet/bottom trays sit flush
    canvas.alpha_composite(resized, (px, py))

    arr = np.array(canvas)
    mask = arr[..., 3] >= 120
    arr[..., 3] = np.where(mask, 255, 0)

    # Quantize opaque RGB to a crisp limited palette
    if np.any(mask):
        rgb_img = Image.fromarray(arr[..., :3], "RGB")
        quant = rgb_img.quantize(colors=max_colors, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE).convert("RGB")
        qarr = np.array(quant)
        arr[mask, :3] = qarr[mask]

    return Image.fromarray(arr, "RGBA")


def add_outline(img: Image.Image, color=OUTLINE_RGB) -> Image.Image:
    arr = np.array(img)
    alpha = arr[..., 3] > 0
    h, w = alpha.shape
    out = arr.copy()
    neighbor = np.zeros_like(alpha)
    neighbor[1:, :] |= alpha[:-1, :]
    neighbor[:-1, :] |= alpha[1:, :]
    neighbor[:, 1:] |= alpha[:, :-1]
    neighbor[:, :-1] |= alpha[:, 1:]
    ring = neighbor & (~alpha)
    out[ring, :3] = color
    out[ring, 3] = 255
    return Image.fromarray(out, "RGBA")


def derive_open_cage(closed_img: Image.Image) -> Image.Image:
    arr = np.array(closed_img).copy()
    h, w, _ = arr.shape
    # Clear the interior bars & bird area (keeping outer frame, hanging ring, top arch, and bottom tray)
    dark_in = np.array([0x18, 0x16, 0x19, 255], dtype=np.uint8)
    wood_bar = np.array([0x4A, 0x31, 0x24, 255], dtype=np.uint8)
    x0, x1 = 10, w - 11
    y0, y1 = 14, h - 7
    for y in range(y0, y1):
        for x in range(x0, x1):
            if arr[y, x, 3] == 0:
                continue
            # Leave a few snapped bar stubs along top & bottom edges
            is_stub = ((y < y0 + 4 or y > y1 - 4) and ((x - x0) % 6 == 0))
            if is_stub:
                arr[y, x] = wood_bar
            elif (x - x0) % 7 == 0 and y < y0 + 9:
                arr[y, x] = dark_in
            else:
                arr[y, x, 3] = 0
    # Add subtle hanging snapped outline
    return add_outline(Image.fromarray(arr, "RGBA"))


def main():
    results = {}
    for name, (src_path, target_wh, dst_path, n_colors) in SOURCES.items():
        os.makedirs(os.path.dirname(dst_path), exist_ok=True)
        raw = Image.open(src_path)
        keyed = chroma_key_magenta(raw)
        cropped = crop_to_alpha(keyed, pad=2)
        if name == "hornbill_cage":
            # Trim extra chain stub off top if very tall
            arr_c = np.array(cropped)
            h_c, w_c, _ = arr_c.shape
            if h_c > w_c * 1.45:
                cropped = cropped.crop((0, int(h_c * 0.08), w_c, h_c))
        fitted = fit_and_quantize(cropped, target_wh, max_colors=n_colors)
        final = add_outline(fitted)
        final.save(dst_path)
        results[name] = final
        a = np.array(final)[..., 3]
        ys = np.where(a.max(axis=1) > 0)[0]
        print(f"Saved {dst_path} | size={final.size} | y={ys[0]}..{ys[-1]} | bottom_pad={final.height-1-ys[-1]}")

    # Derive open birdcage sprite
    open_cage = derive_open_cage(results["hornbill_cage"])
    open_path = os.path.join(OUT_ART, "Environment", "hornbill_cage_open.png")
    open_cage.save(open_path)
    results["hornbill_cage_open"] = open_cage
    print(f"Saved {open_path} | size={open_cage.size}")

    # Build 4x inspection sheet on dark slate bg
    scale = 3
    sheet_w = (96 + 96 + 40 + 48 + 48 + 60) * scale
    sheet_h = 112 * scale
    sheet = Image.new("RGBA", (sheet_w, sheet_h), (28, 38, 42, 255))
    cur_x = 10 * scale
    for key in ["portrait_python", "portrait_hornbill", "borneo_hornbill", "hornbill_cage", "hornbill_cage_open"]:
        im = results[key].resize((results[key].width * scale, results[key].height * scale), Image.NEAREST)
        sheet.alpha_composite(im, (cur_x, sheet_h - im.height - 8 * scale))
        cur_x += im.width + 10 * scale
    sheet.save(PREVIEW_PATH)
    print(f"Preview saved: {PREVIEW_PATH}")


if __name__ == "__main__":
    main()
