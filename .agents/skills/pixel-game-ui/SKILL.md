---
name: pixel-game-ui
description: Locked pixel-art UI rules for Jungle Revenge (480x270 native grid, 4x integer scale on 1920x1080, Silkscreen pixel font, Bornean timber/moss/gold palette from ART_BIBLE_Jungle_Revenge.md, event-driven HUD updates, zero untextured placeholder boxes).
---

# Pixel Game UI — *Jungle Revenge*

Standar wajib seluruh elemen UI (HUD, Tutorial Banner, Modal Result/Unlock, Reticle) agar menyatu 100% dengan gaya *Low-Res Hi-Bit Pixel Art* (`480x270`).

## 1. Skala & Resolusi (4x Integer Grid)
- **Canvas:** `CanvasScaler` mode `Scale With Screen Size`, `Reference Resolution = 1920 x 1080`, `matchWidthOrHeight = 0.5`, `referencePixelsPerUnit = 100`.
- **UI Sprite PPU:** Set `spritePixelsPerUnit = 25` (`100 / 25 = 4`), sehingga `1` art pixel tepat sama dengan `4 x 4` Canvas unit pada `1920x1080` untuk 9-slice border dan ikon.
- **Import Wajib:** `FilterMode.Point`, `TextureImporterCompression.Uncompressed`, `mipmapEnabled = false`, `alphaIsTransparency = true`, **binary alpha** (`0` atau `255`).
- **Safe Area:** Margin minimum `>= 28px` di `1080p` (`(32, -28)` Top-Left cluster, `(0, 32)` Bottom-Center banner).

## 2. Tipografi Piksel
- **Font:** `Silkscreen-Regular.ttf` & `Silkscreen-Bold.ttf` (`Assets/Project/Art/UI/Fonts/`). Dilarang keras memakai `LegacyRuntime.ttf` atau `Arial`.
- **Import Font:** `FontRenderingMode.HintedRaster`, `FontTextureCase.Unicode`, texture `FilterMode.Point`.
- **Ukuran Font:** Kelipatan `8` (`16, 20/24, 32, 40`) agar tidak buram/subpixel. Gunakan `Shadow` tajam `(2, -2)` warna `#1A262B` / `#291C1A` (hindari `Outline` tebal yang bikin teks kecil pecah).

## 3. Palet Terkunci (`ART_BIBLE_Jungle_Revenge.md`)
- **Timber Frame & Outline:** `#291C1A` (outline), `#472E26`, `#6E4434`, `#945E44`
- **Backing Slate / Bark:** `#1A262B`
- **Moss & HP Leaf:** `#1E3028`, `#2D4A38`, `#466E4B`, `#6C995C`, `#A2CC72`, `#D6F29B`
- **Adrenaline & Keycap Brass/Gold:** `#973617`, `#D56A28`, `#F7A253`, `#FFD875`, `#FDE0BF`
- **Heal & Python Skill:** `#3E8C4A`, `#7BC468`, `#CFE892`
- **Danger & Hurt Flash:** `#B52F35`, `#E64E4E`

## 4. Aturan Anti-"AI Slop" & Arsitektur
- **Zero Untextured Solid Boxes:** Semua panel, tombol, trough bar, dan badge keycap wajib memakai 9-slice sprite kayu/rimba dari `Assets/Project/Art/UI/` (`Image.Type.Sliced`).
- **Event-Driven:** Perubahan HP, Adrenalin, Progress Heal, dan Status Piton hanya melalui event (`OnHealthChanged`, `OnAdrenalineChanged`, `OnHealProgress`, `OnPythonUnlockedChanged`, `OnStylePopup`). `Update()` hanya untuk animasi visual ringan (trail meter, shake, pulse).
- **Dynamic Feedback:** Bar progres (Heal Bar) disembunyikan saat progress `<= 0.005f`; Adrenaline punya damage/drain trail bar di belakang fill utama; Portrait berkedip merah + cluster micro-shake saat terkena hit; tombol modal langsung difokuskan ke `EventSystem.current` saat panel hasil muncul.
- **No Parent Layout Conflict:** Elemen `ContentSizeFitter` + `HorizontalLayoutGroup` (seperti `KeyBadge_Pill`) ditaruh pada panel yang bebas dari parent `LayoutGroup`.
