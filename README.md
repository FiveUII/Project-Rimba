# Project-Rimba (*Jungle Revenge*)

Game aksi-platformer 2D pixel-art bergaya *Rusted Moss* / *Celeste* yang dibuat dengan Unity 6 (Universal 2D).

## Persyaratan

- **Unity Editor:** `6000.6.0f1` (Unity 6) dengan modul Universal RP (URP 2D)
- **Git**

## Cara Menjalankan di Unity

1. **Clone repositori:**
   ```bash
   git clone https://github.com/FiveUII/Project-Rimba.git
   cd Project-Rimba
   ```
2. **Buka proyek di Unity Hub:**
   - Klik **Add -> Add project from disk**, lalu pilih subfolder **`Project Rimba/`** (bukan root repo).
   - Buka proyek menggunakan Unity **`6000.6.0f1`**.
   - Tunggu proses import aset dan kompilasi paket selesai.
3. **Buka scene `Stage_1_1`:**
   - Di jendela **Project**, buka `Assets/Project/Scenes/Stage_1_1.unity`.
   - *(Opsional)* Jika ingin meng-generate ulang scene, tilemap, prefab HUD, dan konfigurasi sprite dari awal, klik menu **`Project Rimba -> Build Stage 1-1`** di top menu bar Unity Editor.
4. **Mainkan:**
   - Klik tombol **Play** di toolbar Unity Editor (disarankan aspect ratio `16:9` / `1920x1080`).

## Kontrol Dasar

| Aksi | Tombol |
| :--- | :--- |
| Gerak kiri / kanan | `A` / `D` |
| Lompat (tahan untuk lompat tinggi) | `Space` |
| Panjat akar tebing / pohon | `W` / `S` |
| Serang / Parry kapak / Tebas katrol | `Klik Kiri` |
| Pogo Attack (di udara ke duri / gergaji / musuh) | `S + Klik Kiri` |
| Charge / Seruduk gelondongan (di tanah) | `Shift` |
| Grapple & ayunan ke dahan / balok (tahan + `A`/`D`) | `Klik Kanan` |
| Heal HP (butuh Adrenalin cukup) | Tahan `E` |
| Ulangi / lanjut dari checkpoint saat layar hasil | `R` / `Enter` |
