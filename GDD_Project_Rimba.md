# DOKUMEN DESAIN GIM (GDD): JUNGLE REVENGE (*PROJECT RIMBA*)

**Informasi Proyek & Tim Pengembang**
* **Judul Gim:** *Jungle Revenge* (working title: *Project Rimba*)
* **Kelompok:** Kelompok Bentar, Lagi Dicariin
  1. **Favian Nazmi** (`24523059`)
  2. **Fachryza Manggalih Enno Dellavito** (`24523074`)
  3. **Azzikri Assidqi Samani** (`24523080`)
  4. **Zatya Nurmalia Septyanda** (`24523180`)
* **Target Platform:** PC (Windows / macOS) — *Keyboard + Mouse*
* **Game Engine:** Unity 6 (`6000.6.0f1`, Universal 2D / URP)

---

## BAGIAN 1: CONCEPT DOCUMENT (High-Level Vision)

### 1.1 High Concept Statement
> *"Jungle Revenge adalah gim 2D Action-Platformer / Metroidvania-lite bervisual atmospheric low-res hi-bit pixel art yang menggabungkan pertarungan presisi ala **Hollow Knight**, platforming responsif ala **Celeste**, serta ayunan fisika kanopi ala **Rusted Moss** di tengah krisis perusakan hutan Kalimantan."*

### 1.2 Deskripsi Singkat (Description)
Pemain mengendalikan seekor Orangutan Kalimantan (`36 px` locked) yang harus bertahan hidup dan menghentikan ekspansi pembalakan liar serta pembakaran lahan gambut (*karhutla*). Pemain memadukan gerak presisi (`A`/`D`, *variable jump*, panjat batang pohon & akar tebing), *Ground-Only Charge* (`Shift`) untuk menyeruduk gelondongan kayu, serangan melee 4 arah (*Pogo*, *Axe Parry*, dan *Momentum Strike*), serta ayunan kanopi yang jangkauannya berevolusi setelah membebaskan **Ular Piton**.

### 1.3 Genre, Spin, & Flavor
* **Genre:** 2D Action-Platformer / Metroidvania-lite.
* **Spin (Keunikan Mekanik):** Integrasi ayunan kanopi berbasis momentum (`3.2` → `8.32` unit pasca-Piton) dengan *Momentum Strike* (`2x` damage saat/sesudah ayunan cepat), *Axe Parry*, serta interaksi lingkungan (*PushableLogBarrier*, *DropLogCrane*, *TrackBuzzsaw* pogo, *CrumblingPlatform*).
* **Flavor (Nuansa & Tema):** *Atmospheric Low-Res Hi-Bit Pixel Art* (`480x270`, `16` PPU) berpalet rimba berlumut gelap dan bara karhutla dengan pesan ekologis nyata Kalimantan.

### 1.4 Fitur Utama (Key Features)
1. **Tight Combat & Skillful Counters:** Serangan melee 4 arah (`25` damage), **Pogo Bounce** di atas musuh/duri sawit/gergaji rel, **Axe Parry** (memukul balik kapak lemparan di udara), dan **Momentum Strike** (`2x` damage = `50`).
2. **Brachiation & Cliff Climbing:** Panjat akar tebing (`CliffRoots`) dan batang pohon (`BorneoTree`, `W`/`S` + *Tree Leap*), Ground-Only Charge (`Shift`), serta **Python Whip Grapple (`8.32` unit)** dengan ayunan momentum bebas.
3. **Interactive Environment & Style Rank:** Gelondongan kayu dorong, katrol log gantung, gergaji rel, jembatan kayu rapuh (`CrumblingPlatform`), `CheckpointTotem`, peti sumber daya (`BreakableCrate`), sergapan 2 gelombang, dan penilaian **Style Score & Rank**.
4. **Telegraphed Enemies & Boss (Latar 1 v1):** `AxeLogger` (Stage 1-1), `TorchLogger` & `ChainsawLogger` (Stage 1-2), hingga Boss **Si Pembakar Hutan (*Mandor Kaleng Api*)**.

---

## BAGIAN 2: GAME DESIGN DOCUMENT (Functional Spec - "WHAT")

### 2.1 Cerita & Alur v1
`Main Menu` → `Opening Cutscene (6 Panel)` → `Stage 1-1: Kanopi Terkoyak` *(selesai dibangun)* → `Stage 1-2: Kamp Pembalakan & Gambut Membara` → `Boss Arena: Si Pembakar Hutan` → `Victory / Teaser Latar 2`.

### 2.2 Mekanik Permainan (Game Mechanics)

#### A. Skema Kontrol Pergerakan & Pertarungan (Keyboard + Mouse)
| Input Pemain | Fungsi Pergerakan (Navigasi) | Fungsi Pertarungan (Combat) |
| :--- | :--- | :--- |
| **`A` / `D` (atau Panah)** | Jalan di tanah & lereng (`26.5°`/`45°`), kendali udara, dan memompa ayunan grapple. | Mengatur jarak serang & menghindari *telegraph* musuh. |
| **`W` / `S`** | Menempel & memanjat akar tebing (`CliffRoots`) dan batang pohon (`BorneoTree`) dengan *auto-mantle*. | `S` di udara menentukan arah serangan ke bawah (*Pogo*). |
| **`Space`** | **Variable Jump** (*coyote time* `0.12s`, *jump buffer* `0.12s`); saat memanjat + `A`/`D` = **Tree Leap**. | Melompati lemparan kapak & serangan bawah. |
| **`Left Shift`** | **Ground-Only Charge:** Terjang cepat hanya saat menapak di tanah (`16.5` speed, durasi `0.16s`, *cooldown* `1.0s`). | Mendorong/menggelindingkan **Gelondongan Kayu** (`PushableLogBarrier`) menghancurkan sekat & musuh. |
| **Klik Kiri (+ `W`/`S`/Arah)** | **Pogo Bounce:** Serangan ke bawah di udara pada musuh, duri sawit, atau **gergaji rel (`TrackBuzzsaw`)** memantulkan hero ke atas (`17.5` vel). | **4-Way Melee Slash (`25` dmg):** Mengisi `+20` Adrenalin/hit; memukul kapak = **Axe Parry**; pukul saat/sesudah ayunan cepat = **Momentum Strike (`50` dmg)**. |
| **Tahan Klik Kanan** | **Grapple Swing:** Mengait dahan `Grabbable`/balok atap (`3.2` unit dasar → **`8.32` unit** setelah Piton bebas); lepas dengan *release boost* (`1.22x`). | Rotasi arena vertikal & memicu **Momentum Strike** (`1.15s` jendela sesudah lepas `>= 11.5` speed). |
| **Tahan `E` / Tengah Mouse** | — | **High-Risk Heal:** Tahan `1.5` detik (`40` Adrenalin) untuk pulih `+1` Segmen HP dan memadamkan status `Burn`. |
| **`R` / `Enter` (Layar Hasil)** | — | Memilih **Lanjut Checkpoint** (bila aktif & gugur) atau **Coba Lagi** (`EventSystem` auto-focus). |

#### B. Sistem HP, Adrenalin, Checkpoint & Style Score
* **HP Berbasis Segmen:** **5 Segmen Daun Rimba**, *Invincibility Frames* `1.2` detik pasca-hit, vignette bahaya merah berdenyut saat `1` HP, dan *Death Slow-Mo* (`0.18x`) saat `0/5` HP.
* **Bar Adrenalin (`0–100`):** Terisi `+20` per pukulan melee/pecahkan `BreakableCrate`; `40` Adrenalin dipakai untuk Heal (`E`). Badge `HEAL [E]` berdenyut ketika Adrenalin `>= 50` dan HP belum penuh.
* **Checkpoint (`CheckpointTotem`):** Tersedia `3` totem di Zona C `Stage 1-1` agar pemain yang gugur bisa bangkit langsung di checkpoint aktif (`ReviveFull`) tanpa mengulang dari awal stage.
* **Style Score & Rank (`StyleTracker`):** Mencatat **Axe Parry**, **Momentum Strike**, **Environmental Kill** (Gelondongan / Katrol), waktu tempuh, dan sisa HP untuk menentukan **Rank** di layar hasil.

#### C. Sistem Skill Hewan (NPC Assist)
* **Rilis v1:**
  * **Ular Piton Kalimantan (`Borneo_Python` — Stage 1-1):** dibebaskan dari sangkar di Lantai 2 Gudang → memperluas jangkauan grapple **`2.6x`** (`3.2` → **`8.32` unit**, **Python Whip Grapple**).
  * **Burung Enggang Kalimantan (`Borneo_Hornbill` — Stage 1-2):** dibebaskan dari sangkar di Pos Pantau Puncak **Menara Pantau Api (`6` tingkat, `36` tile)** → memberi **Double Jump (*Kepak Udara*)** saat menekan `Space` lagi di udara.
* **Rencana Ekspansi Latar 2 (Tambang Terbuka):** **Buaya Muara** (*Jaw Crush*), **Trenggiling** (*Iron Scale Curl*), dan **Burung Enggang** (*Double Jump*).

---

### 2.3 Spesifikasi Level & Musuh (Level Specs)

#### LATAR 1 (v1): HUTAN HUJAN KALIMANTAN
* **Stage 1-1: Kanopi Terkoyak *(Sudah Terbangun — `434` tile, `x = 0..434`)***
  * **Zona A (`0–75`):** Tutorial organik, lereng, akar tebing panjat, duri sawit, gubuk panggung + peti atap, serta `AxeLogger` awal.
  * **Zona B — Gudang Penggergajian (`76–146`):** Pintu & sekat kayu, balok atap grapple, gelondongan dorong `Shift`, gergaji rel (`TrackBuzzsaw`), katrol log gantung (`DropLogCrane`), dan **Sangkar Ular Piton** (`8.32` unit grapple).
  * **Zona C — Jurang, Jembatan Rapuh & Sergapan Puncak (`147–434`):** `Checkpoint_ZonaC`, `TallTree`, `GiantCanopyTree` (`3` dahan), **Segmen C5** (`CrumblingPlatform` bergetar `0.70s` lalu runtuh `2.80s`), **Segmen C6** (pos penggergajian 2 tingkat + jurang raksasa), dan **Segmen C7** (**Sergapan Puncak 2 Gelombang** — `SummitAmbushArena` dengan gelondongan & katrol gantung menuju `Goal_Zone`).
  * **Musuh Stage 1-1:** Khusus **`AxeLogger`** (`60` HP, `3` varian palet baju: `v1`, `charcoal`, `bluemud`; patroli terpagar aman + tebas melee + lempar kapak parriable).
* **Stage 1-2: Kamp Pembalakan & Gambut Membara *(Terbangun — `446` tile, `x = 0..446`, bioma tanah berabu/gosong & pohon terbakar grabbable)***
  * **3 Bangunan Utama:** *Pos Jaga Pembakar* (`58–76`), *Kompleks Tungku Arang & Gudang Setengah Ambruk* (`126–200`, Kubah Tungku + seksi tengah ambruk kolam api & `DropLogCrane` + rumah pengeringan 2 lantai + cerobong, tanpa *buzzsaw*), serta *Menara Pantau Api Rangka Terbuka (`6` tingkat `36` tile, `343–363`) + Barikade Gelondongan Raksasa (`362–370`) & Benteng Gerbang Kamp Akhir (`392–430`)* dengan **Sangkar Burung Enggang (*Double Jump*)** di pos pantau puncak & *Burning Rafters* berantai.
  * **Musuh Khusus 1-2:** **`TorchLogger` (Pelempar Kayu Bakar)** (lempar kayu menyala dari atap gubuk & balkon bangunan) & **`ChainsawLogger`** (Elite: `RevUp 0.9s` → `Rush 0.9s` → `Stall 1.5s`).
  * **Bahaya Lingkungan:** **Dahan Terbakar** (`BurningBranch`, maks `1.5s`) dan tanah gambut berapi yang memicu status **`Burn`** (`-1` HP setiap `4.0s` sampai dipadamkan lewat Heal `E`).
* **Boss Arena: Puncak Kamp *(Roadmap Selanjutnya)***
  * **Final Boss Latar 1:** **Si Pembakar Hutan / *Mandor Kaleng Api*** (`68 px`, `~650` HP) dengan *Aerosol Jet*, *Aerosol Bomb* (bisa di-*deflect*), *Canopy Sweep*, dan celah *Ganti Kaleng* `1.8s`.

#### LATAR 2 (Rencana Ekspansi Lanjutan): TAMBANG TERBUKA KALIMANTAN
* **Stage 2-1 s/d Stage 2-3:** Membebaskan **Trenggiling** & **Burung Enggang**, melawan `Pekerja Beliung`, miniboss `Mandor Dinamit`, dan final boss `Bucket-Wheel Excavator`.

---

### 2.4 User Interface (UI), Visual, & Audio
* **Pixel-Art UI `4x` (`Silkscreen` + `ART_BIBLE` Palette):**
  * **HUD Cluster (Kiri Atas):** Frame potret kayu berlumut + potret Orangutan (flash merah & *micro-shake* saat terkena hit), `5` Ikon Daun Rimba penuh/kosong dengan animasi pop, Bar Adrenalin bertingkat dengan *damage/drain trail* + badge `HEAL [E]`, Bar Heal (muncul dinamis saat menahan `E`), Medali Skill Piton, dan **Reticle Crosshair piksel** dinamis.
  * **Tutorial & Feedback:** Plakat kayu 9-slice + `KeyBadge_Pill` otomatis di bawah layar, popup Style Score di kanan atas, serta Modal Hasil (Rank/Skor/Waktu/HP + tombol kayu `Lanjut Checkpoint` / `Coba Lagi`).
* **Audio & Game Juice (`GameJuice`):** `11` SFX prosedural (*Jump, Land, Charge, Swing, Hit, Pogo, Grapple, WoodBreak, Hurt, Chime, KoBoom*) + pooled particle burst + *hit-stop* & *camera shake*.

---

## BAGIAN 3: TECHNICAL SPECIFICATION RINGKAS ("HOW")

1. **Arsitektur Karakter (`OrangutanController`):**
   * **`Rigidbody2D`:** `gravityScale = 4.85f` (`3.0f` saat grapple), `walkSpeed = 9.0f`, `jumpVelocity = 20.0f`, `fallGravityMultiplier = 1.5f`, `maxFallSpeed = 22f`, `dashSpeed = 16.5f` (Ground-Only Charge `0.16s`, cooldown `1.0s`), `pogoVelocity = 17.5f`, `coyoteTime = 0.12s`, `jumpBuffer = 0.12s`.
   * **Grapple (`DistanceJoint2D` + `LineRenderer`):** `grappleRange = 3.2f`, `pythonGrappleMultiplier = 2.6f` (`8.32f`), `swingPumpForce = 75f`, `maxSwingSpeed = 20f`, `releaseBoost = 1.22f`, `maxReleaseSpeed = 24f`.
   * **Climb & Slopes:** `climbSpeed = 6.5f`, `treeLeap = (11.5f, 18.0f)`, `maxSlopeAngle = 50f`, anti-mantle stuck guard di bibir tebing.
2. **Arsitektur Sistem & Level (`Stage1_1Builder` + `ProjectRimba.Systems`):**
   * Komponen modular: `CrumblingPlatform`, `SummitAmbushArena` (2 gelombang), `PushableLogBarrier`, `DropLogCrane`, `TrackBuzzsaw`, `CheckpointTotem`, `BreakableCrate`, `StyleTracker`, `GameJuice`, `HudController`, dan `StageFlowManager`.
   * Physics Layer: `PlayerBody`, `Grabbable`, `Ground`, `Enemy`, dan `Default` (Duri Sawit pogoable).

---

## BAGIAN 4: PEMBAGIAN TUGAS TIM (KELOMPOK BENTAR, LAGI DICARIIN)

* **Favian Nazmi (`24523059`)** — *Lead Game Designer & Core Gameplay / Systems Architecture*
* **Fachryza Manggalih Enno Dellavito (`24523074`)** — *Gameplay Mechanics, Combat & Enemy AI Integration*
* **Azzikri Assidqi Samani (`24523080`)** — *Level Design, Environment Gimmicks & Balancing*
* **Zatya Nurmalia Septyanda (`24523180`)** — *2D Pixel Art, UI/HUD Design, Animation & Audio Polish*
