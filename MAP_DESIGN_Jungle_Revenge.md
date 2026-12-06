# MAP & STORY DESIGN — *Jungle Revenge* (Latar 1 v1, 15–20 Menit)

> **Acuan Visual:** [ART_BIBLE_Jungle_Revenge.md](ART_BIBLE_Jungle_Revenge.md) (`480x270`, `16` PPU, grid `16x16` px = `30 x 16.875` tile per layar kamera).

---

## 1. Alur Lengkap v1 & Opening Cutscene
`Main Menu` → **`Opening Cutscene` (6 Panel)** → **`Stage 1-1`** → **`Stage 1-2`** → **`Boss Arena`** → **`Victory / Teaser`**

### Opening Cutscene (6 Panel Statis `480x270` `hibit_plate`, ~25–30 dtk, `Skip [Space]`)
1. **Panel 1 (Satelit):** Peta Pulau Kalimantan dilihat dari atas dengan kepulan asap kebakaran hutan oranye-abu (*fade-in* lambat).
2. **Panel 2 (Pelarian):** Siluet Orangutan & keluarganya berlari/mengayun di tengah kanopi yang mulai dikepung api.
3. **Panel 3 (Tragedi):** Keluarga terkepung api; protagonis berbalik hendak menolong, lalu **batang pohon terbakar tumbang menghantam & memisahkan jalan** → layar gelap (*blackout* + SFX dentuman).
4. **Panel 4 (Hening):** Terbangun di tanah berabu; menatap **sisa sarang hangus** keluarganya dalam kesunyian.
5. **Panel 5 (Pemicu):** Melangkah ke batas hutan yang masih hijau; terlihat siluet penebang menebang pohon dekat **jerigen bahan bakar & obor**.
6. **Panel 6 (Tekad):** *Close-up* mata Orangutan dengan pantulan bara api → langsung transisi masuk **Stage 1-1**.

---

## 2. Aturan Bahaya Lingkungan & Status `Burn`
* **Jatuh ke Jurang Tebangan (`Pitfall`):**
  * Mengurangi **`1` Segmen HP** lalu me-respawn pemain di titik pijakan aman terakhir (`SafeGroundTracker`).
* **Terkena Api Gambut / `BurningBranch` Overhold (`Burn` DoT):**
  * Memicu status **`Burn` (Terbakar)** pada Orangutan: mengurangi **`1` Segmen HP setiap `4.0` detik** secara berkelanjutan hingga HP habis **kecuali dipadamkan dengan melakukan Heal (tahan `E` / makan pisang)**.
  * **Aturan Anti Soft-Lock:** Setiap area gambut/api wajib menyediakan **musuh ringan atau sarang/objek pengisi Adrenalin** di pulau pijakan terdekat agar pemain yang kehabisan Adrenalin tetap bisa mengisi bar (`40` Adrenalin) dan memadamkan api.

---

## 3. Blueprint Level Latar 1

### A. Stage 1-1: *Kanopi Terkoyak* *(Sudah Terbangun — `x = 0..434` / `434` tile, ~1,5 mnt dev run / ~2,5–3,5 mnt pemain baru)*
* **Struktur:** 3 zona progresif dengan aksi beruntun (lereng, panjat akar tebing, gudang mekanikal, jurang ganda, jembatan rapuh, dan arena sergapan puncak 2 gelombang) serta musuh khusus **`AxeLogger`** (`60` HP, 3 varian baju acak).
* **Progresi Gerak (Cliff/Tree Climb + Charge + Grapple):**
  * **Sebelum Piton:** Panjat batang `BorneoTree` dan akar tebing `CliffRoots` (`W`/`S`, *auto-mantle* di bibir tebing), **Tree Leap** (`Space` + `A`/`D`), **Ground-Only Charge** (`Shift` di tanah: `16.5` speed, *cooldown* `1.0s` untuk menerjang & menggulirkan gelondongan), serta **Grapple jarak dasar (`3.2` unit)**.
  * **Sesudah Bebasin Piton (di Lantai 2 Gudang):** Terbuka **Python Whip Grapple (`8.32` unit, `2.6x`)** memakai sulur bersisik Piton + bonus **Momentum Strike (`2x` damage = `50`)** saat mengayun cepat (`>= 11.5` speed) dan **Axe Parry** (`Klik Kiri` ke kapak di udara).
* **Zona A — Tepi Hutan & Kanopi Awal (Tile `0–75`):**
  * Tutorial organik (`A/D`, `Space`, panjat akar tebing `CliffRoots`, **Pogo** melewati duri sawit, grapple pohon + **Heal `E`**), gubuk panggung kayu + peti atap (`BreakableCrate`), serta *encounter* awal `AxeLogger`.
* **Zona B — Gudang Penggergajian & Pembebasan Piton (Tile `76–146`):**
  * Mendobrak pintu & sekat kayu (`BreakableBarrier`), menghindar lewat balok atap (`WarehouseRafterGrapple`), mendorong **Gelondongan Kayu (`PushableLogBarrier`)** memakai `Shift` Charge untuk menghancurkan sekat/musuh, **Pogo di atas Gergaji Rel (`TrackBuzzsaw`)**, menebas simpul **Katrol Kayu (`DropLogCrane`)** untuk menjatuhkan ikatan log ke penebang di bawah, dan menghancurkan **Kandang Ular Piton** di lantai 2 → membuka **Python Whip Grapple (`8.32` unit)**.
* **Zona C — Jurang Tebangan, Jembatan Rapuh & Sergapan Puncak (Tile `147–434`):**
  * **C1–C4 (`147–241`):** `Checkpoint_ZonaC`, gubuk panggung, `TallTree`, `GiantCanopyTree` (3 dahan grapple), pos menara pengawas (`PushableLogBarrier` + `TrackBuzzsaw`), dan katrol jembatan.
  * **Segmen C5 (`242–311`):** `Checkpoint_ZonaC_Mid`, gubuk + peti atap, lalu jembatan kayu rapuh (`CrumblingPlatform`: bergetar `0.70s`, runtuh `2.80s`, lalu respawn), pulau tengah penembak kapak, dan `TallTree`.
  * **Segmen C6 (`312–390`):** Pos penggergajian 2 tingkat (2 `TrackBuzzsaw`, `PushableLogBarrier` atas, peti stash) → Jurang Raksasa dengan `GiantCanopyTree` + `CrumblingPlatform` → `Checkpoint_Summit_Gate` & peti persiapan puncak.
  * **Segmen C7 (`391–434`):** Arena **Sergapan Puncak 2 Gelombang (`SummitAmbushArena`)** (gerbang terkunci otomatis, Gelombang 1 & 2 `AxeLogger`, gelondongan dorong, katrol gantung, dahan Momentum Strike) → `Goal_Zone` & layar **Rank / Style Score**.

### B. Stage 1-2: *Kamp Pembalakan & Gambut Membara* (`~8–10 menit`, `446` tile — `3` Bangunan Utama + `4` Checkpoint + `1` Satwa Baru)
* **Struktur:** *Linear bercabang bertingkat* dengan atmosfer Karhutla oranye-asap, tanah gambut berabu/gosong (`rimba_tileset_16x16_ash`), pohon Kalimantan hangus hitam berbara yang tetap bisa di-grapple (`borneo_tree_charred`), serta `3` bangunan tema pembakaran & pembalakan gambut.
* **Zona A1 — Pinggir Kamp & Gubuk Panggung (`x = 0–56`):**
  * Tutorial `1` mekanik/kartu: *Fire Thrower Parry* (`TorchLogger` / **Pelempar Kayu Bakar** di atap `StiltHut` `160x104`) dan *Burn Extinguish (`E`)* (`AxeLogger` di tanah).
* **Zona A2 — Bangunan 1: *Pos Jaga Pembakar* (`x = 57–86`):**
  * Pos kayu terbuka 2 lantai dengan `BreakableDoor`, tangga 1-arah, jendela interior menyala, rak kayu, rafter grapple atas, `AxeLogger` lantai 1, dan `TorchLogger` di dek atap dalam.
* **Zona B0 & Bangunan 2: *Koridor Chainsaw & Kompleks Tungku Arang + Gudang Setengah Ambruk* (`x = 87–206`, tanpa `Buzzsaw`):**
  * `Checkpoint_S2_Workshop`, `ChainsawLogger` pertama (`RevUp 0.9s -> Rush 0.9s -> Stall 1.5s`), jembatan rapuh, lalu **Kompleks Tungku Arang (`126–200`)** yang terbagi 3 seksi:
    * *Seksi 1 — Kubah Tungku Arang (`126–153`):* Pintu dobrak, `ChainsawLogger` di depan tungku, `Rafter` atas, serta tangga naik ke dek atas tungku melawan `TorchLogger`.
    * *Seksi 2 — Tengah Ambruk Langit Terbuka (`154–175`):* Atap hancur terbuka ke langit dengan atap seng patah, 2 kolam `PeatFire` + `CrumblingPlatform`, pilar bata (`AxeLogger`) di bawah katrol log gantung (`DropLogCrane`), dan `2` `BurningRafter` berantai (`1.5s`).
    * *Seksi 3 — Rumah Pengeringan 2 Tingkat (`177–200`):* Cerobong asap bata tinggi, `AxeLogger` 1F, dan loteng pengeringan 2F (*Dry-Kiln Loft*) dengan `TorchLogger` + `PushLog` jalan keluar menuju pohon hangus `Tree_S2_PostKiln`.
* **Zona C1 & C2 — Lahan Gambut Membara, Pulau Pos Kayu & Jembatan Rapuh (`x = 205–341`):**
  * `Checkpoint_S2_Peat` → `2` lautan api gambut (`PeatFire`, memicu `Burn`, tidak bisa dipogo) yang diseberangi lewat dahan pohon hangus (`BurningBranch`, batas ayun `1.5s`), pulau tengah (`AxeLogger` sumber Adrenalin + `StiltHut`), `Checkpoint_S2_Ridge`, serta segmen `3` jembatan rapuh (`CrumblingPlatform`) & `BurningBranch` menuju pos panggung kayu.
* **Zona D0 & D1 — Bangunan 3A & 3B: *Menara Pantau Api Rangka Terbuka (6 Tingkat, `36` Tile)* & *Benteng Gerbang Kamp Akhir* (`x = 342–446`):**
  * ***Menara Pantau Api (`343–363`, tinggi `y = 3–39`)* + Barikade Gelondongan Raksasa (`Giant_Log_Barricade`, `362–370`, tinggi `10.9` tile):** Jalur bawah tertutup total oleh tumpukan gelondongan kayu raksasa tak tertembus → memaksa pemain memanjat tangga *switchback* zig-zag `oneWay` (6 tingkat, langkah `<= 3.0` tile) & ayun rafter di rangka baja X-brace terbuka melawan `ChainsawLogger` (dasar), `AxeLogger` (Tier 2 & 4), dan `TorchLogger` (Tier 3 & 5) menuju Pos Pantau Puncak terbuka (`y = 32–39`) berisi **Sangkar Burung Enggang (*Double Jump*)**, lalu turun ke atas barikade gelondongan kayu dan gunakan *Double Jump* untuk melompati parit api gambut menuju `Checkpoint_S2_Gate`.
  * ***Benteng Gerbang Kamp Akhir (`392–430`)*:** pintu dobrak *side-profile*, `PushLog`, `2` **`BurningRafter` (`1.5s`)** berantai di langit-langit, serta kombinasi penutup (`AxeLogger` + `ChainsawLogger` + `TorchLogger` balkon 2F) menuju `Goal_Zone` (`443`).

### C. Boss Arena: *Puncak Kamp — Si Pembakar Hutan (Mandor Kaleng Api)* (`~3–4 menit + retry`, lebar `~45` tile)
* **Tata Arena:** Lantai rata sepanjang `1.5x` layar (`~45` tile) dengan **3 dahan grapple** di ketinggian atas untuk rotasi posisi, kabur dari api, dan *pogo*.
* **Boss (`64–70 px`, `~650 HP` / `~26` pukul):** **Si Pembakar Hutan (*Mandor Kaleng Api*)** — memakai kain penutup hidung/mulut, sabuk penuh selipan kaleng semprot (aerosol), tangan kiri memegang korek api, tangan kanan memegang kaleng semprot.
* **Pola Serangan:**
  1. **Semburan Aerosol (*Aerosol Jet*):** Klik korek (`telegraph 0.7s`, *SFX `"KLEK!"`*) → semburan lidah api horizontal ke depan (memicu **`Burn`**). *Counter:* **Grapple** ke dahan atas atau lompat + **Pogo** di atas kepalanya.
  2. **Lempar Kaleng Panas (*Aerosol Bomb*):** Kocok kaleng (`0.6s`, *SFX `"KOCOK-KOCOK"`*) → lempar `1` kaleng (Fase 2: `2` kaleng) melengkung → mendesis `1.0s` lalu meledak menjadi genangan api gambut selama `4s` (memicu **`Burn`**). *Bonus Counter:* Kaleng di udara **bisa dipukul balik (*deflect*)** ke arah Boss agar langsung *stagger*.
  3. **Bakar Kanopi (*Canopy Sweep* — Fase 2 `< 50% HP`):** Angkat korek & kaleng ke atas (`telegraph 0.8s`) → menyemburkan api ke **1 dari 3 dahan grapple** menjadi **`BurningBranch`** selama `6` detik (memaksa pemain terus berpindah dahan).
  * **Jendela Balas Serang (*Ganti Kaleng* — `1.8s`):** Setiap `3` serangan kaleng habis (*SFX `"PSSSHT..."`*) → ia membuang kaleng kosong dan **mengambil + mengocok kaleng baru dari sabuknya (`1.8s`)**, memberi jendela aman untuk menghajar Boss atau **Heal (`E`)**.
* **Ending v1:** Si Pembakar tumbang, api di sektor rimba padam, siluet **Orangutan & Ular Piton** berdiri di atas kanopi yang mulai pulih dengan teaser kepulan asap tambang di kejauhan (*Latar 2*).

---

## 4. Urutan Eksekusi Produksi (< 1 Bulan)
1. **Selesai (`Stage 1-1` & Sistem Inti):**
   * `OrangutanController` (`480x270`, `16` PPU, `CliffRoots` & `BorneoTree` climb/leap, Ground-Only `Shift` Charge, Grapple `3.2 -> 8.32` unit, `Axe Parry`, `Momentum Strike`), `AxeLogger` (`3` varian), gimmick (`PushableLogBarrier`, `TrackBuzzsaw`, `DropLogCrane`, `CrumblingPlatform`, `BreakableCrate`, `CheckpointTotem`, `SummitAmbushArena`), `StyleTracker`, `GameJuice` (11 SFX prosedural + partikel), Pixel-Art HUD `4x` (`Silkscreen`, 9-slice), dan `Stage_1_1.unity` (`434` tile).
2. **Berikutnya — `Stage 1-2` (*Kamp Pembalakan & Gambut Membara*):**
   * Animasi & AI `TorchLogger` + `ChainsawLogger` (`RevUp -> Rush -> Stall`), status **`Burn`** (+ padam lewat `Heal [E]`), `BurningBranch` (`1.5s` maks), `ObjectPool` proyektil, lalu greybox + dekorasi `Stage_1_2.unity`.
3. **Finalisasi v1 — `Boss Arena`, Menu & Cutscene:**
   * Animasi & state machine `ArsonistBoss` (*Aerosol Jet*, *Aerosol Bomb* deflectable, *Canopy Sweep*, celah *Ganti Kaleng* `1.8s`), `MainMenu`, `PauseMenu`, `OpeningCutscene` (`6` panel), `Victory`, dan final build.
