using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using ProjectRimba.Enemy;
using ProjectRimba.Player;
using ProjectRimba.Systems;
using ProjectRimba.UI;

namespace ProjectRimba.Editor
{
    public static class Stage1_1Builder
    {
        internal const string ArtRoot = "Assets/Project/Art";
        private const string TilesGeneratedDir = ArtRoot + "/Tiles/Generated";
        private const string ScenePath = "Assets/Project/Scenes/Stage_1_1.unity";

        internal static readonly (int col, int row, string name)[] TileCoords =
        {
            (0,0,"top_0"), (1,0,"top_1"), (2,0,"top_2"), (3,0,"top_left_corner"), (4,0,"top_right_corner"),
            (5,0,"deep_earth"), (6,0,"wall_left"), (7,0,"wall_right"), (8,0,"bottom_ceiling"), (9,0,"oneway_branch"),
            (0,1,"slope45_up"), (1,1,"slope45_down"), (2,1,"slope45_fill_up"), (3,1,"slope45_fill_down"),
            (0,2,"slope26_up_low"), (1,2,"slope26_up_high"), (2,2,"slope26_down_high"), (3,2,"slope26_down_low"),
            (0,3,"sawit_thorns"), (1,3,"wood_deck"), (2,3,"sawit_thorns_b"),
        };

        internal static readonly (int col, int row, string name)[] FoliageCoords =
        {
            (0,0,"grass_0"), (1,0,"grass_1"), (2,0,"grass_2"), (3,0,"fern_0"), (4,0,"fern_1"),
            (5,0,"moss_bush_0"), (6,0,"moss_bush_1"), (7,0,"vine_top"), (8,0,"vine_mid"), (9,0,"vine_tip"),
            (0,1,"stilt_post"), (1,1,"stilt_post_base"), (2,1,"stilt_brace_l"), (3,1,"stilt_brace_r"),
            (4,1,"wood_wall_mid"), (5,1,"wood_wall_top"), (6,1,"deck_under_beam"),
            (7,1,"house_bg_wall"), (8,1,"house_bg_window"), (9,1,"wood_stair_plank"),
            (0,2,"cliff_root_l"), (1,2,"cliff_root_r"), (2,2,"cliff_root_top_l"), (3,2,"cliff_root_top_r"),
        };

        [MenuItem("Project Rimba/Build Stage 1-1")]
        public static void BuildStage1_1()
        {
            EnsureDir(TilesGeneratedDir);
            ConfigureSingleSprite(ArtRoot + "/Characters/Hero/orangutan_idle.png", new Vector2(0.5f, 0.5f));
            ConfigureSingleSprite(ArtRoot + "/Characters/Enemies/axe_logger_v1.png", new Vector2(0.5f, 0f));
            ConfigureSingleSprite(ArtRoot + "/Characters/Enemies/axe_logger_v2_charcoal.png", new Vector2(0.5f, 0f));
            ConfigureSingleSprite(ArtRoot + "/Characters/Enemies/axe_logger_v3_bluemud.png", new Vector2(0.5f, 0f));
            ConfigureSingleSprite(ArtRoot + "/Characters/Enemies/torch_logger.png", new Vector2(0.5f, 0f));
            ConfigureSingleSprite(ArtRoot + "/Characters/Enemies/chainsaw_logger.png", new Vector2(0.5f, 0f));
            ConfigureSingleSprite(ArtRoot + "/Characters/Boss/arsonist_boss.png", new Vector2(0.5f, 0f));
            ConfigureSingleSprite(ArtRoot + "/Backgrounds/bg_stage1_plate.png", new Vector2(0.5f, 0.5f));
            ConfigureSingleSprite(ArtRoot + "/Environment/borneo_tree.png", new Vector2(0.5f, 0f));
            ConfigureSingleSprite(ArtRoot + "/Environment/stilt_hut.png", new Vector2(0.5f, 0f));
            ConfigureSingleSprite(ArtRoot + "/Environment/checkpoint_totem.png", new Vector2(0.5f, 0f));
            ConfigureSingleSprite(ArtRoot + "/Environment/checkpoint_flame.png", new Vector2(0.5f, 0.5f));
            ConfigureSingleSprite(ArtRoot + "/Environment/python_cage.png", new Vector2(0.5f, 0f));
            ConfigureSingleSprite(ArtRoot + "/Environment/borneo_python.png", new Vector2(0.5f, 0f));
            ConfigureSingleSprite(ArtRoot + "/Environment/borneo_python_grapple.png", new Vector2(0.5f, 0.5f));
            ConfigureSingleSprite(ArtRoot + "/Characters/Hero/slash_arc.png", new Vector2(0.5f, 0.5f));
            ConfigureSingleSprite(ArtRoot + "/Environment/breakable_door.png", new Vector2(0.5f, 0.5f));
            ConfigureSingleSprite(ArtRoot + "/Environment/breakable_window.png", new Vector2(0.5f, 0.5f));
            ConfigureSingleSprite(ArtRoot + "/Characters/Enemies/axe_projectile.png", new Vector2(0.5f, 0.5f));
            ConfigureSingleSprite(ArtRoot + "/Environment/borneo_tree_v2.png", new Vector2(0.5f, 0f));
            ConfigureSingleSprite(ArtRoot + "/Environment/borneo_tall_tree.png", new Vector2(0.5f, 0f));
            ConfigureSingleSprite(ArtRoot + "/Environment/borneo_tall_tree_abyss.png", new Vector2(0.5f, 0f));
            ConfigureSingleSprite(ArtRoot + "/Environment/borneo_giant_canopy_tree.png", new Vector2(0.5f, 0f));
            ConfigureSingleSprite(ArtRoot + "/Environment/borneo_giant_canopy_tree_abyss.png", new Vector2(0.5f, 0f));

            ConfigureUiAssets();
            RebuildHudCanvasPrefab();

            var whSprites = LoadBatch2HibitSprites();
            var protoSprites = BuildWarehouseProtoSprites();
            foreach (var kv in whSprites) protoSprites[kv.Key] = kv.Value;

            var heroFrames = SliceHeroAnimSheet(ArtRoot + "/Characters/Hero/orangutan_anim_sheet.png");
            var heroController = BuildHeroAnimatorController(heroFrames);
            var axeProjPrefab = BuildStage1AxeProjectilePrefab();
            var loggerAnims = new Dictionary<string, (Sprite idleSprite, AnimatorController controller)>();
            foreach (string variant in new[] { "axe_logger_v1", "axe_logger_v2_charcoal", "axe_logger_v3_bluemud" })
            {
                var mobFrames = SliceMobAnimSheet($"{ArtRoot}/Characters/Enemies/{variant}_anim.png", 19);
                var mobCtrl = BuildAxeLoggerController(variant, mobFrames);
                loggerAnims[variant] = (mobFrames[0], mobCtrl);
            }

            var sprites = SliceAndConfigureGrid16(ArtRoot + "/Tiles/rimba_tileset_16x16.png", TileCoords, 4, true);
            var foliageSprites = SliceAndConfigureGrid16(ArtRoot + "/Tiles/rimba_foliage_16x16.png", FoliageCoords, 3, true);
            foreach (var kv in foliageSprites) sprites[kv.Key] = kv.Value;
            CreateTileAssets(sprites);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var tiles = LoadTileAssets(sprites.Keys);

            int groundLayer = LayerMask.NameToLayer("Ground");
            int playerLayer = LayerMask.NameToLayer("PlayerBody");
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            int grabLayer = LayerMask.NameToLayer("Grabbable");

            // --- Grid & Tilemaps ---
            var gridGo = new GameObject("Stage_Grid");
            var grid = gridGo.AddComponent<Grid>();
            grid.cellSize = Vector3.one;

            var structBackGo = CreateTilemapLayer("Structure_Back_Tilemap", gridGo.transform, 0, -3);
            var structBackTm = structBackGo.GetComponent<Tilemap>();
            var wallBackGo = CreateTilemapLayer("Building_Wall_Tilemap", gridGo.transform, 0, -6);
            var wallBackTm = wallBackGo.GetComponent<Tilemap>();
            wallBackTm.color = new Color(0.72f, 0.68f, 0.64f, 1f);
            var caveBackGo = CreateTilemapLayer("Cave_Back_Tilemap", gridGo.transform, 0, -5);
            var caveBackTm = caveBackGo.GetComponent<Tilemap>();
            caveBackTm.color = new Color(0.34f, 0.30f, 0.32f, 1f);
            var foliageBackGo = CreateTilemapLayer("Foliage_Back_Tilemap", gridGo.transform, 0, -1);
            foliageBackGo.transform.localPosition = new Vector3(0f, -0.0625f, 0f);
            var foliageBackTm = foliageBackGo.GetComponent<Tilemap>();
            var foliageFrontGo = CreateTilemapLayer("Foliage_Front_Tilemap", gridGo.transform, 0, 11);
            foliageFrontGo.transform.localPosition = new Vector3(0f, -0.0625f, 0f);
            var foliageFrontTm = foliageFrontGo.GetComponent<Tilemap>();

            var groundGo = CreateTilemapLayer("Ground_Tilemap", gridGo.transform, groundLayer, 0);
            var groundTm = groundGo.GetComponent<Tilemap>();
            var groundRb = groundGo.AddComponent<Rigidbody2D>();
            groundRb.bodyType = RigidbodyType2D.Static;
            var groundTc = groundGo.AddComponent<TilemapCollider2D>();
            groundTc.compositeOperation = Collider2D.CompositeOperation.Merge;
            var groundCc = groundGo.AddComponent<CompositeCollider2D>();
            groundCc.geometryType = CompositeCollider2D.GeometryType.Polygons;

            var oneWayGo = CreateTilemapLayer("OneWay_Tilemap", gridGo.transform, groundLayer, -1);
            var oneWayTm = oneWayGo.GetComponent<Tilemap>();
            var oneWayRb = oneWayGo.AddComponent<Rigidbody2D>();
            oneWayRb.bodyType = RigidbodyType2D.Static;
            var oneWayTc = oneWayGo.AddComponent<TilemapCollider2D>();
            oneWayTc.compositeOperation = Collider2D.CompositeOperation.Merge;
            var oneWayCc = oneWayGo.AddComponent<CompositeCollider2D>();
            oneWayCc.usedByEffector = true;
            var pe = oneWayGo.AddComponent<PlatformEffector2D>();
            pe.useOneWay = true;
            pe.surfaceArc = 160f;

            PaintStageGeometry(groundTm, oneWayTm, structBackTm, wallBackTm, caveBackTm, foliageBackTm, foliageFrontTm, tiles);
            foreach (var tm in new[] { groundTm, oneWayTm, structBackTm, wallBackTm, caveBackTm, foliageBackTm, foliageFrontTm })
            {
                tm.CompressBounds();
                tm.RefreshAllTiles();
                EditorUtility.SetDirty(tm);
            }
            SyncTilemapCollider(groundTc, groundCc, useEffector: false);
            SyncTilemapCollider(oneWayTc, oneWayCc, useEffector: true);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"[Stage1_1Builder] Tiles painted: ground={groundTm.GetUsedTilesCount()} (ccPaths={groundCc.pathCount}), oneWay={oneWayTm.GetUsedTilesCount()} (ccPaths={oneWayCc.pathCount}), struct={structBackTm.GetUsedTilesCount()}, foliageB={foliageBackTm.GetUsedTilesCount()}, foliageF={foliageFrontTm.GetUsedTilesCount()}");

            // --- Camera + Looping Parallax Background ---
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.position = new Vector3(15f, 5f, -10f);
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
            camFollow.SetBounds(15f, 419f, 3.5f, 30f);

            var bgSprite = LoadSprite(ArtRoot + "/Backgrounds/bg_stage1_plate.png");
            for (int i = -1; i <= 1; i++)
            {
                var bgTile = new GameObject($"BG_Plate_{i + 1}");
                bgTile.transform.SetParent(camGo.transform, false);
                bgTile.transform.localPosition = new Vector3(i * 30f, 0f, 12f);
                var sr = bgTile.AddComponent<SpriteRenderer>();
                sr.sprite = bgSprite;
                sr.sortingOrder = -20;
            }

            // --- Player ---
            var heroGo = BuildPlayer(playerLayer, groundLayer, enemyLayer, grabLayer, heroFrames[0], heroController);
            heroGo.transform.position = new Vector3(4.5f, 2.2f, 0f);
            camFollow.SetTarget(heroGo.transform);

            // --- Climbable Borneo Trees, Cliff Roots & Grapple Branches ---
            var treeSprite = LoadSprite(ArtRoot + "/Environment/borneo_tree.png");
            var treeV2Sprite = LoadSprite(ArtRoot + "/Environment/borneo_tree_v2.png");
            var treeV2Branch = new Vector3(-2.681f, 7.336f, 0f);
            PlaceTree("Tree_ZonaA_27", new Vector3(27.0f, 5f, 0f), treeSprite, grabLayer, withBranch: true, flipX: true);
            PlaceTree("Tree_ZonaA_61", new Vector3(61.5f, 3f, 0f), treeSprite, grabLayer, withBranch: true, flipX: true);
            PlaceTree("Tree_PostWH_157", new Vector3(157.0f, 1f, 0f), treeV2Sprite, grabLayer, withBranch: true, treeV2Branch, trunkOffsetX: 0f, flipX: true);
            PlaceTree("Tree_ZonaC_180", new Vector3(180.0f, 3f, 0f), treeSprite, grabLayer, withBranch: true, flipX: true);
            PlaceTree("Tree_ZonaC_216", new Vector3(216.5f, 3f, 0f), treeSprite, grabLayer, withBranch: true, flipX: true);
            PlaceTree("Tree_C6_Launch", new Vector3(342.0f, 4f, 0f), treeSprite, grabLayer, withBranch: true, flipX: true);
            PlaceTree("Tree_SummitArena_Grapple", new Vector3(416.5f, 15f, 0f), treeV2Sprite, grabLayer, withBranch: true, treeV2Branch, trunkOffsetX: 0f);
            PlaceTree("Tree_ZonaC_End", new Vector3(427.5f, 15f, 0f), treeV2Sprite, grabLayer, withBranch: false, treeV2Branch, trunkOffsetX: 0f);

            PlaceClimbableCliffRoots("CliffRoot_ZonaA_Left", new Vector2(21.55f, 3.6f), new Vector2(1.1f, 5.2f), 1);
            PlaceClimbableCliffRoots("CliffRoot_ZonaA_Right", new Vector2(38.45f, 3.6f), new Vector2(1.1f, 5.2f), -1);
            PlaceClimbableCliffRoots("CliffRoot_ZonaA_Camp", new Vector2(47.55f, 2.1f), new Vector2(1.1f, 4.2f), 1);
            PlaceClimbableCliffRoots("CliffRoot_ZonaC_Mid", new Vector2(229.55f, 1.8f), new Vector2(1.1f, 4.8f), 1);
            PlaceClimbableCliffRoots("CliffRoot_ZonaC_End", new Vector2(241.55f, 2.85f), new Vector2(1.1f, 6.7f), 1);
            PlaceClimbableCliffRoots("CliffRoot_C6_Entry", new Vector2(311.55f, 2.35f), new Vector2(1.1f, 5.7f), 1);
            PlaceClimbableCliffRoots("CliffRoot_C6_SummitApproach", new Vector2(368.55f, 2.85f), new Vector2(1.1f, 6.7f), 1);
            PlaceClimbableCliffRoots("CliffRoot_S1_CaveChimney", new Vector2(386.55f, 10.6f), new Vector2(1.1f, 11.2f), 1);

            // --- Open-Truss Warehouse Grapple Rafters + Warm Lamp Accents & Sawmill Decor ---
            PlaceWarehouseRafterGrapple("Grapple_Rafter_B1_Left", new Vector3(83.5f, 7.0f, 0f), grabLayer, protoSprites, lampOffset: new Vector3(-1.3f, 5.5f, 0f), roofY: 14.0f);
            PlaceWarehouseRafterGrapple("Grapple_Rafter_B1_Right", new Vector3(91.5f, 7.0f, 0f), grabLayer, protoSprites, lampOffset: new Vector3(1.5f, 5.5f, 0f), roofY: 14.0f);
            PlaceWarehouseRafterGrapple("Grapple_Rafter_B2_Saw", new Vector3(107.5f, 7.0f, 0f), grabLayer, protoSprites, lampOffset: new Vector3(2.2f, 5.5f, 0f), roofY: 14.0f);
            PlaceWarehouseRafterGrapple("Grapple_Rafter_B3_Right", new Vector3(124.5f, 7.2f, 0f), grabLayer, protoSprites, lampOffset: Vector3.zero, roofY: 14.0f);
            PlaceWarehouseDecor(protoSprites);

            // --- Tall & Giant Scenery Borneo Trees Replacing Floating Sky Grapple Points ---
            var tallTreeSprite = LoadSprite(ArtRoot + "/Environment/borneo_tall_tree.png");
            var tallTreeAbyssSprite = LoadSprite(ArtRoot + "/Environment/borneo_tall_tree_abyss.png");
            var giantTreeAbyssSprite = LoadSprite(ArtRoot + "/Environment/borneo_giant_canopy_tree_abyss.png");
            PlaceGiantCanopyTree("Tree_Tall_WH_Exit", new Vector3(140.5f, 1.86f, 0f), tallTreeSprite, grabLayer, sortingOrder: -3, flipX: true,
                new[] { new Vector3(-2.65f, 11.305f, 0f) });
            PlaceGiantCanopyTree("Tree_Tall_Chasm1", new Vector3(166.35f, -12.1f, 0f), tallTreeAbyssSprite, grabLayer, sortingOrder: -4, flipX: true,
                new[] { new Vector3(-2.65f, 21.305f, 0f) });
            PlaceGiantCanopyTree("Tree_Tall_C5_Bridge", new Vector3(302.8f, -12.1f, 0f), tallTreeAbyssSprite, grabLayer, sortingOrder: -4, flipX: true,
                new[] { new Vector3(-2.65f, 21.305f, 0f) });
            PlaceGiantCanopyTree("Tree_Giant_C6_Gorge", new Vector3(358.0f, -12.1f, 0f), giantTreeAbyssSprite, grabLayer, sortingOrder: -4, flipX: false,
                new[]
                {
                    new Vector3(-4.372f, 20.183f, 0f),
                    new Vector3(1.275f, 21.367f, 0f),
                    new Vector3(4.434f, 20.308f, 0f),
                });
            PlaceGiantCanopyTree("Tree_Giant_Chasm2", new Vector3(231.5f, -12.1f, 0f), giantTreeAbyssSprite, grabLayer, sortingOrder: -4, flipX: false,
                new[]
                {
                    new Vector3(-4.372f, 20.183f, 0f),
                    new Vector3(1.275f, 21.367f, 0f),
                    new Vector3(4.434f, 20.308f, 0f),
                });

            // --- Sawit Thorns Hazards (pogoable on Default layer, 2 jagged variants) ---
            Sprite thornA = sprites["sawit_thorns"];
            Sprite thornB = sprites["sawit_thorns_b"];
            PlaceThornCluster("Thorns_ZonaA_Intro", 14, 15, 2f, thornA, thornB);
            PlaceThornCluster("Thorns_ZonaA_SafePogo", 41, 44, 0f, thornA, thornB);
            PlaceThornCluster("Thorns_ZonaC_CraneTrench", 190, 195, 1f, thornA, thornB);
            PlaceThornCluster("Thorns_S1_Cave", 375, 377, 4f, thornA, thornB);

            // --- Indonesian Stilt Logger Huts (native 160x104 human-proportioned side-view) ---
            var hutSprite = LoadSprite(ArtRoot + "/Environment/stilt_hut.png");
            PlaceStiltHut("StiltHut_ZonaA_52", new Vector3(54.0f, 2.92f, 0f), hutSprite, groundLayer, flipX: false, scale: 1.0f, roofOffsetY: 5.70f, roofWidth: 8.6f);
            PlaceStiltHut("StiltHut_ZonaC_151", new Vector3(153.0f, 0.92f, 0f), hutSprite, groundLayer, flipX: true, scale: 1.0f, roofOffsetY: 5.70f, roofWidth: 8.6f);
            PlaceStiltHut("StiltHut_ZonaC_251", new Vector3(251.5f, 4.92f, 0f), hutSprite, groundLayer, flipX: false, scale: 1.0f, roofOffsetY: 5.70f, roofWidth: 8.6f);

            // --- Jungle Storytelling Floor Props & Breakable Resource Crates ---
            PlaceForestFloorProps(protoSprites);
            PlaceBreakableCrate("Crate_ZonaA_HutRoof", new Vector3(54.0f, 8.80f, 0f), protoSprites["prop_logger_crate"], enemyLayer, adrenaline: 35f, heal: true);
            PlaceBreakableCrate("Crate_WH_Approach", new Vector3(74.0f, 1.94f, 0f), protoSprites["prop_logger_crate"], enemyLayer, adrenaline: 40f, heal: true);
            PlaceBreakableCrate("Crate_WH_B3_1F_Stash", new Vector3(136.0f, 1.94f, 0f), protoSprites["prop_logger_crate"], enemyLayer, adrenaline: 50f, heal: true);
            PlaceBreakableCrate("Crate_Outside_Exit", new Vector3(140.5f, 1.94f, 0f), protoSprites["prop_logger_crate"], enemyLayer, adrenaline: 35f, heal: false);
            PlaceBreakableCrate("Crate_ZonaC_Watchtower", new Vector3(197.0f, 1.94f, 0f), protoSprites["prop_logger_crate"], enemyLayer, adrenaline: 35f, heal: true);
            PlaceBreakableCrate("Crate_C5_HutRoof", new Vector3(251.5f, 10.80f, 0f), protoSprites["prop_logger_crate"], enemyLayer, adrenaline: 45f, heal: true);
            PlaceBreakableCrate("Crate_C6_Lower", new Vector3(314.5f, 3.94f, 0f), protoSprites["prop_logger_crate"], enemyLayer, adrenaline: 30f, heal: false);
            PlaceBreakableCrate("Crate_C6_HighStash", new Vector3(320.0f, 7.82f, 0f), protoSprites["prop_logger_crate"], enemyLayer, adrenaline: 45f, heal: true);
            PlaceBreakableCrate("Crate_S1_HillSummit", new Vector3(380.5f, 14.94f, 0f), protoSprites["prop_logger_crate"], enemyLayer, adrenaline: 45f, heal: true);
            PlaceBreakableCrate("Crate_PreSummit", new Vector3(384.8f, 4.94f, 0f), protoSprites["prop_logger_crate"], enemyLayer, adrenaline: 60f, heal: true);

            // --- Checkpoint Totems ---
            PlaceCheckpointTotem("Checkpoint_WH_Entry", new Vector3(72.0f, 1.94f, 0f), protoSprites);
            PlaceCheckpointTotem("Checkpoint_ZonaC", new Vector3(145.5f, 1.94f, 0f), protoSprites);
            PlaceCheckpointTotem("Checkpoint_ZonaC_Mid", new Vector3(245.5f, 4.94f, 0f), protoSprites);
            PlaceCheckpointTotem("Checkpoint_Summit_Gate", new Vector3(391.8f, 14.94f, 0f), protoSprites);

            // --- Warehouse Doors, Charge-Roll Logs, Pogo Buzzsaws & Drop-Log Cranes ---
            PlaceBreakableBarrier("Breakable_Door_1F", new Vector3(76.5f, 3.5f, 0f), LoadSprite(ArtRoot + "/Environment/breakable_door.png"),
                enemyLayer, groundLayer, maxHp: 50f, breakOnDash: false, new Vector2(1.3f, 3.0f), new Vector2(0.85f, 3.0f));
            PlaceBreakableBarrier("Breakable_Partition_B1B2", new Vector3(98.5f, 3.5f, 0f), protoSprites["breakable_partition"],
                enemyLayer, groundLayer, maxHp: 50f, breakOnDash: false, new Vector2(1.4f, 3.0f), new Vector2(0.85f, 3.0f));

            PlacePushableLogBarrier("PushLog_WH_B1", new Vector3(96.2f, 3.0f, 0f), protoSprites["proto_roll_log"],
                enemyLayer, groundLayer, allowMeleeHits: true, rollDir: 1, maxRollDistance: 8.2f, dropOnEdge: false);
            PlacePushableLogBarrier("PushLog_WH_Exit2F", new Vector3(136.0f, 10.0f, 0f), protoSprites["proto_roll_log"],
                enemyLayer, groundLayer, allowMeleeHits: true, rollDir: 1, maxRollDistance: 14f, dropOnEdge: true);
            PlacePushableLogBarrier("PushLog_ZonaC_Tower", new Vector3(209.2f, 6.875f, 0f), protoSprites["proto_roll_log"],
                enemyLayer, groundLayer, allowMeleeHits: true, rollDir: 1, maxRollDistance: 11f, dropOnEdge: true);
            PlacePushableLogBarrier("PushLog_C6_Upper", new Vector3(333.5f, 8.875f, 0f), protoSprites["proto_roll_log"],
                enemyLayer, groundLayer, allowMeleeHits: true, rollDir: -1, maxRollDistance: 14f, dropOnEdge: true);
            PlacePushableLogBarrier("PushLog_Summit", new Vector3(397.5f, 16.0f, 0f), protoSprites["proto_roll_log"],
                enemyLayer, groundLayer, allowMeleeHits: true, rollDir: 1, maxRollDistance: 16f, dropOnEdge: false);

            PlaceTrackBuzzsaw("Buzzsaw_WH_B2", new Vector3(107.5f, 2.55f, 0f), new Vector2(-2.2f, 0f), new Vector2(2.2f, 0f), 3.8f, protoSprites);
            PlaceTrackBuzzsaw("Buzzsaw_WH_B3", new Vector3(124.5f, 2.55f, 0f), new Vector2(-2.5f, 0f), new Vector2(2.5f, 0f), 4.0f, protoSprites);
            PlaceTrackBuzzsaw("Buzzsaw_ZonaC_Outpost", new Vector3(205.5f, 3.55f, 0f), new Vector2(-2.8f, 0f), new Vector2(2.8f, 0f), 4.2f, protoSprites);
            PlaceTrackBuzzsaw("Buzzsaw_C6_Left", new Vector3(321.5f, 4.55f, 0f), new Vector2(-2.5f, 0f), new Vector2(2.5f, 0f), 4.0f, protoSprites);
            PlaceTrackBuzzsaw("Buzzsaw_C6_Right", new Vector3(336.0f, 4.55f, 0f), new Vector2(-2.5f, 0f), new Vector2(2.5f, 0f), 4.2f, protoSprites);

            PlaceDropLogCrane("Crane_WH_B2", knotWorldPos: new Vector3(116.8f, 7.6f, 0f), bundleWorldPos: new Vector3(116.8f, 9.4f, 0f),
                roofY: 14.0f, bundleWidth: 3.2f, useTargetLandingY: false, targetLandingY: 2.5f, enemyLayer, groundLayer, protoSprites);
            PlaceDropLogCrane("Crane_ZonaC_Bridge", knotWorldPos: new Vector3(189.2f, 4.6f, 0f), bundleWorldPos: new Vector3(193.0f, 6.4f, 0f),
                roofY: 10.2f, bundleWidth: 5.6f, useTargetLandingY: true, targetLandingY: 2.6f, enemyLayer, groundLayer, protoSprites);
            PlaceDropLogCrane("Crane_Summit_Ambush", knotWorldPos: new Vector3(408.5f, 19.6f, 0f), bundleWorldPos: new Vector3(408.5f, 21.4f, 0f),
                roofY: 25.2f, bundleWidth: 3.6f, useTargetLandingY: false, targetLandingY: 15.5f, enemyLayer, groundLayer, protoSprites);

            // --- Crumbling Timber Bridge & Weathered Pilings ---
            Sprite plankSprite = tiles["wood_stair_plank"].sprite;
            PlaceCrumblingPlatform("Crumble_C5_1", new Vector3(266.0f, 4.79f, 0f), 3, plankSprite, groundLayer);
            PlaceCrumblingPlatform("Crumble_C5_2", new Vector3(271.5f, 5.79f, 0f), 3, plankSprite, groundLayer);
            PlaceCrumblingPlatform("Crumble_C5_3", new Vector3(275.5f, 4.79f, 0f), 2, plankSprite, groundLayer);
            PlaceCrumblingPlatform("Crumble_C5_4", new Vector3(290.5f, 4.79f, 0f), 3, plankSprite, groundLayer);
            PlaceCrumblingPlatform("Crumble_C5_5", new Vector3(296.0f, 5.79f, 0f), 3, plankSprite, groundLayer);

            // --- Pitfalls & Chasm Abyss Shadows ---
            PlacePitfall("Pitfall_ZonaC_Chasm1", new Vector3(169.0f, -5f, 0f), new Vector2(14f, 3f));
            PlacePitfall("Pitfall_ZonaC_Chasm2", new Vector3(231.0f, -5f, 0f), new Vector2(22f, 3f));
            PlacePitfall("Pitfall_C5_Bridge", new Vector3(287.0f, -5f, 0f), new Vector2(49f, 3f));
            PlacePitfall("Pitfall_C6_Gorge", new Vector3(358.0f, -5f, 0f), new Vector2(23f, 3f));
            PlaceChasmAbyssShadow("ChasmShadow_ZonaC_1", 163, 175, 1.8f, -15f, protoSprites["proto_chasm_shadow"]);
            PlaceChasmAbyssShadow("ChasmShadow_ZonaC_2", 221, 241, 3.2f, -15f, protoSprites["proto_chasm_shadow"]);
            PlaceChasmAbyssShadow("ChasmShadow_C5_Bridge", 263, 311, 3.2f, -15f, protoSprites["proto_chasm_shadow"]);
            PlaceChasmAbyssShadow("ChasmShadow_C6_Gorge", 347, 368, 3.2f, -15f, protoSprites["proto_chasm_shadow"]);

            // --- Python Cage & Borneo Python (2F Mezzanine Office inside Warehouse at x=130.0, y=9) ---
            PlacePythonCage(new Vector3(130.0f, 9f, 0f), enemyLayer);

            // --- Enemies (14 AxeLoggers: spacious patrol lanes or calm stationary tactical sentries) ---
            var plateauLogger = PlaceAxeLogger("AxeLogger_ZonaA_Plateau", new Vector3(33.5f, 5f, 0f), "axe_logger_v1", loggerAnims["axe_logger_v1"], enemyLayer, heroGo.transform, axeProjPrefab, 2.5f);
            AttachEnemyIntroTutorial(plateauLogger, heroGo.transform);
            var campLogger = PlaceAxeLogger("AxeLogger_ZonaA_Camp", new Vector3(57.5f, 3f, 0f), "axe_logger_v2_charcoal", loggerAnims["axe_logger_v2_charcoal"], enemyLayer, heroGo.transform, axeProjPrefab, 2.0f);
            AttachEnemyIntroTutorial(campLogger, heroGo.transform);

            PlaceAxeLogger("AxeLogger_WH_Approach", new Vector3(70.0f, 2f, 0f), "axe_logger_v3_bluemud", loggerAnims["axe_logger_v3_bluemud"], enemyLayer, heroGo.transform, axeProjPrefab, 2.0f);
            PlaceAxeLogger("AxeLogger_WH_Approach_B", new Vector3(75.0f, 2f, 0f), "axe_logger_v1", loggerAnims["axe_logger_v1"], enemyLayer, heroGo.transform, axeProjPrefab, 2.0f);
            PlaceAxeLogger("AxeLogger_WH_B1_Pit", new Vector3(86.0f, 1f, 0f), "axe_logger_v1", loggerAnims["axe_logger_v1"], enemyLayer, heroGo.transform, axeProjPrefab, 2.0f);
            PlaceAxeLogger("AxeLogger_WH_B1_Right", new Vector3(93.1f, 2f, 0f), "axe_logger_v2_charcoal", loggerAnims["axe_logger_v2_charcoal"], enemyLayer, heroGo.transform, axeProjPrefab, 1.6f);
            PlaceAxeLogger("AxeLogger_WH_B2_Entry", new Vector3(102.0f, 2f, 0f), "axe_logger_v1", loggerAnims["axe_logger_v1"], enemyLayer, heroGo.transform, axeProjPrefab, 0f);
            PlaceAxeLogger("AxeLogger_WH_B2_Mid", new Vector3(109.5f, 2f, 0f), "axe_logger_v2_charcoal", loggerAnims["axe_logger_v2_charcoal"], enemyLayer, heroGo.transform, axeProjPrefab, 2.0f);
            PlaceAxeLogger("AxeLogger_WH_B2_Guard", new Vector3(116.8f, 2f, 0f), "axe_logger_v3_bluemud", loggerAnims["axe_logger_v3_bluemud"], enemyLayer, heroGo.transform, axeProjPrefab, 0f);
            PlaceAxeLogger("AxeLogger_WH_B3_Lower", new Vector3(133.0f, 2f, 0f), "axe_logger_v2_charcoal", loggerAnims["axe_logger_v2_charcoal"], enemyLayer, heroGo.transform, axeProjPrefab, 2.0f);
            PlaceAxeLogger("AxeLogger_WH_B3_Right", new Vector3(128.0f, 2f, 0f), "axe_logger_v1", loggerAnims["axe_logger_v1"], enemyLayer, heroGo.transform, axeProjPrefab, 1.8f);
            PlaceAxeLogger("AxeLogger_WH_2F_Guard", new Vector3(124.0f, 9f, 0f), "axe_logger_v1", loggerAnims["axe_logger_v1"], enemyLayer, heroGo.transform, axeProjPrefab, 2.2f);
            PlaceAxeLogger("AxeLogger_Outside_Exit", new Vector3(143.5f, 2f, 0f), "axe_logger_v3_bluemud", loggerAnims["axe_logger_v3_bluemud"], enemyLayer, heroGo.transform, axeProjPrefab, 0f);
            PlaceAxeLogger("AxeLogger_ZonaC_Island1", new Vector3(185.5f, 3f, 0f), "axe_logger_v2_charcoal", loggerAnims["axe_logger_v2_charcoal"], enemyLayer, heroGo.transform, axeProjPrefab, 2.2f);
            PlaceAxeLogger("AxeLogger_ZonaC_Island1_B", new Vector3(189.0f, 3f, 0f), "axe_logger_v1", loggerAnims["axe_logger_v1"], enemyLayer, heroGo.transform, axeProjPrefab, 1.8f);
            PlaceAxeLogger("AxeLogger_ZonaC_TowerHigh", new Vector3(205.0f, 5.875f, 0f), "axe_logger_v3_bluemud", loggerAnims["axe_logger_v3_bluemud"], enemyLayer, heroGo.transform, axeProjPrefab, 1.8f);
            PlaceAxeLogger("AxeLogger_ZonaC_TowerLow", new Vector3(213.5f, 3f, 0f), "axe_logger_v1", loggerAnims["axe_logger_v1"], enemyLayer, heroGo.transform, axeProjPrefab, 0f);
            PlaceAxeLogger("AxeLogger_C5_Guard", new Vector3(258.5f, 5f, 0f), "axe_logger_v1", loggerAnims["axe_logger_v1"], enemyLayer, heroGo.transform, axeProjPrefab, 1.6f);
            PlaceAxeLogger("AxeLogger_C5_BridgeSniper", new Vector3(282.5f, 5f, 0f), "axe_logger_v3_bluemud", loggerAnims["axe_logger_v3_bluemud"], enemyLayer, heroGo.transform, axeProjPrefab, 1.8f);
            PlaceAxeLogger("AxeLogger_C6_Mid", new Vector3(328.5f, 4f, 0f), "axe_logger_v2_charcoal", loggerAnims["axe_logger_v2_charcoal"], enemyLayer, heroGo.transform, axeProjPrefab, 2.0f);
            PlaceAxeLogger("AxeLogger_C6_Mid_B", new Vector3(333.5f, 4f, 0f), "axe_logger_v1", loggerAnims["axe_logger_v1"], enemyLayer, heroGo.transform, axeProjPrefab, 2.0f);
            PlaceAxeLogger("AxeLogger_C6_Upper", new Vector3(326.0f, 7.875f, 0f), "axe_logger_v3_bluemud", loggerAnims["axe_logger_v3_bluemud"], enemyLayer, heroGo.transform, axeProjPrefab, 2.2f);
            PlaceAxeLogger("AxeLogger_C6_Exit", new Vector3(344.0f, 4f, 0f), "axe_logger_v1", loggerAnims["axe_logger_v1"], enemyLayer, heroGo.transform, axeProjPrefab, 0f);
            PlaceAxeLogger("AxeLogger_C6_Gatekeeper", new Vector3(381.0f, 5f, 0f), "axe_logger_v2_charcoal", loggerAnims["axe_logger_v2_charcoal"], enemyLayer, heroGo.transform, axeProjPrefab, 1.8f);

            var summitW1A = PlaceAxeLogger("AxeLogger_Summit_W1_A", new Vector3(403.0f, 15f, 0f), "axe_logger_v2_charcoal", loggerAnims["axe_logger_v2_charcoal"], enemyLayer, heroGo.transform, axeProjPrefab, 2.0f);
            var summitW1B = PlaceAxeLogger("AxeLogger_Summit_W1_B", new Vector3(410.5f, 15f, 0f), "axe_logger_v1", loggerAnims["axe_logger_v1"], enemyLayer, heroGo.transform, axeProjPrefab, 1.8f);
            var summitW2A = PlaceAxeLogger("AxeLogger_Summit_W2_A", new Vector3(401.5f, 15f, 0f), "axe_logger_v3_bluemud", loggerAnims["axe_logger_v3_bluemud"], enemyLayer, heroGo.transform, axeProjPrefab, 2.0f);
            var summitW2B = PlaceAxeLogger("AxeLogger_Summit_W2_B", new Vector3(412.5f, 15f, 0f), "axe_logger_v2_charcoal", loggerAnims["axe_logger_v2_charcoal"], enemyLayer, heroGo.transform, axeProjPrefab, 1.8f);
            var summitW2C = PlaceAxeLogger("AxeLogger_Summit_W2_C", new Vector3(407.0f, 15f, 0f), "axe_logger_v1", loggerAnims["axe_logger_v1"], enemyLayer, heroGo.transform, axeProjPrefab, 2.0f);

            PlaceSummitAmbushArena(
                new[] { summitW1A.GetComponent<AxeLumberjack>(), summitW1B.GetComponent<AxeLumberjack>() },
                new[] { summitW2A.GetComponent<AxeLumberjack>(), summitW2B.GetComponent<AxeLumberjack>(), summitW2C.GetComponent<AxeLumberjack>() },
                groundLayer, protoSprites);

            // --- Goal Zone & HUD / StageFlow ---
            var goalGo = new GameObject("Goal_Zone");
            goalGo.transform.position = new Vector3(430.5f, 16.5f, 0f);
            var goalCol = goalGo.AddComponent<BoxCollider2D>();
            goalCol.isTrigger = true;
            goalCol.size = new Vector2(3f, 5f);
            var goalZone = goalGo.AddComponent<GoalZone>();

            var tutUi = WireHudAndFlow(heroGo, goalZone, nextSceneName: "Stage_1_2", nextButtonLabel: "NEXT: STAGE 1-2");
            PlaceMapBoundaries(0.0f, 434.0f, groundLayer);

            // --- Stage 1 Tutorial Trigger Prompts (Translucent Card + World Highlight + Upper-Center Reminder) ---
            Color goldHl = new Color(1f, 0.847f, 0.459f, 1f);
            Color hazardHl = new Color(1f, 0.42f, 0.35f, 1f);
            Color mossHl = new Color(0.635f, 0.800f, 0.447f, 1f);

            PlaceTutorialZone("Tut_01a_Move", "TUTORIAL - BERGERAK", true,
                new Vector2(6.0f, 3.0f), new Vector2(4.5f, 5f),
                "A / D", "Gunakan [A] dan [D] untuk bergerak ke kiri dan kanan.",
                tutUi);
            PlaceTutorialZone("Tut_01b_Jump", "TUTORIAL - LOMPAT", true,
                new Vector2(11.5f, 3.0f), new Vector2(4.5f, 5f),
                "SPACE", "Tekan [SPACE] untuk melompat melewati duri. Tahan lebih lama agar lompatan lebih tinggi!",
                tutUi, useHighlight: true, highlightPos: new Vector2(15.0f, 2.5f), highlightSize: new Vector2(2.4f, 1.4f), highlightColor: hazardHl);
            PlaceTutorialZone("Tut_02_ClimbCliff", "TUTORIAL - PANJAT AKAR TEBING", true,
                new Vector2(19.5f, 3.5f), new Vector2(5f, 6f),
                "TAHAN W", "Dekati akar tebing dan tahan [W] untuk memanjat naik!",
                tutUi, useFocus: true, focusPoint: new Vector2(22.5f, 4.2f), focusOrtho: 6.5f,
                useHighlight: true, highlightPos: new Vector2(21.5f, 3.0f), highlightSize: new Vector2(2.0f, 4.8f), highlightColor: goldHl);
            PlaceTutorialZone("Tut_02b_Attack", "TUTORIAL - SERANG MUSUH", true,
                new Vector2(28.5f, 6.0f), new Vector2(5f, 6f),
                "KLIK KIRI", "Tekan [Klik Kiri] untuk menyerang penebang di depanmu!",
                tutUi, useFocus: true, focusPoint: new Vector2(32.5f, 6.2f), focusOrtho: 6.8f,
                useHighlight: true, highlightPos: new Vector2(33.5f, 6.6f), highlightSize: new Vector2(2.4f, 3.2f), highlightColor: goldHl,
                highlightTarget: plateauLogger.transform, highlightTargetOffset: new Vector2(0f, 1.6f));
            PlaceTutorialZone("Tut_03_AttackPogo", "TUTORIAL - POGO ATTACK", true,
                new Vector2(40.5f, 3.5f), new Vector2(6f, 6f),
                "KLIK KIRI (DI UDARA)", "Saat jatuh di atas duri sawit, tekan [Klik Kiri] untuk melenting ke atas!",
                tutUi, useFocus: true, focusPoint: new Vector2(42.5f, 2.0f), focusOrtho: 6.8f,
                useHighlight: true, highlightPos: new Vector2(43.0f, 0.5f), highlightSize: new Vector2(4.4f, 1.4f), highlightColor: hazardHl);
            PlaceTutorialZone("Tut_04a_Heal", "TUTORIAL - HEAL (PULIHKAN HP)", true,
                new Vector2(53.5f, 4.5f), new Vector2(5f, 6f),
                "TAHAN E", "Jika HP berkurang dan bar adrenalin cukup, tahan [E] untuk memulihkan HP!",
                tutUi);
            PlaceTutorialZone("Tut_04b_Grapple", "TUTORIAL - AYUNAN DAHAN", true,
                new Vector2(61.0f, 4.5f), new Vector2(6f, 8f),
                "TAHAN KLIK KANAN", "Arahkan kursor ke dahan pohon, lalu tahan [Klik Kanan] untuk berayun!",
                tutUi, useFocus: true, focusPoint: new Vector2(63.35f, 9.2f), focusOrtho: 7.6f,
                useHighlight: true, highlightPos: new Vector2(63.35f, 11.95f), highlightSize: new Vector2(2.4f, 2.2f), highlightColor: mossHl);
            PlaceTutorialZone("Tut_05_BreakWarehouseDoor", "GUDANG PEMBALAKAN", false,
                new Vector2(73.5f, 4.5f), new Vector2(5f, 6f),
                "KLIK KIRI", "Dobrak pintu gudang kayu di depan dengan seranganmu!",
                tutUi, useFocus: true, focusPoint: new Vector2(77.5f, 4.5f), focusOrtho: 6.8f);
            PlaceTutorialZone("Tut_06_RafterGrapple", "JALUR ATAP GUDANG", false,
                new Vector2(86.0f, 4.5f), new Vector2(9f, 6f),
                "TAHAN KLIK KANAN", "Ayun ke balok atap untuk melintas di atas penjaga!",
                tutUi, useFocus: true, focusPoint: new Vector2(87.5f, 5.8f), focusOrtho: 7.6f);
            PlaceTutorialZone("Tut_07_DashRollLog", "TUTORIAL - SERUDUK KAYU", true,
                new Vector2(94.5f, 3.5f), new Vector2(5f, 5f),
                "SHIFT", "Di tanah, tekan [Shift] untuk seruduk gelondongan kayu!",
                tutUi, useFocus: true, focusPoint: new Vector2(97.5f, 4.0f), focusOrtho: 6.6f,
                useHighlight: true, highlightPos: new Vector2(96.2f, 3.0f), highlightSize: new Vector2(2.6f, 2.4f), highlightColor: goldHl);
            PlaceTutorialZone("Tut_08a_SawPogo", "TUTORIAL - POGO GERGAJI", true,
                new Vector2(104.5f, 4.5f), new Vector2(5f, 6f),
                "KLIK KIRI (DI UDARA)", "Saat jatuh di atas bilah gergaji, tekan [Klik Kiri] untuk melenting aman!",
                tutUi, useFocus: true, focusPoint: new Vector2(107.5f, 4.2f), focusOrtho: 7.2f,
                useHighlight: true, highlightPos: new Vector2(107.5f, 2.6f), highlightSize: new Vector2(5.4f, 1.6f), highlightColor: hazardHl);
            PlaceTutorialZone("Tut_08b_CutCrane", "TUTORIAL - POTONG KATROL", true,
                new Vector2(113.0f, 4.5f), new Vector2(5f, 7f),
                "KLIK KIRI", "Lompat dan tebas simpul tali katrol di atas untuk menjatuhkan kayu!",
                tutUi, useFocus: true, focusPoint: new Vector2(116.8f, 7.6f), focusOrtho: 7.4f,
                useHighlight: true, highlightPos: new Vector2(116.8f, 7.6f), highlightSize: new Vector2(2.2f, 2.2f), highlightColor: goldHl);
            PlaceTutorialZone("Tut_09_RescueExitLog", "TUTORIAL - BEBASKAN PITON", true,
                new Vector2(129.0f, 10.2f), new Vector2(14f, 5f),
                "KLIK KIRI", "Hancurkan sangkar untuk membebaskan Ular Piton Kalimantan!",
                tutUi, useFocus: true, focusPoint: new Vector2(130.0f, 10.0f), focusOrtho: 6.8f,
                afterPyBadge: "SHIFT",
                afterPyMsg: "Seruduk gelondongan kayu di depan untuk membuka jalan keluar gudang!",
                useAfterPyFocus: true, afterPyFocusPoint: new Vector2(137.5f, 10.5f), afterPyOrtho: 7.8f,
                useHighlight: true, highlightPos: new Vector2(130.0f, 10.5f), highlightSize: new Vector2(3.6f, 3.4f), highlightColor: mossHl);
            PlaceTutorialZone("Tut_10_ZonaCPython", "TUTORIAL - PYTHON WHIP GRAPPLE", true,
                new Vector2(158.0f, 4.5f), new Vector2(7f, 6f),
                "TAHAN KLIK KANAN", "Jangkauan ayunan Piton lebih jauh! Tahan [Klik Kanan] ke dahan di atas jurang.",
                tutUi, useFocus: true, focusPoint: new Vector2(169.0f, 6.0f), focusOrtho: 9.4f,
                useHighlight: true, highlightPos: new Vector2(169.0f, 9.2f), highlightSize: new Vector2(2.8f, 2.4f), highlightColor: mossHl);
            PlaceTutorialZone("Tut_11_CrumblingBridge", "AWAS JEMBATAN RAPUH!", true,
                new Vector2(260.0f, 6.5f), new Vector2(6f, 6f),
                "TERUS BERLARI", "Papan kayu tua bergetar dan runtuh saat diinjak — jangan berhenti di atasnya!",
                tutUi,
                useHighlight: true, highlightPos: new Vector2(266.0f, 4.8f), highlightSize: new Vector2(3.4f, 1.2f), highlightColor: goldHl);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Stage1_1Builder] Built and saved Stage_1_1.unity successfully.");
        }

        private static void PaintStageGeometry(Tilemap ground, Tilemap oneWay, Tilemap structBack, Tilemap wallBack, Tilemap caveBack, Tilemap foliageBack, Tilemap foliageFront, Dictionary<string, Tile> t)
        {
            static bool SkipFloorFoliage(int x)
            {
                if ((x >= 14 && x <= 15) || (x >= 41 && x <= 44) || (x >= 168 && x <= 169) || (x >= 190 && x <= 195)) return true; // thorns
                if ((x >= 49 && x <= 59) || (x >= 148 && x <= 158) || (x >= 246 && x <= 257)) return true; // stilt huts
                if (x == 7 || x == 8 || x == 67 || x == 68 || (x >= 71 && x <= 74) || x == 140 || x == 141 || x == 177 || x == 178 || x == 198 || x == 199 || x == 245 || x == 246 || (x >= 372 && x <= 390)) return true; // floor props & hill cave
                if (x == 21 || x == 38 || x == 47 || x == 229 || x == 241 || x == 311 || x == 368 || x == 386) return true; // climbable cliff roots
                if (x >= 76 && x <= 146) return true; // warehouse + outside exit zone
                if (x == 26 || x == 27 || x == 61 || x == 62 || x == 157 || x == 180 || x == 216 || x == 217 || x == 342 || x == 416 || (x >= 427 && x <= 428)) return true; // tree trunks
                if (x >= 202 && x <= 211) return true; // outpost buzzsaw & watchtower
                if (x == 315 || (x >= 318 && x <= 339)) return true; // C6 lower crates, posts, buzzsaws
                if ((x >= 393 && x <= 398) || x == 405 || (x >= 423 && x <= 426)) return true; // C7 gates, pushlog, gantry
                return false;
            }

            void DecorateFlat(int x, int aboveY)
            {
                if (SkipFloorFoliage(x)) return;
                int h = Mathf.Abs(x * 17 + aboveY * 31) % 10;
                if (h <= 4)
                {
                    string gName = h switch { 0 => "grass_0", 1 => "grass_1", 2 => "grass_2", 3 => "fern_0", _ => "fern_1" };
                    foliageBack.SetTile(new Vector3Int(x, aboveY, 0), t[gName]);
                }
                else if (h <= 6)
                {
                    foliageBack.SetTile(new Vector3Int(x, aboveY, 0), t[h == 5 ? "moss_bush_0" : "moss_bush_1"]);
                }
                if (Mathf.Abs(x) % 4 == 1)
                {
                    foliageFront.SetTile(new Vector3Int(x, aboveY, 0), t[Mathf.Abs(x) % 8 == 1 ? "grass_0" : "grass_1"]);
                }
            }

            // Fill deep underground helper
            void FillColumn(int x, int topY, string topName = null, bool decorate = true)
            {
                if (topName == null)
                {
                    int v = Mathf.Abs(x * 7) % 3;
                    topName = v == 0 ? "top_0" : (v == 1 ? "top_1" : "top_2");
                }
                ground.SetTile(new Vector3Int(x, topY, 0), t[topName]);
                for (int y = topY - 1; y >= -14; y--)
                    ground.SetTile(new Vector3Int(x, y, 0), t["deep_earth"]);
                if (decorate) DecorateFlat(x, topY + 1);
            }

            // Seamless Left Entry Runway (-6..-1)
            for (int x = -6; x <= -1; x++) FillColumn(x, 0, decorate: false);

            // ZONA A (x = 0..75): Spacious Opening Glade, Rooted Plateau, Safe Pogo Pit, Rest Camp Terrace & Warehouse Approach
            for (int x = 0; x <= 10; x++) FillColumn(x, 0);
            for (int x = 11; x <= 18; x++)
                FillColumn(x, 1, x == 11 ? "top_left_corner" : (x == 18 ? "top_right_corner" : null));
            ground.SetTile(new Vector3Int(11, 0, 0), t["wall_left"]);
            ground.SetTile(new Vector3Int(18, 0, 0), t["wall_right"]);
            for (int x = 19; x <= 21; x++) FillColumn(x, 0);

            for (int x = 22; x <= 37; x++)
                FillColumn(x, 4, x == 22 ? "top_left_corner" : (x == 37 ? "top_right_corner" : null));
            for (int y = 1; y <= 3; y++)
            {
                ground.SetTile(new Vector3Int(22, y, 0), t["wall_left"]);
                ground.SetTile(new Vector3Int(37, y, 0), t["wall_right"]);
                foliageBack.SetTile(new Vector3Int(21, y, 0), t["cliff_root_l"]);
                foliageBack.SetTile(new Vector3Int(38, y, 0), t["cliff_root_r"]);
            }
            foliageBack.SetTile(new Vector3Int(21, 4, 0), t["cliff_root_top_l"]);
            foliageBack.SetTile(new Vector3Int(38, 4, 0), t["cliff_root_top_r"]);

            for (int x = 38; x <= 40; x++)
                FillColumn(x, 0, x == 40 ? "top_right_corner" : null);
            ground.SetTile(new Vector3Int(40, 0, 0), t["wall_right"]);

            // Safe Pogo Pit (x = 41..44, y = -1 -> surface y = 0)
            for (int x = 41; x <= 44; x++) FillColumn(x, -1);

            for (int x = 45; x <= 47; x++)
                FillColumn(x, 0, x == 45 ? "top_left_corner" : null);
            ground.SetTile(new Vector3Int(45, 0, 0), t["wall_left"]);

            // Elevated Logger Camp & Canopy Terrace (x = 48..65, y = 2 -> surface y = 3)
            for (int x = 48; x <= 65; x++)
                FillColumn(x, 2, x == 48 ? "top_left_corner" : (x == 65 ? "top_right_corner" : null));
            for (int y = 0; y <= 1; y++) ground.SetTile(new Vector3Int(48, y, 0), t["wall_left"]);
            ground.SetTile(new Vector3Int(65, 1, 0), t["wall_right"]);
            foliageBack.SetTile(new Vector3Int(47, 0, 0), t["cliff_root_l"]);
            foliageBack.SetTile(new Vector3Int(47, 1, 0), t["cliff_root_l"]);
            foliageBack.SetTile(new Vector3Int(47, 2, 0), t["cliff_root_top_l"]);

            // Warehouse Approach (x = 66..75, y = 1 -> surface y = 2)
            for (int x = 66; x <= 75; x++)
                FillColumn(x, 1, x == 66 ? "top_left_corner" : null);

            // ZONA B (x = 76..146): Spacious Open-Truss Logging Warehouse + Exit Yard
            for (int x = 76; x <= 82; x++)
                FillColumn(x, 1, x == 82 ? "top_right_corner" : null);
            ground.SetTile(new Vector3Int(82, 1, 0), t["wall_right"]);
            for (int x = 83; x <= 89; x++) FillColumn(x, 0);
            for (int x = 90; x <= 146; x++)
                FillColumn(x, 1, x == 90 ? "top_left_corner" : (x == 146 ? "top_right_corner" : null));
            ground.SetTile(new Vector3Int(90, 1, 0), t["wall_left"]);
            ground.SetTile(new Vector3Int(146, 1, 0), t["wall_right"]);

            // --- OPEN-TRUSS LOGGING WAREHOUSE (x = 76..139, height up to y = 14) ---
            for (int x = 76; x <= 139; x++) ground.SetTile(new Vector3Int(x, 14, 0), t["wood_deck"]);

            // Exterior Left Wall above 1F entry door & B1->B2 Partition Wall above doorway
            for (int y = 5; y <= 13; y++)
            {
                ground.SetTile(new Vector3Int(76, y, 0), t["wood_wall_mid"]);
                ground.SetTile(new Vector3Int(98, y, 0), t["wood_wall_mid"]);
            }

            // Right Exterior Wall below 2F Exit Chute (opening y = 9..13) with clean timber exit posts
            for (int y = 2; y <= 8; y++) ground.SetTile(new Vector3Int(138, y, 0), t["wood_wall_mid"]);
            for (int y = 9; y <= 13; y++) structBack.SetTile(new Vector3Int(138, y, 0), t["stilt_post"]);

            // 2F Mezzanine Office Floor (x = 119..137, y = 8 -> top surface y = 9)
            for (int x = 119; x <= 137; x++) ground.SetTile(new Vector3Int(x, 8, 0), t["wood_deck"]);

            // Open Timber Truss Framework (StructBack) kept clear of all 4 warehouse grapple rafters (83.5, 91.5, 107.5, 124.5)
            foreach (int px in new[] { 77, 87, 97, 103, 112, 119, 129, 137 })
            {
                int baseY = (px >= 83 && px <= 89) ? 1 : 2;
                structBack.SetTile(new Vector3Int(px, baseY, 0), t["stilt_post_base"]);
                for (int y = baseY + 1; y <= 13; y++) structBack.SetTile(new Vector3Int(px, y, 0), t["stilt_post"]);
                if (px - 1 >= 77) structBack.SetTile(new Vector3Int(px - 1, 13, 0), t["stilt_brace_l"]);
                if (px + 1 <= 137) structBack.SetTile(new Vector3Int(px + 1, 13, 0), t["stilt_brace_r"]);
            }
            for (int x = 77; x <= 137; x++) structBack.SetTile(new Vector3Int(x, 13, 0), t["deck_under_beam"]);

            // Full grounded warehouse interior back wall (1F + 2F across x = 77..137) on Building_Wall_Tilemap (-6)
            for (int x = 77; x <= 137; x++)
            {
                int baseY = (x >= 83 && x <= 89) ? 1 : 2;
                for (int y = baseY; y <= 13; y++)
                {
                    bool isWinLow = y == 5 && (x == 80 || x == 90 || x == 101 || x == 108 || x == 116 || x == 123 || x == 133);
                    bool isWinHigh = y == 11 && (x == 81 || x == 91 || x == 101 || x == 109 || x == 123 || x == 128 || x == 133);
                    wallBack.SetTile(new Vector3Int(x, y, 0), t[(isWinLow || isWinHigh) ? "house_bg_window" : "house_bg_wall"]);
                }
            }

            // B2 Clean Unobstructed Stairs (clear of Crane_WH_B2 drop lane at x = 116.8) with grounded supports
            for (int x = 110; x <= 111; x++) oneWay.SetTile(new Vector3Int(x, 4, 0), t["wood_stair_plank"]);
            for (int x = 112; x <= 114; x++) oneWay.SetTile(new Vector3Int(x, 6, 0), t["wood_stair_plank"]);
            PaintAbandonedWoodenBridge(structBack, foliageBack, t, 110, 111, 4, 2, groundedBase: true, addVines: false);
            PaintAbandonedWoodenBridge(structBack, foliageBack, t, 112, 114, 6, 2, groundedBase: true, addVines: false);

            // ZONA C (x = 147..264): Stilt Outpost (147..162), Chasm 1 (163..175), Ridge (176..189), Trench (190..195), Watchtower (196..220), Grand Canyon (221..241), Summit (242..264)
            for (int x = 147; x <= 162; x++)
                FillColumn(x, 0, x == 162 ? "top_right_corner" : null);
            for (int y = -14; y <= -1; y++) ground.SetTile(new Vector3Int(162, y, 0), t["wall_right"]);

            // Chasm 1 (163..175) — cleared for unobstructed grapple swing

            // Flat Jungle Ridge (176..189, y = 2 -> surface 3.0)
            for (int x = 176; x <= 189; x++)
                FillColumn(x, 2, x == 176 ? "top_left_corner" : (x == 189 ? "top_right_corner" : null));
            for (int y = -14; y <= 1; y++) ground.SetTile(new Vector3Int(176, y, 0), t["wall_left"]);
            ground.SetTile(new Vector3Int(189, 1, 0), t["wall_right"]);

            // Deep Thorn Canyon (190..195, y = 0) with flush overhead timber gantry for Crane_ZonaC_Bridge
            for (int x = 190; x <= 195; x++) FillColumn(x, 0);
            structBack.SetTile(new Vector3Int(189, 3, 0), t["stilt_post_base"]);
            for (int y = 4; y <= 9; y++) structBack.SetTile(new Vector3Int(189, y, 0), t["stilt_post"]);
            for (int x = 189; x <= 194; x++) structBack.SetTile(new Vector3Int(x, 10, 0), t["wood_deck"]);

            // Sawmill Watchtower Stronghold (196..200 y = 1, 201..220 y = 2) with single OneWay deck (202..210, y = 5)
            for (int x = 196; x <= 200; x++)
                FillColumn(x, 1, x == 196 ? "top_left_corner" : null);
            ground.SetTile(new Vector3Int(196, 0, 0), t["wall_left"]);
            for (int x = 201; x <= 220; x++)
                FillColumn(x, 2, x == 201 ? "top_left_corner" : (x == 220 ? "top_right_corner" : null));
            ground.SetTile(new Vector3Int(201, 1, 0), t["wall_left"]);
            for (int y = -14; y <= 1; y++) ground.SetTile(new Vector3Int(220, y, 0), t["wall_right"]);
            for (int x = 202; x <= 210; x++) oneWay.SetTile(new Vector3Int(x, 5, 0), t["wood_stair_plank"]);
            PaintAbandonedWoodenBridge(structBack, foliageBack, t, 202, 210, 5, 3, groundedBase: true, addVines: true);

            // Chasm 2 Grand Canyon (221..241) with Mid-Canyon Recovery Outcrop (230..232, y = 2)
            FillColumn(230, 2, "top_left_corner", decorate: false);
            FillColumn(231, 2, null, decorate: true);
            FillColumn(232, 2, "top_right_corner", decorate: false);
            for (int y = -14; y <= 1; y++)
            {
                ground.SetTile(new Vector3Int(230, y, 0), t["wall_left"]);
                ground.SetTile(new Vector3Int(232, y, 0), t["wall_right"]);
            }
            foliageBack.SetTile(new Vector3Int(229, 0, 0), t["cliff_root_l"]);
            foliageBack.SetTile(new Vector3Int(229, 1, 0), t["cliff_root_l"]);
            foliageBack.SetTile(new Vector3Int(229, 2, 0), t["cliff_root_top_l"]);

            // Segmen C5A Mid-Plateau (242..262, y = 4 -> surface 5.0) with climbable left roots
            for (int x = 242; x <= 262; x++)
                FillColumn(x, 4, x == 242 ? "top_left_corner" : x == 262 ? "top_right_corner" : null);
            for (int y = -14; y <= 3; y++) ground.SetTile(new Vector3Int(242, y, 0), t["wall_left"]);
            for (int y = -14; y <= 3; y++) ground.SetTile(new Vector3Int(262, y, 0), t["wall_right"]);
            for (int y = 0; y <= 3; y++) foliageBack.SetTile(new Vector3Int(241, y, 0), t["cliff_root_l"]);
            foliageBack.SetTile(new Vector3Int(241, 4, 0), t["cliff_root_top_l"]);

            // Segmen C5B Mid-Bridge Island (278..286, y = 4 -> surface 5.0) & Weathered Bridge Pilings down into chasm
            for (int x = 278; x <= 286; x++)
                FillColumn(x, 4, x == 278 ? "top_left_corner" : x == 286 ? "top_right_corner" : null);
            for (int y = -14; y <= 3; y++) ground.SetTile(new Vector3Int(278, y, 0), t["wall_left"]);
            for (int y = -14; y <= 3; y++) ground.SetTile(new Vector3Int(286, y, 0), t["wall_right"]);

            PaintAbandonedWoodenBridge(structBack, foliageBack, t, 265, 266, 4, -14, groundedBase: false, addVines: true);
            PaintAbandonedWoodenBridge(structBack, foliageBack, t, 270, 272, 5, -14, groundedBase: false, addVines: true);
            PaintAbandonedWoodenBridge(structBack, foliageBack, t, 275, 275, 4, -14, groundedBase: false, addVines: true);
            PaintAbandonedWoodenBridge(structBack, foliageBack, t, 289, 291, 4, -14, groundedBase: false, addVines: true);
            PaintAbandonedWoodenBridge(structBack, foliageBack, t, 295, 296, 5, -14, groundedBase: false, addVines: true);

            // Segmen C6A Double-Tier Sawmill Outpost (312..346, y = 3 -> surface 4.0) with climbable left roots
            for (int x = 312; x <= 346; x++)
                FillColumn(x, 3, x == 312 ? "top_left_corner" : x == 346 ? "top_right_corner" : null);
            for (int y = -14; y <= 2; y++) ground.SetTile(new Vector3Int(312, y, 0), t["wall_left"]);
            for (int y = -14; y <= 2; y++) ground.SetTile(new Vector3Int(346, y, 0), t["wall_right"]);
            for (int y = 0; y <= 2; y++) foliageBack.SetTile(new Vector3Int(311, y, 0), t["cliff_root_l"]);
            foliageBack.SetTile(new Vector3Int(311, 3, 0), t["cliff_root_top_l"]);

            for (int x = 314; x <= 316; x++) oneWay.SetTile(new Vector3Int(x, 5, 0), t["wood_stair_plank"]);
            PaintAbandonedWoodenBridge(structBack, foliageBack, t, 314, 316, 5, 4, groundedBase: true, addVines: false);
            for (int x = 318; x <= 336; x++) oneWay.SetTile(new Vector3Int(x, 7, 0), t["wood_stair_plank"]);
            PaintAbandonedWoodenBridge(structBack, foliageBack, t, 318, 336, 7, 4, groundedBase: true, addVines: true);

            // Segmen C6C Bukit Rimba & Gua Akar (Pattern A: cave mouth 372 -> thorn trough 375..377 -> rooted chimney 384..386 -> sloped organic hill crest up to permanent Summit Plateau x=387..442, y=14!)
            for (int x = 369; x <= 371; x++)
                FillColumn(x, 4, x == 369 ? "top_left_corner" : null);
            for (int y = -14; y <= 3; y++) ground.SetTile(new Vector3Int(369, y, 0), t["wall_left"]);
            for (int y = 0; y <= 3; y++) foliageBack.SetTile(new Vector3Int(368, y, 0), t["cliff_root_l"]);
            foliageBack.SetTile(new Vector3Int(368, 4, 0), t["cliff_root_top_l"]);

            for (int x = 372; x <= 374; x++) FillColumn(x, 4, decorate: false);
            for (int x = 375; x <= 377; x++) FillColumn(x, 3, decorate: false);
            for (int x = 378; x <= 386; x++) FillColumn(x, 4, decorate: false);

            for (int x = 372; x <= 386; x++)
                for (int y = 5; y <= 9; y++)
                    caveBack.SetTile(new Vector3Int(x, y, 0), t["deep_earth"]);
            for (int x = 384; x <= 386; x++)
                for (int y = 10; y <= 14; y++)
                    caveBack.SetTile(new Vector3Int(x, y, 0), t["deep_earth"]);

            // Left brow (372..373, y=9..10) + organic 45-deg hill slope (374..377, y=11..14) + summit crest (378..383, y=14)
            for (int x = 372; x <= 373; x++)
            {
                ground.SetTile(new Vector3Int(x, 9, 0), t[x == 372 ? "wall_left" : "bottom_ceiling"]);
                ground.SetTile(new Vector3Int(x, 10, 0), t[x == 372 ? "top_left_corner" : "top_0"]);
            }
            for (int x = 374; x <= 377; x++)
            {
                int slopeY = 10 + (x - 373);
                ground.SetTile(new Vector3Int(x, 9, 0), t["bottom_ceiling"]);
                for (int y = 10; y < slopeY; y++) ground.SetTile(new Vector3Int(x, y, 0), t["deep_earth"]);
                ground.SetTile(new Vector3Int(x, slopeY, 0), t["slope45_up"]);
            }
            for (int x = 378; x <= 383; x++)
            {
                ground.SetTile(new Vector3Int(x, 9, 0), t[x == 383 ? "wall_right" : "bottom_ceiling"]);
                for (int y = 10; y <= 13; y++) ground.SetTile(new Vector3Int(x, y, 0), t[x == 383 ? "wall_right" : "deep_earth"]);
                string crestKey = x == 383 ? "top_right_corner" : (Mathf.Abs(x) % 3 == 0 ? "top_0" : Mathf.Abs(x) % 3 == 1 ? "top_1" : "top_2");
                ground.SetTile(new Vector3Int(x, 14, 0), t[crestKey]);
                if (x >= 378 && x <= 382 && x != 380 && x != 381)
                {
                    int vh = Mathf.Abs(x * 17) % 10;
                    if (vh <= 4) foliageBack.SetTile(new Vector3Int(x, 15, 0), t[vh == 0 ? "grass_0" : "moss_bush_0"]);
                }
            }
            foreach (int vx in new[] { 373, 376, 379, 382 })
            {
                foliageBack.SetTile(new Vector3Int(vx, 8, 0), t["vine_tip"]);
            }

            // Chimney right wall & Permanent Elevated Final Summit Plateau (x = 387..434 y=14 -> surface 15.0) + Exit Runway (435..442)
            for (int x = 387; x <= 434; x++)
                FillColumn(x, 14, x == 387 ? "top_left_corner" : null);
            for (int x = 435; x <= 442; x++) FillColumn(x, 14, decorate: false);
            for (int y = 5; y <= 13; y++) ground.SetTile(new Vector3Int(387, y, 0), t["wall_left"]);

            for (int y = 5; y <= 13; y++) foliageBack.SetTile(new Vector3Int(386, y, 0), t["cliff_root_l"]);
            foliageBack.SetTile(new Vector3Int(386, 14, 0), t["cliff_root_top_l"]);

            // Flush Summit Ambush Crane Gantry (structBack)
            structBack.SetTile(new Vector3Int(405, 15, 0), t["stilt_post_base"]);
            for (int y = 16; y <= 24; y++) structBack.SetTile(new Vector3Int(405, y, 0), t["stilt_post"]);
            for (int x = 405; x <= 410; x++) structBack.SetTile(new Vector3Int(x, 25, 0), t["wood_deck"]);
        }

        internal static GameObject BuildPlayer(int playerLayer, int groundLayer, int enemyLayer, int grabLayer, Sprite idleFrame, AnimatorController heroController, bool startWithPythonUnlocked = false, bool startWithHornbillUnlocked = false)
        {
            var go = new GameObject("Orangutan_Player") { layer = playerLayer };

            var visualGo = new GameObject("Visual");
            visualGo.transform.SetParent(go.transform, false);
            visualGo.transform.localPosition = new Vector3(0f, -1.10f, 0f);
            var sr = visualGo.AddComponent<SpriteRenderer>();
            sr.sprite = idleFrame != null ? idleFrame : LoadSprite(ArtRoot + "/Characters/Hero/orangutan_idle.png");
            sr.sortingOrder = 10;
            var anim = visualGo.AddComponent<Animator>();
            anim.runtimeAnimatorController = heroController;

            var rb = go.AddComponent<Rigidbody2D>();
            rb.mass = 5f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.gravityScale = 4.85f;

            var col = go.AddComponent<CapsuleCollider2D>();
            col.size = new Vector2(1.0f, 1.9f);
            col.offset = new Vector2(0f, -0.15f);
            var lowFriction = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Project/Art/Physics/LowFriction.physicsMaterial2D");
            if (lowFriction != null) col.sharedMaterial = lowFriction;

            var joint = go.AddComponent<DistanceJoint2D>();
            joint.enabled = false;

            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.startWidth = 0.22f;
            lr.endWidth = 0.18f;
            lr.sortingOrder = 8;
            lr.material = new Material(Shader.Find("Sprites/Default"));
            lr.startColor = new Color(0.42f, 0.56f, 0.34f, 1f);
            lr.endColor = new Color(0.64f, 0.80f, 0.45f, 1f);
            lr.enabled = false;

            var slashGo = new GameObject("Slash_Visual");
            slashGo.transform.SetParent(go.transform, false);
            var slashSr = slashGo.AddComponent<SpriteRenderer>();
            slashSr.sprite = LoadSprite(ArtRoot + "/Characters/Hero/slash_arc.png");
            slashSr.sortingOrder = 15;
            slashSr.enabled = false;

            var health = go.AddComponent<PlayerHealth>();
            var adrenaline = go.AddComponent<PlayerAdrenaline>();
            var ctrl = go.AddComponent<OrangutanController>();

            var soCtrl = new SerializedObject(ctrl);
            soCtrl.FindProperty("walkSpeed").floatValue = 9.0f;
            soCtrl.FindProperty("groundAccel").floatValue = 85f;
            soCtrl.FindProperty("airAccel").floatValue = 58f;
            soCtrl.FindProperty("jumpVelocity").floatValue = 20.0f;
            soCtrl.FindProperty("fallGravityMultiplier").floatValue = 1.5f;
            soCtrl.FindProperty("maxFallSpeed").floatValue = 22f;
            soCtrl.FindProperty("dashSpeed").floatValue = 16.5f;
            soCtrl.FindProperty("dashDuration").floatValue = 0.16f;
            soCtrl.FindProperty("dashCooldown").floatValue = 1.0f;
            soCtrl.FindProperty("pogoVelocity").floatValue = 17.5f;
            soCtrl.FindProperty("grappleRange").floatValue = 3.2f;
            soCtrl.FindProperty("pythonGrappleMultiplier").floatValue = 2.6f;
            soCtrl.FindProperty("swingPumpForce").floatValue = 75f;
            soCtrl.FindProperty("releaseBoost").floatValue = 1.22f;
            soCtrl.FindProperty("maxSwingSpeed").floatValue = 20f;
            soCtrl.FindProperty("maxReleaseSpeed").floatValue = 24f;
            soCtrl.FindProperty("climbSpeed").floatValue = 6.5f;
            soCtrl.FindProperty("treeLeapHorizontalSpeed").floatValue = 11.5f;
            soCtrl.FindProperty("treeLeapVerticalSpeed").floatValue = 18.0f;
            soCtrl.FindProperty("slopeCheckDistance").floatValue = 1.45f;
            soCtrl.FindProperty("enemyLayers").intValue = 1 << enemyLayer;
            soCtrl.FindProperty("pogoableLayers").intValue = 1 << 0; // Default layer holds Sawit Thorns
            soCtrl.FindProperty("grabbableLayers").intValue = 1 << grabLayer;
            soCtrl.FindProperty("groundLayers").intValue = 1 << groundLayer;
            soCtrl.FindProperty("groundCheckOffset").vector2Value = new Vector2(0f, -1.10f);
            soCtrl.FindProperty("visualTransform").objectReferenceValue = visualGo.transform;
            soCtrl.FindProperty("slashVisual").objectReferenceValue = slashSr;
            soCtrl.FindProperty("grappleLine").objectReferenceValue = lr;
            soCtrl.FindProperty("startWithPythonUnlocked").boolValue = startWithPythonUnlocked;
            soCtrl.FindProperty("startWithHornbillUnlocked").boolValue = startWithHornbillUnlocked;
            var pyMat = BuildBorneoPythonGrappleMaterial();
            if (pyMat != null) soCtrl.FindProperty("pythonGrappleMaterial").objectReferenceValue = pyMat;
            soCtrl.ApplyModifiedPropertiesWithoutUndo();

            var soAdr = new SerializedObject(adrenaline);
            soAdr.FindProperty("playerController").objectReferenceValue = ctrl;
            soAdr.ApplyModifiedPropertiesWithoutUndo();

            visualGo.AddComponent<CharacterVisualAnimator>();

            return go;
        }

        internal static void PlaceTree(string name, Vector3 pos, Sprite treeSprite, int grabLayer, bool withBranch, Vector3? customBranchOffset = null, float trunkOffsetX = 0.55f, bool flipX = false)
        {
            Vector3 groundedPos = new Vector3(pos.x, pos.y - 0.14f, pos.z);
            var go = new GameObject(name);
            go.transform.position = groundedPos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = treeSprite;
            sr.flipX = flipX;
            sr.sortingOrder = -2;

            var climbCol = go.AddComponent<BoxCollider2D>();
            climbCol.isTrigger = true;
            climbCol.offset = new Vector2(flipX ? -trunkOffsetX : trunkOffsetX, 5.8f);
            climbCol.size = new Vector2(1.7f, 11.0f);
            go.AddComponent<ClimbableTree>();

            if (withBranch)
            {
                Vector3 branchOffset = customBranchOffset ?? new Vector3(-1.85f, 9.09f, 0f);
                if (flipX) branchOffset.x = -branchOffset.x;
                PlaceGrappleNode("GrappleBranch", groundedPos + branchOffset, grabLayer, go.transform);
            }
        }

        internal static void PlaceClimbableCliffRoots(string name, Vector2 centerPos, Vector2 size, int autoMantleDir = 0)
        {
            var go = new GameObject(name);
            go.transform.position = new Vector3(centerPos.x, centerPos.y, 0f);
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = size;
            var climb = go.AddComponent<ClimbableTree>();
            if (autoMantleDir != 0)
            {
                var so = new SerializedObject(climb);
                so.FindProperty("autoMantleDir").intValue = autoMantleDir;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void PlaceGrappleNode(string name, Vector3 worldPos, int grabLayer, Transform parent = null)
        {
            var node = new GameObject(name) { layer = grabLayer };
            if (parent != null) node.transform.SetParent(parent, true);
            node.transform.position = worldPos;
            var cc = node.AddComponent<CircleCollider2D>();
            cc.isTrigger = true;
            cc.radius = 0.65f;
        }

        internal static void PlaceGiantCanopyTree(string name, Vector3 pos, Sprite treeSprite, int grabLayer, int sortingOrder, bool flipX, Vector3[] branchOffsets)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = treeSprite;
            sr.flipX = flipX;
            sr.sortingOrder = sortingOrder;

            if (branchOffsets == null) return;
            for (int i = 0; i < branchOffsets.Length; i++)
            {
                Vector3 off = branchOffsets[i];
                if (flipX) off.x = -off.x;
                PlaceGrappleNode($"GrappleBranch_{i}", pos + off, grabLayer, go.transform);
            }
        }

        internal static void PlaceThornCluster(string name, int xStart, int xEnd, float y, Sprite thornA, Sprite thornB)
        {
            var parent = new GameObject(name);
            parent.transform.position = new Vector3(xStart, y, 0f);
            for (int x = xStart; x <= xEnd; x++)
            {
                var thorn = new GameObject($"Thorn_{x}") { layer = 0 };
                thorn.transform.SetParent(parent.transform, false);
                thorn.transform.position = new Vector3(x + 0.5f, y + 0.5f, 0f);
                var sr = thorn.AddComponent<SpriteRenderer>();
                sr.sprite = ((x - xStart) % 2 == 0 || thornB == null) ? thornA : thornB;
                sr.flipX = (x % 3 == 0);
                sr.sortingOrder = 2;
                var box = thorn.AddComponent<BoxCollider2D>();
                box.offset = new Vector2(0f, -0.10f);
                box.size = new Vector2(0.85f, 0.65f);
                var hz = thorn.AddComponent<Hazard>();
                var soHz = new SerializedObject(hz);
                soHz.FindProperty("enableThornGlint").boolValue = true;
                soHz.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        internal static void PlaceStiltHut(string name, Vector3 pos, Sprite hutSprite, int groundLayer, bool flipX = false, float scale = 1.0f, float roofOffsetY = 5.70f, float roofWidth = 8.6f)
        {
            var hut = new GameObject(name);
            hut.transform.position = pos;
            hut.transform.localScale = new Vector3(scale, scale, 1f);
            var sr = hut.AddComponent<SpriteRenderer>();
            sr.sprite = hutSprite;
            sr.flipX = flipX;
            sr.sortingOrder = -4;

            var verandaGo = new GameObject("HutVeranda_OneWay") { layer = groundLayer };
            verandaGo.transform.SetParent(hut.transform, false);
            var vCol = verandaGo.AddComponent<BoxCollider2D>();
            vCol.offset = new Vector2(0f, 2.45f);
            vCol.size = new Vector2(9.2f, 0.35f);
            vCol.usedByEffector = true;
            var vPe = verandaGo.AddComponent<PlatformEffector2D>();
            vPe.useOneWay = true;
            vPe.surfaceArc = 160f;

            var roofGo = new GameObject("HutRoof_OneWay") { layer = groundLayer };
            roofGo.transform.SetParent(hut.transform, false);
            var col = roofGo.AddComponent<BoxCollider2D>();
            col.offset = new Vector2(0f, roofOffsetY);
            col.size = new Vector2(roofWidth, 0.35f);
            col.usedByEffector = true;
            var pe = roofGo.AddComponent<PlatformEffector2D>();
            pe.useOneWay = true;
            pe.surfaceArc = 160f;
        }

        internal static Dictionary<string, Sprite> LoadBatch2HibitSprites()
        {
            var map = new Dictionary<string, Sprite>();
            var centerPaths = new[]
            {
                ("proto_roll_log", ArtRoot + "/Environment/Warehouse/roll_log.png"),
                ("proto_log_stack", ArtRoot + "/Environment/Warehouse/log_stack_crane.png"),
                ("proto_buzzsaw", ArtRoot + "/Environment/Warehouse/buzzsaw_blade.png"),
                ("proto_saw_rail", ArtRoot + "/Environment/Warehouse/saw_rail.png"),
                ("proto_rafter_tie", ArtRoot + "/Environment/Warehouse/rafter_grapple_beam.png"),
                ("proto_rafter_chain", ArtRoot + "/Environment/Warehouse/rafter_chain.png"),
                ("proto_hanging_lamp", ArtRoot + "/Environment/Warehouse/sawmill_lamp.png"),
                ("proto_crane_knot", ArtRoot + "/Environment/Warehouse/crane_pulley_knot.png"),
                ("breakable_partition", ArtRoot + "/Environment/Warehouse/breakable_partition.png"),
                ("warehouse_corrugated_truss", ArtRoot + "/Environment/Warehouse/warehouse_corrugated_truss.png"),
            };
            foreach (var (key, path) in centerPaths)
            {
                ConfigureSingleSprite(path, new Vector2(0.5f, 0.5f));
                map[key] = LoadSprite(path);
            }

            var bottomPaths = new[]
            {
                ("warehouse_lumber_rack", ArtRoot + "/Environment/Warehouse/warehouse_lumber_rack.png"),
                ("prop_stump", ArtRoot + "/Environment/Props/prop_stump.png"),
                ("prop_fallen_log", ArtRoot + "/Environment/Props/prop_fallen_log.png"),
                ("prop_timber_pile", ArtRoot + "/Environment/Props/prop_timber_pile.png"),
                ("prop_logger_crate", ArtRoot + "/Environment/Props/prop_logger_crate.png"),
            };
            foreach (var (key, path) in bottomPaths)
            {
                ConfigureSingleSprite(path, new Vector2(0.5f, 0f));
                map[key] = LoadSprite(path);
            }
            return map;
        }

        private static void PlaceWarehouseDecor(Dictionary<string, Sprite> sprites)
        {
            var parent = new GameObject("Warehouse_HibitDecor");
            var rackPlacements = new (float x, float y)[]
            {
                (78.5f, 1.94f),
                (86.0f, 0.94f),
                (100.5f, 1.94f),
                (121.0f, 1.94f),
                (134.5f, 1.94f),
            };
            foreach (var (rx, ry) in rackPlacements)
            {
                var go = new GameObject($"Warehouse_LumberRack_{rx:F0}");
                go.transform.SetParent(parent.transform, false);
                go.transform.position = new Vector3(rx, ry, 0f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprites["warehouse_lumber_rack"];
                sr.sortingOrder = -2;
            }

            for (float x = 78f; x <= 138f; x += 4f)
            {
                var roof = new GameObject($"Warehouse_RoofTruss_{x:F0}");
                roof.transform.SetParent(parent.transform, false);
                roof.transform.position = new Vector3(x, 14.0f, 0f);
                var sr = roof.AddComponent<SpriteRenderer>();
                sr.sprite = sprites["warehouse_corrugated_truss"];
                sr.sortingOrder = 1;
            }
        }

        private static void PlaceForestFloorProps(Dictionary<string, Sprite> sprites)
        {
            var parent = new GameObject("Jungle_FloorProps");
            var placements = new (string key, Vector3 pos, bool flip)[]
            {
                ("prop_stump", new Vector3(7.5f, 0.94f, 0f), false),
                ("prop_fallen_log", new Vector3(67.5f, 1.94f, 0f), false),
                ("prop_stump", new Vector3(177.5f, 2.94f, 0f), true),
                ("prop_timber_pile", new Vector3(199.5f, 1.94f, 0f), true),
            };
            for (int i = 0; i < placements.Length; i++)
            {
                var (key, pos, flip) = placements[i];
                var go = new GameObject($"{key}_{i}");
                go.transform.SetParent(parent.transform, false);
                go.transform.position = pos;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprites[key];
                sr.flipX = flip;
                sr.sortingOrder = -1;
            }
        }

        internal static void PlaceBreakableCrate(string name, Vector3 pos, Sprite sprite, int enemyLayer, float adrenaline, bool heal)
        {
            var go = new GameObject(name) { layer = enemyLayer };
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 4;

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.offset = new Vector2(0f, 0.7f);
            col.size = new Vector2(1.5f, 1.5f);

            var crate = go.AddComponent<BreakableCrate>();
            var so = new SerializedObject(crate);
            so.FindProperty("adrenalineReward").floatValue = adrenaline;
            so.FindProperty("healOnBreak").boolValue = heal;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void PlaceCheckpointTotem(string name, Vector3 pos, Dictionary<string, Sprite> sprites)
        {
            var totemSprite = LoadSprite(ArtRoot + "/Environment/checkpoint_totem.png");
            var flameSprite = LoadSprite(ArtRoot + "/Environment/checkpoint_flame.png");

            var go = new GameObject(name);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = totemSprite != null ? totemSprite : sprites["prop_stump"];
            sr.sortingOrder = 2;

            var glowGo = new GameObject("FlameGlow");
            glowGo.transform.SetParent(go.transform, false);
            glowGo.transform.localPosition = new Vector3(0f, totemSprite != null ? 1.81f : 1.65f, 0f);
            glowGo.transform.localScale = flameSprite != null ? Vector3.one : new Vector3(0.75f, 0.75f, 1f);
            var gsr = glowGo.AddComponent<SpriteRenderer>();
            gsr.sprite = flameSprite != null ? flameSprite : sprites["proto_crane_knot"];
            gsr.sortingOrder = 3;

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.offset = new Vector2(0f, 1.4f);
            col.size = new Vector2(2.2f, 3.5f);

            var totem = go.AddComponent<CheckpointTotem>();
            var so = new SerializedObject(totem);
            so.FindProperty("flameGlow").objectReferenceValue = gsr;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void PlaceCrumblingPlatform(string name, Vector3 centerPos, int tileCount, Sprite plankSprite, int groundLayer)
        {
            var go = new GameObject(name) { layer = groundLayer };
            go.transform.position = centerPos;

            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(tileCount, 0.44f);

            var visualGo = new GameObject("Visual");
            visualGo.transform.SetParent(go.transform, false);
            for (int i = 0; i < tileCount; i++)
            {
                var tileGo = new GameObject($"Plank_{i}");
                tileGo.transform.SetParent(visualGo.transform, false);
                tileGo.transform.localPosition = new Vector3(i - (tileCount - 1) * 0.5f, -0.25f, 0f);
                var sr = tileGo.AddComponent<SpriteRenderer>();
                sr.sprite = plankSprite;
                sr.sortingOrder = 2;
            }

            var crumble = go.AddComponent<CrumblingPlatform>();
            var so = new SerializedObject(crumble);
            so.FindProperty("visualRoot").objectReferenceValue = visualGo.transform;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void PlaceSummitAmbushArena(AxeLumberjack[] wave1, AxeLumberjack[] wave2, int groundLayer, Dictionary<string, Sprite> protoSprites)
        {
            GameObject MakeGate(string gateName, Vector3 pos, Sprite spr)
            {
                var gate = new GameObject(gateName) { layer = groundLayer };
                gate.transform.position = pos;
                var sr = gate.AddComponent<SpriteRenderer>();
                sr.sprite = spr;
                sr.sortingOrder = 5;
                var box = gate.AddComponent<BoxCollider2D>();
                box.size = new Vector2(0.9f, 3.2f);
                return gate;
            }

            var entryGate = MakeGate("Ambush_EntryBarricade", new Vector3(393.5f, 16.0f, 0f), protoSprites["breakable_partition"]);
            var exitGate = MakeGate("Ambush_ExitGate", new Vector3(423.5f, 16.5f, 0f), LoadSprite(ArtRoot + "/Environment/breakable_door.png"));

            var arenaGo = new GameObject("Summit_Ambush_Arena");
            arenaGo.transform.position = new Vector3(399.0f, 17.0f, 0f);
            var trig = arenaGo.AddComponent<BoxCollider2D>();
            trig.isTrigger = true;
            trig.size = new Vector2(4.0f, 6.0f);

            var arena = arenaGo.AddComponent<SummitAmbushArena>();
            var so = new SerializedObject(arena);
            var w1Prop = so.FindProperty("ambushEnemies");
            w1Prop.arraySize = wave1.Length;
            for (int i = 0; i < wave1.Length; i++) w1Prop.GetArrayElementAtIndex(i).objectReferenceValue = wave1[i];
            var w2Prop = so.FindProperty("wave2Enemies");
            w2Prop.arraySize = wave2.Length;
            for (int i = 0; i < wave2.Length; i++) w2Prop.GetArrayElementAtIndex(i).objectReferenceValue = wave2[i];
            so.FindProperty("entryBarricade").objectReferenceValue = entryGate;
            so.FindProperty("exitGate").objectReferenceValue = exitGate;
            so.FindProperty("triggerX").floatValue = 396.5f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void PlacePitfall(string name, Vector3 pos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = size;
            go.AddComponent<PitfallZone>();
        }

        internal static void PlaceChasmAbyssShadow(string name, int xStart, int xEnd, float topY, float bottomY, Sprite shadowSprite)
        {
            var parent = new GameObject(name);
            float centerX = (xStart + xEnd + 1) * 0.5f;
            float gapWidth = xEnd - xStart + 1f;

            var backGo = new GameObject("AbyssBack");
            backGo.transform.SetParent(parent.transform, false);
            backGo.transform.position = new Vector3(centerX, (topY + bottomY) * 0.5f, 0f);
            backGo.transform.localScale = new Vector3((gapWidth + 0.4f) * 0.5f, (topY - bottomY) * 0.25f, 1f);
            var bsr = backGo.AddComponent<SpriteRenderer>();
            bsr.sprite = shadowSprite;
            bsr.sortingOrder = -5;

            const float frontTopY = -2.0f;
            var frontGo = new GameObject("AbyssFrontBottom");
            frontGo.transform.SetParent(parent.transform, false);
            frontGo.transform.position = new Vector3(centerX, (frontTopY + bottomY) * 0.5f, 0f);
            frontGo.transform.localScale = new Vector3(gapWidth * 0.5f, (frontTopY - bottomY) * 0.25f, 1f);
            var fsr = frontGo.AddComponent<SpriteRenderer>();
            fsr.sprite = shadowSprite;
            fsr.sortingOrder = 12;
        }

        private static void PlacePythonCage(Vector3 pos, int enemyLayer)
        {
            var cageGo = new GameObject("Python_Cage") { layer = enemyLayer };
            cageGo.transform.position = pos;
            var sr = cageGo.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite(ArtRoot + "/Environment/python_cage.png");
            sr.sortingOrder = 3;
            var col = cageGo.AddComponent<BoxCollider2D>();
            col.offset = new Vector2(0f, 1.5f);
            col.size = new Vector2(3.2f, 3.0f);

            var pyGo = new GameObject("Borneo_Python");
            pyGo.transform.SetParent(cageGo.transform, false);
            pyGo.transform.localPosition = new Vector3(0.4f, 0f, 0f);
            var pySr = pyGo.AddComponent<SpriteRenderer>();
            pySr.sprite = LoadSprite(ArtRoot + "/Environment/borneo_python.png");
            pySr.sortingOrder = 4;
            pyGo.SetActive(false);

            var cage = cageGo.AddComponent<AnimalCage>();
            var so = new SerializedObject(cage);
            so.FindProperty("closedSprite").objectReferenceValue = sr.sprite;
            so.FindProperty("pythonVisual").objectReferenceValue = pyGo;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Material BuildBorneoPythonGrappleMaterial()
        {
            const string matDir = ArtRoot + "/Materials";
            EnsureDir(matDir);
            const string matPath = matDir + "/Mat_BorneoPythonGrapple.mat";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtRoot + "/Environment/borneo_python_grapple.png");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Sprites/Default"));
                AssetDatabase.CreateAsset(mat, matPath);
            }
            if (tex != null) mat.mainTexture = tex;
            mat.color = Color.white;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        internal static void PlaceBreakableBarrier(string name, Vector3 pos, Sprite sprite, int enemyLayer, int groundLayer, float maxHp, bool breakOnDash, Vector2 triggerSize, Vector2 blockerSize, Vector3? visualScale = null)
        {
            var go = new GameObject(name) { layer = enemyLayer };
            go.transform.position = pos;
            if (visualScale.HasValue) go.transform.localScale = visualScale.Value;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 5;

            var trigger = go.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = triggerSize;

            var solidGo = new GameObject("SolidBlocker") { layer = groundLayer };
            solidGo.transform.SetParent(go.transform, false);
            var solidBox = solidGo.AddComponent<BoxCollider2D>();
            solidBox.size = blockerSize;

            var barrier = go.AddComponent<BreakableBarrier>();
            var so = new SerializedObject(barrier);
            so.FindProperty("maxHp").floatValue = maxHp;
            so.FindProperty("breakOnDash").boolValue = breakOnDash;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static GameObject PlaceAxeLogger(string name, Vector3 pos, string variantName, (Sprite idleSprite, AnimatorController controller) animData, int enemyLayer, Transform player, GameObject projPrefab, float patrolRange = 3f)
        {
            var go = new GameObject(name) { layer = enemyLayer };
            go.transform.position = pos;

            var visualGo = new GameObject("Visual") { layer = enemyLayer };
            visualGo.transform.SetParent(go.transform, false);
            visualGo.transform.localPosition = Vector3.zero;
            var sr = visualGo.AddComponent<SpriteRenderer>();
            sr.sprite = animData.idleSprite != null ? animData.idleSprite : LoadSprite($"{ArtRoot}/Characters/Enemies/{variantName}.png");
            sr.sortingOrder = 6;
            var anim = visualGo.AddComponent<Animator>();
            anim.runtimeAnimatorController = animData.controller;
            visualGo.AddComponent<CharacterVisualAnimator>();

            var box = go.AddComponent<BoxCollider2D>();
            box.offset = new Vector2(0f, 1.6f);
            box.size = new Vector2(1.3f, 3.2f);

            var ai = go.AddComponent<AxeLumberjack>();
            var so = new SerializedObject(ai);
            so.FindProperty("patrolRange").floatValue = patrolRange;
            so.FindProperty("playerTorso").objectReferenceValue = player;
            if (projPrefab != null) so.FindProperty("axeProjectilePrefab").objectReferenceValue = projPrefab;
            so.FindProperty("throwSpawnOffset").vector2Value = new Vector2(0.65f, 1.85f);
            so.ApplyModifiedPropertiesWithoutUndo();
            return go;
        }

        private static void AttachEnemyIntroTutorial(GameObject loggerGo, Transform player)
        {
            if (loggerGo == null) return;
            var intro = loggerGo.AddComponent<EnemyIntroTutorial>();
            var so = new SerializedObject(intro);
            so.FindProperty("playerTransform").objectReferenceValue = player;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void PlaceWarehouseRafterGrapple(string name, Vector3 worldPos, int grabLayer, Dictionary<string, Sprite> protoSprites, Vector3 lampOffset, float roofY = 14.0f)
        {
            var node = new GameObject(name) { layer = grabLayer };
            node.transform.position = worldPos;

            var sr = node.AddComponent<SpriteRenderer>();
            sr.sprite = protoSprites["proto_rafter_tie"];
            sr.sortingOrder = 4;

            var cc = node.AddComponent<CircleCollider2D>();
            cc.isTrigger = true;
            cc.radius = 0.72f;

            if (protoSprites.TryGetValue("proto_rafter_chain", out var chainSpr) && chainSpr != null && roofY > worldPos.y + 0.35f)
            {
                float topY = roofY + 0.25f;
                float botY = worldPos.y + 0.35f;
                float chainH = Mathf.Max(0.4f, topY - botY);
                var chainGo = new GameObject("HangerChain");
                chainGo.transform.SetParent(node.transform, false);
                chainGo.transform.localPosition = new Vector3(0f, (botY + topY) * 0.5f - worldPos.y, 0f);
                chainGo.transform.localScale = new Vector3(1f, chainH, 1f);
                var csr = chainGo.AddComponent<SpriteRenderer>();
                csr.sprite = chainSpr;
                csr.sortingOrder = -4;
            }

            if (lampOffset != Vector3.zero)
            {
                var lampGo = new GameObject("WarmLamp_Decor");
                lampGo.transform.SetParent(node.transform, false);
                lampGo.transform.localPosition = lampOffset;
                var lsr = lampGo.AddComponent<SpriteRenderer>();
                lsr.sprite = protoSprites["proto_hanging_lamp"];
                lsr.sortingOrder = -1;
            }
        }

        internal static void PlacePushableLogBarrier(string name, Vector3 pos, Sprite sprite, int enemyLayer, int groundLayer, bool allowMeleeHits, int rollDir, float maxRollDistance, bool dropOnEdge)
        {
            var go = new GameObject(name) { layer = enemyLayer };
            go.transform.position = pos;

            var vis = new GameObject("Visual") { layer = enemyLayer };
            vis.transform.SetParent(go.transform, false);
            var sr = vis.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 5;

            var trigger = go.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(2.3f, 2.2f);

            var solidGo = new GameObject("SolidBlocker") { layer = groundLayer };
            solidGo.transform.SetParent(go.transform, false);
            var solidBox = solidGo.AddComponent<BoxCollider2D>();
            solidBox.size = new Vector2(1.9f, 2.0f);

            var log = go.AddComponent<PushableLogBarrier>();
            var so = new SerializedObject(log);
            so.FindProperty("allowMeleeHits").boolValue = allowMeleeHits;
            so.FindProperty("maxHp").floatValue = 75f;
            so.FindProperty("rollDir").intValue = rollDir;
            so.FindProperty("maxRollDistance").floatValue = maxRollDistance;
            so.FindProperty("dropOnEdge").boolValue = dropOnEdge;
            so.FindProperty("enemyLayerMask").intValue = 1 << enemyLayer;
            so.FindProperty("groundLayerMask").intValue = 1 << groundLayer;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void PlaceTrackBuzzsaw(string name, Vector3 centerPos, Vector2 localA, Vector2 localB, float moveSpeed, Dictionary<string, Sprite> protoSprites)
        {
            float span = Vector2.Distance(localA, localB) + 1.4f;
            var railGo = new GameObject(name + "_Rail");
            railGo.transform.position = centerPos + new Vector3(0f, -0.45f, 0f);
            railGo.transform.localScale = new Vector3(span * 0.5f, 1f, 1f);
            var rsr = railGo.AddComponent<SpriteRenderer>();
            rsr.sprite = protoSprites["proto_saw_rail"];
            rsr.sortingOrder = 1;

            var sawGo = new GameObject(name) { layer = 0 };
            sawGo.transform.position = centerPos;

            var bladeVis = new GameObject("BladeVisual") { layer = 0 };
            bladeVis.transform.SetParent(sawGo.transform, false);
            var sr = bladeVis.AddComponent<SpriteRenderer>();
            sr.sprite = protoSprites["proto_buzzsaw"];
            sr.sortingOrder = 4;

            var col = sawGo.AddComponent<CircleCollider2D>();
            col.radius = 0.72f;

            sawGo.AddComponent<Hazard>();
            var track = sawGo.AddComponent<TrackBuzzsaw>();
            var so = new SerializedObject(track);
            so.FindProperty("localPointA").vector2Value = localA;
            so.FindProperty("localPointB").vector2Value = localB;
            so.FindProperty("moveSpeed").floatValue = moveSpeed;
            so.FindProperty("bladeVisual").objectReferenceValue = bladeVis.transform;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void PlaceDropLogCrane(string name, Vector3 knotWorldPos, Vector3 bundleWorldPos, float roofY, float bundleWidth, bool useTargetLandingY, float targetLandingY, int enemyLayer, int groundLayer, Dictionary<string, Sprite> protoSprites)
        {
            var craneRoot = new GameObject(name);
            craneRoot.transform.position = knotWorldPos;

            float anchorRoofY = roofY + 0.25f;
            float minRopeY = Mathf.Abs(bundleWorldPos.x - knotWorldPos.x) < 0.35f
                ? Mathf.Min(bundleWorldPos.y, knotWorldPos.y)
                : bundleWorldPos.y;
            float ropeHeight = Mathf.Max(0.5f, anchorRoofY - minRopeY);
            var ropeGo = new GameObject("RopeVisual");
            ropeGo.transform.SetParent(craneRoot.transform, true);
            ropeGo.transform.position = new Vector3(bundleWorldPos.x, (anchorRoofY + minRopeY) * 0.5f, 0f);
            ropeGo.transform.localScale = new Vector3(1f, ropeHeight, 1f);
            var rsr = ropeGo.AddComponent<SpriteRenderer>();
            rsr.sprite = protoSprites["proto_rope_seg"];
            rsr.sortingOrder = -4;

            if (Mathf.Abs(bundleWorldPos.x - knotWorldPos.x) >= 0.35f)
            {
                float knotRopeH = Mathf.Max(0.5f, anchorRoofY - knotWorldPos.y);
                var knotRopeGo = new GameObject("KnotRopeVisual");
                knotRopeGo.transform.position = new Vector3(knotWorldPos.x, (anchorRoofY + knotWorldPos.y) * 0.5f, 0f);
                knotRopeGo.transform.localScale = new Vector3(1f, knotRopeH, 1f);
                knotRopeGo.transform.SetParent(ropeGo.transform, true);
                var krsr = knotRopeGo.AddComponent<SpriteRenderer>();
                krsr.sprite = protoSprites["proto_rope_seg"];
                krsr.sortingOrder = -4;
            }

            var bundleGo = new GameObject("LogBundle") { layer = groundLayer };
            bundleGo.transform.SetParent(craneRoot.transform, true);
            bundleGo.transform.position = bundleWorldPos;
            bundleGo.transform.localScale = new Vector3(bundleWidth / 3.0f, 1.0f, 1f);
            var bsr = bundleGo.AddComponent<SpriteRenderer>();
            bsr.sprite = protoSprites["proto_log_stack"];
            bsr.sortingOrder = 4;
            var bundleCol = bundleGo.AddComponent<BoxCollider2D>();
            bundleCol.size = new Vector2(2.9f, 1.15f);
            bundleCol.usedByEffector = true;
            var pe = bundleGo.AddComponent<PlatformEffector2D>();
            pe.useOneWay = true;
            pe.surfaceArc = 160f;

            var knotGo = new GameObject("HitKnot") { layer = enemyLayer };
            knotGo.transform.SetParent(craneRoot.transform, true);
            knotGo.transform.position = knotWorldPos;
            var ksr = knotGo.AddComponent<SpriteRenderer>();
            ksr.sprite = protoSprites["proto_crane_knot"];
            ksr.sortingOrder = 7;
            var kcol = knotGo.AddComponent<BoxCollider2D>();
            kcol.isTrigger = true;
            kcol.size = new Vector2(1.4f, 1.6f);

            var crane = knotGo.AddComponent<DropLogCrane>();
            var so = new SerializedObject(crane);
            so.FindProperty("logBundle").objectReferenceValue = bundleGo.transform;
            so.FindProperty("ropeVisual").objectReferenceValue = ropeGo.transform;
            so.FindProperty("useTargetLandingY").boolValue = useTargetLandingY;
            so.FindProperty("targetLandingY").floatValue = targetLandingY;
            so.FindProperty("crushBoxSize").vector2Value = new Vector2(bundleWidth + 0.5f, 1.5f);
            so.FindProperty("enemyMask").intValue = 1 << enemyLayer;
            so.FindProperty("groundMask").intValue = 1 << groundLayer;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static Dictionary<string, Sprite> BuildWarehouseProtoSprites()
        {
            const string dir = ArtRoot + "/Environment/WarehouseProto";
            EnsureDir(dir);
            var result = new Dictionary<string, Sprite>();

            Sprite MakePng(string key, int w, int h, Vector2 pivot, System.Action<Texture2D> draw)
            {
                string path = $"{dir}/{key}.png";
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                var clear = new Color32[w * h];
                tex.SetPixels32(clear);
                draw(tex);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                ConfigureSingleSprite(path, pivot);
                var sp = LoadSprite(path);
                result[key] = sp;
                return sp;
            }

            void FillRect(Texture2D tex, int x0, int y0, int x1, int y1, Color c)
            {
                for (int y = Mathf.Max(0, y0); y <= Mathf.Min(tex.height - 1, y1); y++)
                    for (int x = Mathf.Max(0, x0); x <= Mathf.Min(tex.width - 1, x1); x++)
                        tex.SetPixel(x, y, c);
            }

            Color barkDark = new Color32(42, 26, 20, 255);
            Color barkMid = new Color32(92, 56, 36, 255);
            Color woodLight = new Color32(200, 141, 85, 255);
            Color woodRing = new Color32(158, 102, 56, 255);
            Color woodHi = new Color32(236, 198, 138, 255);
            Color ropeLime = new Color32(229, 245, 156, 255);
            Color ropeShade = new Color32(162, 184, 92, 255);

            MakePng("proto_roll_log", 32, 32, new Vector2(0.5f, 0.5f), tex =>
            {
                float cx = 15.5f, cy = 15.5f;
                for (int y = 0; y < 32; y++)
                    for (int x = 0; x < 32; x++)
                    {
                        float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                        if (d > 14.8f) continue;
                        if (d >= 13.3f) tex.SetPixel(x, y, barkDark);
                        else if (d >= 11.2f) tex.SetPixel(x, y, barkMid);
                        else if ((int)d % 3 == 0 && d > 2f) tex.SetPixel(x, y, woodRing);
                        else tex.SetPixel(x, y, (y - cy) - (x - cx) > 6f ? woodHi : woodLight);
                    }
            });

            MakePng("proto_log_stack", 48, 32, new Vector2(0.5f, 0.5f), tex =>
            {
                void DrawHorizontalLog(int y0, int y1, int x0, int x1)
                {
                    FillRect(tex, x0, y0, x1, y1, barkMid);
                    FillRect(tex, x0, y1 - 1, x1, y1, barkDark);
                    FillRect(tex, x0, y0, x1, y0 + 1, barkDark);
                    FillRect(tex, x0 + 1, y0 + 2, x0 + 6, y1 - 2, woodLight);
                    FillRect(tex, x1 - 6, y0 + 2, x1 - 1, y1 - 2, woodRing);
                }
                DrawHorizontalLog(2, 13, 1, 23);
                DrawHorizontalLog(2, 13, 24, 46);
                DrawHorizontalLog(14, 25, 11, 36);
                FillRect(tex, 15, 2, 17, 25, ropeLime);
                FillRect(tex, 30, 2, 32, 25, ropeLime);
            });

            MakePng("proto_buzzsaw", 28, 28, new Vector2(0.5f, 0.5f), tex =>
            {
                Color rimRed = new Color32(217, 66, 56, 255);
                Color steel = new Color32(198, 212, 222, 255);
                Color steelMid = new Color32(126, 145, 160, 255);
                Color hubDark = new Color32(37, 42, 48, 255);
                float cx = 13.5f, cy = 13.5f;
                for (int y = 0; y < 28; y++)
                    for (int x = 0; x < 28; x++)
                    {
                        float dx = x - cx, dy = y - cy;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float ang = Mathf.Atan2(dy, dx);
                        float tooth = 11.2f + (Mathf.Sin(ang * 10f) > 0.1f ? 2.4f : 0f);
                        if (d > tooth) continue;
                        if (d <= 2.2f) tex.SetPixel(x, y, ropeLime);
                        else if (d <= 4.5f) tex.SetPixel(x, y, hubDark);
                        else if (d >= 11.3f) tex.SetPixel(x, y, rimRed);
                        else tex.SetPixel(x, y, d > 8.2f ? steel : steelMid);
                    }
            });

            MakePng("proto_saw_rail", 16, 8, new Vector2(0.5f, 0.5f), tex =>
            {
                FillRect(tex, 0, 1, 15, 5, new Color32(37, 42, 48, 255));
                FillRect(tex, 0, 4, 15, 5, new Color32(102, 118, 132, 255));
                tex.SetPixel(3, 3, new Color32(180, 194, 204, 255));
                tex.SetPixel(12, 3, new Color32(180, 194, 204, 255));
            });

            MakePng("proto_rafter_tie", 24, 24, new Vector2(0.5f, 0.5f), tex =>
            {
                FillRect(tex, 0, 9, 23, 14, barkMid);
                FillRect(tex, 9, 0, 14, 23, barkMid);
                FillRect(tex, 7, 7, 16, 16, barkDark);
                FillRect(tex, 8, 8, 15, 15, ropeLime);
                FillRect(tex, 9, 9, 14, 11, ropeShade);
            });

            MakePng("proto_hanging_lamp", 16, 32, new Vector2(0.5f, 0.5f), tex =>
            {
                Color iron = new Color32(42, 46, 52, 255);
                FillRect(tex, 7, 19, 8, 31, iron);
                FillRect(tex, 4, 15, 11, 18, iron);
                FillRect(tex, 5, 13, 10, 15, new Color32(255, 224, 130, 255));
                for (int y = 2; y < 17; y++)
                    for (int x = 1; x < 15; x++)
                    {
                        float d = Mathf.Sqrt((x - 7.5f) * (x - 7.5f) + (y - 10f) * (y - 10f));
                        if (d < 7.2f && tex.GetPixel(x, y).a < 0.1f)
                        {
                            byte a = (byte)Mathf.Clamp((int)((1f - d / 7.2f) * 140f), 0, 140);
                            tex.SetPixel(x, y, new Color32(255, 210, 105, a));
                        }
                    }
            });

            MakePng("proto_crane_knot", 16, 16, new Vector2(0.5f, 0.5f), tex =>
            {
                FillRect(tex, 6, 0, 9, 15, ropeShade);
                FillRect(tex, 4, 4, 11, 11, ropeLime);
                FillRect(tex, 5, 6, 10, 9, new Color32(232, 93, 63, 255));
            });

            MakePng("proto_rope_seg", 4, 16, new Vector2(0.5f, 0.5f), tex =>
            {
                FillRect(tex, 1, 0, 2, 15, new Color32(168, 134, 88, 255));
                for (int y = 0; y < 16; y += 3) tex.SetPixel(1, y, new Color32(118, 90, 56, 255));
            });

            MakePng("proto_chasm_shadow", 32, 64, new Vector2(0.5f, 0.5f), tex =>
            {
                for (int y = 0; y < 64; y++)
                {
                    int band = y / 4; // stepped pixel-art bands from bottom (0) to top (15)
                    int baseAlpha = band >= 14 ? 0
                        : band == 13 ? 45
                        : band == 12 ? 95
                        : band == 11 ? 145
                        : band == 10 ? 190
                        : band == 9 ? 225
                        : 250;
                    for (int x = 0; x < 32; x++)
                    {
                        if (baseAlpha == 0) continue;
                        int wallExtra = (x < 4 || x >= 28) ? 30 : 0;
                        byte a = (byte)Mathf.Min(252, baseAlpha + wallExtra);
                        tex.SetPixel(x, y, baseAlpha >= 245 ? new Color32(5, 9, 11, a) : new Color32(9, 17, 20, a));
                    }
                }
            });

            return result;
        }

        internal static GameObject BuildStage1AxeProjectilePrefab()
        {
            const string prefabPath = "Assets/Project/Prefabs/Enemies/Axe_Projectile_Stage1.prefab";
            var root = new GameObject("Axe_Projectile_Stage1") { layer = LayerMask.NameToLayer("Enemy") };
            root.transform.localScale = Vector3.one;

            var sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite(ArtRoot + "/Characters/Enemies/axe_projectile.png");
            sr.sortingOrder = 12;

            var rb = root.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.useFullKinematicContacts = true;
            rb.gravityScale = 0f;

            var col = root.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.45f;

            var proj = root.AddComponent<AxeProjectile>();
            var so = new SerializedObject(proj);
            so.FindProperty("speed").floatValue = 10.5f;
            so.FindProperty("spinSpeed").floatValue = 720f;
            so.FindProperty("damage").floatValue = 1f;
            so.FindProperty("lifetime").floatValue = 3.5f;
            so.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        internal readonly struct TutorialUiRefs
        {
            public readonly CanvasGroup BannerGroup;
            public readonly Text BannerBadge;
            public readonly Text BannerBody;
            public readonly GameObject ModalRoot;
            public readonly Text ModalTitle;
            public readonly Text ModalBody;
            public readonly Text ModalContinue;
            public readonly GameObject[] KeyPills;
            public readonly Text[] KeySeps;

            public TutorialUiRefs(CanvasGroup bg, Text bb, Text body, GameObject mr, Text mt, Text mb, Text mc, GameObject[] pills, Text[] seps)
            {
                BannerGroup = bg; BannerBadge = bb; BannerBody = body;
                ModalRoot = mr; ModalTitle = mt; ModalBody = mb; ModalContinue = mc;
                KeyPills = pills; KeySeps = seps;
            }
        }

        internal static TutorialUiRefs WireHudAndFlow(GameObject heroGo, GoalZone goalZone, string nextSceneName = "Stage_1_2", string nextButtonLabel = "")
        {
            var hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Project/Prefabs/UI/HUD_Canvas.prefab");
            GameObject hudGo = null;
            GameObject resultPanel = null;
            Text resultText = null;
            Button retryBtn = null;
            Button menuBtn = null;
            GameObject pausePanelGo = null;
            Button pauseResumeBtn = null;
            Button pauseRestartBtn = null;
            Button pauseLobbyBtn = null;
            Button pauseToggleControlsBtn = null;
            Button pauseToggleMusicBtn = null;
            GameObject controlsHudStripGo = null;
            TutorialUiRefs tutUi = default;

            if (hudPrefab != null)
            {
                hudGo = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab);
                var hud = hudGo.GetComponentInChildren<HudController>();
                if (hud != null)
                {
                    var soHud = new SerializedObject(hud);
                    soHud.FindProperty("playerHealth").objectReferenceValue = heroGo.GetComponent<PlayerHealth>();
                    soHud.FindProperty("playerAdrenaline").objectReferenceValue = heroGo.GetComponent<PlayerAdrenaline>();
                    soHud.FindProperty("playerController").objectReferenceValue = heroGo.GetComponent<OrangutanController>();
                    soHud.ApplyModifiedPropertiesWithoutUndo();
                }

                var reticle = hudGo.GetComponentInChildren<CursorReticle>(true);
                if (reticle != null)
                {
                    var soReticle = new SerializedObject(reticle);
                    soReticle.FindProperty("playerController").objectReferenceValue = heroGo.GetComponent<OrangutanController>();
                    soReticle.ApplyModifiedPropertiesWithoutUndo();
                }

                var panelTf = hudGo.transform.Find("Result_Panel") ?? hudGo.transform.Find("ResultPanel");
                if (panelTf != null)
                {
                    resultPanel = panelTf.gameObject;
                    var modalTf = panelTf.Find("Result_Modal") ?? panelTf;
                    var titleTf = modalTf.Find("Result_Title") ?? panelTf.Find("Result_Title");
                    resultText = titleTf != null ? titleTf.GetComponent<Text>() : panelTf.GetComponentInChildren<Text>(true);
                    var retryTf = modalTf.Find("Retry_Button") ?? panelTf.Find("Retry_Button");
                    retryBtn = retryTf != null ? retryTf.GetComponent<Button>() : panelTf.GetComponentInChildren<Button>(true);
                }

                var menuBtnTf = hudGo.transform.Find("Menu_Button");
                menuBtn = menuBtnTf != null ? menuBtnTf.GetComponent<Button>() : null;

                var pausePanelTf = hudGo.transform.Find("PauseMenu_Panel");
                pausePanelGo = pausePanelTf != null ? pausePanelTf.gameObject : null;
                var pauseModalTf = pausePanelTf != null ? (pausePanelTf.Find("Pause_Modal") ?? pausePanelTf) : null;
                pauseResumeBtn = pauseModalTf != null ? pauseModalTf.Find("Pause_Resume_Button")?.GetComponent<Button>() : null;
                pauseRestartBtn = pauseModalTf != null ? pauseModalTf.Find("Pause_Restart_Button")?.GetComponent<Button>() : null;
                pauseLobbyBtn = pauseModalTf != null ? pauseModalTf.Find("Pause_Lobby_Button")?.GetComponent<Button>() : null;
                pauseToggleControlsBtn = pauseModalTf != null ? pauseModalTf.Find("Pause_ToggleControls_Button")?.GetComponent<Button>() : null;
                pauseToggleMusicBtn = pauseModalTf != null ? pauseModalTf.Find("Pause_ToggleMusic_Button")?.GetComponent<Button>() : null;
                controlsHudStripGo = hudGo.transform.Find("Controls_HUD_Strip")?.gameObject;

                tutUi = CreateTutorialUi(hudGo.transform);
            }

            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                var esGo = new GameObject("EventSystem");
                esGo.AddComponent<EventSystem>();
                esGo.AddComponent<InputSystemUIInputModule>();
            }

            var flow = hudGo != null ? hudGo.GetComponent<StageFlowManager>() : null;
            if (flow == null)
            {
                var flowGo = new GameObject("StageFlowManager");
                flow = flowGo.AddComponent<StageFlowManager>();
            }
            var soFlow = new SerializedObject(flow);
            soFlow.FindProperty("playerHealth").objectReferenceValue = heroGo.GetComponent<PlayerHealth>();
            soFlow.FindProperty("goalZone").objectReferenceValue = goalZone;
            if (resultPanel != null) soFlow.FindProperty("resultPanel").objectReferenceValue = resultPanel;
            if (resultText != null) soFlow.FindProperty("resultTitleText").objectReferenceValue = resultText;
            if (retryBtn != null) soFlow.FindProperty("retryButton").objectReferenceValue = retryBtn;
            if (menuBtn != null) soFlow.FindProperty("menuButton").objectReferenceValue = menuBtn;
            if (pausePanelGo != null) soFlow.FindProperty("pausePanel").objectReferenceValue = pausePanelGo;
            if (pauseResumeBtn != null) soFlow.FindProperty("pauseResumeButton").objectReferenceValue = pauseResumeBtn;
            if (pauseRestartBtn != null) soFlow.FindProperty("pauseRestartButton").objectReferenceValue = pauseRestartBtn;
            if (pauseLobbyBtn != null) soFlow.FindProperty("pauseLobbyButton").objectReferenceValue = pauseLobbyBtn;
            if (pauseToggleControlsBtn != null) soFlow.FindProperty("pauseToggleControlsButton").objectReferenceValue = pauseToggleControlsBtn;
            if (pauseToggleMusicBtn != null) soFlow.FindProperty("pauseToggleMusicButton").objectReferenceValue = pauseToggleMusicBtn;
            if (controlsHudStripGo != null) soFlow.FindProperty("controlsHudStrip").objectReferenceValue = controlsHudStripGo;
            soFlow.FindProperty("nextSceneName").stringValue = nextSceneName ?? string.Empty;
            soFlow.FindProperty("nextButtonLabel").stringValue = nextButtonLabel ?? string.Empty;
            soFlow.ApplyModifiedPropertiesWithoutUndo();

            return tutUi;
        }

        private static TutorialUiRefs CreateTutorialUi(Transform canvasRoot)
        {
            Font fontBold = LoadPixelFont(ArtRoot + "/UI/Fonts/Silkscreen-Bold.ttf");
            Font fontReg = LoadPixelFont(ArtRoot + "/UI/Fonts/Silkscreen-Regular.ttf");
            Sprite pillSpr = LoadSprite(ArtRoot + "/UI/ui_keycap_pill.png");

            GameObject BuildKeyPill(string pillName, Transform parent, int fontSize, int padX, int padT, int padB, out Text labelTxt)
            {
                var pillGo = new GameObject(pillName);
                pillGo.transform.SetParent(parent, false);
                var pillRect = pillGo.AddComponent<RectTransform>();
                pillRect.anchorMin = new Vector2(0.5f, 0.5f);
                pillRect.anchorMax = new Vector2(0.5f, 0.5f);

                var pillImg = pillGo.AddComponent<UnityEngine.UI.Image>();
                pillImg.sprite = pillSpr;
                pillImg.type = UnityEngine.UI.Image.Type.Sliced;
                pillImg.color = Color.white;
                pillImg.raycastTarget = false;

                var hlg = pillGo.AddComponent<HorizontalLayoutGroup>();
                hlg.padding = new RectOffset(padX, padX, padT, padB);
                hlg.childAlignment = TextAnchor.MiddleCenter;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = false;
                hlg.childForceExpandHeight = false;

                var csf = pillGo.AddComponent<ContentSizeFitter>();
                csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
                csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

                var textGo = new GameObject("KeyBadge_Text");
                textGo.transform.SetParent(pillGo.transform, false);
                labelTxt = textGo.AddComponent<Text>();
                labelTxt.font = fontBold;
                labelTxt.fontSize = fontSize;
                labelTxt.alignment = TextAnchor.MiddleCenter;
                labelTxt.color = new Color(1f, 0.847f, 0.459f, 1f); // #FFD875
                labelTxt.raycastTarget = false;
                var sh = textGo.AddComponent<Shadow>();
                sh.effectColor = new Color(0.161f, 0.110f, 0.102f, 0.95f);
                sh.effectDistance = new Vector2(2f, -2f);
                return pillGo;
            }

            Text AddPixelText(string objName, Transform parent, Vector2 pos, Vector2 size, Font font, int fontSize, Color col, float lineSpacing = 1.15f)
            {
                var go = new GameObject(objName);
                go.transform.SetParent(parent, false);
                var rt = go.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = pos;
                rt.sizeDelta = size;
                var txt = go.AddComponent<Text>();
                txt.font = font;
                txt.fontSize = fontSize;
                txt.lineSpacing = lineSpacing;
                txt.alignment = TextAnchor.MiddleCenter;
                txt.color = col;
                txt.raycastTarget = false;
                var sh = go.AddComponent<Shadow>();
                sh.effectColor = new Color(0.102f, 0.149f, 0.169f, 0.95f);
                sh.effectDistance = new Vector2(2f, -2f);
                return txt;
            }

            // 1. Upper-Center Reminder Banner (clear of Top-Left HUD & Top-Right Style Popup)
            var panelGo = new GameObject("TutorialBanner_Panel");
            panelGo.transform.SetParent(canvasRoot, false);
            var rect = panelGo.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -24f);
            rect.sizeDelta = new Vector2(800f, 180f);

            var bg = panelGo.AddComponent<UnityEngine.UI.Image>();
            bg.sprite = LoadSprite(ArtRoot + "/UI/ui_panel_plaque.png");
            bg.type = UnityEngine.UI.Image.Type.Sliced;
            bg.color = Color.white;
            bg.raycastTarget = false;

            var group = panelGo.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            var pill = BuildKeyPill("KeyBadge_Pill", panelGo.transform, 24, 22, 8, 10, out var badge);
            pill.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 38f);
            var body = AddPixelText("Body_Text", panelGo.transform, new Vector2(0f, -26f), new Vector2(720f, 80f),
                fontReg, 24, new Color(0.992f, 0.878f, 0.749f, 1f), lineSpacing: 1.2f);

            // 2. Translucent Top-Center Tutorial Card (consistent position with upper-center reminder banner)
            var modalRoot = new GameObject("TutorialModal_Panel");
            modalRoot.transform.SetParent(canvasRoot, false);
            var mRootRt = modalRoot.AddComponent<RectTransform>();
            mRootRt.anchorMin = Vector2.zero;
            mRootRt.anchorMax = Vector2.one;
            mRootRt.offsetMin = Vector2.zero;
            mRootRt.offsetMax = Vector2.zero;
            var scrim = modalRoot.AddComponent<UnityEngine.UI.Image>();
            scrim.color = new Color(0.102f, 0.149f, 0.169f, 0.22f);
            scrim.raycastTarget = true;

            var cardGo = new GameObject("Modal_Card");
            cardGo.transform.SetParent(modalRoot.transform, false);
            var cardRt = cardGo.AddComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 1f);
            cardRt.anchorMax = new Vector2(0.5f, 1f);
            cardRt.pivot = new Vector2(0.5f, 1f);
            cardRt.anchoredPosition = new Vector2(0f, -24f);
            cardRt.sizeDelta = new Vector2(800f, 256f);
            var cardImg = cardGo.AddComponent<UnityEngine.UI.Image>();
            cardImg.sprite = LoadSprite(ArtRoot + "/UI/ui_panel_plaque.png");
            cardImg.type = UnityEngine.UI.Image.Type.Sliced;
            cardImg.color = new Color(1f, 1f, 1f, 0.86f);

            var modalTitle = AddPixelText("Modal_Title", cardGo.transform, new Vector2(0f, 78f), new Vector2(720f, 34f),
                fontBold, 24, new Color(0.812f, 0.910f, 0.573f, 1f));

            var keyRowGo = new GameObject("Modal_KeycapRow");
            keyRowGo.transform.SetParent(cardGo.transform, false);
            var keyRowRt = keyRowGo.AddComponent<RectTransform>();
            keyRowRt.anchorMin = new Vector2(0.5f, 0.5f);
            keyRowRt.anchorMax = new Vector2(0.5f, 0.5f);
            keyRowRt.anchoredPosition = new Vector2(0f, 26f);
            keyRowRt.sizeDelta = new Vector2(720f, 56f);
            var rowHlg = keyRowGo.AddComponent<HorizontalLayoutGroup>();
            rowHlg.childAlignment = TextAnchor.MiddleCenter;
            rowHlg.spacing = 14f;
            rowHlg.childControlWidth = false;
            rowHlg.childControlHeight = false;
            rowHlg.childForceExpandWidth = false;
            rowHlg.childForceExpandHeight = false;

            var pills = new GameObject[4];
            var seps = new Text[3];
            for (int i = 0; i < 4; i++)
            {
                pills[i] = BuildKeyPill($"KeyPill_{i}", keyRowGo.transform, 24, 22, 8, 10, out _);
                if (i < 3)
                {
                    seps[i] = AddPixelText($"KeySep_{i}", keyRowGo.transform, Vector2.zero, new Vector2(30f, 44f),
                        fontBold, 24, new Color(0.812f, 0.910f, 0.573f, 1f));
                    seps[i].text = "+";
                }
            }

            var modalBody = AddPixelText("Modal_Body", cardGo.transform, new Vector2(0f, -36f), new Vector2(720f, 72f),
                fontReg, 24, new Color(0.992f, 0.878f, 0.749f, 1f), lineSpacing: 1.15f);
            var modalContinue = AddPixelText("Modal_Continue", cardGo.transform, new Vector2(0f, -86f), new Vector2(720f, 28f),
                fontBold, 16, new Color(0.635f, 0.800f, 0.447f, 1f));
            modalContinue.text = "TEKAN [SPACE] / [KLIK] UNTUK LANJUT";
            modalRoot.SetActive(false);

            return new TutorialUiRefs(group, badge, body, modalRoot, modalTitle, modalBody, modalContinue, pills, seps);
        }

        internal static void PlaceTutorialZone(string name, string modalTitle, bool showCenterModal, Vector2 center, Vector2 size,
            string keyBadge, string msg, TutorialUiRefs ui,
            bool useFocus = false, Vector2 focusPoint = default, float focusOrtho = 6.6f, float focusBlend = 0.45f,
            string afterPyBadge = "", string afterPyMsg = "",
            bool useAfterPyFocus = false, Vector2 afterPyFocusPoint = default, float afterPyOrtho = 7.3f,
            bool useHighlight = false, Vector2 highlightPos = default, Vector2 highlightSize = default, Color? highlightColor = null,
            bool requireHornbill = false, Transform highlightTarget = null, Vector2 highlightTargetOffset = default)
        {
            var go = new GameObject(name);
            go.transform.position = new Vector3(center.x, center.y, 0f);
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = size;

            var tz = go.AddComponent<TutorialZone>();
            var so = new SerializedObject(tz);
            so.FindProperty("tutorialId").stringValue = name;
            so.FindProperty("modalTitle").stringValue = modalTitle;
            so.FindProperty("showCenterModal").boolValue = showCenterModal;
            so.FindProperty("keyBadge").stringValue = keyBadge;
            so.FindProperty("messageText").stringValue = msg;
            so.FindProperty("afterPythonKeyBadge").stringValue = afterPyBadge;
            so.FindProperty("afterPythonMessage").stringValue = afterPyMsg;
            so.FindProperty("useCameraFocus").boolValue = useFocus;
            so.FindProperty("focusWorldPoint").vector2Value = focusPoint;
            so.FindProperty("focusOrthoSize").floatValue = focusOrtho;
            so.FindProperty("focusBlend").floatValue = focusBlend;
            so.FindProperty("useAfterPythonFocus").boolValue = useAfterPyFocus;
            so.FindProperty("afterPythonFocusPoint").vector2Value = afterPyFocusPoint;
            so.FindProperty("afterPythonOrthoSize").floatValue = afterPyOrtho;
            so.FindProperty("useTargetHighlight").boolValue = useHighlight;
            so.FindProperty("highlightWorldPos").vector2Value = highlightPos;
            so.FindProperty("highlightSize").vector2Value = highlightSize == default ? new Vector2(2.2f, 2.2f) : highlightSize;
            so.FindProperty("highlightColor").colorValue = highlightColor ?? new Color(1f, 0.847f, 0.459f, 1f);
            so.FindProperty("requireHornbillUnlocked").boolValue = requireHornbill;
            if (highlightTarget != null) so.FindProperty("highlightTarget").objectReferenceValue = highlightTarget;
            so.FindProperty("highlightTargetOffset").vector2Value = highlightTargetOffset;
            if (ui.BannerGroup != null) so.FindProperty("bannerGroup").objectReferenceValue = ui.BannerGroup;
            if (ui.BannerBadge != null) so.FindProperty("badgeText").objectReferenceValue = ui.BannerBadge;
            if (ui.BannerBody != null) so.FindProperty("bodyText").objectReferenceValue = ui.BannerBody;
            if (ui.ModalRoot != null) so.FindProperty("modalRoot").objectReferenceValue = ui.ModalRoot;
            if (ui.ModalTitle != null) so.FindProperty("modalTitleText").objectReferenceValue = ui.ModalTitle;
            if (ui.ModalBody != null) so.FindProperty("modalBodyText").objectReferenceValue = ui.ModalBody;
            if (ui.ModalContinue != null) so.FindProperty("modalContinueText").objectReferenceValue = ui.ModalContinue;
            if (ui.KeyPills != null)
            {
                var pArr = so.FindProperty("modalKeyPills");
                pArr.arraySize = ui.KeyPills.Length;
                for (int i = 0; i < ui.KeyPills.Length; i++) pArr.GetArrayElementAtIndex(i).objectReferenceValue = ui.KeyPills[i];
            }
            if (ui.KeySeps != null)
            {
                var sArr = so.FindProperty("modalKeySeps");
                sArr.arraySize = ui.KeySeps.Length;
                for (int i = 0; i < ui.KeySeps.Length; i++) sArr.GetArrayElementAtIndex(i).objectReferenceValue = ui.KeySeps[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static GameObject CreateTilemapLayer(string name, Transform parent, int layer, int sortOrder)
        {
            var go = new GameObject(name) { layer = layer };
            go.transform.SetParent(parent, false);
            go.AddComponent<Tilemap>();
            var tr = go.AddComponent<TilemapRenderer>();
            tr.sortingOrder = sortOrder;
            var defaultMat = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
            if (defaultMat != null) tr.sharedMaterial = defaultMat;
            return go;
        }

        internal static void PaintAbandonedWoodenBridge(
            Tilemap structBack,
            Tilemap foliageBack,
            Dictionary<string, Tile> t,
            int xStart,
            int xEnd,
            int deckY,
            int bottomY,
            bool groundedBase,
            bool addVines = true)
        {
            if (xEnd < xStart) (xStart, xEnd) = (xEnd, xStart);
            int span = xEnd - xStart;
            int postCount = span == 0 ? 1 : (span <= 6 ? 2 : Mathf.CeilToInt(span / 6f) + 1);
            var posts = new int[postCount];
            for (int i = 0; i < postCount; i++)
            {
                posts[i] = postCount == 1 ? xStart : Mathf.RoundToInt(Mathf.Lerp(xStart, xEnd, i / (float)(postCount - 1)));
            }

            foreach (int px in posts)
            {
                if (groundedBase)
                {
                    structBack.SetTile(new Vector3Int(px, bottomY, 0), t["stilt_post_base"]);
                    for (int y = bottomY + 1; y <= deckY; y++) structBack.SetTile(new Vector3Int(px, y, 0), t["stilt_post"]);
                }
                else
                {
                    for (int y = bottomY; y <= deckY; y++) structBack.SetTile(new Vector3Int(px, y, 0), t["stilt_post"]);
                }
            }

            for (int s = 0; s < posts.Length - 1; s++)
            {
                int pL = posts[s];
                int pR = posts[s + 1];
                int innerWidth = pR - pL - 1;
                if (innerWidth <= 0) continue;

                if (addVines && foliageBack != null && deckY - 1 > bottomY)
                {
                    int hash = Mathf.Abs(pL * 17 + deckY * 31);
                    int vx = (pL + pR) / 2;
                    foliageBack.SetTile(new Vector3Int(vx, deckY, 0), t["vine_top"]);
                    int len = 1 + (hash % 2);
                    if (len >= 2 && deckY - 2 > bottomY)
                    {
                        foliageBack.SetTile(new Vector3Int(vx, deckY - 1, 0), t["vine_mid"]);
                        foliageBack.SetTile(new Vector3Int(vx, deckY - 2, 0), t["vine_tip"]);
                    }
                    else
                    {
                        foliageBack.SetTile(new Vector3Int(vx, deckY - 1, 0), t["vine_tip"]);
                    }
                }
            }
        }

        internal static void PaintCrumblePilings(Tilemap structBack, Dictionary<string, Tile> t, int[] postXs, int topY, int bottomY, bool groundedBase)
        {
            if (postXs == null || postXs.Length == 0) return;
            PaintAbandonedWoodenBridge(structBack, null, t, postXs[0], postXs[postXs.Length - 1], topY, bottomY, groundedBase, addVines: false);
        }

        internal static void PlaceMapBoundaries(float leftEdgeX, float rightEdgeX, int groundLayer)
        {
            var parent = new GameObject("Map_Boundaries");
            var lowFriction = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Project/Art/Physics/LowFriction.physicsMaterial2D");
            foreach (var (name, x) in new[] { ("WorldBoundary_Left", leftEdgeX - 0.5f), ("WorldBoundary_Right", rightEdgeX + 0.5f) })
            {
                var wall = new GameObject(name) { layer = groundLayer };
                wall.transform.SetParent(parent.transform, false);
                wall.transform.position = new Vector3(x, 25f, 0f);
                var col = wall.AddComponent<BoxCollider2D>();
                col.size = new Vector2(1.0f, 110f);
                if (lowFriction != null) col.sharedMaterial = lowFriction;
            }

            // Full-map continuous pitfall safety net so falling anywhere never leaves player stuck out-of-bounds
            var pitFloor = new GameObject("Pitfall_WorldFloor");
            pitFloor.transform.SetParent(parent.transform, false);
            pitFloor.transform.position = new Vector3((leftEdgeX + rightEdgeX) * 0.5f, -10.5f, 0f);
            var pitCol = pitFloor.AddComponent<BoxCollider2D>();
            pitCol.isTrigger = true;
            pitCol.size = new Vector2((rightEdgeX - leftEdgeX) + 60f, 10f);
            pitFloor.AddComponent<PitfallZone>();
        }

        internal static void SyncTilemapCollider(TilemapCollider2D tc, CompositeCollider2D cc, bool useEffector)
        {
            tc.ProcessTilemapChanges();
            Physics2D.SyncTransforms();
            cc.GenerateGeometry();
            if (cc.pathCount == 0)
            {
                tc.compositeOperation = Collider2D.CompositeOperation.None;
                tc.usedByEffector = useEffector;
                tc.ProcessTilemapChanges();
                Physics2D.SyncTransforms();
            }
            EditorUtility.SetDirty(tc);
            EditorUtility.SetDirty(cc);
        }

        internal static void ConfigureSingleSprite(string assetPath, Vector2 pivot)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            var tis = new TextureImporterSettings();
            importer.ReadTextureSettings(tis);
            tis.spriteMode = (int)SpriteImportMode.Single;
            tis.spritePixelsPerUnit = 16f;
            tis.spriteAlignment = (int)SpriteAlignment.Custom;
            tis.spritePivot = pivot;
            importer.SetTextureSettings(tis);
            importer.SaveAndReimport();
        }

        internal static void ConfigureUiAssets()
        {
            ConfigurePixelFont(ArtRoot + "/UI/Fonts/Silkscreen-Regular.ttf");
            ConfigurePixelFont(ArtRoot + "/UI/Fonts/Silkscreen-Bold.ttf");

            ConfigureUiSprite(ArtRoot + "/UI/ui_portrait_frame.png");
            ConfigureUiSprite(ArtRoot + "/UI/ui_portrait_orangutan.png");
            ConfigureUiSprite(ArtRoot + "/UI/ui_leaf_full.png");
            ConfigureUiSprite(ArtRoot + "/UI/ui_leaf_empty.png");
            ConfigureUiSprite(ArtRoot + "/UI/ui_bar_frame.png", new Vector4(5, 3, 5, 3));
            ConfigureUiSprite(ArtRoot + "/UI/ui_bar_fill_adrenaline.png");
            ConfigureUiSprite(ArtRoot + "/UI/ui_bar_fill_heal.png");
            ConfigureUiSprite(ArtRoot + "/UI/ui_bar_fill_trail.png");
            ConfigureUiSprite(ArtRoot + "/UI/ui_crest_frame.png");
            ConfigureUiSprite(ArtRoot + "/UI/ui_icon_python.png");
            ConfigureUiSprite(ArtRoot + "/UI/ui_icon_hornbill.png");
            ConfigureUiSprite(ArtRoot + "/UI/ui_panel_plaque.png", new Vector4(10, 6, 10, 6));
            ConfigureUiSprite(ArtRoot + "/UI/ui_panel_modal.png", new Vector4(12, 12, 12, 12));
            ConfigureUiSprite(ArtRoot + "/UI/ui_keycap_pill.png", new Vector4(5, 4, 5, 3));
            ConfigureUiSprite(ArtRoot + "/UI/ui_button_wood.png", new Vector4(7, 5, 7, 4));
            ConfigureUiSprite(ArtRoot + "/UI/ui_reticle.png");
            AssetDatabase.Refresh();
        }

        private static void ConfigureUiSprite(string assetPath, Vector4 border = default)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            var tis = new TextureImporterSettings();
            importer.ReadTextureSettings(tis);
            tis.spriteMode = (int)SpriteImportMode.Single;
            tis.spritePixelsPerUnit = 25f;
            tis.spriteAlignment = (int)SpriteAlignment.Center;
            tis.spriteBorder = border;
            importer.SetTextureSettings(tis);
            importer.SaveAndReimport();
        }

        private static void ConfigurePixelFont(string assetPath)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(assetPath) as TrueTypeFontImporter;
            if (importer != null)
            {
                importer.fontRenderingMode = FontRenderingMode.HintedRaster;
                importer.fontTextureCase = FontTextureCase.Unicode;
                importer.SaveAndReimport();
            }

            var font = AssetDatabase.LoadAssetAtPath<Font>(assetPath);
            if (font != null && font.material != null && font.material.mainTexture != null)
            {
                font.material.mainTexture.filterMode = FilterMode.Point;
            }
        }

        internal static Font LoadPixelFont(string assetPath)
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(assetPath);
            if (font != null && font.material != null && font.material.mainTexture != null)
            {
                font.material.mainTexture.filterMode = FilterMode.Point;
                return font;
            }
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        internal static void RebuildHudCanvasPrefab()
        {
            const string prefabPath = "Assets/Project/Prefabs/UI/HUD_Canvas.prefab";
            EnsureDir("Assets/Project/Prefabs/UI");

            Font fontBold = LoadPixelFont(ArtRoot + "/UI/Fonts/Silkscreen-Bold.ttf");
            Font fontReg = LoadPixelFont(ArtRoot + "/UI/Fonts/Silkscreen-Regular.ttf");

            Sprite portraitFrameSpr = LoadSprite(ArtRoot + "/UI/ui_portrait_frame.png");
            Sprite portraitHeroSpr = LoadSprite(ArtRoot + "/UI/ui_portrait_orangutan.png");
            Sprite leafFullSpr = LoadSprite(ArtRoot + "/UI/ui_leaf_full.png");
            Sprite leafEmptySpr = LoadSprite(ArtRoot + "/UI/ui_leaf_empty.png");
            Sprite barFrameSpr = LoadSprite(ArtRoot + "/UI/ui_bar_frame.png");
            Sprite barAdrenalineSpr = LoadSprite(ArtRoot + "/UI/ui_bar_fill_adrenaline.png");
            Sprite barHealSpr = LoadSprite(ArtRoot + "/UI/ui_bar_fill_heal.png");
            Sprite barTrailSpr = LoadSprite(ArtRoot + "/UI/ui_bar_fill_trail.png");
            Sprite crestFrameSpr = LoadSprite(ArtRoot + "/UI/ui_crest_frame.png");
            Sprite pythonIconSpr = LoadSprite(ArtRoot + "/UI/ui_icon_python.png");
            Sprite hornbillIconSpr = LoadSprite(ArtRoot + "/UI/ui_icon_hornbill.png");
            Sprite modalSpr = LoadSprite(ArtRoot + "/UI/ui_panel_modal.png");
            Sprite plaqueSpr = LoadSprite(ArtRoot + "/UI/ui_panel_plaque.png");
            Sprite pillSpr = LoadSprite(ArtRoot + "/UI/ui_keycap_pill.png");
            Sprite buttonSpr = LoadSprite(ArtRoot + "/UI/ui_button_wood.png");
            Sprite reticleSpr = LoadSprite(ArtRoot + "/UI/ui_reticle.png");

            RectTransform MakeRectGo(string goName, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
            {
                var go = new GameObject(goName);
                go.transform.SetParent(parent, false);
                var rt = go.AddComponent<RectTransform>();
                rt.anchorMin = anchorMin;
                rt.anchorMax = anchorMax;
                rt.pivot = pivot;
                rt.anchoredPosition = pos;
                rt.sizeDelta = size;
                return rt;
            }

            UnityEngine.UI.Image AddImg(RectTransform rt, Sprite spr, UnityEngine.UI.Image.Type imgType = UnityEngine.UI.Image.Type.Simple, bool raycast = false)
            {
                var img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
                img.sprite = spr;
                img.type = imgType;
                img.color = Color.white;
                img.raycastTarget = raycast;
                return img;
            }

            Button MakeHudWoodButton(string btnName, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, string label, int fontSize)
            {
                var bRt = MakeRectGo(btnName, parent, anchor, anchor, pivot, pos, size);
                var bImg = AddImg(bRt, buttonSpr, UnityEngine.UI.Image.Type.Sliced, raycast: true);
                var bComp = bRt.gameObject.AddComponent<Button>();
                bComp.targetGraphic = bImg;
                var bCols = bComp.colors;
                bCols.normalColor = Color.white;
                bCols.highlightedColor = new Color(1f, 0.92f, 0.78f, 1f);
                bCols.selectedColor = new Color(1f, 0.92f, 0.78f, 1f);
                bCols.pressedColor = new Color(0.78f, 0.72f, 0.65f, 1f);
                bComp.colors = bCols;

                var bTxtRt = MakeRectGo("Text", bRt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                var bTxt = bTxtRt.gameObject.AddComponent<Text>();
                bTxt.font = fontBold;
                bTxt.fontSize = fontSize;
                bTxt.text = label;
                bTxt.alignment = TextAnchor.MiddleCenter;
                bTxt.color = new Color(1f, 0.847f, 0.459f, 1f);
                bTxt.raycastTarget = false;
                var bSh = bTxtRt.gameObject.AddComponent<Shadow>();
                bSh.effectColor = new Color(0.161f, 0.110f, 0.102f, 0.95f);
                bSh.effectDistance = new Vector2(2f, -2f);
                return bComp;
            }

            var root = new GameObject("HUD_Canvas");
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.referencePixelsPerUnit = 100f;
            canvas.sortingOrder = 10;

            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = 100f;
            root.AddComponent<GraphicRaycaster>();

            var hudCtrl = root.AddComponent<HudController>();

            // Top-Left HUD Cluster (safe margin 32, -28)
            var clusterRt = MakeRectGo("HUD_Cluster", root.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(32f, -28f), new Vector2(460f, 210f));

            var portraitFrameRt = MakeRectGo("Portrait_Frame", clusterRt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(112f, 112f));
            AddImg(portraitFrameRt, portraitFrameSpr);

            var portraitRt = MakeRectGo("Portrait_Orangutan", portraitFrameRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(88f, 88f));
            var portraitImg = AddImg(portraitRt, portraitHeroSpr);
            portraitImg.preserveAspect = true;

            // HP Leaf Row
            var leafIcons = new UnityEngine.UI.Image[5];
            for (int i = 0; i < 5; i++)
            {
                var leafRt = MakeRectGo($"Leaf_HP_{i + 1}", clusterRt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(124f + i * 54f, -8f), new Vector2(48f, 48f));
                leafIcons[i] = AddImg(leafRt, leafFullSpr);
            }

            // Adrenaline Bar + Trail + Heal Ready Badge
            var adrenRt = MakeRectGo("Adrenaline_Bar", clusterRt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(124f, -64f), new Vector2(248f, 40f));
            var adrenBgRt = MakeRectGo("Adrenaline_BG", adrenRt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            AddImg(adrenBgRt, barFrameSpr, UnityEngine.UI.Image.Type.Sliced);

            RectTransform MakeInsetFill(string fillName, Transform parent, Sprite spr)
            {
                var rt = fillName == null ? null : new GameObject(fillName).AddComponent<RectTransform>();
                rt.transform.SetParent(parent, false);
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = new Vector2(12f, 12f);
                rt.offsetMax = new Vector2(-12f, -12f);
                var img = AddImg(rt, spr, UnityEngine.UI.Image.Type.Filled);
                img.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
                img.fillOrigin = (int)UnityEngine.UI.Image.OriginHorizontal.Left;
                return rt;
            }

            var trailRt = MakeInsetFill("Adrenaline_Trail", adrenRt, barTrailSpr);
            var adrenFillRt = MakeInsetFill("Adrenaline_Fill", adrenRt, barAdrenalineSpr);

            var badgeRt = MakeRectGo("HealReady_Badge", adrenRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(258f, 0f), new Vector2(132f, 36f));
            AddImg(badgeRt, pillSpr, UnityEngine.UI.Image.Type.Sliced);
            var badgeTxtRt = MakeRectGo("Text", badgeRt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var badgeTxt = badgeTxtRt.gameObject.AddComponent<Text>();
            badgeTxt.font = fontBold;
            badgeTxt.fontSize = 16;
            badgeTxt.text = "HEAL [E]";
            badgeTxt.alignment = TextAnchor.MiddleCenter;
            badgeTxt.color = new Color(1f, 0.847f, 0.459f, 1f);
            badgeTxt.raycastTarget = false;
            var badgeShadow = badgeTxtRt.gameObject.AddComponent<Shadow>();
            badgeShadow.effectColor = new Color(0.161f, 0.110f, 0.102f, 0.95f);
            badgeShadow.effectDistance = new Vector2(2f, -2f);
            badgeRt.gameObject.SetActive(false);

            // Heal Cast Bar (hidden unless holding E)
            var healRt = MakeRectGo("Heal_Bar", clusterRt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(184f, -110f), new Vector2(200f, 36f));
            var healBgRt = MakeRectGo("Heal_BG", healRt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            AddImg(healBgRt, barFrameSpr, UnityEngine.UI.Image.Type.Sliced);
            var healFillRt = MakeInsetFill("Heal_Fill", healRt, barHealSpr);
            healRt.gameObject.SetActive(false);

            // Python Skill Medallion Slot
            var slotRt = MakeRectGo("Python_Skill_Slot", clusterRt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -124f), new Vector2(72f, 72f));
            AddImg(slotRt, crestFrameSpr);
            var pyIconRt = MakeRectGo("Python_Skill_Icon", slotRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(48f, 48f));
            var pyIconImg = AddImg(pyIconRt, pythonIconSpr);

            // Hornbill Double-Jump Skill Medallion Slot
            var hbSlotRt = MakeRectGo("Hornbill_Skill_Slot", clusterRt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(100f, -124f), new Vector2(72f, 72f));
            AddImg(hbSlotRt, crestFrameSpr);
            var hbIconRt = MakeRectGo("Hornbill_Skill_Icon", hbSlotRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(48f, 48f));
            var hbIconImg = AddImg(hbIconRt, hornbillIconSpr);

            // Python Unlock Toast (Top-Center)
            var pyPopRt = MakeRectGo("Python_Popup_Panel", root.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(620f, 100f));
            AddImg(pyPopRt, modalSpr, UnityEngine.UI.Image.Type.Sliced);
            var pyPopIconRt = MakeRectGo("Icon", pyPopRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(28f, 0f), new Vector2(48f, 48f));
            AddImg(pyPopIconRt, pythonIconSpr);

            var pyTitleRt = MakeRectGo("Title", pyPopRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(28f, 14f), new Vector2(500f, 32f));
            var pyTitleTxt = pyTitleRt.gameObject.AddComponent<Text>();
            pyTitleTxt.font = fontBold;
            pyTitleTxt.fontSize = 24;
            pyTitleTxt.text = "ULAR PITON BEBAS!";
            pyTitleTxt.alignment = TextAnchor.MiddleCenter;
            pyTitleTxt.color = new Color(0.812f, 0.910f, 0.573f, 1f); // #CFE892
            pyTitleTxt.raycastTarget = false;
            var pySubRt = MakeRectGo("Subtitle", pyPopRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(28f, -16f), new Vector2(510f, 28f));
            var pySubTxt = pySubRt.gameObject.AddComponent<Text>();
            pySubTxt.font = fontReg;
            pySubTxt.fontSize = 16;
            pySubTxt.text = "Tahan Klik Kanan untuk mengayun ke dahan!";
            pySubTxt.alignment = TextAnchor.MiddleCenter;
            pySubTxt.color = new Color(0.992f, 0.878f, 0.749f, 1f);
            pySubTxt.raycastTarget = false;
            pyPopRt.gameObject.SetActive(false);

            // Top-Right Menu Button
            MakeHudWoodButton("Menu_Button", root.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-32f, -28f), new Vector2(248f, 60f), "MENU [ESC]", 24);

            // Bottom-Left Compact Vertical Controls HUD Card
            var ctrlStripRt = MakeRectGo("Controls_HUD_Strip", root.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(32f, 24f), new Vector2(252f, 306f));
            var ctrlStripBg = AddImg(ctrlStripRt, plaqueSpr, UnityEngine.UI.Image.Type.Sliced, raycast: false);
            ctrlStripBg.color = new Color(1f, 1f, 1f, 0.86f);
            var ctrlStripVlg = ctrlStripRt.gameObject.AddComponent<VerticalLayoutGroup>();
            ctrlStripVlg.padding = new RectOffset(14, 14, 12, 12);
            ctrlStripVlg.spacing = 6f;
            ctrlStripVlg.childAlignment = TextAnchor.MiddleLeft;
            ctrlStripVlg.childControlWidth = true;
            ctrlStripVlg.childControlHeight = false;
            ctrlStripVlg.childForceExpandWidth = true;
            ctrlStripVlg.childForceExpandHeight = false;

            var controlHints = new (string key, string action)[]
            {
                ("A/D", "GERAK"),
                ("SPACE", "LOMPAT"),
                ("SHIFT", "DASH"),
                ("W/S", "PANJAT"),
                ("LMB", "SERANG"),
                ("RMB", "AYUN"),
                ("Q", "AUMAN"),
                ("E", "HEAL")
            };
            for (int cIdx = 0; cIdx < controlHints.Length; cIdx++)
            {
                var (keyLabel, actionLabel) = controlHints[cIdx];
                var itemRt = MakeRectGo($"Ctrl_{cIdx}", ctrlStripRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(224f, 30f));
                var itemHlg = itemRt.gameObject.AddComponent<HorizontalLayoutGroup>();
                itemHlg.spacing = 10f;
                itemHlg.childAlignment = TextAnchor.MiddleLeft;
                itemHlg.childControlWidth = false;
                itemHlg.childControlHeight = false;
                itemHlg.childForceExpandWidth = false;
                itemHlg.childForceExpandHeight = false;

                var keyPillRt = MakeRectGo("KeyPill", itemRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(96f, 28f));
                var keyPillImg = keyPillRt.gameObject.AddComponent<UnityEngine.UI.Image>();
                keyPillImg.sprite = pillSpr;
                keyPillImg.type = UnityEngine.UI.Image.Type.Sliced;
                keyPillImg.color = Color.white;
                keyPillImg.raycastTarget = false;

                var keyTxtRt = MakeRectGo("Key_Text", keyPillRt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                var keyTxt = keyTxtRt.gameObject.AddComponent<Text>();
                keyTxt.font = fontBold;
                keyTxt.fontSize = 16;
                keyTxt.text = keyLabel;
                keyTxt.alignment = TextAnchor.MiddleCenter;
                keyTxt.color = new Color(1f, 0.847f, 0.459f, 1f);
                keyTxt.raycastTarget = false;
                var keySh = keyTxtRt.gameObject.AddComponent<Shadow>();
                keySh.effectColor = new Color(0.161f, 0.110f, 0.102f, 0.95f);
                keySh.effectDistance = new Vector2(2f, -2f);

                var actRt = MakeRectGo("Action_Text", itemRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(114f, 28f));
                var actTxt = actRt.gameObject.AddComponent<Text>();
                actTxt.font = fontReg;
                actTxt.fontSize = 16;
                actTxt.text = actionLabel;
                actTxt.alignment = TextAnchor.MiddleLeft;
                actTxt.color = new Color(0.992f, 0.878f, 0.749f, 1f);
                actTxt.raycastTarget = false;
                var actSh = actRt.gameObject.AddComponent<Shadow>();
                actSh.effectColor = new Color(0.102f, 0.149f, 0.169f, 0.95f);
                actSh.effectDistance = new Vector2(2f, -2f);
            }

            // Pixel Crosshair Reticle
            var retRt = MakeRectGo("Cursor_Reticle", root.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(52f, 52f));
            AddImg(retRt, reticleSpr);
            retRt.gameObject.AddComponent<CursorReticle>();

            // Center Modal Result Panel
            var resPanelRt = MakeRectGo("Result_Panel", root.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var scrimImg = resPanelRt.gameObject.AddComponent<UnityEngine.UI.Image>();
            scrimImg.color = new Color(0.102f, 0.149f, 0.169f, 0.72f);

            var modalRt = MakeRectGo("Result_Modal", resPanelRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 380f));
            AddImg(modalRt, modalSpr, UnityEngine.UI.Image.Type.Sliced, raycast: true);

            var resTitleRt = MakeRectGo("Result_Title", modalRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 44f), new Vector2(660f, 190f));
            var resTitleTxt = resTitleRt.gameObject.AddComponent<Text>();
            resTitleTxt.font = fontBold;
            resTitleTxt.fontSize = 24;
            resTitleTxt.lineSpacing = 1.25f;
            resTitleTxt.text = "STAGE SELESAI";
            resTitleTxt.alignment = TextAnchor.MiddleCenter;
            resTitleTxt.color = new Color(0.992f, 0.878f, 0.749f, 1f);
            resTitleTxt.raycastTarget = false;
            var resShadow = resTitleRt.gameObject.AddComponent<Shadow>();
            resShadow.effectColor = new Color(0.102f, 0.149f, 0.169f, 0.95f);
            resShadow.effectDistance = new Vector2(2f, -2f);

            var btnRt = MakeRectGo("Retry_Button", modalRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -104f), new Vector2(360f, 72f));
            var btnImg = AddImg(btnRt, buttonSpr, UnityEngine.UI.Image.Type.Sliced, raycast: true);
            var btn = btnRt.gameObject.AddComponent<Button>();
            btn.targetGraphic = btnImg;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.92f, 0.78f, 1f);
            colors.selectedColor = new Color(1f, 0.92f, 0.78f, 1f);
            colors.pressedColor = new Color(0.78f, 0.72f, 0.65f, 1f);
            btn.colors = colors;

            var btnTxtRt = MakeRectGo("Text", btnRt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var btnTxt = btnTxtRt.gameObject.AddComponent<Text>();
            btnTxt.font = fontBold;
            btnTxt.fontSize = 24;
            btnTxt.text = "COBA LAGI";
            btnTxt.alignment = TextAnchor.MiddleCenter;
            btnTxt.color = new Color(1f, 0.847f, 0.459f, 1f);
            btnTxt.raycastTarget = false;
            var btnShadow = btnTxtRt.gameObject.AddComponent<Shadow>();
            btnShadow.effectColor = new Color(0.161f, 0.110f, 0.102f, 0.95f);
            btnShadow.effectDistance = new Vector2(2f, -2f);
            resPanelRt.gameObject.SetActive(false);

            // Center Modal Pause Panel
            var pausePanelRt = MakeRectGo("PauseMenu_Panel", root.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var pauseScrimImg = pausePanelRt.gameObject.AddComponent<UnityEngine.UI.Image>();
            pauseScrimImg.color = new Color(0.102f, 0.149f, 0.169f, 0.72f);

            var pauseModalRt = MakeRectGo("Pause_Modal", pausePanelRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620f, 576f));
            AddImg(pauseModalRt, modalSpr, UnityEngine.UI.Image.Type.Sliced, raycast: true);

            var pauseTitleRt = MakeRectGo("Pause_Title", pauseModalRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 228f), new Vector2(540f, 46f));
            var pauseTitleTxt = pauseTitleRt.gameObject.AddComponent<Text>();
            pauseTitleTxt.font = fontBold;
            pauseTitleTxt.fontSize = 32;
            pauseTitleTxt.text = "MENU JEDA";
            pauseTitleTxt.alignment = TextAnchor.MiddleCenter;
            pauseTitleTxt.color = new Color(1f, 0.847f, 0.459f, 1f);
            pauseTitleTxt.raycastTarget = false;
            var pauseTitleSh = pauseTitleRt.gameObject.AddComponent<Shadow>();
            pauseTitleSh.effectColor = new Color(0.161f, 0.110f, 0.102f, 0.95f);
            pauseTitleSh.effectDistance = new Vector2(2f, -2f);

            var pauseSubRt = MakeRectGo("Pause_Subtitle", pauseModalRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 186f), new Vector2(540f, 34f));
            var pauseSubTxt = pauseSubRt.gameObject.AddComponent<Text>();
            pauseSubTxt.font = fontReg;
            pauseSubTxt.fontSize = 20;
            pauseSubTxt.text = "TEKAN [ESC] UNTUK LANJUT";
            pauseSubTxt.alignment = TextAnchor.MiddleCenter;
            pauseSubTxt.color = new Color(0.635f, 0.800f, 0.447f, 1f);
            pauseSubTxt.raycastTarget = false;
            var pauseSubSh = pauseSubRt.gameObject.AddComponent<Shadow>();
            pauseSubSh.effectColor = new Color(0.102f, 0.149f, 0.169f, 0.95f);
            pauseSubSh.effectDistance = new Vector2(2f, -2f);

            MakeHudWoodButton("Pause_Resume_Button", pauseModalRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 112f), new Vector2(440f, 56f), "LANJUTKAN", 22);
            MakeHudWoodButton("Pause_ToggleMusic_Button", pauseModalRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 44f), new Vector2(440f, 56f), "MUSIK: ON", 20);
            MakeHudWoodButton("Pause_ToggleControls_Button", pauseModalRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -24f), new Vector2(440f, 56f), "INFO KONTROL: ON", 20);
            MakeHudWoodButton("Pause_Restart_Button", pauseModalRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -92f), new Vector2(440f, 56f), "ULANG STAGE", 22);
            MakeHudWoodButton("Pause_Lobby_Button", pauseModalRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -160f), new Vector2(440f, 56f), "KEMBALI KE LOBBY", 22);
            pausePanelRt.gameObject.SetActive(false);

            // Wire HudController references
            var so = new SerializedObject(hudCtrl);
            var leafArr = so.FindProperty("leafIcons");
            leafArr.arraySize = leafIcons.Length;
            for (int i = 0; i < leafIcons.Length; i++)
            {
                leafArr.GetArrayElementAtIndex(i).objectReferenceValue = leafIcons[i];
            }
            so.FindProperty("adrenalineFill").objectReferenceValue = adrenFillRt.GetComponent<UnityEngine.UI.Image>();
            so.FindProperty("adrenalineTrailFill").objectReferenceValue = trailRt.GetComponent<UnityEngine.UI.Image>();
            so.FindProperty("healProgressFill").objectReferenceValue = healFillRt.GetComponent<UnityEngine.UI.Image>();
            so.FindProperty("healBarContainer").objectReferenceValue = healRt.gameObject;
            so.FindProperty("healReadyBadge").objectReferenceValue = badgeRt.gameObject;
            so.FindProperty("pythonSkillIcon").objectReferenceValue = pyIconImg;
            so.FindProperty("hornbillSkillIcon").objectReferenceValue = hbIconImg;
            so.FindProperty("pythonPopupSprite").objectReferenceValue = pythonIconSpr;
            so.FindProperty("hornbillPopupSprite").objectReferenceValue = hornbillIconSpr;
            so.FindProperty("pythonPopupPanel").objectReferenceValue = pyPopRt.gameObject;
            so.FindProperty("hudClusterRoot").objectReferenceValue = clusterRt;
            so.FindProperty("portraitImage").objectReferenceValue = portraitImg;
            so.FindProperty("fullLeafSprite").objectReferenceValue = leafFullSpr;
            so.FindProperty("emptyLeafSprite").objectReferenceValue = leafEmptySpr;
            so.FindProperty("uiFont").objectReferenceValue = fontBold;
            string pyPortPath = ArtRoot + "/UI/portrait_python.png";
            string hbPortPath = ArtRoot + "/UI/portrait_hornbill.png";
            if (File.Exists(pyPortPath))
            {
                ConfigureSingleSprite(pyPortPath, new Vector2(0.5f, 0f));
                so.FindProperty("pythonPortraitSprite").objectReferenceValue = LoadSprite(pyPortPath);
            }
            if (File.Exists(hbPortPath))
            {
                ConfigureSingleSprite(hbPortPath, new Vector2(0.5f, 0f));
                so.FindProperty("hornbillPortraitSprite").objectReferenceValue = LoadSprite(hbPortPath);
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
        }

        internal static Dictionary<string, Sprite> SliceAndConfigureGrid16(string assetPath, (int col, int row, string name)[] coords, int totalRows, bool applyPhysicsOutlines)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = 16f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var dp = factory.GetSpriteEditorDataProviderFromObject(importer);
            dp.InitSpriteEditorDataProvider();

            var rects = new List<SpriteRect>();
            var shapes = new Dictionary<GUID, Vector2[]>();
            var solidBox = new[] { new Vector2(-8f, -8f), new Vector2(8f, -8f), new Vector2(8f, 8f), new Vector2(-8f, 8f) };

            foreach (var (col, row, name) in coords)
            {
                var id = GUID.Generate();
                rects.Add(new SpriteRect
                {
                    name = name,
                    spriteID = id,
                    rect = new Rect(col * 16, (totalRows - 1 - row) * 16, 16, 16),
                    alignment = SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f)
                });
                if (applyPhysicsOutlines) shapes[id] = GetPhysicsPoly(name, solidBox);
            }

            dp.SetSpriteRects(rects.ToArray());
            if (applyPhysicsOutlines)
            {
                var physicsDp = dp.GetDataProvider<ISpritePhysicsOutlineDataProvider>();
                if (physicsDp != null)
                {
                    foreach (var kv in shapes)
                    {
                        physicsDp.SetOutlines(kv.Key, new List<Vector2[]> { kv.Value });
                        physicsDp.SetTessellationDetail(kv.Key, 0f);
                    }
                }
            }
            dp.Apply();
            importer.SaveAndReimport();

            var map = new Dictionary<string, Sprite>();
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(assetPath))
            {
                if (obj is Sprite sp) map[sp.name] = sp;
            }
            return map;
        }

        private static Vector2[] GetPhysicsPoly(string name, Vector2[] solidBox) => name switch
        {
            "slope45_up" => new[] { new Vector2(-8f, -8f), new Vector2(8f, -8f), new Vector2(8f, 8f) },
            "slope45_down" => new[] { new Vector2(-8f, -8f), new Vector2(8f, -8f), new Vector2(-8f, 8f) },
            "slope26_up_low" => new[] { new Vector2(-8f, -8f), new Vector2(8f, -8f), new Vector2(8f, 0f) },
            "slope26_up_high" => new[] { new Vector2(-8f, -8f), new Vector2(8f, -8f), new Vector2(8f, 8f), new Vector2(-8f, 0f) },
            "slope26_down_high" => new[] { new Vector2(-8f, -8f), new Vector2(8f, -8f), new Vector2(8f, 0f), new Vector2(-8f, 8f) },
            "slope26_down_low" => new[] { new Vector2(-8f, -8f), new Vector2(8f, -8f), new Vector2(-8f, 0f) },
            "oneway_branch" => new[] { new Vector2(-8f, 2f), new Vector2(8f, 2f), new Vector2(8f, 6f), new Vector2(-8f, 6f) },
            "wood_stair_plank" => new[] { new Vector2(-8f, 2f), new Vector2(8f, 2f), new Vector2(8f, 6f), new Vector2(-8f, 6f) },
            _ => solidBox
        };

        internal static void CreateTileAssets(Dictionary<string, Sprite> sprites, string targetDir = null)
        {
            string dir = string.IsNullOrEmpty(targetDir) ? TilesGeneratedDir : targetDir;
            EnsureDir(dir);
            foreach (var kv in sprites)
            {
                string path = $"{dir}/{kv.Key}.asset";
                var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
                if (tile == null)
                {
                    tile = ScriptableObject.CreateInstance<Tile>();
                    AssetDatabase.CreateAsset(tile, path);
                }
                tile.sprite = kv.Value;
                tile.colliderType = Tile.ColliderType.Sprite;
                EditorUtility.SetDirty(tile);
            }
        }

        internal static Dictionary<string, Tile> LoadTileAssets(IEnumerable<string> keys, string targetDir = null)
        {
            string dir = string.IsNullOrEmpty(targetDir) ? TilesGeneratedDir : targetDir;
            var result = new Dictionary<string, Tile>();
            foreach (var key in keys)
            {
                var tile = AssetDatabase.LoadAssetAtPath<Tile>($"{dir}/{key}.asset");
                if (tile != null) result[key] = tile;
            }
            return result;
        }

        public static Sprite[] SliceHorizontalAnimStrip(string assetPath, int frameCount, Vector2 pivot, string prefix = "fx_")
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            if (tex == null) return new Sprite[0];

            int cellW = tex.width / Mathf.Max(1, frameCount);
            int cellH = tex.height;

            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = 16f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var dp = factory.GetSpriteEditorDataProviderFromObject(importer);
            dp.InitSpriteEditorDataProvider();

            var rects = new List<SpriteRect>(frameCount);
            for (int i = 0; i < frameCount; i++)
            {
                rects.Add(new SpriteRect
                {
                    name = $"{prefix}{i:00}",
                    spriteID = GUID.Generate(),
                    rect = new Rect(i * cellW, 0, cellW, cellH),
                    alignment = SpriteAlignment.Custom,
                    pivot = pivot
                });
            }
            dp.SetSpriteRects(rects.ToArray());
            dp.Apply();
            importer.SaveAndReimport();

            var result = new Sprite[frameCount];
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(assetPath))
            {
                if (obj is Sprite sp && sp.name.StartsWith(prefix) && int.TryParse(sp.name.Substring(prefix.Length), out int idx) && idx >= 0 && idx < frameCount)
                {
                    result[idx] = sp;
                }
            }
            return result;
        }

        internal static Sprite[] SliceHeroAnimSheet(string assetPath) => SliceSpriteSheet64(assetPath, "hero_", 23);

        internal static Sprite[] SliceMobAnimSheet(string assetPath, int frameCount) => SliceSpriteSheet64(assetPath, "mob_", frameCount);

        private static Sprite[] SliceSpriteSheet64(string assetPath, string prefix, int frameCount)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = 16f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var dp = factory.GetSpriteEditorDataProviderFromObject(importer);
            dp.InitSpriteEditorDataProvider();

            var rects = new List<SpriteRect>(frameCount);
            for (int i = 0; i < frameCount; i++)
            {
                rects.Add(new SpriteRect
                {
                    name = $"{prefix}{i:00}",
                    spriteID = GUID.Generate(),
                    rect = new Rect(i * 64, 0, 64, 64),
                    alignment = SpriteAlignment.Custom,
                    pivot = new Vector2(0.5f, 4.5f / 64f)
                });
            }
            dp.SetSpriteRects(rects.ToArray());
            dp.Apply();
            importer.SaveAndReimport();

            var result = new Sprite[frameCount];
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(assetPath))
            {
                if (obj is Sprite sp && sp.name.StartsWith(prefix) && int.TryParse(sp.name.Substring(prefix.Length), out int idx) && idx >= 0 && idx < frameCount)
                {
                    result[idx] = sp;
                }
            }
            return result;
        }

        internal static AnimationClip MakeSpriteClip(string animDir, string fileName, Sprite[] frames, int[] indices, float fps, bool loop)
        {
            string path = $"{animDir}/{fileName}";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, path);
            }
            clip.frameRate = fps;
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            var keys = new ObjectReferenceKeyframe[indices.Length];
            for (int i = 0; i < indices.Length; i++)
            {
                keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[indices[i]] };
            }
            var binding = EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite");
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        internal static AnimatorStateTransition SnapTransition(AnimatorStateTransition t)
        {
            t.hasExitTime = false;
            t.duration = 0f;
            return t;
        }

        internal static AnimatorController BuildAxeLoggerController(string variantName, Sprite[] frames)
        {
            const string animDir = ArtRoot + "/Animations/Stage1_Mobs";
            EnsureDir(animDir);

            var idleClip = MakeSpriteClip(animDir, $"{variantName}_Idle.anim", frames, new[] { 0, 1 }, 4f, true);
            var walkClip = MakeSpriteClip(animDir, $"{variantName}_Walk.anim", frames, new[] { 2, 3, 4, 5 }, 8f, true);
            var windClip = MakeSpriteClip(animDir, $"{variantName}_Windup.anim", frames, new[] { 6, 7 }, 5f, false);
            var atkClip = MakeSpriteClip(animDir, $"{variantName}_Attack.anim", frames, new[] { 8, 9 }, 10f, false);
            var throwClip = MakeSpriteClip(animDir, $"{variantName}_Throw.anim", frames, new[] { 11, 12, 13, 14 }, 4.5f, false);
            var hurtClip = MakeSpriteClip(animDir, $"{variantName}_Hurt.anim", frames, new[] { 10 }, 6f, false);
            var koFallClip = MakeSpriteClip(animDir, $"{variantName}_KOFall.anim", frames, new[] { 15, 15 }, 8f, false);
            var koLoopClip = MakeSpriteClip(animDir, $"{variantName}_KOLoop.anim", frames, new[] { 16, 17, 18 }, 6f, true);

            string ctrlPath = $"{animDir}/AxeLogger_{variantName}.controller";
            if (File.Exists(ctrlPath)) AssetDatabase.DeleteAsset(ctrlPath);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("IsWindingUp", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsDefeated", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Defeat", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Throw", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Hurt", AnimatorControllerParameterType.Trigger);

            var sm = ctrl.layers[0].stateMachine;
            var sIdle = sm.AddState("Idle"); sIdle.motion = idleClip; sm.defaultState = sIdle;
            var sWalk = sm.AddState("Walk"); sWalk.motion = walkClip;
            var sWind = sm.AddState("Windup"); sWind.motion = windClip;
            var sAtk = sm.AddState("Attack"); sAtk.motion = atkClip;
            var sThrow = sm.AddState("Throw"); sThrow.motion = throwClip;
            var sHurt = sm.AddState("Hurt"); sHurt.motion = hurtClip;
            var sKOFall = sm.AddState("KO_Fall"); sKOFall.motion = koFallClip;
            var sKOLoop = sm.AddState("KO_Unconscious"); sKOLoop.motion = koLoopClip;

            SnapTransition(sIdle.AddTransition(sWalk)).AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
            SnapTransition(sWalk.AddTransition(sIdle)).AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

            var anyWind = SnapTransition(sm.AddAnyStateTransition(sWind));
            anyWind.canTransitionToSelf = false;
            anyWind.AddCondition(AnimatorConditionMode.If, 0f, "IsWindingUp");
            anyWind.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDefeated");
            SnapTransition(sWind.AddTransition(sIdle)).AddCondition(AnimatorConditionMode.IfNot, 0f, "IsWindingUp");

            var anyAtk = SnapTransition(sm.AddAnyStateTransition(sAtk));
            anyAtk.canTransitionToSelf = true;
            anyAtk.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            anyAtk.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDefeated");
            var atkExit = sAtk.AddTransition(sIdle);
            atkExit.hasExitTime = true; atkExit.exitTime = 1f; atkExit.duration = 0f;

            var anyThrow = SnapTransition(sm.AddAnyStateTransition(sThrow));
            anyThrow.canTransitionToSelf = true;
            anyThrow.AddCondition(AnimatorConditionMode.If, 0f, "Throw");
            anyThrow.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDefeated");
            var throwExit = sThrow.AddTransition(sIdle);
            throwExit.hasExitTime = true; throwExit.exitTime = 1f; throwExit.duration = 0f;

            var anyHurt = SnapTransition(sm.AddAnyStateTransition(sHurt));
            anyHurt.canTransitionToSelf = true;
            anyHurt.AddCondition(AnimatorConditionMode.If, 0f, "Hurt");
            anyHurt.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDefeated");
            var hurtExit = sHurt.AddTransition(sIdle);
            hurtExit.hasExitTime = true; hurtExit.exitTime = 1f; hurtExit.duration = 0f;

            var anyKO = SnapTransition(sm.AddAnyStateTransition(sKOFall));
            anyKO.canTransitionToSelf = false;
            anyKO.AddCondition(AnimatorConditionMode.If, 0f, "Defeat");
            var koExit = sKOFall.AddTransition(sKOLoop);
            koExit.hasExitTime = true; koExit.exitTime = 1f; koExit.duration = 0f;

            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            return ctrl;
        }

        internal static AnimatorController BuildHeroAnimatorController(Sprite[] frames)
        {
            const string animDir = ArtRoot + "/Animations/Stage1_Hero";
            EnsureDir(animDir);

            AnimationClip MakeClip(string fileName, int[] indices, float fps, bool loop) =>
                MakeSpriteClip(animDir, fileName, frames, indices, fps, loop);

            var idleClip = MakeClip("Hero_Idle.anim", new[] { 0, 1, 2, 3 }, 6f, true);
            var runClip = MakeClip("Hero_Run.anim", new[] { 4, 5, 6, 7 }, 10f, true);
            var jumpClip = MakeClip("Hero_Jump.anim", new[] { 8 }, 6f, false);
            var fallClip = MakeClip("Hero_Fall.anim", new[] { 9 }, 6f, false);
            var climbClip = MakeClip("Hero_Climb.anim", new[] { 10, 11 }, 6f, true);
            var swingClip = MakeClip("Hero_Swing.anim", new[] { 12 }, 6f, false);
            var attackClip = MakeClip("Hero_Attack.anim", new[] { 13, 14, 15 }, 14f, false);
            var attackUpClip = MakeClip("Hero_AttackUp.anim", new[] { 13, 16, 15 }, 14f, false);
            var healClip = MakeClip("Hero_Heal.anim", new[] { 17, 18 }, 5f, true);
            var hurtClip = MakeClip("Hero_Hurt.anim", new[] { 19, 22 }, 7f, false);
            var dashClip = MakeClip("Hero_Dash.anim", new[] { 20, 21 }, 12f, false);

            string ctrlPath = $"{animDir}/Hero_Stage1.controller";
            if (File.Exists(ctrlPath)) AssetDatabase.DeleteAsset(ctrlPath);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("VelY", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("ClimbSpeed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsGrappling", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsClimbing", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsDashing", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsHealing", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("AttackUp", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("AttackDown", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Hurt", AnimatorControllerParameterType.Trigger);

            var sm = ctrl.layers[0].stateMachine;
            var sIdle = sm.AddState("Idle"); sIdle.motion = idleClip; sm.defaultState = sIdle;
            var sRun = sm.AddState("Run"); sRun.motion = runClip;
            var sJump = sm.AddState("Jump"); sJump.motion = jumpClip;
            var sFall = sm.AddState("Fall"); sFall.motion = fallClip;
            var sClimb = sm.AddState("Climb"); sClimb.motion = climbClip;
            sClimb.speedParameterActive = true; sClimb.speedParameter = "ClimbSpeed";
            var sSwing = sm.AddState("Swing"); sSwing.motion = swingClip;
            var sDash = sm.AddState("Dash"); sDash.motion = dashClip;
            var sHeal = sm.AddState("Heal"); sHeal.motion = healClip;
            var sHurt = sm.AddState("Hurt"); sHurt.motion = hurtClip;
            var sAtk = sm.AddState("Attack"); sAtk.motion = attackClip;
            var sAtkUp = sm.AddState("AttackUp"); sAtkUp.motion = attackUpClip;
            var sAtkDown = sm.AddState("AttackDown"); sAtkDown.motion = attackClip;

            static AnimatorStateTransition Snap(AnimatorStateTransition t)
            {
                t.hasExitTime = false;
                t.duration = 0f;
                return t;
            }

            // Grounded locomotion
            Snap(sIdle.AddTransition(sRun)).AddCondition(AnimatorConditionMode.Greater, 0.2f, "Speed");
            Snap(sRun.AddTransition(sIdle)).AddCondition(AnimatorConditionMode.Less, 0.2f, "Speed");

            // Grounded <-> Jump / Fall
            foreach (var gState in new[] { sIdle, sRun })
            {
                var tj = Snap(gState.AddTransition(sJump));
                tj.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsGrounded");
                tj.AddCondition(AnimatorConditionMode.Greater, 0.5f, "VelY");
                var tf = Snap(gState.AddTransition(sFall));
                tf.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsGrounded");
                tf.AddCondition(AnimatorConditionMode.Less, 0.501f, "VelY");
            }
            Snap(sJump.AddTransition(sFall)).AddCondition(AnimatorConditionMode.Less, 0.501f, "VelY");
            Snap(sFall.AddTransition(sJump)).AddCondition(AnimatorConditionMode.Greater, 0.5f, "VelY");
            Snap(sJump.AddTransition(sIdle)).AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
            Snap(sFall.AddTransition(sIdle)).AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");

            // Climb & Swing
            var anyClimb = Snap(sm.AddAnyStateTransition(sClimb));
            anyClimb.canTransitionToSelf = false;
            anyClimb.AddCondition(AnimatorConditionMode.If, 0f, "IsClimbing");
            Snap(sClimb.AddTransition(sIdle)).AddCondition(AnimatorConditionMode.IfNot, 0f, "IsClimbing");

            var anySwing = Snap(sm.AddAnyStateTransition(sSwing));
            anySwing.canTransitionToSelf = false;
            anySwing.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsClimbing");
            anySwing.AddCondition(AnimatorConditionMode.If, 0f, "IsGrappling");
            Snap(sSwing.AddTransition(sIdle)).AddCondition(AnimatorConditionMode.IfNot, 0f, "IsGrappling");

            var anyDash = Snap(sm.AddAnyStateTransition(sDash));
            anyDash.canTransitionToSelf = false;
            anyDash.AddCondition(AnimatorConditionMode.If, 0f, "IsDashing");
            Snap(sDash.AddTransition(sIdle)).AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDashing");

            var anyHeal = Snap(sm.AddAnyStateTransition(sHeal));
            anyHeal.canTransitionToSelf = false;
            anyHeal.AddCondition(AnimatorConditionMode.If, 0f, "IsHealing");
            Snap(sHeal.AddTransition(sIdle)).AddCondition(AnimatorConditionMode.IfNot, 0f, "IsHealing");

            var anyHurt = Snap(sm.AddAnyStateTransition(sHurt));
            anyHurt.canTransitionToSelf = true;
            anyHurt.AddCondition(AnimatorConditionMode.If, 0f, "Hurt");
            var hurtExit = sHurt.AddTransition(sIdle);
            hurtExit.hasExitTime = true;
            hurtExit.exitTime = 1f;
            hurtExit.duration = 0f;

            // Attacks (exit cleanly on last frame)
            foreach (var (trg, st) in new[] { ("Attack", sAtk), ("AttackUp", sAtkUp), ("AttackDown", sAtkDown) })
            {
                var tAny = Snap(sm.AddAnyStateTransition(st));
                tAny.canTransitionToSelf = true;
                tAny.AddCondition(AnimatorConditionMode.If, 0f, trg);
                var tExit = st.AddTransition(sIdle);
                tExit.hasExitTime = true;
                tExit.exitTime = 1f;
                tExit.duration = 0f;
            }

            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            return ctrl;
        }

        internal static Sprite LoadSprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);

        internal static void EnsureDir(string assetDir)
        {
            if (!Directory.Exists(assetDir)) Directory.CreateDirectory(assetDir);
        }

        internal static void AddSceneToBuildSettings(string path)
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!list.Exists(s => s.path == path))
            {
                list.Insert(0, new EditorBuildSettingsScene(path, true));
                EditorBuildSettings.scenes = list.ToArray();
            }
        }

        public static void CaptureStage1_1Previews()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                Debug.LogError("[Stage1_1Builder] Camera.main not found.");
                return;
            }

            var ppc = cam.GetComponent<PixelPerfectCamera>();
            bool ppcWasEnabled = ppc != null && ppc.enabled;
            if (ppc != null) ppc.enabled = false;

            Vector3 origPos = cam.transform.position;
            float origSize = cam.orthographicSize;
            cam.orthographicSize = 8.4375f;

            string outDir = @"C:\Users\favia\.gemini\antigravity\brain\5bbca393-561b-447e-956a-26c235c6a8b5";
            var rt = new RenderTexture(960, 540, 24) { filterMode = FilterMode.Point };
            cam.targetTexture = rt;
            RenderTexture.active = rt;

            void RenderAt(Vector3 pos, string fileName)
            {
                cam.transform.position = pos;
                cam.Render();
                var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(outDir, fileName), tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }

            RenderAt(new Vector3(52.0f, 5.0f, -10f), "unity_stage1_zonaA.png");
            RenderAt(new Vector3(96.0f, 6.5f, -10f), "unity_stage1_zonaB.png");
            RenderAt(new Vector3(134.0f, 6.5f, -10f), "unity_stage1_hut.png");
            RenderAt(new Vector3(169.0f, 6.0f, -10f), "unity_stage1_chasm1.png");
            RenderAt(new Vector3(192.0f, 5.5f, -10f), "unity_stage1_crane.png");
            RenderAt(new Vector3(231.5f, 7.0f, -10f), "unity_stage1_chasm2.png");
            RenderAt(new Vector3(284.0f, 7.0f, -10f), "unity_stage1_c5_bridge.png");
            RenderAt(new Vector3(332.0f, 7.0f, -10f), "unity_stage1_c6_sawmill.png");
            RenderAt(new Vector3(358.0f, 7.5f, -10f), "unity_stage1_c6_gorge.png");
            RenderAt(new Vector3(409.0f, 9.0f, -10f), "unity_stage1_summit.png");

            // UI Overlay Preview Capture (ScreenSpaceCamera temporarily during camera render, then cleanly restored)
            var canvas = Object.FindAnyObjectByType<Canvas>();
            if (canvas != null)
            {
                var origMode = canvas.renderMode;
                var origWorldCam = canvas.worldCamera;
                float origPlaneDist = canvas.planeDistance;
                int origSortOrder = canvas.sortingOrder;
                var tutPanel = canvas.transform.Find("TutorialBanner_Panel");
                var tutGroup = tutPanel != null ? tutPanel.GetComponent<CanvasGroup>() : null;
                var badgeTxt = tutPanel != null ? tutPanel.Find("KeyBadge_Pill/KeyBadge_Text")?.GetComponent<Text>() : null;
                var bodyTxt = tutPanel != null ? tutPanel.Find("Body_Text")?.GetComponent<Text>() : null;
                string origBadge = badgeTxt != null ? badgeTxt.text : string.Empty;
                string origBody = bodyTxt != null ? bodyTxt.text : string.Empty;
                float origAlpha = tutGroup != null ? tutGroup.alpha : 0f;

                var resultTf = canvas.transform.Find("Result_Panel");
                bool origResultActive = resultTf != null && resultTf.gameObject.activeSelf;
                var resultTitle = resultTf != null ? resultTf.Find("Result_Modal/Result_Title")?.GetComponent<Text>() : null;
                string origResultTitle = resultTitle != null ? resultTitle.text : string.Empty;

                var healReadyTf = canvas.transform.Find("HUD_Cluster/Adrenaline_Bar/HealReady_Badge");
                bool origHealReady = healReadyTf != null && healReadyTf.gameObject.activeSelf;
                var reticleTf = canvas.transform.Find("Cursor_Reticle") as RectTransform;
                Vector2 origReticlePos = reticleTf != null ? reticleTf.anchoredPosition : Vector2.zero;

                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 5f;
                canvas.sortingOrder = 500;
                if (reticleTf != null) reticleTf.anchoredPosition = new Vector2(240f, 60f);
                if (healReadyTf != null) healReadyTf.gameObject.SetActive(true);
                if (badgeTxt != null) badgeTxt.text = "TAHAN KLIK KANAN + A / D";
                if (bodyTxt != null) bodyTxt.text = "Ayun dari cabang pohon untuk melintasi jurang!";
                if (tutGroup != null) tutGroup.alpha = 1f;
                if (resultTf != null) resultTf.gameObject.SetActive(false);
                Canvas.ForceUpdateCanvases();
                RenderAt(new Vector3(52.0f, 5.0f, -10f), "unity_stage1_ui_preview.png");

                if (tutGroup != null) tutGroup.alpha = 0f;
                if (healReadyTf != null) healReadyTf.gameObject.SetActive(false);

                var tutModalTf = canvas.transform.Find("TutorialModal_Panel");
                if (tutModalTf != null)
                {
                    var cardTf = tutModalTf.Find("Modal_Card");
                    var mTitle = cardTf?.Find("Modal_Title")?.GetComponent<Text>();
                    var mBody = cardTf?.Find("Modal_Body")?.GetComponent<Text>();
                    var rowTf = cardTf?.Find("Modal_KeycapRow") as RectTransform;
                    var pill0 = rowTf?.Find("KeyPill_0")?.gameObject;
                    var sep0 = rowTf?.Find("KeySep_0")?.GetComponent<Text>();
                    var pill1 = rowTf?.Find("KeyPill_1")?.gameObject;
                    var sep1 = rowTf?.Find("KeySep_1")?.GetComponent<Text>();
                    var pill2 = rowTf?.Find("KeyPill_2")?.gameObject;
                    var sep2 = rowTf?.Find("KeySep_2")?.GetComponent<Text>();
                    var pill3 = rowTf?.Find("KeyPill_3")?.gameObject;
                    if (mTitle != null) mTitle.text = "TUTORIAL - POGO ATTACK";
                    if (mBody != null) mBody.text = "Saat jatuh di atas duri sawit, tekan [Klik Kiri] untuk melenting!";
                    if (pill0 != null) { pill0.SetActive(true); pill0.GetComponentInChildren<Text>(true).text = "KLIK KIRI (DI UDARA)"; }
                    if (sep0 != null) sep0.gameObject.SetActive(false);
                    if (pill1 != null) pill1.SetActive(false);
                    if (sep1 != null) sep1.gameObject.SetActive(false);
                    if (pill2 != null) pill2.SetActive(false);
                    if (sep2 != null) sep2.gameObject.SetActive(false);
                    if (pill3 != null) pill3.SetActive(false);

                    TutorialZone.PreviewHighlight(new Vector2(43.0f, 0.55f), new Vector2(4.4f, 1.4f), new Color(1f, 0.42f, 0.35f, 1f));
                    tutModalTf.gameObject.SetActive(true);
                    Canvas.ForceUpdateCanvases();
                    if (pill0 != null) LayoutRebuilder.ForceRebuildLayoutImmediate(pill0.GetComponent<RectTransform>());
                    if (rowTf != null) LayoutRebuilder.ForceRebuildLayoutImmediate(rowTf);
                    RenderAt(new Vector3(42.5f, 3.5f, -10f), "unity_stage1_tutorial_modal_preview.png");
                    tutModalTf.gameObject.SetActive(false);
                    TutorialZone.ClearPreviewHighlight();
                }

                if (resultTitle != null) resultTitle.text = "STAGE 1-1 SELESAI!\nRANK A  |  SKOR 2450\nWAKTU 01:30  |  HP 5/5";
                if (resultTf != null) resultTf.gameObject.SetActive(true);
                Canvas.ForceUpdateCanvases();
                RenderAt(new Vector3(52.0f, 5.0f, -10f), "unity_stage1_ui_result_preview.png");

                if (badgeTxt != null) badgeTxt.text = origBadge;
                if (bodyTxt != null) bodyTxt.text = origBody;
                if (tutGroup != null) tutGroup.alpha = origAlpha;
                if (resultTitle != null) resultTitle.text = origResultTitle;
                if (resultTf != null) resultTf.gameObject.SetActive(origResultActive);
                if (healReadyTf != null) healReadyTf.gameObject.SetActive(origHealReady);
                if (reticleTf != null) reticleTf.anchoredPosition = origReticlePos;
                canvas.renderMode = origMode;
                canvas.worldCamera = origWorldCam;
                canvas.planeDistance = origPlaneDist;
                canvas.sortingOrder = origSortOrder;
            }

            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            cam.transform.position = origPos;
            cam.orthographicSize = origSize;
            if (ppc != null) ppc.enabled = ppcWasEnabled;

            int trees = Object.FindObjectsByType<ClimbableTree>().Length;
            int enemies = Object.FindObjectsByType<AxeLumberjack>().Length;
            int pitfalls = Object.FindObjectsByType<PitfallZone>().Length;
            int cages = Object.FindObjectsByType<AnimalCage>().Length;
            Debug.Log($"[Stage1_1Builder] Verified Stage_1_1: trees={trees}, enemies={enemies}, pitfalls={pitfalls}, cages={cages}");
        }
    }
}
