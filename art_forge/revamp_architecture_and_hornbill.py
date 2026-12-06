import json
import shutil
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

ROOT = Path(r"C:\Users\favia\.gemini\antigravity\scratch\game-project")
OUT_FORGE = ROOT / "art_forge" / "revamp-pack"
ART_DIR = ROOT / "Project Rimba" / "Assets" / "Project" / "Art"

# Strict ART_BIBLE_Jungle_Revenge.md locked Bornean timber, zinc, moss, foliage & Karhutla palette
PAL = {
    "outline": (26, 20, 22, 255),        # #1A1416
    "wood_xdark": (44, 30, 26, 255),     # #2C1E1A
    "wood_dark": (72, 46, 36, 255),      # #482E24
    "wood_mid": (110, 72, 52, 255),      # #6E4834
    "wood_light": (152, 104, 72, 255),   # #986848
    "wood_hi": (188, 136, 92, 255),      # #BC885C
    "zinc_dark": (54, 68, 60, 255),      # #36443C
    "zinc_mid": (78, 98, 84, 255),       # #4E6254
    "zinc_light": (108, 132, 112, 255),  # #6C8470
    "rust": (143, 62, 42, 255),          # #8F3E2A
    "iron_dark": (58, 66, 74, 255),      # #3A424A
    "iron_light": (140, 153, 163, 255),  # #8C99A3
    "gold": (255, 216, 117, 255),        # #FFD875
    "amber": (255, 174, 66, 255),        # #FFAE42
    "ember": (224, 120, 43, 255),        # #E0782B
    "crimson": (181, 47, 53, 255),       # #B52F35
    "leaf_dark": (62, 140, 74, 255),     # #3E8C4A
    "leaf_light": (207, 232, 146, 255),  # #CFE892
    "charcoal": (30, 34, 42, 255),       # #1E222A
    "slate": (52, 58, 68, 255),          # #343A44
    "ivory": (245, 230, 208, 255),       # #F5E6D0
    "glass_dark": (34, 24, 22, 255),     # #221816
}
ALLOWED_RGB = {c[:3] for c in PAL.values()}


def p(draw: ImageDraw.ImageDraw, x: int, y: int, key: str) -> None:
    draw.point((x, y), fill=PAL[key])


def rect(draw: ImageDraw.ImageDraw, x0: int, y0: int, x1: int, y1: int, key: str) -> None:
    draw.rectangle([x0, y0, x1, y1], fill=PAL[key])


def make_breakable_door() -> Image.Image:
    """16x48 (1x3 tiles) true SIDE-PROFILE heavy timber door + lintel + iron hinges."""
    im = Image.new("RGBA", (16, 48), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    # Top lintel header beam connecting cleanly to wood_wall_mid above
    rect(d, 0, 0, 15, 5, "outline")
    rect(d, 1, 1, 14, 4, "wood_dark")
    rect(d, 1, 1, 14, 2, "wood_mid")
    p(d, 2, 3, "iron_light")
    p(d, 13, 3, "iron_light")

    # Vertical door slab seen edge-on (thickness 6px centered, frame sill bottom)
    rect(d, 4, 6, 11, 47, "outline")
    rect(d, 5, 6, 10, 46, "wood_dark")
    rect(d, 6, 6, 9, 45, "wood_mid")
    # Vertical highlight bevel on strike side
    rect(d, 6, 7, 6, 44, "wood_light")
    # Plank/bolt grain lines across door edge
    for y in (12, 22, 32, 41):
        rect(d, 5, y, 10, y, "wood_xdark")

    # Iron strap hinges + handle latch protruding left/right in profile
    for hy in (14, 34):
        rect(d, 2, hy, 13, hy + 2, "outline")
        rect(d, 3, hy + 1, 12, hy + 1, "iron_light")
        p(d, 5, hy + 1, "iron_dark")
        p(d, 10, hy + 1, "iron_dark")

    # Brass lock plate & lever handle protruding left & right
    rect(d, 2, 24, 13, 27, "outline")
    rect(d, 3, 25, 12, 26, "gold")
    rect(d, 6, 25, 9, 26, "iron_dark")

    # Bottom wooden threshold sill
    rect(d, 1, 44, 14, 47, "outline")
    rect(d, 2, 45, 13, 46, "wood_dark")
    rect(d, 2, 45, 13, 45, "wood_mid")
    return im


def make_breakable_partition() -> Image.Image:
    """16x48 (1x3 tiles) SIDE-PROFILE splintered plank barricade seen edge-on."""
    im = Image.new("RGBA", (16, 48), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    # Top & bottom cross-beams anchoring to wall/floor
    rect(d, 2, 0, 13, 4, "outline")
    rect(d, 3, 1, 12, 3, "wood_dark")
    rect(d, 2, 43, 13, 47, "outline")
    rect(d, 3, 44, 12, 46, "wood_dark")

    # Double-plank nailed barricade seen from side profile
    rect(d, 4, 4, 11, 43, "outline")
    rect(d, 5, 4, 10, 43, "wood_mid")
    rect(d, 7, 5, 8, 42, "wood_dark")

    # Side-nailed horizontal crossbars sticking out slightly (clearly breakable!)
    for cy in (10, 21, 33):
        rect(d, 1, cy, 14, cy + 3, "outline")
        rect(d, 2, cy + 1, 13, cy + 2, "wood_light")
        p(d, 3, cy + 1, "iron_light")
        p(d, 12, cy + 1, "iron_light")

    # Diagonal splinter crack highlight right across middle
    for i, (cx, cy) in enumerate([(5, 16), (6, 17), (7, 18), (8, 19), (7, 26), (8, 27), (9, 28), (10, 29)]):
        p(d, cx, cy, "wood_hi")
        p(d, cx + 1, cy, "wood_xdark")
    return im


def make_rafter_grapple_beam() -> Image.Image:
    """24x24 SIDE-PROFILE hanging timber beam bracket + iron eye + emerald/gold grapple ring."""
    im = Image.new("RGBA", (24, 24), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    # Top iron clamp connecting to vertical hanger chain at x=10..13
    rect(d, 8, 0, 15, 5, "outline")
    rect(d, 9, 1, 14, 4, "iron_dark")
    rect(d, 10, 2, 13, 3, "iron_light")

    # Side-profile horizontal timber cross-beam with iron end caps
    rect(d, 1, 5, 22, 12, "outline")
    rect(d, 2, 6, 21, 11, "wood_mid")
    rect(d, 2, 6, 21, 7, "wood_light")
    rect(d, 2, 10, 21, 11, "wood_dark")
    # Iron bracket straps
    rect(d, 2, 6, 4, 11, "iron_dark")
    rect(d, 19, 6, 21, 11, "iron_dark")
    rect(d, 9, 6, 14, 12, "iron_dark")
    p(d, 10, 8, "iron_light")
    p(d, 13, 8, "iron_light")

    # Bottom glowing grapple loop/ring (high contrast, unmistakably grabbable!)
    rect(d, 7, 12, 16, 21, "outline")
    rect(d, 8, 13, 15, 20, "leaf_dark")
    rect(d, 9, 14, 14, 19, "leaf_light")
    rect(d, 10, 15, 13, 18, "gold")
    rect(d, 11, 16, 12, 17, "outline")
    return im


def make_rafter_chain() -> Image.Image:
    """8x16 repeatable vertical hanger rod / chain linking rafter beam up to roof."""
    im = Image.new("RGBA", (8, 16), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    for y0 in (0, 8):
        rect(d, 1, y0, 6, y0 + 7, "outline")
        rect(d, 2, y0 + 1, 5, y0 + 6, "iron_dark")
        p(d, 2, y0 + 2, "iron_light")
        p(d, 2, y0 + 3, "iron_light")
        rect(d, 3, y0 + 2, 4, y0 + 5, "outline")
    return im


def make_corrugated_truss() -> Image.Image:
    """64x32 seamless 4x2-tile corrugated zinc roof + horizontal timber beam & diagonal truss."""
    im = Image.new("RGBA", (64, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    # Sloped/tiered corrugated roof ridge edge-to-edge (y=0..15) so copies tile cleanly
    rect(d, 0, 0, 63, 15, "outline")
    rect(d, 0, 1, 63, 4, "zinc_light")
    rect(d, 0, 5, 63, 11, "zinc_mid")
    rect(d, 0, 12, 63, 14, "zinc_dark")
    # Corrugation vertical ribs every 4px + subtle rust patches
    for x in range(0, 64, 4):
        rect(d, x, 1, x, 14, "zinc_dark")
        rect(d, x + 2, 2, x + 2, 11, "zinc_light")
    for rx in (10, 26, 46):
        rect(d, rx, 6, rx + 4, 11, "rust")
        rect(d, rx + 1, 7, rx + 3, 9, "ember")

    # Continuous wooden roof purlin/eave + lower chord beam (y=16..30)
    rect(d, 0, 16, 63, 20, "outline")
    rect(d, 0, 17, 63, 19, "wood_dark")
    rect(d, 0, 17, 63, 17, "wood_mid")

    # Open diagonal Warren truss struts between y=20 and y=28
    def strut(x0: int, y0: int, x1: int, y1: int) -> None:
        steps = max(abs(x1 - x0), abs(y1 - y0))
        for i in range(steps + 1):
            t = i / max(1, steps)
            xx = int(round(x0 + (x1 - x0) * t))
            yy = int(round(y0 + (y1 - y0) * t))
            rect(d, max(0, xx - 1), yy - 1, min(63, xx + 1), yy + 1, "outline")
            rect(d, max(0, xx), yy, min(63, xx), yy, "wood_mid")

    for bx in (0, 16, 32, 48):
        rect(d, bx, 20, min(63, bx + 2), 28, "outline")
        rect(d, bx + 1, 20, min(63, bx + 1), 28, "wood_dark")
        strut(bx + 1, 27, min(63, bx + 8), 20)
        strut(min(63, bx + 8), 20, min(63, bx + 15), 27)

    # Bottom chord beam (edge-to-edge)
    rect(d, 0, 27, 63, 31, "outline")
    rect(d, 0, 28, 63, 30, "wood_dark")
    rect(d, 0, 28, 63, 28, "wood_mid")
    p(d, 8, 29, "iron_light")
    p(d, 24, 29, "iron_light")
    p(d, 40, 29, "iron_light")
    p(d, 56, 29, "iron_light")
    return im


def make_stilt_hut_sideview() -> Image.Image:
    """160x104 (10x6.5 tiles @16 PPU) true flat 2D SIDE-VIEW Bornean timber stilt hut sized to human loggers."""
    w, h = 160, 104
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    # 1. Four stout timber stilts (y=66..103, 38px) with mud-pad footings & diagonal cross-braces
    for sx in (18, 56, 96, 134):
        rect(d, sx, 66, sx + 7, 103, "outline")
        rect(d, sx + 1, 66, sx + 6, 102, "wood_dark")
        rect(d, sx + 2, 66, sx + 3, 101, "wood_mid")
        rect(d, sx + 1, 66, sx + 1, 99, "wood_light")
        # Footing pads resting cleanly on y=103
        rect(d, sx - 2, 99, sx + 9, 103, "outline")
        rect(d, sx - 1, 100, sx + 8, 102, "wood_xdark")
        rect(d, sx - 1, 100, sx + 8, 100, "wood_mid")

    # Diagonal timber cross-braces between outer stilts
    draw_strut(d, 25, 70, 56, 88, w, h, "wood_mid", "wood_light")
    draw_strut(d, 134, 70, 103, 88, w, h, "wood_mid", "wood_light")

    # Side porch wooden railing posts on left & right veranda ends (x=8..18, 141..151)
    for rx0, rx1 in [(8, 19), (140, 151)]:
        rect(d, rx0, 50, rx1, 53, "outline")
        rect(d, rx0 + 1, 51, rx1 - 1, 52, "wood_light")
        for px in (rx0, (rx0 + rx1) // 2 - 1, rx1 - 2):
            rect(d, px, 50, px + 2, 61, "outline")
            rect(d, px + 1, 51, px + 1, 61, "wood_mid")

    # 2. Continuous elevated veranda deck (x=6..153, y=61..66; walkable top at y=62 -> +2.625 tiles)
    rect(d, 6, 61, 153, 66, "outline")
    rect(d, 7, 62, 152, 65, "wood_mid")
    rect(d, 7, 62, 152, 62, "wood_light")
    for px in range(16, 148, 16):
        p(d, px, 63, "iron_dark")

    # 3. Human-scale Side-View Cabin Box (x=20..139, y=17..61 -> 45px tall)
    rect(d, 20, 17, 139, 61, "outline")
    rect(d, 21, 18, 138, 60, "wood_dark")
    for py in range(20, 60, 5):
        rect(d, 21, py, 138, py + 3, "wood_mid")
        rect(d, 21, py, 138, py, "wood_light")
        # Horizontal plank seam rivets
        p(d, 24, py + 2, "wood_xdark")
        p(d, 135, py + 2, "wood_xdark")
    # Stout corner wall columns
    rect(d, 21, 18, 26, 60, "wood_xdark")
    rect(d, 22, 18, 23, 60, "wood_dark")
    rect(d, 133, 18, 138, 60, "wood_xdark")
    rect(d, 136, 18, 137, 60, "wood_dark")

    # 4. Human-scale wooden Doorway (x=34..58, y=19..61 -> 1.5x2.69 tiles) with lintel, hinges & brass knob
    rect(d, 33, 18, 59, 61, "outline")
    rect(d, 34, 19, 58, 22, "wood_xdark")
    rect(d, 34, 22, 58, 60, "glass_dark")
    rect(d, 36, 23, 56, 60, "wood_xdark")
    for dy in (27, 37, 47):
        rect(d, 36, dy, 56, dy, "outline")
    # Iron strap hinges & brass latch
    for hy in (29, 49):
        rect(d, 35, hy, 42, hy + 2, "outline")
        rect(d, 36, hy + 1, 41, hy + 1, "iron_light")
    rect(d, 52, 39, 55, 43, "outline")
    rect(d, 53, 40, 54, 42, "gold")

    # 5. Glowing 6-pane Timber Shuttered Window (x=80..114, y=26..46)
    rect(d, 79, 25, 115, 47, "outline")
    rect(d, 80, 26, 114, 46, "wood_light")
    rect(d, 82, 28, 112, 44, "outline")
    rect(d, 83, 29, 111, 43, "amber")
    rect(d, 85, 31, 108, 40, "gold")
    # Mullions (2 vertical, 1 horizontal) + windowsill ledge
    rect(d, 92, 29, 93, 43, "outline")
    rect(d, 102, 29, 103, 43, "outline")
    rect(d, 83, 35, 111, 36, "outline")
    rect(d, 77, 45, 117, 48, "outline")
    rect(d, 78, 46, 116, 47, "wood_hi")

    # 6. Hanging Ember Lantern under right eave (x=143..151, y=20..34)
    rect(d, 146, 17, 148, 22, "outline")
    rect(d, 147, 18, 147, 21, "iron_dark")
    rect(d, 143, 22, 151, 32, "outline")
    rect(d, 144, 23, 150, 31, "amber")
    rect(d, 145, 24, 149, 29, "gold")
    rect(d, 143, 22, 151, 23, "iron_dark")

    # 7. Corrugated Zinc Standable Roof (walkable flat crest at y=10 -> +5.875 tiles across x=12..147)
    rect(d, 11, 9, 148, 18, "outline")
    rect(d, 4, 13, 155, 18, "outline")
    rect(d, 12, 10, 147, 13, "zinc_light")
    rect(d, 5, 14, 154, 17, "zinc_mid")
    rect(d, 5, 16, 154, 17, "zinc_dark")
    for rx in range(8, 152, 6):
        rect(d, rx, 13, rx, 17, "zinc_dark")
    for rx in range(15, 146, 6):
        rect(d, rx, 10, rx, 12, "zinc_mid")
    for rx in (32, 76, 120):
        rect(d, rx, 11, rx + 5, 15, "rust")
        rect(d, rx + 1, 12, rx + 4, 14, "ember")
    # Timber eave beam & brackets under overhanging roof
    rect(d, 10, 17, 149, 20, "outline")
    rect(d, 11, 18, 148, 19, "wood_mid")
    return im


def patch_foliage_interior_tiles() -> None:
    """Replace house_bg_wall (7,1) & house_bg_window (8,1) in rimba_foliage_16x16.png cleanly."""
    src = ART_DIR / "Tiles" / "rimba_foliage_16x16.png"
    backup = OUT_FORGE / "rimba_foliage_16x16_orig.png"
    if not backup.exists():
        shutil.copy2(src, backup)

    im = Image.open(backup).convert("RGBA")
    # Unity grid row 1 from bottom on 48px high image -> y = (3 - 1 - 1)*16 = 16 bottom-up -> PIL top-down y = 16..31
    # Tile (7, 1): x=112..127, y=16..31 -> Horizontal Bornean dark timber planks
    wall = Image.new("RGBA", (16, 16), PAL["wood_xdark"])
    dw = ImageDraw.Draw(wall)
    for y0 in (0, 4, 8, 12):
        rect(dw, 0, y0, 15, y0 + 2, "wood_dark")
        rect(dw, 0, y0, 15, y0, "wood_mid")
    # Staggered vertical plank seams & iron nail specks
    rect(dw, 7, 0, 7, 3, "outline")
    rect(dw, 15, 4, 15, 7, "outline")
    rect(dw, 3, 8, 3, 11, "outline")
    rect(dw, 11, 12, 11, 15, "outline")
    p(dw, 6, 1, "iron_dark")
    p(dw, 8, 1, "iron_dark")
    p(dw, 2, 9, "iron_dark")
    p(dw, 10, 13, "iron_dark")
    im.paste(wall, (7 * 16, 16))

    # Tile (8, 1): x=128..143, y=16..31 -> Framed cabin window glowing with warm amber lantern inside
    win = wall.copy()
    dwin = ImageDraw.Draw(win)
    rect(dwin, 1, 1, 14, 14, "outline")
    rect(dwin, 2, 2, 13, 13, "wood_light")
    rect(dwin, 3, 3, 12, 12, "outline")
    rect(dwin, 4, 4, 11, 11, "amber")
    rect(dwin, 5, 5, 10, 10, "gold")
    rect(dwin, 7, 4, 8, 11, "outline")
    rect(dwin, 4, 7, 11, 8, "outline")
    im.paste(win, (8 * 16, 16))

    im.save(OUT_FORGE / "rimba_foliage_16x16.png")
    shutil.copy2(OUT_FORGE / "rimba_foliage_16x16.png", src)


def make_borneo_hornbill() -> Image.Image:
    """48x40 pixel-exact Bornean Rhinoceros Hornbill (Burung Enggang Kalimantan) soaring left."""
    im = Image.new("RGBA", (48, 40), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    # Tail feathers fanned right with iconic white band & black sub-terminal bar
    rect(d, 31, 20, 45, 29, "outline")
    rect(d, 32, 21, 44, 28, "ivory")
    rect(d, 39, 21, 42, 28, "charcoal")
    rect(d, 43, 22, 44, 27, "ivory")

    # Main charcoal-black torso
    rect(d, 16, 16, 33, 29, "outline")
    rect(d, 17, 17, 32, 28, "charcoal")
    rect(d, 18, 18, 29, 24, "slate")

    # Spread soaring wings upper-back
    rect(d, 18, 4, 38, 18, "outline")
    rect(d, 19, 5, 37, 17, "charcoal")
    for wx in range(21, 36, 3):
        rect(d, wx, 6, wx + 1, 15, "slate")
    rect(d, 20, 5, 34, 7, "ivory")  # pale feather edge highlight

    # Head & neck
    rect(d, 12, 11, 21, 19, "outline")
    rect(d, 13, 12, 20, 18, "charcoal")
    rect(d, 14, 16, 18, 18, "ivory")  # pale throat patch
    p(d, 15, 13, "gold")              # keen eye

    # Curved golden-amber beak & crimson upturned Rhinoceros Casque (left-facing)
    rect(d, 2, 11, 13, 17, "outline")
    rect(d, 3, 12, 12, 16, "amber")
    rect(d, 3, 13, 10, 15, "gold")
    rect(d, 7, 7, 15, 12, "outline")
    rect(d, 8, 8, 14, 11, "crimson")
    rect(d, 8, 8, 11, 9, "ember")

    # Claws tucked below torso
    rect(d, 21, 29, 25, 32, "outline")
    rect(d, 22, 29, 24, 31, "gold")
    return im


def make_hornbill_cage() -> Image.Image:
    """60x50 tall heavy timber-and-iron bird cage holding perched Bornean Hornbill inside."""
    im = Image.new("RGBA", (60, 50), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    # Solid dark interior floor & roof beam
    rect(d, 8, 4, 51, 49, "outline")
    rect(d, 10, 6, 49, 45, "charcoal")

    # Visible small perched hornbill silhouette inside behind bars
    rect(d, 22, 22, 36, 35, "slate")
    rect(d, 23, 17, 30, 23, "slate")
    rect(d, 15, 18, 23, 21, "amber")
    rect(d, 18, 15, 24, 18, "crimson")
    rect(d, 35, 31, 41, 37, "ivory")
    rect(d, 38, 32, 40, 36, "charcoal")
    p(d, 25, 19, "gold")

    # Timber outer posts & horizontal lock beams
    rect(d, 6, 2, 12, 49, "outline")
    rect(d, 7, 3, 11, 48, "wood_mid")
    rect(d, 47, 2, 53, 49, "outline")
    rect(d, 48, 3, 52, 48, "wood_mid")
    rect(d, 5, 2, 54, 7, "outline")
    rect(d, 6, 3, 53, 6, "wood_dark")
    rect(d, 5, 44, 54, 49, "outline")
    rect(d, 6, 45, 53, 48, "wood_dark")

    # Vertical iron cage bars across opening
    for bx in range(15, 46, 6):
        rect(d, bx, 7, bx + 2, 44, "outline")
        rect(d, bx + 1, 7, bx + 1, 44, "iron_light")

    # Center padlock bar
    rect(d, 11, 25, 48, 28, "outline")
    rect(d, 12, 26, 47, 27, "iron_dark")
    rect(d, 27, 23, 33, 30, "outline")
    rect(d, 28, 24, 32, 29, "gold")
    p(d, 30, 27, "outline")
    return im


def make_hornbill_icon() -> Image.Image:
    """24x24 crisp UI medallion icon showing Hornbill head & red casque."""
    im = Image.new("RGBA", (24, 24), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    rect(d, 11, 6, 21, 19, "outline")
    rect(d, 12, 7, 20, 18, "charcoal")
    rect(d, 13, 8, 19, 13, "slate")
    rect(d, 14, 14, 19, 18, "ivory")
    p(d, 15, 10, "gold")
    rect(d, 2, 8, 12, 15, "outline")
    rect(d, 3, 9, 11, 14, "amber")
    rect(d, 3, 10, 9, 12, "gold")
    rect(d, 6, 3, 16, 9, "outline")
    rect(d, 7, 4, 15, 8, "crimson")
    rect(d, 8, 5, 12, 6, "ember")
    return im


def clean_torch_logger_purple_fringe() -> dict:
    """Neutralize lingering purple magenta-bleed pixels on torch_logger_anim.png sleeves/edges."""
    src = ART_DIR / "Characters" / "Enemies" / "torch_logger_anim.png"
    im = Image.open(src).convert("RGBA")
    arr = np.array(im, dtype=np.int16)
    r, g, b, a = arr[:, :, 0], arr[:, :, 1], arr[:, :, 2], arr[:, :, 3]
    purplish = (a > 0) & ((r - g) > 18) & ((b - g) > 14) & (b > 75) & (r < 190)
    fixed_count = int(purplish.sum())
    # Shift toward warm umber skin/shirt shadow (keep luminance close, remove magenta cast)
    arr[purplish, 0] = np.clip(arr[purplish, 0] - 10, 0, 255)
    arr[purplish, 1] = np.clip(arr[purplish, 1] + 10, 0, 255)
    arr[purplish, 2] = np.clip(arr[purplish, 2] - 28, 0, 255)
    cleaned = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGBA")
    cleaned.save(OUT_FORGE / "torch_logger_anim.png")
    shutil.copy2(OUT_FORGE / "torch_logger_anim.png", src)
    return {"purplePixelsFixed": fixed_count, "size": list(cleaned.size)}


def draw_strut(draw: ImageDraw.ImageDraw, x0: int, y0: int, x1: int, y1: int,
               w: int, h: int, fill_key: str, hi_key: str | None = None) -> None:
    """Crisp pixel-art diagonal beam with 1px dark outline."""
    steps = max(abs(x1 - x0), abs(y1 - y0), 1)
    for i in range(steps + 1):
        t = i / steps
        xx = int(round(x0 + (x1 - x0) * t))
        yy = int(round(y0 + (y1 - y0) * t))
        rect(draw, max(0, xx - 2), max(0, yy - 1), min(w - 1, xx + 2), min(h - 1, yy + 2), "outline")
    for i in range(steps + 1):
        t = i / steps
        xx = int(round(x0 + (x1 - x0) * t))
        yy = int(round(y0 + (y1 - y0) * t))
        rect(draw, max(0, xx - 1), max(0, yy), min(w - 1, xx + 1), min(h - 1, yy + 1), fill_key)
        if hi_key:
            p(draw, max(0, xx - 1), max(0, yy), hi_key)


def make_tower_xbrace() -> Image.Image:
    """128x80 (8x5 tiles) open-air steel/dark-timber fire lookout lattice bay with X-bracing."""
    w, h = 128, 80
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    # Diagonal X-brace cross-struts across transparent interior (drawn first so perimeter gussets layer cleanly)
    draw_strut(d, 5, 5, 122, 74, w, h, "iron_dark", "iron_light")
    draw_strut(d, 122, 5, 5, 74, w, h, "iron_dark", "iron_light")

    # Top & bottom horizontal perimeter girders
    rect(d, 0, 0, w - 1, 5, "outline")
    rect(d, 1, 1, w - 2, 4, "iron_dark")
    rect(d, 1, 1, w - 2, 2, "iron_light")
    rect(d, 0, h - 6, w - 1, h - 1, "outline")
    rect(d, 1, h - 5, w - 2, h - 2, "iron_dark")
    rect(d, 1, h - 5, w - 2, h - 4, "iron_light")

    # Slim left & right vertical corner lattice posts
    rect(d, 0, 0, 5, h - 1, "outline")
    rect(d, 1, 1, 4, h - 2, "iron_dark")
    rect(d, 1, 1, 2, h - 2, "iron_light")
    rect(d, w - 6, 0, w - 1, h - 1, "outline")
    rect(d, w - 5, 1, w - 2, h - 2, "iron_dark")
    rect(d, w - 3, 1, w - 2, h - 2, "iron_light")

    # Corner gusset plates & rivets + center X intersection gusset plate
    for gx, gy in [(0, 0), (w - 10, 0), (0, h - 10), (w - 10, h - 10), (w // 2 - 5, h // 2 - 5)]:
        rect(d, gx, gy, gx + 9, gy + 9, "outline")
        rect(d, gx + 1, gy + 1, gx + 8, gy + 8, "slate")
        p(d, gx + 2, gy + 2, "iron_light")
        p(d, gx + 7, gy + 2, "iron_light")
        p(d, gx + 2, gy + 7, "iron_light")
        p(d, gx + 7, gy + 7, "iron_light")
    return im


def make_tower_stair_flight() -> Image.Image:
    """96x80 (6x5 tiles) diagonal switchback staircase ascending bottom-left (6,79) to top-right (89,4)."""
    w, h = 96, 80
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    # Diagonal main steel/timber stringer + upper parallel handrail bar
    draw_strut(d, 6, 77, 89, 10, w, h, "wood_dark", "wood_mid")
    # Slim handrail stringer ~14px above treads
    for i in range(84):
        t = i / 83.0
        xx = int(round(6 + 83 * t))
        yy = int(round(61 - 60 * t))
        rect(d, max(0, xx - 1), max(0, yy - 1), min(w - 1, xx + 1), min(h - 1, yy + 1), "outline")
        p(d, xx, yy, "iron_light")

    # Open horizontal treads & vertical handrail balusters along flight
    n_treads = 8
    for i in range(n_treads):
        t = i / (n_treads - 1)
        tx = int(round(8 + t * 76))
        ty = int(round(75 - t * 66))
        # Vertical handrail post from tread up to handrail
        rail_y = int(round(60 - t * 58))
        rect(d, tx - 1, max(0, rail_y), tx + 1, ty, "outline")
        rect(d, tx, max(0, rail_y), tx, ty - 1, "iron_dark")
        # Horizontal step tread
        x0 = max(0, tx - 5)
        x1 = min(w - 1, tx + 5)
        rect(d, x0, ty - 2, x1, min(h - 1, ty + 1), "outline")
        rect(d, x0 + 1, ty - 1, x1 - 1, ty, "wood_light")
        rect(d, x0 + 1, ty - 1, x1 - 1, ty - 1, "wood_hi")
    return im


def make_tower_railing() -> Image.Image:
    """32x16 (2x1 tiles) lookout cab balcony safety guardrail."""
    w, h = 32, 16
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    # Horizontal top handrail & mid-rail
    rect(d, 0, 1, w - 1, 4, "outline")
    rect(d, 1, 2, w - 2, 3, "iron_light")
    rect(d, 0, 8, w - 1, 10, "outline")
    rect(d, 1, 9, w - 2, 9, "iron_dark")

    # Vertical balusters + left/right end stanchions
    for px in (0, 10, 20, 29):
        rect(d, px, 1, px + 2, h - 1, "outline")
        rect(d, px + 1, 2, px + 1, h - 2, "iron_light" if px in (0, 29) else "iron_dark")
        p(d, px + 1, 1, "gold")
    return im


def make_giant_log_barricade() -> Image.Image:
    """128x192 (8x12 tiles) impassable mountain of stacked felled trunks braced in iron H-stakes & chains."""
    w, h = 128, 192
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    def draw_log_end(cx: int, cy: int, rad: int, seed: int) -> None:
        # Outer bark ring
        d.ellipse([cx - rad, cy - rad, cx + rad, cy + rad], fill=PAL["outline"])
        d.ellipse([cx - rad + 2, cy - rad + 2, cx + rad - 2, cy + rad - 2], fill=PAL["wood_xdark"])
        d.ellipse([cx - rad + 4, cy - rad + 4, cx + rad - 4, cy + rad - 4], fill=PAL["wood_dark"])
        # Cut heartwood face
        ir = rad - 5
        d.ellipse([cx - ir, cy - ir, cx + ir, cy + ir], fill=PAL["wood_mid"])
        hr = max(3, ir - 3)
        d.ellipse([cx - hr, cy - hr, cx + hr, cy + hr], fill=PAL["wood_light"])
        # Concentric growth rings + radial crack + top highlight crescent
        d.ellipse([cx - hr + 2, cy - hr + 2, cx + hr - 2, cy + hr - 2], outline=PAL["wood_mid"])
        cr = max(2, hr // 2)
        d.ellipse([cx - cr, cy - cr, cx + cr, cy + cr], fill=PAL["wood_hi"])
        d.ellipse([cx - max(1, cr // 2), cy - max(1, cr // 2), cx + max(1, cr // 2), cy + max(1, cr // 2)], fill=PAL["wood_mid"])
        # Radial timber split
        dx = -1 if seed % 2 == 0 else 1
        d.line([(cx, cy), (cx + dx * (ir - 1), cy + (ir // 2))], fill=PAL["wood_xdark"], width=1)
        # Bark rim highlight top-left
        d.arc([cx - rad + 2, cy - rad + 2, cx + rad - 2, cy + rad - 2], start=200, end=315, fill=PAL["wood_mid"], width=1)

    # Dark timber back-fill behind log interstices so stack reads solid & impenetrable
    rect(d, 10, 48, 117, 191, "outline")
    rect(d, 12, 50, 115, 190, "wood_xdark")
    rect(d, 36, 26, 91, 52, "outline")
    rect(d, 38, 28, 89, 52, "wood_xdark")

    # Stacked rows from bottom to top (pyramid taper near top so silhouette is unmistakable)
    rows = [
        (175, [22, 49, 77, 105], 15),
        (150, [21, 49, 78, 106], 15),
        (125, [24, 50, 77, 103], 14),
        (100, [27, 52, 77, 101], 14),
        (76, [34, 62, 91], 14),
        (52, [40, 65, 90], 13),
        (30, [50, 77], 13),
        (14, [64], 11),
    ]
    for ri, (cy, xs, rad) in enumerate(rows):
        for xi, cx in enumerate(xs):
            draw_log_end(cx, cy, rad, ri * 7 + xi)

    # Heavy vertical steel H-beam retention stakes on left & right sides (y=28..191)
    for sx in (6, 113):
        rect(d, sx, 26, sx + 8, 191, "outline")
        rect(d, sx + 1, 27, sx + 7, 190, "iron_dark")
        rect(d, sx + 2, 27, sx + 3, 190, "iron_light")
        rect(d, sx - 1, 24, sx + 9, 28, "outline")
        rect(d, sx, 25, sx + 8, 27, "rust")
        # Heavy base concrete/iron footing
        rect(d, sx - 2, 184, sx + 10, 191, "outline")
        rect(d, sx - 1, 185, sx + 9, 190, "slate")

    # Heavy taut iron binding chains strapping across the stack (diagonal & horizontal)
    for cy in (88, 140):
        rect(d, 10, cy, 117, cy + 4, "outline")
        for x in range(12, 115, 4):
            rect(d, x, cy + 1, x + 2, cy + 3, "iron_dark")
            p(d, x, cy + 1, "iron_light")
    draw_strut(d, 10, 44, 117, 168, w, h, "iron_dark", "iron_light")
    draw_strut(d, 117, 44, 10, 168, w, h, "iron_dark", "iron_light")
    return im


def qa_check(im: Image.Image) -> dict:
    arr = np.array(im.convert("RGBA"))
    a = arr[:, :, 3]
    binary = bool(np.all((a == 0) | (a == 255)))
    fg = a > 0
    rgb = arr[fg][:, :3]
    off_pal = 0
    if len(rgb) > 0:
        uniq = {tuple(map(int, px)) for px in np.unique(rgb.reshape(-1, 3), axis=0)}
        off_pal = len(uniq - ALLOWED_RGB)
    return {"size": list(im.size), "alphaBinary": binary, "offPaletteColors": off_pal}


def main() -> None:
    OUT_FORGE.mkdir(parents=True, exist_ok=True)
    assets = {
        "breakable_door": (make_breakable_door(), ART_DIR / "Environment" / "breakable_door.png"),
        "breakable_partition": (make_breakable_partition(), ART_DIR / "Environment" / "Warehouse" / "breakable_partition.png"),
        "rafter_grapple_beam": (make_rafter_grapple_beam(), ART_DIR / "Environment" / "Warehouse" / "rafter_grapple_beam.png"),
        "rafter_chain": (make_rafter_chain(), ART_DIR / "Environment" / "Warehouse" / "rafter_chain.png"),
        "warehouse_corrugated_truss": (make_corrugated_truss(), ART_DIR / "Environment" / "Warehouse" / "warehouse_corrugated_truss.png"),
        "stilt_hut": (make_stilt_hut_sideview(), ART_DIR / "Environment" / "stilt_hut.png"),
        "hornbill_cage": (make_hornbill_cage(), ART_DIR / "Environment" / "hornbill_cage.png"),
        "borneo_hornbill": (make_borneo_hornbill(), ART_DIR / "Environment" / "borneo_hornbill.png"),
        "ui_icon_hornbill": (make_hornbill_icon(), ART_DIR / "UI" / "ui_icon_hornbill.png"),
        "tower_xbrace": (make_tower_xbrace(), ART_DIR / "Environment" / "Warehouse" / "tower_xbrace.png"),
        "tower_stair_flight": (make_tower_stair_flight(), ART_DIR / "Environment" / "Warehouse" / "tower_stair_flight.png"),
        "tower_railing": (make_tower_railing(), ART_DIR / "Environment" / "Warehouse" / "tower_railing.png"),
        "giant_log_barricade": (make_giant_log_barricade(), ART_DIR / "Environment" / "Warehouse" / "giant_log_barricade.png"),
    }

    report = {}
    all_binary = True
    off_total = 0
    for name, (im, dest) in assets.items():
        forge_copy = OUT_FORGE / f"{name}.png"
        im.save(forge_copy)
        dest.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(forge_copy, dest)
        st = qa_check(im)
        all_binary = all_binary and st["alphaBinary"]
        off_total += st["offPaletteColors"]
        report[name] = st

    patch_foliage_interior_tiles()
    torch_clean = clean_torch_logger_purple_fringe()

    # Build 4x contact sheet on neutral slate-brown backdrop for visual inspection (first 9 items)
    cell_w, cell_h = 96, 72
    cols, rows = 3, 3
    sheet = Image.new("RGBA", (cols * cell_w * 4, rows * cell_h * 4), (42, 34, 38, 255))
    items = list(assets.items())[:9]
    for idx, (name, (im, _)) in enumerate(items):
        r, c = divmod(idx, cols)
        scale_f = 2 if im.width > cell_w or im.height > cell_h else 4
        up = im.resize((im.width * scale_f, im.height * scale_f), Image.Resampling.NEAREST)
        ox = c * cell_w * 4 + (cell_w * 4 - up.width) // 2
        oy = r * cell_h * 4 + (cell_h * 4 - up.height) // 2
        sheet.paste(up, (ox, oy), up)
    sheet.save(OUT_FORGE / "revamp_review_x4.png")

    # Dedicated full-resolution 4x review image for the 160x104 human-scale Stilt Hut
    hut_im = assets["stilt_hut"][0]
    hut_sheet = Image.new("RGBA", ((hut_im.width + 24) * 4, (hut_im.height + 24) * 4), (42, 34, 38, 255))
    hut_up = hut_im.resize((hut_im.width * 4, hut_im.height * 4), Image.Resampling.NEAREST)
    hut_sheet.paste(hut_up, (12 * 4, 12 * 4), hut_up)
    hut_sheet.save(OUT_FORGE / "stilt_hut_review_x4.png")

    # Separate 4x contact sheet for the 4 new tower & giant log barricade assets
    tcell_w, tcell_h = 144, 208
    tsheet = Image.new("RGBA", (2 * tcell_w * 4, 2 * tcell_h * 4), (42, 34, 38, 255))
    for idx, tname in enumerate(["tower_xbrace", "tower_stair_flight", "tower_railing", "giant_log_barricade"]):
        im = assets[tname][0]
        r, c = divmod(idx, 2)
        up = im.resize((im.width * 4, im.height * 4), Image.Resampling.NEAREST)
        ox = c * tcell_w * 4 + (tcell_w * 4 - up.width) // 2
        oy = r * tcell_h * 4 + (tcell_h * 4 - up.height) // 2
        tsheet.paste(up, (ox, oy), up)
    tsheet.save(OUT_FORGE / "tower_assets_review_x4.png")

    meta = {
        "provenance": "code-drawn, no image model (palette-exact ART_BIBLE_Jungle_Revenge.md, 16 PPU)",
        "allBinary": all_binary,
        "offPaletteTotal": off_total,
        "assets": report,
        "torchCleanup": torch_clean,
    }
    with open(OUT_FORGE / "codeart-meta.json", "w", encoding="utf-8") as f:
        json.dump(meta, f, indent=2)
    print(json.dumps(meta))
    assert all_binary and off_total == 0, "QA failed!"


if __name__ == "__main__":
    main()
