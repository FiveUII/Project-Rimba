using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using ProjectRimba.Systems;
using ProjectRimba.UI;

namespace ProjectRimba.Editor
{
    public static class MainMenuBuilder
    {
        private const string ArtRoot = Stage1_1Builder.ArtRoot;
        private const string ScenePath = "Assets/Project/Scenes/MainMenu.unity";

        [MenuItem("Project Rimba/Build Main Menu (Lobby)")]
        public static void BuildMainMenu()
        {
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Backgrounds/bg_stage1_plate.png", new Vector2(0.5f, 0.5f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Environment/borneo_tree.png", new Vector2(0.5f, 0f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Environment/borneo_tree_v2.png", new Vector2(0.5f, 0f));
            Stage1_1Builder.ConfigureUiAssets();
            ConfigureBgmAudioAssets();

            var heroFrames = Stage1_1Builder.SliceHeroAnimSheet(ArtRoot + "/Characters/Hero/orangutan_anim_sheet.png");
            var heroController = Stage1_1Builder.BuildHeroAnimatorController(heroFrames);

            var sprites = Stage1_1Builder.SliceAndConfigureGrid16(ArtRoot + "/Tiles/rimba_tileset_16x16.png", Stage1_1Builder.TileCoords, 4, true);
            var foliageSprites = Stage1_1Builder.SliceAndConfigureGrid16(ArtRoot + "/Tiles/rimba_foliage_16x16.png", Stage1_1Builder.FoliageCoords, 3, true);
            foreach (var kv in foliageSprites) sprites[kv.Key] = kv.Value;
            Stage1_1Builder.CreateTileAssets(sprites);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var tiles = Stage1_1Builder.LoadTileAssets(sprites.Keys);

            // --- Camera (480x270 PixelPerfectCamera, 16 PPU, Unlit URP 2D) ---
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.position = new Vector3(0f, 3.2f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 8.4375f;
            cam.backgroundColor = new Color(0.102f, 0.149f, 0.169f, 1f); // #1A262B
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>();

            var ppc = camGo.AddComponent<PixelPerfectCamera>();
            ppc.assetsPPU = 16;
            ppc.refResolutionX = 480;
            ppc.refResolutionY = 270;
            ppc.gridSnapping = PixelPerfectCamera.GridSnapping.UpscaleRenderTexture;

            // --- Parallax Canopy Backdrop (seamless 3-tile wrap at 30 units) ---
            var parallaxRoot = new GameObject("Parallax_Root");
            parallaxRoot.transform.SetParent(camGo.transform, false);
            parallaxRoot.transform.localPosition = new Vector3(0f, 0f, 12f);
            var bgSprite = Stage1_1Builder.LoadSprite(ArtRoot + "/Backgrounds/bg_stage1_plate.png");
            for (int i = -1; i <= 1; i++)
            {
                var bgTile = new GameObject($"BG_Plate_{i + 1}");
                bgTile.transform.SetParent(parallaxRoot.transform, false);
                bgTile.transform.localPosition = new Vector3(i * 30f, 0f, 0f);
                var sr = bgTile.AddComponent<SpriteRenderer>();
                sr.sprite = bgSprite;
                sr.sortingOrder = -20;
            }

            // --- Jungle Lookout Scene Tilemap (x = -18..18) ---
            var gridGo = new GameObject("Stage_Grid");
            var grid = gridGo.AddComponent<Grid>();
            grid.cellSize = Vector3.one;

            var foliageBackGo = Stage1_1Builder.CreateTilemapLayer("Foliage_Back_Tilemap", gridGo.transform, 0, -2);
            foliageBackGo.transform.localPosition = new Vector3(0f, -0.0625f, 0f);
            var foliageBackTm = foliageBackGo.GetComponent<Tilemap>();

            var groundGo = Stage1_1Builder.CreateTilemapLayer("Ground_Tilemap", gridGo.transform, 0, 0);
            var groundTm = groundGo.GetComponent<Tilemap>();

            PaintLobbyGeometry(groundTm, foliageBackTm, tiles);
            foreach (var tm in new[] { groundTm, foliageBackTm })
            {
                tm.CompressBounds();
                tm.RefreshAllTiles();
                EditorUtility.SetDirty(tm);
            }

            // --- Lush Borneo Canopy Trees & Animated Idle Orangutan Hero ---
            AddProp("Lobby_Tree_Left", Stage1_1Builder.LoadSprite(ArtRoot + "/Environment/borneo_tree.png"), new Vector3(-12.5f, -0.15f, 0f), -4, flipX: false);
            AddProp("Lobby_Tree_Right", Stage1_1Builder.LoadSprite(ArtRoot + "/Environment/borneo_tree_v2.png"), new Vector3(11.8f, -2.15f, 0f), -4, flipX: true);

            var heroVis = new GameObject("Lobby_Orangutan");
            heroVis.transform.position = new Vector3(-8.5f, 0.0f, 0f);
            var heroSr = heroVis.AddComponent<SpriteRenderer>();
            heroSr.sprite = heroFrames[0];
            heroSr.sortingOrder = 5;
            var heroAnim = heroVis.AddComponent<Animator>();
            heroAnim.runtimeAnimatorController = heroController;

            // --- 4x Pixel-Art UI Canvas (1920x1080 Reference) ---
            var canvasGo = new GameObject("MainMenu_Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = 100f;
            canvasGo.AddComponent<GraphicRaycaster>();

            Font fontBold = Stage1_1Builder.LoadPixelFont(ArtRoot + "/UI/Fonts/Silkscreen-Bold.ttf");
            Font fontReg = Stage1_1Builder.LoadPixelFont(ArtRoot + "/UI/Fonts/Silkscreen-Regular.ttf");
            Sprite modalSpr = Stage1_1Builder.LoadSprite(ArtRoot + "/UI/ui_panel_modal.png");
            Sprite plaqueSpr = Stage1_1Builder.LoadSprite(ArtRoot + "/UI/ui_panel_plaque.png");
            Sprite btnWoodSpr = Stage1_1Builder.LoadSprite(ArtRoot + "/UI/ui_button_wood.png");
            Sprite pillSpr = Stage1_1Builder.LoadSprite(ArtRoot + "/UI/ui_keycap_pill.png");

            Color timberDark = new Color(0.161f, 0.110f, 0.102f, 0.96f); // #291C1A
            Color goldText = new Color(1f, 0.847f, 0.459f, 1f);        // #FFD875
            Color creamText = new Color(0.992f, 0.878f, 0.749f, 1f);   // #FDE0BF
            Color mossText = new Color(0.839f, 0.949f, 0.608f, 1f);    // #D6F29B

            Text AddText(string name, Transform parent, Vector2 pos, Vector2 size, string content, Font font, int fontSize, Color col, TextAnchor align = TextAnchor.MiddleCenter, int shadowOffset = 2)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                var rt = go.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = pos;
                rt.sizeDelta = size;
                var txt = go.AddComponent<Text>();
                txt.font = font;
                txt.fontSize = fontSize;
                txt.text = content;
                txt.color = col;
                txt.alignment = align;
                txt.horizontalOverflow = HorizontalWrapMode.Wrap;
                txt.verticalOverflow = VerticalWrapMode.Overflow;
                txt.raycastTarget = false;
                var sh = go.AddComponent<Shadow>();
                sh.effectColor = timberDark;
                sh.effectDistance = new Vector2(shadowOffset, -shadowOffset);
                return txt;
            }

            Button AddWoodButton(string name, Transform parent, Vector2 pos, Vector2 size, string label, int fontSize = 24)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                var rt = go.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = pos;
                rt.sizeDelta = size;

                var img = go.AddComponent<Image>();
                img.sprite = btnWoodSpr;
                img.type = Image.Type.Sliced;
                img.color = Color.white;

                var btn = go.AddComponent<Button>();
                var colors = btn.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color(1f, 0.90f, 0.64f, 1f);
                colors.selectedColor = new Color(1f, 0.90f, 0.64f, 1f);
                colors.pressedColor = new Color(0.78f, 0.62f, 0.44f, 1f);
                btn.colors = colors;

                AddText("Label", go.transform, Vector2.zero, new Vector2(size.x - 24f, size.y - 12f), label, fontBold, fontSize, creamText);
                return btn;
            }

            Image AddSlicedPanel(string name, Transform parent, Vector2 pos, Vector2 size, Sprite sprite)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                var rt = go.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = pos;
                rt.sizeDelta = size;
                var img = go.AddComponent<Image>();
                img.sprite = sprite;
                img.type = Image.Type.Sliced;
                img.color = Color.white;
                return img;
            }

            // Title Header & Main Menu Stack (positioned right-of-center to showcase Orangutan lookout on the left)
            var mainRootGo = new GameObject("Main_Buttons_Root");
            mainRootGo.transform.SetParent(canvasGo.transform, false);
            var mainRootRt = mainRootGo.AddComponent<RectTransform>();
            mainRootRt.anchorMin = Vector2.zero;
            mainRootRt.anchorMax = Vector2.one;
            mainRootRt.offsetMin = Vector2.zero;
            mainRootRt.offsetMax = Vector2.zero;

            AddText("Game_Title", mainRootGo.transform, new Vector2(210f, 250f), new Vector2(900f, 96f), "JUNGLE REVENGE", fontBold, 56, goldText, TextAnchor.MiddleCenter, shadowOffset: 4);
            var subPlaque = AddSlicedPanel("Subtitle_Plaque", mainRootGo.transform, new Vector2(210f, 168f), new Vector2(560f, 52f), plaqueSpr);
            AddText("Subtitle_Text", subPlaque.transform, Vector2.zero, new Vector2(530f, 40f), "RIMBA KALIMANTAN - EPISODE 1", fontBold, 20, mossText);

            var startBtn = AddWoodButton("Btn_Start", mainRootGo.transform, new Vector2(210f, 84f), new Vector2(460f, 64f), "MULAI PETUALANGAN", 22);
            var stageSelectBtn = AddWoodButton("Btn_StageSelect", mainRootGo.transform, new Vector2(210f, 8f), new Vector2(460f, 64f), "PILIH STAGE", 22);
            var settingsBtn = AddWoodButton("Btn_Settings", mainRootGo.transform, new Vector2(210f, -68f), new Vector2(460f, 64f), "PENGATURAN", 22);
            var controlsBtn = AddWoodButton("Btn_Controls", mainRootGo.transform, new Vector2(210f, -144f), new Vector2(460f, 64f), "KONTROL", 22);
            var quitBtn = AddWoodButton("Btn_Quit", mainRootGo.transform, new Vector2(210f, -220f), new Vector2(460f, 64f), "KELUAR", 22);

            // Stage Select Sub-Panel (initially hidden)
            var stagePanelImg = AddSlicedPanel("StageSelect_Panel", canvasGo.transform, new Vector2(0f, 10f), new Vector2(760f, 540f), modalSpr);
            AddText("StageSelect_Title", stagePanelImg.transform, new Vector2(0f, 204f), new Vector2(680f, 52f), "PILIH STAGE", fontBold, 32, goldText, shadowOffset: 3);
            var s1Btn = AddWoodButton("Btn_Stage_1_1", stagePanelImg.transform, new Vector2(0f, 106f), new Vector2(620f, 74f), "1-1  KANOPI TERKOYAK", 20);
            var s2Btn = AddWoodButton("Btn_Stage_1_2", stagePanelImg.transform, new Vector2(0f, 14f), new Vector2(620f, 74f), "1-2  GAMBUT MEMBARA", 20);
            var s3Btn = AddWoodButton("Btn_Stage_1_3", stagePanelImg.transform, new Vector2(0f, -78f), new Vector2(620f, 74f), "1-3  KEJARAN API & BOSS", 20);
            var stageBackBtn = AddWoodButton("Btn_StageBack", stagePanelImg.transform, new Vector2(0f, -186f), new Vector2(280f, 64f), "KEMBALI", 20);
            stagePanelImg.gameObject.SetActive(false);

            // Settings Sub-Panel (initially hidden)
            var settingsPanelImg = AddSlicedPanel("Settings_Panel", canvasGo.transform, new Vector2(0f, 10f), new Vector2(760f, 460f), modalSpr);
            AddText("Settings_Title", settingsPanelImg.transform, new Vector2(0f, 166f), new Vector2(680f, 52f), "PENGATURAN", fontBold, 32, goldText, shadowOffset: 3);
            var settingsMusicBtn = AddWoodButton("Btn_SettingsMusic", settingsPanelImg.transform, new Vector2(0f, 52f), new Vector2(540f, 68f), "MUSIK: ON", 22);
            var settingsControlsBtn = AddWoodButton("Btn_SettingsControlsHud", settingsPanelImg.transform, new Vector2(0f, -36f), new Vector2(540f, 68f), "INFO KONTROL: ON", 22);
            var settingsBackBtn = AddWoodButton("Btn_SettingsBack", settingsPanelImg.transform, new Vector2(0f, -146f), new Vector2(280f, 62f), "KEMBALI", 20);
            settingsPanelImg.gameObject.SetActive(false);

            // Controls Sub-Panel (initially hidden)
            var ctrlPanelImg = AddSlicedPanel("Controls_Panel", canvasGo.transform, new Vector2(0f, 10f), new Vector2(920f, 640f), modalSpr);
            AddText("Controls_Title", ctrlPanelImg.transform, new Vector2(0f, 252f), new Vector2(820f, 52f), "KONTROL PERMAINAN", fontBold, 32, goldText, shadowOffset: 3);
            var controlRows = new (string key, string desc)[]
            {
                ("A / D", "Berjalan & kendali arah di udara"),
                ("W / S", "Panjat akar tebing & batang pohon"),
                ("SPACE", "Lompat & Double Jump (Kepak Enggang)"),
                ("LEFT SHIFT", "Dash cepat & dobrak pintu kayu"),
                ("KLIK KIRI", "Combo 3-Hit, Pogo sawit & Parry proyektil"),
                ("KLIK KANAN / E", "Ayunan dahan [Kanan] & Heal/Padam [E]"),
                ("Q", "Auman Rimba (40 Adrenalin, pantul proyektil)"),
            };
            for (int r = 0; r < controlRows.Length; r++)
            {
                float rowY = 178f - r * 54f;
                var pill = AddSlicedPanel($"CtrlPill_{r}", ctrlPanelImg.transform, new Vector2(-240f, rowY), new Vector2(260f, 44f), pillSpr);
                AddText("KeyText", pill.transform, Vector2.zero, new Vector2(244f, 38f), controlRows[r].key, fontBold, 16, goldText);
                AddText($"CtrlDesc_{r}", ctrlPanelImg.transform, new Vector2(145f, rowY), new Vector2(470f, 44f), controlRows[r].desc, fontReg, 16, creamText, TextAnchor.MiddleLeft);
            }
            var controlsBackBtn = AddWoodButton("Btn_ControlsBack", ctrlPanelImg.transform, new Vector2(0f, -242f), new Vector2(280f, 64f), "KEMBALI", 20);
            ctrlPanelImg.gameObject.SetActive(false);

            // EventSystem & MainMenuController wiring
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            var ctrlGo = new GameObject("MainMenuController");
            var menuCtrl = ctrlGo.AddComponent<MainMenuController>();
            var soMenu = new SerializedObject(menuCtrl);
            soMenu.FindProperty("mainButtonsRoot").objectReferenceValue = mainRootGo;
            soMenu.FindProperty("stageSelectPanel").objectReferenceValue = stagePanelImg.gameObject;
            soMenu.FindProperty("settingsPanel").objectReferenceValue = settingsPanelImg.gameObject;
            soMenu.FindProperty("controlsPanel").objectReferenceValue = ctrlPanelImg.gameObject;
            soMenu.FindProperty("startButton").objectReferenceValue = startBtn;
            soMenu.FindProperty("stageSelectButton").objectReferenceValue = stageSelectBtn;
            soMenu.FindProperty("settingsButton").objectReferenceValue = settingsBtn;
            soMenu.FindProperty("controlsButton").objectReferenceValue = controlsBtn;
            soMenu.FindProperty("quitButton").objectReferenceValue = quitBtn;
            soMenu.FindProperty("stage1Button").objectReferenceValue = s1Btn;
            soMenu.FindProperty("stage2Button").objectReferenceValue = s2Btn;
            soMenu.FindProperty("stage3Button").objectReferenceValue = s3Btn;
            soMenu.FindProperty("stageBackButton").objectReferenceValue = stageBackBtn;
            soMenu.FindProperty("settingsMusicButton").objectReferenceValue = settingsMusicBtn;
            soMenu.FindProperty("settingsControlsHudButton").objectReferenceValue = settingsControlsBtn;
            soMenu.FindProperty("settingsBackButton").objectReferenceValue = settingsBackBtn;
            soMenu.FindProperty("controlsBackButton").objectReferenceValue = controlsBackBtn;
            soMenu.FindProperty("parallaxRoot").objectReferenceValue = parallaxRoot.transform;
            soMenu.FindProperty("heroAnimator").objectReferenceValue = heroAnim;
            soMenu.FindProperty("driftSpeed").floatValue = 0.65f;
            soMenu.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
            SetOrderedBuildSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[MainMenuBuilder] Built and saved MainMenu.unity at build index 0.");
        }

        public static void ConfigureBgmAudioAssets()
        {
            const string bgmFolder = "Assets/Project/Resources/Audio/BGM";
            if (!Directory.Exists(bgmFolder)) return;

            AssetDatabase.Refresh();
            foreach (string path in Directory.GetFiles(bgmFolder, "*.wav"))
            {
                string assetPath = path.Replace("\\", "/");
                var imp = AssetImporter.GetAtPath(assetPath) as AudioImporter;
                if (imp == null) continue;
                var settings = imp.defaultSampleSettings;
                if (settings.loadType != AudioClipLoadType.CompressedInMemory || settings.compressionFormat != AudioCompressionFormat.Vorbis)
                {
                    settings.loadType = AudioClipLoadType.CompressedInMemory;
                    settings.compressionFormat = AudioCompressionFormat.Vorbis;
                    settings.quality = 0.78f;
                    imp.defaultSampleSettings = settings;
                    imp.SaveAndReimport();
                }
            }
        }

        private static void PaintLobbyGeometry(Tilemap ground, Tilemap foliageBack, Dictionary<string, Tile> t)
        {
            void FillColumn(int x, int topY, string edgeTile = null)
            {
                for (int y = -10; y < topY; y++) ground.SetTile(new Vector3Int(x, y, 0), t["deep_earth"]);
                string topKey = edgeTile ?? ((Mathf.Abs(x) % 3) switch { 0 => "top_0", 1 => "top_1", _ => "top_2" });
                ground.SetTile(new Vector3Int(x, topY, 0), t[topKey]);
                int h = Mathf.Abs(x * 13 + topY * 29) % 8;
                if (edgeTile == null)
                {
                    if (h <= 2) foliageBack.SetTile(new Vector3Int(x, topY + 1, 0), t[h == 0 ? "grass_0" : h == 1 ? "grass_1" : "fern_0"]);
                    else if (h == 4) foliageBack.SetTile(new Vector3Int(x, topY + 1, 0), t["moss_bush_0"]);
                }
            }

            // Hero lookout ledge on the left (x = -18..-5, topY = -1 -> surface 0.0)
            for (int x = -18; x <= -5; x++) FillColumn(x, -1, x == -5 ? "top_right_corner" : null);
            ground.SetTile(new Vector3Int(-5, -2, 0), t["wall_right"]);

            // Lower misty jungle valley extending right (x = -4..18, topY = -3 -> surface -2.0)
            for (int x = -4; x <= 18; x++) FillColumn(x, -3);
        }

        private static void AddProp(string name, Sprite sprite, Vector3 pos, int sortOrder, bool flipX = false, Color? tint = null, Vector3? scale = null)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            if (scale.HasValue) go.transform.localScale = scale.Value;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.flipX = flipX;
            sr.sortingOrder = sortOrder;
            if (tint.HasValue) sr.color = tint.Value;
        }

        private static void SetOrderedBuildSettings()
        {
            string[] orderedPaths =
            {
                "Assets/Project/Scenes/MainMenu.unity",
                "Assets/Project/Scenes/Stage_1_1.unity",
                "Assets/Project/Scenes/Stage_1_2.unity",
                "Assets/Project/Scenes/Stage_1_3_Boss.unity",
            };
            var result = new List<EditorBuildSettingsScene>();
            var seen = new HashSet<string>();
            foreach (string p in orderedPaths)
            {
                if (File.Exists(p) && seen.Add(p))
                    result.Add(new EditorBuildSettingsScene(p, true));
            }
            foreach (var existing in EditorBuildSettings.scenes)
            {
                if (!seen.Contains(existing.path) && seen.Add(existing.path))
                    result.Add(existing);
            }
            EditorBuildSettings.scenes = result.ToArray();
        }

        public static void CaptureMainMenuPreviews()
        {
            var cam = Camera.main;
            var canvas = Object.FindAnyObjectByType<Canvas>();
            if (cam == null || canvas == null) return;

            var ppc = cam.GetComponent<PixelPerfectCamera>();
            bool ppcWasEnabled = ppc != null && ppc.enabled;
            if (ppc != null) ppc.enabled = false;

            var origMode = canvas.renderMode;
            var origCam = canvas.worldCamera;
            float origPlane = canvas.planeDistance;
            int origOrder = canvas.sortingOrder;

            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5f;
            canvas.sortingOrder = 500;

            string outDir = @"C:\Users\favia\.gemini\antigravity\brain\5bbca393-561b-447e-956a-26c235c6a8b5";
            var rt = new RenderTexture(960, 540, 24) { filterMode = FilterMode.Point };
            cam.targetTexture = rt;
            RenderTexture.active = rt;

            void RenderFile(string fileName)
            {
                Canvas.ForceUpdateCanvases();
                cam.Render();
                var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(outDir, fileName), tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }

            var mainRoot = canvas.transform.Find("Main_Buttons_Root")?.gameObject;
            var stagePanel = canvas.transform.Find("StageSelect_Panel")?.gameObject;
            var ctrlPanel = canvas.transform.Find("Controls_Panel")?.gameObject;

            if (mainRoot != null) mainRoot.SetActive(true);
            if (stagePanel != null) stagePanel.SetActive(false);
            if (ctrlPanel != null) ctrlPanel.SetActive(false);
            RenderFile("unity_mainmenu_home.png");

            if (mainRoot != null) mainRoot.SetActive(false);
            if (stagePanel != null) stagePanel.SetActive(true);
            RenderFile("unity_mainmenu_stages.png");

            if (stagePanel != null) stagePanel.SetActive(false);
            if (ctrlPanel != null) ctrlPanel.SetActive(true);
            RenderFile("unity_mainmenu_controls.png");

            if (mainRoot != null) mainRoot.SetActive(true);
            if (stagePanel != null) stagePanel.SetActive(false);
            if (ctrlPanel != null) ctrlPanel.SetActive(false);

            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            canvas.renderMode = origMode;
            canvas.worldCamera = origCam;
            canvas.planeDistance = origPlane;
            canvas.sortingOrder = origOrder;
            if (ppc != null) ppc.enabled = ppcWasEnabled;
        }
    }
}
