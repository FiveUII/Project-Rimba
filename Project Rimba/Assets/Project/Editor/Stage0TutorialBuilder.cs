using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using ProjectRimba.Systems;

namespace ProjectRimba.Editor
{
    /// <summary>
    /// Builds the safe, concise pre-Stage-1-1 training corridor (Assets/Project/Scenes/Stage_0_Tutorial.unity).
    /// Zero lethal pits, 5 focused stations teaching movement, climbing, melee/dash doors, pogo, grapple, and heal/roar.
    /// </summary>
    public static class Stage0TutorialBuilder
    {
        private const string ArtRoot = Stage1_1Builder.ArtRoot;
        private const string ScenePath = "Assets/Project/Scenes/Stage_0_Tutorial.unity";

        [MenuItem("Project Rimba/Build Stage 0 (Tutorial)")]
        public static void BuildStage0Tutorial()
        {
            var heroFrames = Stage1_1Builder.SliceHeroAnimSheet(ArtRoot + "/Characters/Hero/orangutan_anim_sheet.png");
            var heroController = Stage1_1Builder.BuildHeroAnimatorController(heroFrames);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var keys = new List<string>();
            foreach (var item in Stage1_1Builder.TileCoords) keys.Add(item.name);
            foreach (var item in Stage1_1Builder.FoliageCoords) keys.Add(item.name);
            var tiles = Stage1_1Builder.LoadTileAssets(keys);

            int groundLayer = LayerMask.NameToLayer("Ground");
            int playerLayer = LayerMask.NameToLayer("PlayerBody");
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            int grabLayer = LayerMask.NameToLayer("Grabbable");

            // --- Grid & Tilemaps ---
            var gridGo = new GameObject("Stage_Grid");
            var grid = gridGo.AddComponent<Grid>();
            grid.cellSize = Vector3.one;

            var structBackGo = Stage1_1Builder.CreateTilemapLayer("Structure_Back_Tilemap", gridGo.transform, 0, -3);
            var structBack = structBackGo.GetComponent<Tilemap>();
            var foliageBackGo = Stage1_1Builder.CreateTilemapLayer("Foliage_Back_Tilemap", gridGo.transform, 0, -1);
            foliageBackGo.transform.localPosition = new Vector3(0f, -0.0625f, 0f);
            var foliageBack = foliageBackGo.GetComponent<Tilemap>();

            var groundGo = Stage1_1Builder.CreateTilemapLayer("Ground_Tilemap", gridGo.transform, groundLayer, 0);
            var ground = groundGo.GetComponent<Tilemap>();
            var groundRb = groundGo.AddComponent<Rigidbody2D>();
            groundRb.bodyType = RigidbodyType2D.Static;
            var groundTc = groundGo.AddComponent<TilemapCollider2D>();
            groundTc.compositeOperation = Collider2D.CompositeOperation.Merge;
            var groundCc = groundGo.AddComponent<CompositeCollider2D>();
            groundCc.geometryType = CompositeCollider2D.GeometryType.Polygons;

            var oneWayGo = Stage1_1Builder.CreateTilemapLayer("OneWay_Tilemap", gridGo.transform, groundLayer, -1);
            var oneWay = oneWayGo.GetComponent<Tilemap>();
            var oneWayRb = oneWayGo.AddComponent<Rigidbody2D>();
            oneWayRb.bodyType = RigidbodyType2D.Static;
            var oneWayTc = oneWayGo.AddComponent<TilemapCollider2D>();
            oneWayTc.compositeOperation = Collider2D.CompositeOperation.Merge;
            var oneWayCc = oneWayGo.AddComponent<CompositeCollider2D>();
            oneWayCc.usedByEffector = true;
            var pe = oneWayGo.AddComponent<PlatformEffector2D>();
            pe.useOneWay = true;
            pe.surfaceArc = 160f;

            PaintTutorialGeometry(ground, oneWay, structBack, foliageBack, tiles);
            foreach (var tm in new[] { ground, oneWay, structBack, foliageBack })
            {
                tm.CompressBounds();
                tm.RefreshAllTiles();
                EditorUtility.SetDirty(tm);
            }
            Stage1_1Builder.SyncTilemapCollider(groundTc, groundCc, useEffector: false);
            Stage1_1Builder.SyncTilemapCollider(oneWayTc, oneWayCc, useEffector: true);
            Debug.Log($"[Stage0TutorialBuilder] Tiles painted: ground={ground.GetUsedTilesCount()} (ccPaths={groundCc.pathCount}), oneWay={oneWay.GetUsedTilesCount()} (ccPaths={oneWayCc.pathCount}), struct={structBack.GetUsedTilesCount()}, foliage={foliageBack.GetUsedTilesCount()}");
            if (ground.GetUsedTilesCount() == 0 || groundCc.pathCount == 0)
                throw new System.InvalidOperationException($"Stage_0_Tutorial failed to paint ground tiles! tilesDict={tiles.Count}, groundTiles={ground.GetUsedTilesCount()}, ccPaths={groundCc.pathCount}");
            EditorSceneManager.MarkSceneDirty(scene);

            // --- Camera & Background Plate ---
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.position = new Vector3(15f, 5.5f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 8.4375f;
            cam.backgroundColor = new Color(0.102f, 0.149f, 0.169f, 1f);
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>();

            var ppc = camGo.AddComponent<PixelPerfectCamera>();
            ppc.assetsPPU = 16;
            ppc.refResolutionX = 480;
            ppc.refResolutionY = 270;
            ppc.gridSnapping = PixelPerfectCamera.GridSnapping.UpscaleRenderTexture;

            var camFollow = camGo.AddComponent<CameraFollow2D>();
            camFollow.SetBounds(15f, 92f, 3.5f, 16f);

            var bgSprite = Stage1_1Builder.LoadSprite(ArtRoot + "/Backgrounds/bg_stage1_plate.png");
            for (int i = -1; i <= 1; i++)
            {
                var bgTile = new GameObject($"BG_Plate_{i + 1}");
                bgTile.transform.SetParent(camGo.transform, false);
                bgTile.transform.localPosition = new Vector3(i * 30f, 0f, 12f);
                var sr = bgTile.AddComponent<SpriteRenderer>();
                sr.sprite = bgSprite;
                sr.color = Color.white;
                sr.flipX = (i != 0);
                sr.sortingOrder = -20;
            }

            // --- Player (Base Moveset Only — Python & Hornbill unlock in Stage 1-1 / 1-2) ---
            var heroGo = Stage1_1Builder.BuildPlayer(playerLayer, groundLayer, enemyLayer, grabLayer, heroFrames[0], heroController,
                startWithPythonUnlocked: false, startWithHornbillUnlocked: false);
            heroGo.transform.position = new Vector3(4.5f, 4.2f, 0f);
            camFollow.SetTarget(heroGo.transform);

            // --- Pos 2: Climbable Cliff Root (x = 28 -> topY = 6) ---
            Stage1_1Builder.PlaceClimbableCliffRoots("CliffRoot_Tut_Climb", new Vector2(28.55f, 4.8f), new Vector2(1.1f, 4.4f), autoMantleDir: 1);

            // --- Pos 3: Training Crates, Breakable Door (Melee or Dash!), & Safe Pogo Thorns ---
            Sprite crateSprite = Stage1_1Builder.LoadSprite(ArtRoot + "/Environment/Props/prop_logger_crate.png");
            Sprite doorSprite = Stage1_1Builder.LoadSprite(ArtRoot + "/Environment/breakable_door.png");
            Stage1_1Builder.PlaceBreakableCrate("Crate_Tut_1", new Vector3(35.5f, 6.94f, 0f), crateSprite, enemyLayer, adrenaline: 40f, heal: true);
            Stage1_1Builder.PlaceBreakableCrate("Crate_Tut_2", new Vector3(38.5f, 6.94f, 0f), crateSprite, enemyLayer, adrenaline: 40f, heal: true);
            Stage1_1Builder.PlaceBreakableBarrier("Breakable_Door_Tut", new Vector3(42.5f, 8.5f, 0f), doorSprite,
                enemyLayer, groundLayer, maxHp: 50f, breakOnDash: true, new Vector2(1.3f, 3.0f), new Vector2(0.85f, 3.0f));

            // Shallow safe Sawit Thorn pit (x = 49..51, y = 4) for pogo practice
            int pogoLayer = LayerMask.NameToLayer("Pogoable");
            if (pogoLayer < 0) pogoLayer = 0;
            for (int x = 49; x <= 51; x++)
            {
                var thornGo = new GameObject($"Sawit_Tut_{x}") { layer = pogoLayer };
                thornGo.transform.position = new Vector3(x + 0.5f, 4.5f, 0f);
                var tSr = thornGo.AddComponent<SpriteRenderer>();
                tSr.sprite = tiles[x % 2 == 0 ? "sawit_thorns_b" : "sawit_thorns"].sprite;
                tSr.sortingOrder = 2;
                var tCol = thornGo.AddComponent<BoxCollider2D>();
                tCol.isTrigger = true;
                tCol.size = new Vector2(0.95f, 0.85f);
                var hz = thornGo.AddComponent<Hazard>();
                var soHz = new SerializedObject(hz);
                soHz.FindProperty("allowPogo").boolValue = true;
                soHz.FindProperty("inflictBurn").boolValue = false;
                soHz.FindProperty("enableThornGlint").boolValue = true;
                soHz.ApplyModifiedPropertiesWithoutUndo();
            }
            Stage1_1Builder.PlaceClimbableCliffRoots("CliffRoot_Tut_PogoExit", new Vector2(55.55f, 5.2f), new Vector2(1.1f, 3.6f), autoMantleDir: 1);

            // --- Pos 4: Safe Valley Grapple Swing (no lethal chasm!) ---
            Sprite treeSprite = Stage1_1Builder.LoadSprite(ArtRoot + "/Environment/borneo_tree.png");
            Stage1_1Builder.PlaceTree("Tree_Tut_Swing", new Vector3(71.0f, 3.0f, 0f), treeSprite, grabLayer, withBranch: true);
            Stage1_1Builder.PlaceClimbableCliffRoots("CliffRoot_Tut_SwingExit", new Vector2(77.55f, 4.8f), new Vector2(1.1f, 4.4f), autoMantleDir: 1);

            // --- Pos 5: Heal/Roar Resource Crates & Goal Gate -> Stage_1_1 ---
            Stage1_1Builder.PlaceBreakableCrate("Crate_Tut_Heal1", new Vector3(84.5f, 6.94f, 0f), crateSprite, enemyLayer, adrenaline: 50f, heal: true);
            Stage1_1Builder.PlaceBreakableCrate("Crate_Tut_Heal2", new Vector3(87.5f, 6.94f, 0f), crateSprite, enemyLayer, adrenaline: 50f, heal: true);

            var goalGo = new GameObject("Goal_Zone");
            goalGo.transform.position = new Vector3(100.0f, 8.5f, 0f);
            var goalCol = goalGo.AddComponent<BoxCollider2D>();
            goalCol.isTrigger = true;
            goalCol.size = new Vector2(3.0f, 6.0f);
            var goalZone = goalGo.AddComponent<GoalZone>();

            var tutUi = Stage1_1Builder.WireHudAndFlow(heroGo, goalZone, nextSceneName: "Stage_1_1", nextButtonLabel: "MULAI STAGE 1-1");
            Stage1_1Builder.PlaceMapBoundaries(0.0f, 108.0f, groundLayer);

            // --- Non-Blocking Banner Tutorials (zero pause-modal spam!) ---
            Color goldHl = new Color(1f, 0.847f, 0.459f, 1f);
            Color mossHl = new Color(0.55f, 0.95f, 0.45f, 1f);
            Color hazardHl = new Color(0.95f, 0.36f, 0.28f, 1f);

            Stage1_1Builder.PlaceTutorialZone("Tut_T1_MoveJump", "GERAK & LOMPAT", false,
                new Vector2(11.0f, 4.5f), new Vector2(14.0f, 6.0f),
                "A / D • SPACE", "Jalan dengan [A]/[D] lalu tahan [SPACE] untuk lompat melewati gundukan.",
                tutUi);
            Stage1_1Builder.PlaceTutorialZone("Tut_T2_Climb", "PANJAT AKAR TEBING", false,
                new Vector2(26.5f, 4.8f), new Vector2(6.0f, 6.0f),
                "TAHAN W", "Dekati akar tebing dan tahan [W] untuk memanjat naik.",
                tutUi, useHighlight: true, highlightPos: new Vector2(28.55f, 4.8f), highlightSize: new Vector2(2.0f, 4.4f), highlightColor: goldHl);
            Stage1_1Builder.PlaceTutorialZone("Tut_T3_AttackDash", "SERANG & DOBRAK PINTU", false,
                new Vector2(38.0f, 8.8f), new Vector2(10.0f, 6.0f),
                "KLIK KIRI • SHIFT", "Pukul peti dengan [KLIK KIRI]. Dobrak pintu kayu pakai [SHIFT] atau pukul!",
                tutUi, useHighlight: true, highlightPos: new Vector2(42.5f, 8.5f), highlightSize: new Vector2(2.2f, 3.4f), highlightColor: goldHl);
            Stage1_1Builder.PlaceTutorialZone("Tut_T4_Pogo", "POGO DURI SAWIT", false,
                new Vector2(49.5f, 7.5f), new Vector2(9.0f, 7.0f),
                "KLIK KIRI (UDARA)", "Saat melayang di atas duri, tekan [KLIK KIRI] untuk memantul ke atas!",
                tutUi, useHighlight: true, highlightPos: new Vector2(50.5f, 4.6f), highlightSize: new Vector2(3.6f, 1.5f), highlightColor: hazardHl);
            Stage1_1Builder.PlaceTutorialZone("Tut_T5_Grapple", "AYUN DAHAN", false,
                new Vector2(67.5f, 6.5f), new Vector2(10.0f, 8.0f),
                "TAHAN KLIK KANAN", "Arahkan kursor ke dahan lalu tahan [KLIK KANAN] untuk berayun melewati lembah!",
                tutUi, useHighlight: true, highlightPos: new Vector2(69.15f, 11.95f), highlightSize: new Vector2(2.8f, 2.4f), highlightColor: mossHl);
            Stage1_1Builder.PlaceTutorialZone("Tut_T6_HealGoal", "HEAL, AUMAN & MULAI", false,
                new Vector2(89.0f, 9.0f), new Vector2(14.0f, 6.0f),
                "TAHAN E • Q", "Tahan [E] untuk Heal, tekan [Q] untuk Auman Rimba. Lanjut ke kanan untuk Stage 1-1!",
                tutUi);

            EditorSceneManager.SaveScene(scene, ScenePath);
            MainMenuBuilder.SetOrderedBuildSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[Stage0TutorialBuilder] Built and saved Stage_0_Tutorial.unity successfully.");
        }

        private static void PaintTutorialGeometry(Tilemap ground, Tilemap oneWay, Tilemap structBack, Tilemap foliageBack, Dictionary<string, Tile> t)
        {
            void FillColumn(int x, int topY, string edgeTile = null, bool decorate = true)
            {
                for (int y = -10; y < topY; y++) ground.SetTile(new Vector3Int(x, y, 0), t["deep_earth"]);
                string topKey = edgeTile ?? ((Mathf.Abs(x) % 3) switch { 0 => "top_0", 1 => "top_1", _ => "top_2" });
                ground.SetTile(new Vector3Int(x, topY, 0), t[topKey]);
                if (decorate && edgeTile == null)
                {
                    int h = Mathf.Abs(x * 13 + topY * 29) % 7;
                    if (h <= 1) foliageBack.SetTile(new Vector3Int(x, topY + 1, 0), t[h == 0 ? "grass_0" : "grass_1"]);
                    else if (h == 3) foliageBack.SetTile(new Vector3Int(x, topY + 1, 0), t["fern_0"]);
                    else if (h == 5) foliageBack.SetTile(new Vector3Int(x, topY + 1, 0), t["moss_bush_0"]);
                }
            }

            // Seamless left runway (-12..-1) + Pos 1 flat start (0..13), gentle 1-tile mound (14..18), safe dip (19..21), approach (22..28)
            for (int x = -12; x <= 13; x++) FillColumn(x, 2, decorate: x >= -4);
            for (int x = 14; x <= 18; x++) FillColumn(x, 3, x == 14 ? "top_left_corner" : (x == 18 ? "top_right_corner" : null));
            for (int x = 19; x <= 21; x++) FillColumn(x, 1, decorate: false);
            for (int x = 22; x <= 28; x++) FillColumn(x, 2, x == 22 ? "top_left_corner" : null);

            // Pos 2 & 3A: Elevated cliff (29..46, topY = 6) with climbable root on x = 28
            for (int x = 29; x <= 46; x++) FillColumn(x, 6, x == 29 ? "top_left_corner" : (x == 46 ? "top_right_corner" : null));
            for (int y = 3; y <= 5; y++) ground.SetTile(new Vector3Int(29, y, 0), t["wall_left"]);
            for (int y = 3; y <= 5; y++) foliageBack.SetTile(new Vector3Int(28, y, 0), t["cliff_root_l"]);
            foliageBack.SetTile(new Vector3Int(28, 6, 0), t["cliff_root_top_l"]);
            // Rustic wooden archway header above Breakable_Door_Tut (x = 42) so players must smash/dash through
            for (int y = 10; y <= 14; y++) ground.SetTile(new Vector3Int(42, y, 0), t["wood_wall_mid"]);
            for (int x = 41; x <= 43; x++) ground.SetTile(new Vector3Int(x, 15, 0), t["wood_deck"]);
            structBack.SetTile(new Vector3Int(41, 14, 0), t["deck_under_beam"]);
            structBack.SetTile(new Vector3Int(43, 14, 0), t["deck_under_beam"]);

            // Pos 3B: Shallow safe Pogo pit (47..55, topY = 3) + exit cliff (56..64, topY = 6)
            for (int x = 47; x <= 55; x++) FillColumn(x, 3, decorate: false);
            for (int y = 4; y <= 5; y++) ground.SetTile(new Vector3Int(46, y, 0), t["wall_right"]);
            for (int x = 56; x <= 64; x++) FillColumn(x, 6, x == 56 ? "top_left_corner" : (x == 64 ? "top_right_corner" : null));
            for (int y = 4; y <= 5; y++) ground.SetTile(new Vector3Int(56, y, 0), t["wall_left"]);
            for (int y = 4; y <= 5; y++) foliageBack.SetTile(new Vector3Int(55, y, 0), t["cliff_root_l"]);
            foliageBack.SetTile(new Vector3Int(55, 6, 0), t["cliff_root_top_l"]);

            // Pos 4: Safe grassy swing valley (65..77, topY = 2) + One-Way plank launch step (65..67, y = 5)
            for (int x = 65; x <= 77; x++) FillColumn(x, 2);
            for (int y = 3; y <= 5; y++) ground.SetTile(new Vector3Int(64, y, 0), t["wall_right"]);
            for (int x = 65; x <= 67; x++) oneWay.SetTile(new Vector3Int(x, 5, 0), t["wood_stair_plank"]);
            Stage1_1Builder.PaintAbandonedWoodenBridge(structBack, foliageBack, t, 65, 67, 5, 3, groundedBase: true, addVines: false);

            // Exit climb root (x = 77) up to Pos 5 plateau (78..108, topY = 6) + right runway (109..116)
            for (int x = 78; x <= 116; x++) FillColumn(x, 6, x == 78 ? "top_left_corner" : null, decorate: x <= 108);
            for (int y = 3; y <= 5; y++) ground.SetTile(new Vector3Int(78, y, 0), t["wall_left"]);
            for (int y = 3; y <= 5; y++) foliageBack.SetTile(new Vector3Int(77, y, 0), t["cliff_root_l"]);
            foliageBack.SetTile(new Vector3Int(77, 6, 0), t["cliff_root_top_l"]);
        }
    }
}
