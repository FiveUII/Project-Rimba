using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using ProjectRimba.Enemy;
using ProjectRimba.Player;
using ProjectRimba.Systems;

namespace ProjectRimba.Editor
{
    public static class Stage1_2Builder
    {
        private const string ArtRoot = Stage1_1Builder.ArtRoot;
        internal const string Stage2TilesDir = ArtRoot + "/Tiles/Generated_S2";
        private const string ScenePath = "Assets/Project/Scenes/Stage_1_2.unity";
        private const int HighY = 8;
        private const float HighYf = 8f;

        [MenuItem("Project Rimba/Build Stage 1-2")]
        public static void BuildStage1_2()
        {
            Stage1_1Builder.EnsureDir(Stage2TilesDir);
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Characters/Hero/orangutan_idle.png", new Vector2(0.5f, 0.5f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Characters/Enemies/axe_logger_v1.png", new Vector2(0.5f, 0f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Characters/Enemies/axe_logger_v2_charcoal.png", new Vector2(0.5f, 0f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Characters/Enemies/axe_logger_v3_bluemud.png", new Vector2(0.5f, 0f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Characters/Enemies/torch_logger.png", new Vector2(0.5f, 0f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Characters/Enemies/chainsaw_logger.png", new Vector2(0.5f, 0f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Characters/Enemies/axe_projectile.png", new Vector2(0.5f, 0.5f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Characters/Enemies/fire_projectile.png", new Vector2(0.5f, 0.5f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Backgrounds/bg_stage2_plate.png", new Vector2(0.5f, 0.5f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Environment/borneo_tree_charred.png", new Vector2(0.5f, 0f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Environment/borneo_tree_v2_charred.png", new Vector2(0.5f, 0f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Environment/borneo_tall_tree_abyss_charred.png", new Vector2(0.5f, 0f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Environment/borneo_giant_canopy_tree_abyss_charred.png", new Vector2(0.5f, 0f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Environment/Warehouse/charcoal_kiln_dome.png", new Vector2(0.5f, 0f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Environment/Warehouse/collapsed_roof_ruin.png", new Vector2(0.5f, 0f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Environment/Warehouse/kiln_chimney_stack.png", new Vector2(0.5f, 0f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Environment/stilt_hut.png", new Vector2(0.5f, 0f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Environment/stilt_hut_charred.png", new Vector2(0.5f, 0f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Environment/checkpoint_totem.png", new Vector2(0.5f, 0f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Environment/checkpoint_flame.png", new Vector2(0.5f, 0.5f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Environment/breakable_door.png", new Vector2(0.5f, 0.5f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Environment/hornbill_cage.png", new Vector2(0.5f, 0f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Environment/hornbill_cage_open.png", new Vector2(0.5f, 0f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Environment/borneo_hornbill.png", new Vector2(0.5f, 0f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Environment/peat_fire.png", new Vector2(0.5f, 0f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Environment/burning_branch_glow.png", new Vector2(0.5f, 0.5f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Characters/Hero/slash_arc.png", new Vector2(0.5f, 0.5f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Environment/Warehouse/tower_xbrace.png", new Vector2(0.5f, 0f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Environment/Warehouse/tower_stair_flight.png", new Vector2(0.5f, 0f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Environment/Warehouse/tower_railing.png", new Vector2(0.5f, 0f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Environment/Warehouse/giant_log_barricade.png", new Vector2(0.5f, 0f));

            Stage1_1Builder.ConfigureUiAssets();
            Stage1_1Builder.RebuildHudCanvasPrefab();

            var whSprites = Stage1_1Builder.LoadBatch2HibitSprites();
            var protoSprites = Stage1_1Builder.BuildWarehouseProtoSprites();
            foreach (var kv in whSprites) protoSprites[kv.Key] = kv.Value;
            protoSprites["tower_xbrace"] = Stage1_1Builder.LoadSprite(ArtRoot + "/Environment/Warehouse/tower_xbrace.png");
            protoSprites["tower_stair_flight"] = Stage1_1Builder.LoadSprite(ArtRoot + "/Environment/Warehouse/tower_stair_flight.png");
            protoSprites["tower_railing"] = Stage1_1Builder.LoadSprite(ArtRoot + "/Environment/Warehouse/tower_railing.png");
            protoSprites["giant_log_barricade"] = Stage1_1Builder.LoadSprite(ArtRoot + "/Environment/Warehouse/giant_log_barricade.png");
            protoSprites["charcoal_kiln_dome"] = Stage1_1Builder.LoadSprite(ArtRoot + "/Environment/Warehouse/charcoal_kiln_dome.png");
            protoSprites["collapsed_roof_ruin"] = Stage1_1Builder.LoadSprite(ArtRoot + "/Environment/Warehouse/collapsed_roof_ruin.png");
            protoSprites["kiln_chimney_stack"] = Stage1_1Builder.LoadSprite(ArtRoot + "/Environment/Warehouse/kiln_chimney_stack.png");

            var heroFrames = Stage1_1Builder.SliceHeroAnimSheet(ArtRoot + "/Characters/Hero/orangutan_anim_sheet.png");
            var heroController = Stage1_1Builder.BuildHeroAnimatorController(heroFrames);
            var axeProjPrefab = Stage1_1Builder.BuildStage1AxeProjectilePrefab();
            var fireProjPrefab = BuildStage2FireProjectilePrefab();

            var loggerAnims = new Dictionary<string, (Sprite idleSprite, AnimatorController controller)>();
            foreach (string variant in new[] { "axe_logger_v1", "axe_logger_v2_charcoal", "axe_logger_v3_bluemud" })
            {
                var mobFrames = Stage1_1Builder.SliceMobAnimSheet($"{ArtRoot}/Characters/Enemies/{variant}_anim.png", 19);
                var mobCtrl = Stage1_1Builder.BuildAxeLoggerController(variant, mobFrames);
                loggerAnims[variant] = (mobFrames[0], mobCtrl);
            }
            var torchFrames = Stage1_1Builder.SliceMobAnimSheet(ArtRoot + "/Characters/Enemies/torch_logger_anim.png", 14);
            var torchCtrl = BuildTorchLoggerController(torchFrames);
            var chainsawFrames = Stage1_1Builder.SliceMobAnimSheet(ArtRoot + "/Characters/Enemies/chainsaw_logger_anim.png", 16);
            var chainsawCtrl = BuildChainsawLoggerController(chainsawFrames);

            var sprites = Stage1_1Builder.SliceAndConfigureGrid16(ArtRoot + "/Tiles/rimba_tileset_16x16_ash.png", Stage1_1Builder.TileCoords, 4, true);
            var foliageSprites = Stage1_1Builder.SliceAndConfigureGrid16(ArtRoot + "/Tiles/rimba_foliage_16x16_ash.png", Stage1_1Builder.FoliageCoords, 3, true);
            foreach (var kv in foliageSprites) sprites[kv.Key] = kv.Value;
            Stage1_1Builder.CreateTileAssets(sprites, Stage2TilesDir);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var tiles = Stage1_1Builder.LoadTileAssets(sprites.Keys, Stage2TilesDir);

            int groundLayer = LayerMask.NameToLayer("Ground");
            int playerLayer = LayerMask.NameToLayer("PlayerBody");
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            int grabLayer = LayerMask.NameToLayer("Grabbable");

            // --- Grid & Tilemaps (Unlit URP 2D path with warm Karhutla color tints) ---
            var gridGo = new GameObject("Stage_Grid");
            var grid = gridGo.AddComponent<Grid>();
            grid.cellSize = Vector3.one;

            var structBackGo = Stage1_1Builder.CreateTilemapLayer("Structure_Back_Tilemap", gridGo.transform, 0, -3);
            var structBackTm = structBackGo.GetComponent<Tilemap>();
            structBackTm.color = new Color(0.92f, 0.84f, 0.80f, 1f);
            var wallBackGo = Stage1_1Builder.CreateTilemapLayer("Building_Wall_Tilemap", gridGo.transform, 0, -6);
            var wallBackTm = wallBackGo.GetComponent<Tilemap>();
            wallBackTm.color = new Color(0.68f, 0.58f, 0.54f, 1f);
            var caveBackGo = Stage1_1Builder.CreateTilemapLayer("Cave_Back_Tilemap", gridGo.transform, 0, -5);
            var caveBackTm = caveBackGo.GetComponent<Tilemap>();
            caveBackTm.color = new Color(0.30f, 0.24f, 0.25f, 1f);
            var foliageBackGo = Stage1_1Builder.CreateTilemapLayer("Foliage_Back_Tilemap", gridGo.transform, 0, -1);
            foliageBackGo.transform.localPosition = new Vector3(0f, -0.0625f, 0f);
            var foliageBackTm = foliageBackGo.GetComponent<Tilemap>();
            foliageBackTm.color = Color.white;

            var groundGo = Stage1_1Builder.CreateTilemapLayer("Ground_Tilemap", gridGo.transform, groundLayer, 0);
            var groundTm = groundGo.GetComponent<Tilemap>();
            groundTm.color = Color.white;
            var groundRb = groundGo.AddComponent<Rigidbody2D>();
            groundRb.bodyType = RigidbodyType2D.Static;
            var groundTc = groundGo.AddComponent<TilemapCollider2D>();
            groundTc.compositeOperation = Collider2D.CompositeOperation.Merge;
            var groundCc = groundGo.AddComponent<CompositeCollider2D>();
            groundCc.geometryType = CompositeCollider2D.GeometryType.Polygons;

            var oneWayGo = Stage1_1Builder.CreateTilemapLayer("OneWay_Tilemap", gridGo.transform, groundLayer, -1);
            var oneWayTm = oneWayGo.GetComponent<Tilemap>();
            oneWayTm.color = new Color(0.95f, 0.88f, 0.84f, 1f);
            var oneWayRb = oneWayGo.AddComponent<Rigidbody2D>();
            oneWayRb.bodyType = RigidbodyType2D.Static;
            var oneWayTc = oneWayGo.AddComponent<TilemapCollider2D>();
            oneWayTc.compositeOperation = Collider2D.CompositeOperation.Merge;
            var oneWayCc = oneWayGo.AddComponent<CompositeCollider2D>();
            oneWayCc.usedByEffector = true;
            var pe = oneWayGo.AddComponent<PlatformEffector2D>();
            pe.useOneWay = true;
            pe.surfaceArc = 160f;

            PaintStage2Geometry(groundTm, oneWayTm, structBackTm, wallBackTm, caveBackTm, foliageBackTm, tiles);
            foreach (var tm in new[] { groundTm, oneWayTm, structBackTm, wallBackTm, caveBackTm, foliageBackTm })
            {
                tm.CompressBounds();
                tm.RefreshAllTiles();
                EditorUtility.SetDirty(tm);
            }
            Stage1_1Builder.SyncTilemapCollider(groundTc, groundCc, useEffector: false);
            Stage1_1Builder.SyncTilemapCollider(oneWayTc, oneWayCc, useEffector: true);
            EditorSceneManager.MarkSceneDirty(scene);

            // --- Camera + Smoky Karhutla Background ---
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.position = new Vector3(15f, 5f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 8.4375f;
            cam.backgroundColor = new Color(0.114f, 0.078f, 0.098f, 1f); // #1D1419
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>();

            var ppc = camGo.AddComponent<PixelPerfectCamera>();
            ppc.assetsPPU = 16;
            ppc.refResolutionX = 480;
            ppc.refResolutionY = 270;
            ppc.gridSnapping = PixelPerfectCamera.GridSnapping.UpscaleRenderTexture;

            var camFollow = camGo.AddComponent<CameraFollow2D>();
            camFollow.SetBounds(15f, 431f, 3.5f, 41f + HighYf);

            var bgSprite = Stage1_1Builder.LoadSprite(ArtRoot + "/Backgrounds/bg_stage2_plate.png");
            for (int i = -1; i <= 1; i++)
            {
                var bgTile = new GameObject($"BG_Plate_{i + 1}");
                bgTile.transform.SetParent(camGo.transform, false);
                bgTile.transform.localPosition = new Vector3(i * 30f, 0f, 12f);
                var sr = bgTile.AddComponent<SpriteRenderer>();
                sr.sprite = bgSprite;
                sr.sortingOrder = -20;
            }

            // --- Player (starts with Python Whip Grapple unlocked from Stage 1-1) ---
            var heroGo = Stage1_1Builder.BuildPlayer(playerLayer, groundLayer, enemyLayer, grabLayer, heroFrames[0], heroController, startWithPythonUnlocked: true);
            heroGo.transform.position = new Vector3(3.5f, 3.2f, 0f);
            camFollow.SetTarget(heroGo.transform);

            // --- Charred Trees (burned charcoal bark, still grabbable!), Climbable Cliff Roots & BurningBranches ---
            var treeSprite = Stage1_1Builder.LoadSprite(ArtRoot + "/Environment/borneo_tree_charred.png");
            var treeV2Sprite = Stage1_1Builder.LoadSprite(ArtRoot + "/Environment/borneo_tree_v2_charred.png");
            var tallTreeAbyssSprite = Stage1_1Builder.LoadSprite(ArtRoot + "/Environment/borneo_tall_tree_abyss_charred.png");
            var giantTreeAbyssSprite = Stage1_1Builder.LoadSprite(ArtRoot + "/Environment/borneo_giant_canopy_tree_abyss_charred.png");
            var emberGlowSprite = Stage1_1Builder.LoadSprite(ArtRoot + "/Environment/burning_branch_glow.png");
            var treeV2Branch = new Vector3(-2.681f, 7.336f, 0f);

            Stage1_1Builder.PlaceTree("Tree_S2_A1_Charred", new Vector3(32.5f, 2f, 0f), treeSprite, grabLayer, withBranch: true, flipX: false);
            Stage1_1Builder.PlaceTree("Tree_S2_B0_Escape", new Vector3(96.5f, 3f, 0f), treeSprite, grabLayer, withBranch: true, flipX: true);

            // Charred BurningBranch trees over Zona C1 & C2 Peat Fires (elevated +HighYf after hill climb)
            PlaceBurningBranchTree("Tree_Burn_C1", new Vector3(231.5f, -12.1f + HighYf, 0f), tallTreeAbyssSprite, grabLayer,
                new Vector3[] { new Vector3(-2.65f, 21.305f, 0f) }, emberGlowSprite, flipX: false);
            PlaceBurningBranchTree("Tree_Burn_C2", new Vector3(235.5f, -12.1f + HighYf, 0f), tallTreeAbyssSprite, grabLayer,
                new Vector3[] { new Vector3(-2.65f, 21.305f, 0f) }, emberGlowSprite, flipX: true);
            PlaceBurningBranchTree("Tree_Burn_C3_Giant", new Vector3(270.5f, -12.1f + HighYf, 0f), giantTreeAbyssSprite, grabLayer,
                new Vector3[] { new Vector3(-4.372f, 20.183f, 0f), new Vector3(1.275f, 21.367f, 0f), new Vector3(4.434f, 20.308f, 0f) },
                emberGlowSprite, flipX: false);
            PlaceBurningBranchTree("Tree_Burn_C4", new Vector3(309.5f, -12.1f + HighYf, 0f), tallTreeAbyssSprite, grabLayer,
                new Vector3[] { new Vector3(-2.65f, 21.305f, 0f) }, emberGlowSprite, flipX: false);

            Stage1_1Builder.PlaceTree("Tree_S2_Gate", new Vector3(437.0f, 3f + HighYf, 0f), treeSprite, grabLayer, withBranch: true, flipX: false);
            Stage1_1Builder.PlaceTree("Tree_S2_End", new Vector3(441.5f, 3f + HighYf, 0f), treeV2Sprite, grabLayer, withBranch: false, treeV2Branch, trunkOffsetX: 0f);

            Stage1_1Builder.PlaceClimbableCliffRoots("CliffRoot_S2_B0", new Vector2(86.55f, 2.0f), new Vector2(1.1f, 2.2f), 1);
            Stage1_1Builder.PlaceClimbableCliffRoots("CliffRoot_S2_RuinPier", new Vector2(161.55f, 1.35f), new Vector2(1.1f, 4.7f), 1);
            Stage1_1Builder.PlaceClimbableCliffRoots("CliffRoot_S2_DryingEntry", new Vector2(175.55f, 1.35f), new Vector2(1.1f, 4.7f), 1);
            Stage1_1Builder.PlaceClimbableCliffRoots("CliffRoot_S2_CaveChimney", new Vector2(216.55f, 7.6f), new Vector2(1.1f, 9.2f), 1);
            Stage1_1Builder.PlaceClimbableCliffRoots("CliffRoot_S2_PeatMid", new Vector2(243.55f, 1.35f + HighYf), new Vector2(1.1f, 4.7f), 1);
            Stage1_1Builder.PlaceClimbableCliffRoots("CliffRoot_S2_C2Ridge", new Vector2(282.55f, 1.35f + HighYf), new Vector2(1.1f, 4.7f), 1);
            Stage1_1Builder.PlaceClimbableCliffRoots("CliffRoot_S2_C2Exit", new Vector2(322.55f, 1.35f + HighYf), new Vector2(1.1f, 4.7f), 1);
            Stage1_1Builder.PlaceClimbableCliffRoots("CliffRoot_GateRest", new Vector2(380.55f, 1.35f + HighYf), new Vector2(1.1f, 4.7f), 1);

            // --- Stilt Huts (True Side-View 160x104, charred in Zona A1), Checkpoints, Hornbill Cage & Crates ---
            var hutSprite = Stage1_1Builder.LoadSprite(ArtRoot + "/Environment/stilt_hut.png");
            var hutCharredSprite = Stage1_1Builder.LoadSprite(ArtRoot + "/Environment/stilt_hut_charred.png");
            Stage1_1Builder.PlaceStiltHut("StiltHut_S2_A1", new Vector3(18.5f, 1.92f, 0f), hutCharredSprite, groundLayer, flipX: false, scale: 1.0f, roofOffsetY: 5.82f, roofWidth: 8.6f);
            Stage1_1Builder.PlaceStiltHut("StiltHut_S2_A2", new Vector3(40.5f, 1.92f, 0f), hutCharredSprite, groundLayer, flipX: true, scale: 1.0f, roofOffsetY: 5.82f, roofWidth: 8.6f);
            Stage1_1Builder.PlaceStiltHut("StiltHut_S2_C1", new Vector3(251.0f, 2.92f + HighYf, 0f), hutSprite, groundLayer, flipX: false, scale: 1.0f, roofOffsetY: 5.70f, roofWidth: 8.6f);

            PlaceHornbillCage(new Vector3(351.5f, 33.85f + HighYf, 0f), enemyLayer, protoSprites);

            Stage1_1Builder.PlaceCheckpointTotem("Checkpoint_S2_Workshop", new Vector3(89.5f, 2.94f, 0f), protoSprites);
            Stage1_1Builder.PlaceCheckpointTotem("Checkpoint_S2_Peat", new Vector3(202.5f, 2.94f, 0f), protoSprites);
            Stage1_1Builder.PlaceCheckpointTotem("Checkpoint_S2_Ridge", new Vector3(286.5f, 2.94f + HighYf, 0f), protoSprites);
            Stage1_1Builder.PlaceCheckpointTotem("Checkpoint_S2_Gate", new Vector3(385.5f, 2.94f + HighYf, 0f), protoSprites);

            Stage1_1Builder.PlaceBreakableCrate("Crate_S2_A2Roof", new Vector3(40.5f, 7.92f, 0f), protoSprites["prop_logger_crate"], enemyLayer, adrenaline: 40f, heal: true);
            Stage1_1Builder.PlaceBreakableCrate("Crate_S2_B0", new Vector3(92.5f, 2.94f, 0f), protoSprites["prop_logger_crate"], enemyLayer, adrenaline: 45f, heal: true);
            Stage1_1Builder.PlaceBreakableCrate("Crate_S2_KilnRoof", new Vector3(136.5f, 10.82f, 0f), protoSprites["prop_logger_crate"], enemyLayer, adrenaline: 45f, heal: true);
            Stage1_1Builder.PlaceBreakableCrate("Crate_S2_WS2F", new Vector3(185.0f, 8.94f, 0f), protoSprites["prop_logger_crate"], enemyLayer, adrenaline: 50f, heal: true);
            Stage1_1Builder.PlaceBreakableCrate("Crate_S2_WS1F_Stash", new Vector3(196.0f, 2.94f, 0f), protoSprites["prop_logger_crate"], enemyLayer, adrenaline: 45f, heal: true);
            Stage1_1Builder.PlaceBreakableCrate("Crate_S2_HillSummit", new Vector3(211.5f, 10.94f, 0f), protoSprites["prop_logger_crate"], enemyLayer, adrenaline: 45f, heal: true);
            Stage1_1Builder.PlaceBreakableCrate("Crate_S2_PeatEntry", new Vector3(214.8f, 2.94f, 0f), protoSprites["prop_logger_crate"], enemyLayer, adrenaline: 50f, heal: true);
            Stage1_1Builder.PlaceBreakableCrate("Crate_S2_C1Roof", new Vector3(251.0f, 8.80f + HighYf, 0f), protoSprites["prop_logger_crate"], enemyLayer, adrenaline: 60f, heal: true);
            Stage1_1Builder.PlaceBreakableCrate("Crate_S2_C2Entry", new Vector3(290.0f, 2.94f + HighYf, 0f), protoSprites["prop_logger_crate"], enemyLayer, adrenaline: 50f, heal: true);
            Stage1_1Builder.PlaceBreakableCrate("Crate_Tower_T3", new Vector3(359.2f, 17.82f + HighYf, 0f), protoSprites["prop_logger_crate"], enemyLayer, adrenaline: 45f, heal: true);
            Stage1_1Builder.PlaceBreakableCrate("Crate_Tower_Summit", new Vector3(346.0f, 32.82f + HighYf, 0f), protoSprites["prop_logger_crate"], enemyLayer, adrenaline: 50f, heal: true);
            Stage1_1Builder.PlaceBreakableCrate("Crate_S2_PreGate1", new Vector3(388.0f, 2.94f + HighYf, 0f), protoSprites["prop_logger_crate"], enemyLayer, adrenaline: 60f, heal: true);
            Stage1_1Builder.PlaceBreakableCrate("Crate_S2_PreGate2", new Vector3(390.0f, 2.94f + HighYf, 0f), protoSprites["prop_logger_crate"], enemyLayer, adrenaline: 60f, heal: true);

            // --- Building Doors (Side-Profile), Chained Rafters, Cranes & Buzzsaws ---
            var doorSprite = Stage1_1Builder.LoadSprite(ArtRoot + "/Environment/breakable_door.png");
            Stage1_1Builder.PlaceBreakableBarrier("Breakable_Door_Bldg1", new Vector3(58.5f, 3.5f, 0f), doorSprite,
                enemyLayer, groundLayer, maxHp: 50f, breakOnDash: true, new Vector2(1.3f, 3.0f), new Vector2(0.85f, 3.0f));
            Stage1_1Builder.PlaceBreakableBarrier("Breakable_Door_Workshop", new Vector3(126.5f, 4.5f, 0f), doorSprite,
                enemyLayer, groundLayer, maxHp: 50f, breakOnDash: true, new Vector2(1.3f, 3.0f), new Vector2(0.85f, 3.0f));
            Stage1_1Builder.PlaceBreakableBarrier("Breakable_Part_Workshop", new Vector3(151.5f, 4.5f, 0f), protoSprites["breakable_partition"],
                enemyLayer, groundLayer, maxHp: 50f, breakOnDash: false, new Vector2(1.4f, 3.0f), new Vector2(0.85f, 3.0f));
            Stage1_1Builder.PlaceBreakableBarrier("Breakable_Door_Fortress", new Vector3(392.5f, 4.5f + HighYf, 0f), doorSprite,
                enemyLayer, groundLayer, maxHp: 50f, breakOnDash: true, new Vector2(1.3f, 3.0f), new Vector2(0.85f, 3.0f));

            // Rafters & BurningRafters inside Buildings 1, 2 (Kiln & Collapsed Ruin), Menara Pantau Api (3A), Benteng (3B)
            Stage1_1Builder.PlaceWarehouseRafterGrapple("Rafter_Bldg1", new Vector3(61.5f, 8.6f, 0f), grabLayer, protoSprites, new Vector3(-0.9f, 2.8f, 0f), roofY: 12.0f);
            Stage1_1Builder.PlaceWarehouseRafterGrapple("Rafter_Kiln_Entry", new Vector3(145.0f, 7.6f, 0f), grabLayer, protoSprites, Vector3.zero, roofY: 10.6f);
            PlaceBurningRafterGrapple("BurningRafter_Ruin_1", new Vector3(157.5f, 11.2f, 0f), grabLayer, protoSprites, emberGlowSprite, roofY: 14.0f);
            PlaceBurningRafterGrapple("BurningRafter_Ruin_2", new Vector3(171.5f, 11.2f, 0f), grabLayer, protoSprites, emberGlowSprite, roofY: 14.0f);

            Stage1_1Builder.PlaceWarehouseRafterGrapple("Rafter_Tower_Low", new Vector3(347.5f, 11.0f + HighYf, 0f), grabLayer, protoSprites, Vector3.zero, roofY: 12.6f + HighYf);
            Stage1_1Builder.PlaceWarehouseRafterGrapple("Rafter_Tower_Mid", new Vector3(359.5f, 25.8f + HighYf, 0f), grabLayer, protoSprites, Vector3.zero, roofY: 27.5f + HighYf);
            PlaceBurningRafterGrapple("BurningRafter_Tower_Top", new Vector3(347.5f, 30.8f + HighYf, 0f), grabLayer, protoSprites, emberGlowSprite, roofY: 32.6f + HighYf);

            PlaceBurningRafterGrapple("BurningRafter_D1", new Vector3(402.5f, 9.6f + HighYf, 0f), grabLayer, protoSprites, emberGlowSprite, roofY: 14.0f + HighYf);
            PlaceBurningRafterGrapple("BurningRafter_D2", new Vector3(410.5f, 9.8f + HighYf, 0f), grabLayer, protoSprites, emberGlowSprite, roofY: 14.0f + HighYf);

            PlaceStage2BuildingDecor(protoSprites, groundLayer);

            // Kiln DropLogCrane over Ruin Guard Pier + PushLogs (NO Buzzsaw in Stage 1-2!)
            Stage1_1Builder.PlaceDropLogCrane("Crane_S2_Kiln", knotWorldPos: new Vector3(164.5f, 9.0f, 0f),
                bundleWorldPos: new Vector3(164.5f, 10.8f, 0f), roofY: 14.0f, bundleWidth: 3.2f,
                useTargetLandingY: true, targetLandingY: 3.5f, enemyLayer, groundLayer, protoSprites);

            Stage1_1Builder.PlacePushableLogBarrier("PushLog_S2_WS2F_Exit", new Vector3(196.0f, 10.0f, 0f), protoSprites["proto_roll_log"],
                enemyLayer, groundLayer, allowMeleeHits: true, rollDir: 1, maxRollDistance: 4.5f, dropOnEdge: true);
            Stage1_1Builder.PlacePushableLogBarrier("PushLog_S2_Gate", new Vector3(397.0f, 4.0f + HighYf, 0f), protoSprites["proto_roll_log"],
                enemyLayer, groundLayer, allowMeleeHits: true, rollDir: 1, maxRollDistance: 16f, dropOnEdge: false);

            // --- Crumbling Platforms, Chasm Shadows & Peat Fires ---
            Sprite plankSprite = tiles["wood_stair_plank"].sprite;
            Stage1_1Builder.PlaceCrumblingPlatform("Crumble_S2_B0", new Vector3(118.5f, 2.79f, 0f), 3, plankSprite, groundLayer);
            Stage1_1Builder.PlacePitfall("Pitfall_S2_B0_Gap", new Vector3(118.5f, -5f, 0f), new Vector2(6f, 3f));
            Stage1_1Builder.PlaceChasmAbyssShadow("ChasmShadow_S2_B0", 116, 121, 2.5f, -15f, protoSprites["proto_chasm_shadow"]);

            Stage1_1Builder.PlaceCrumblingPlatform("Crumble_S2_Ruin1", new Vector3(157.5f, 2.79f, 0f), 3, plankSprite, groundLayer);
            Stage1_1Builder.PlaceCrumblingPlatform("Crumble_S2_Ruin2", new Vector3(171.0f, 2.79f, 0f), 3, plankSprite, groundLayer);

            Stage1_1Builder.PlaceCrumblingPlatform("Crumble_S2_C2_1", new Vector3(297.5f, 2.79f + HighYf, 0f), 3, plankSprite, groundLayer);
            Stage1_1Builder.PlaceCrumblingPlatform("Crumble_S2_C2_2", new Vector3(305.5f, 3.79f + HighYf, 0f), 3, plankSprite, groundLayer);
            Stage1_1Builder.PlaceCrumblingPlatform("Crumble_S2_C2_3", new Vector3(314.5f, 2.79f + HighYf, 0f), 3, plankSprite, groundLayer);

            var peatFireFrames = Stage1_1Builder.SliceHorizontalAnimStrip(ArtRoot + "/FX/peat_fire_anim.png", 4, new Vector2(0.5f, 0f), "peat_fire_");
            PlacePeatFireCluster("PeatFire_Bldg2_Collapse_L", 154, 161, 0f, peatFireFrames);
            PlacePeatFireCluster("PeatFire_Bldg2_Collapse_R", 167, 175, 0f, peatFireFrames);
            PlacePeatFireCluster("PeatFire_S2_Cave", 207, 209, 2f, peatFireFrames);
            PlacePeatFireCluster("PeatFire_C1", 223, 243, HighYf, peatFireFrames);
            PlacePeatFireCluster("PeatFire_C2", 259, 282, HighYf, peatFireFrames);
            PlacePeatFireCluster("PeatFire_C3", 293, 322, HighYf, peatFireFrames);
            PlacePeatFireCluster("PeatFire_D0_TowerMoat", 370, 380, HighYf, peatFireFrames);

            // --- Enemies (Pelempar Kayu Bakar, ChainsawLogger, AxeLogger) ---
            var torchA1 = PlaceTorchLogger("TorchLogger_S2_A1", new Vector3(18.5f, 7.92f, 0f), enemyLayer, heroGo.transform, fireProjPrefab, patrolRange: 1.6f, torchFrames[0], torchCtrl);
            Stage1_1Builder.PlaceAxeLogger("AxeLogger_S2_A1", new Vector3(28.5f, 2f, 0f), "axe_logger_v1", loggerAnims["axe_logger_v1"], enemyLayer, heroGo.transform, axeProjPrefab, 2.0f);
            Stage1_1Builder.PlaceAxeLogger("AxeLogger_S2_A1_B", new Vector3(32.5f, 2f, 0f), "axe_logger_v3_bluemud", loggerAnims["axe_logger_v3_bluemud"], enemyLayer, heroGo.transform, axeProjPrefab, 1.8f);
            Stage1_1Builder.PlaceAxeLogger("AxeLogger_S2_A2", new Vector3(49.5f, 2f, 0f), "axe_logger_v2_charcoal", loggerAnims["axe_logger_v2_charcoal"], enemyLayer, heroGo.transform, axeProjPrefab, 1.8f);

            // Bangunan 1: Pos Jaga Pembakar
            Stage1_1Builder.PlaceAxeLogger("AxeLogger_S2_Bldg1", new Vector3(67.5f, 2f, 0f), "axe_logger_v3_bluemud", loggerAnims["axe_logger_v3_bluemud"], enemyLayer, heroGo.transform, axeProjPrefab, 1.8f);
            Stage1_1Builder.PlaceAxeLogger("AxeLogger_S2_Bldg1_B", new Vector3(63.5f, 2f, 0f), "axe_logger_v1", loggerAnims["axe_logger_v1"], enemyLayer, heroGo.transform, axeProjPrefab, 1.8f);
            PlaceTorchLogger("TorchLogger_S2_Bldg1", new Vector3(67.0f, 6.875f, 0f), enemyLayer, heroGo.transform, fireProjPrefab, patrolRange: 1.6f, torchFrames[0], torchCtrl);

            // Zona B0 & Bangunan 2: Kompleks Tungku Arang & Gudang Setengah Ambruk
            var chainsawB1 = PlaceChainsawLogger("ChainsawLogger_S2_B1", new Vector3(107.0f, 3f, 0f), enemyLayer, heroGo.transform, patrolRange: 3.0f, chainsawFrames[0], chainsawCtrl);
            Stage1_1Builder.PlaceAxeLogger("AxeLogger_S2_B1_Escort", new Vector3(111.5f, 3f, 0f), "axe_logger_v2_charcoal", loggerAnims["axe_logger_v2_charcoal"], enemyLayer, heroGo.transform, axeProjPrefab, 2.0f);
            var chainsawB2 = PlaceChainsawLogger("ChainsawLogger_S2_B2", new Vector3(139.0f, 3f, 0f), enemyLayer, heroGo.transform, patrolRange: 2.8f, chainsawFrames[0], chainsawCtrl);
            Stage1_1Builder.PlaceAxeLogger("AxeLogger_S2_KilnEscort", new Vector3(145.5f, 3f, 0f), "axe_logger_v3_bluemud", loggerAnims["axe_logger_v3_bluemud"], enemyLayer, heroGo.transform, axeProjPrefab, 2.0f);
            PlaceTorchLogger("TorchLogger_S2_KilnRoof", new Vector3(143.0f, 10.875f, 0f), enemyLayer, heroGo.transform, fireProjPrefab, patrolRange: 1.8f, torchFrames[0], torchCtrl);
            Stage1_1Builder.PlaceAxeLogger("AxeLogger_S2_RuinGuard", new Vector3(164.5f, 3f, 0f), "axe_logger_v1", loggerAnims["axe_logger_v1"], enemyLayer, heroGo.transform, axeProjPrefab, 0f);
            PlaceTorchLogger("TorchLogger_S2_Workshop2F", new Vector3(189.0f, 9f, 0f), enemyLayer, heroGo.transform, fireProjPrefab, patrolRange: 1.8f, torchFrames[0], torchCtrl);
            Stage1_1Builder.PlaceAxeLogger("AxeLogger_S2_WS1F", new Vector3(188.5f, 3f, 0f), "axe_logger_v2_charcoal", loggerAnims["axe_logger_v2_charcoal"], enemyLayer, heroGo.transform, axeProjPrefab, 2.0f);
            Stage1_1Builder.PlaceAxeLogger("AxeLogger_S2_WS1F_B", new Vector3(193.0f, 3f, 0f), "axe_logger_v1", loggerAnims["axe_logger_v1"], enemyLayer, heroGo.transform, axeProjPrefab, 1.8f);
            Stage1_1Builder.PlaceAxeLogger("AxeLogger_S2_CaveGuard", new Vector3(212.0f, 3f, 0f), "axe_logger_v1", loggerAnims["axe_logger_v1"], enemyLayer, heroGo.transform, axeProjPrefab, 1.5f);

            // Zona C1 & C2: Gambut Membara Islands (elevated +HighYf)
            Stage1_1Builder.PlaceAxeLogger("AxeLogger_S2_Peat1", new Vector3(246.5f, 3f + HighYf, 0f), "axe_logger_v3_bluemud", loggerAnims["axe_logger_v3_bluemud"], enemyLayer, heroGo.transform, axeProjPrefab, 0.6f);
            Stage1_1Builder.PlaceAxeLogger("AxeLogger_S2_Peat2", new Vector3(255.5f, 3f + HighYf, 0f), "axe_logger_v1", loggerAnims["axe_logger_v1"], enemyLayer, heroGo.transform, axeProjPrefab, 0.6f);
            PlaceTorchLogger("TorchLogger_S2_C2", new Vector3(332.0f, 6.875f + HighYf, 0f), enemyLayer, heroGo.transform, fireProjPrefab, patrolRange: 1.6f, torchFrames[0], torchCtrl);
            Stage1_1Builder.PlaceAxeLogger("AxeLogger_S2_C2", new Vector3(331.5f, 3f + HighYf, 0f), "axe_logger_v2_charcoal", loggerAnims["axe_logger_v2_charcoal"], enemyLayer, heroGo.transform, axeProjPrefab, 2.0f);
            Stage1_1Builder.PlaceAxeLogger("AxeLogger_S2_C2_B", new Vector3(336.0f, 3f + HighYf, 0f), "axe_logger_v1", loggerAnims["axe_logger_v1"], enemyLayer, heroGo.transform, axeProjPrefab, 1.8f);

            // Zona D0: Tall 6-Tier Open-Lattice Menara Pantau Api Enemies
            PlaceChainsawLogger("ChainsawLogger_S2_Tower", new Vector3(353.5f, 3f + HighYf, 0f), enemyLayer, heroGo.transform, patrolRange: 2.5f, chainsawFrames[0], chainsawCtrl);
            Stage1_1Builder.PlaceAxeLogger("AxeLogger_S2_TowerT2", new Vector3(350.5f, 12.875f + HighYf, 0f), "axe_logger_v1", loggerAnims["axe_logger_v1"], enemyLayer, heroGo.transform, axeProjPrefab, 2.0f);
            PlaceTorchLogger("TorchLogger_S2_TowerT3", new Vector3(355.5f, 17.875f + HighYf, 0f), enemyLayer, heroGo.transform, fireProjPrefab, patrolRange: 1.8f, torchFrames[0], torchCtrl);
            Stage1_1Builder.PlaceAxeLogger("AxeLogger_S2_TowerT4", new Vector3(351.0f, 22.875f + HighYf, 0f), "axe_logger_v2_charcoal", loggerAnims["axe_logger_v2_charcoal"], enemyLayer, heroGo.transform, axeProjPrefab, 2.0f);
            PlaceTorchLogger("TorchLogger_S2_TowerT5", new Vector3(355.5f, 27.875f + HighYf, 0f), enemyLayer, heroGo.transform, fireProjPrefab, patrolRange: 1.6f, torchFrames[0], torchCtrl);

            // Zona D1: Benteng Gerbang Kamp Akhir
            Stage1_1Builder.PlaceAxeLogger("AxeLogger_S2_Gate", new Vector3(403.5f, 3f + HighYf, 0f), "axe_logger_v3_bluemud", loggerAnims["axe_logger_v3_bluemud"], enemyLayer, heroGo.transform, axeProjPrefab, 1.5f);
            Stage1_1Builder.PlaceAxeLogger("AxeLogger_S2_Gate_B", new Vector3(408.5f, 3f + HighYf, 0f), "axe_logger_v1", loggerAnims["axe_logger_v1"], enemyLayer, heroGo.transform, axeProjPrefab, 1.8f);
            Stage1_1Builder.PlaceAxeLogger("AxeLogger_S2_Gate_C", new Vector3(415.0f, 3f + HighYf, 0f), "axe_logger_v2_charcoal", loggerAnims["axe_logger_v2_charcoal"], enemyLayer, heroGo.transform, axeProjPrefab, 2.0f);
            PlaceChainsawLogger("ChainsawLogger_S2_Gate", new Vector3(419.5f, 3f + HighYf, 0f), enemyLayer, heroGo.transform, patrolRange: 3.0f, chainsawFrames[0], chainsawCtrl);
            PlaceTorchLogger("TorchLogger_S2_Gate", new Vector3(421.0f, 6.875f + HighYf, 0f), enemyLayer, heroGo.transform, fireProjPrefab, patrolRange: 1.8f, torchFrames[0], torchCtrl);

            // --- Goal Zone & HUD / StageFlow ---
            var goalGo = new GameObject("Goal_Zone");
            goalGo.transform.position = new Vector3(443.5f, 4.5f + HighYf, 0f);
            var goalCol = goalGo.AddComponent<BoxCollider2D>();
            goalCol.isTrigger = true;
            goalCol.size = new Vector2(3f, 5f);
            var goalZone = goalGo.AddComponent<GoalZone>();

            var tutUi = Stage1_1Builder.WireHudAndFlow(heroGo, goalZone, nextSceneName: "Stage_1_3_Boss", nextButtonLabel: "NEXT: STAGE BOSS");
            Stage1_1Builder.PlaceMapBoundaries(0.0f, 446.0f, groundLayer);

            // --- Stage 1-2 Tutorials (Strictly 1 Mechanic Per Card) ---
            Color emberHl = new Color(1f, 0.42f, 0.17f, 1f);
            Color goldHl = new Color(1f, 0.847f, 0.459f, 1f);

            Stage1_1Builder.PlaceTutorialZone("Tut_S2_01a_FireThrower", "MUSUH BARU - PELEMPAR KAYU BAKAR", true,
                new Vector2(12.5f, 3.5f), new Vector2(4.0f, 5.0f),
                "KLIK KIRI (PARRY)", "Pelempar Kayu Bakar melempar kayu api dari jarak jauh! Pukul kayunya di udara dengan [KLIK KIRI] untuk memantulkannya balik.",
                tutUi, useFocus: true, focusPoint: new Vector2(18.5f, 8.8f), focusOrtho: 7.4f,
                useHighlight: true, highlightPos: new Vector2(18.5f, 9.4f), highlightSize: new Vector2(2.4f, 3.4f), highlightColor: emberHl,
                highlightTarget: torchA1.transform, highlightTargetOffset: new Vector2(0f, 1.6f));

            Stage1_1Builder.PlaceTutorialZone("Tut_S2_01b_ExtinguishBurn", "STATUS BARU - TERBAKAR (BURN)", true,
                new Vector2(23.5f, 3.5f), new Vector2(4.0f, 5.0f),
                "TAHAN E", "Jika tepi layar berkedip kuning, kamu Terbakar dan HP terkikis perlahan! Kumpulkan Adrenalin lalu tahan [E] untuk Heal & memadamkan api.",
                tutUi);

            Stage1_1Builder.PlaceTutorialZone("Tut_S2_02a_ChainsawDodge", "ELITE - GERGAJI MESIN", true,
                new Vector2(99.5f, 4.5f), new Vector2(4.0f, 5.5f),
                "LOMPAT / PANJAT", "Terjangan Gergaji Mesin mengurangi 2 HP! Saat ia menyalakan mesin untuk menerjang, segera lompat atau panjat pohon ke atas.",
                tutUi, useFocus: true, focusPoint: new Vector2(106.5f, 5.2f), focusOrtho: 7.8f,
                useHighlight: true, highlightPos: new Vector2(107.0f, 4.65f), highlightSize: new Vector2(2.8f, 3.4f), highlightColor: goldHl,
                highlightTarget: chainsawB1.transform, highlightTargetOffset: new Vector2(0f, 1.65f));

            Stage1_1Builder.PlaceTutorialZone("Tut_S2_02b_ChainsawStall", "CELAH SERANG - MESIN MATI", true,
                new Vector2(132.5f, 4.5f), new Vector2(4.0f, 5.5f),
                "KLIK KIRI", "Setelah selesai menerjang, gergajinya tersendat (Stall) dan diam sejenak. Hajar dengan [KLIK KIRI] saat itu untuk damage ekstra!",
                tutUi, useFocus: true, focusPoint: new Vector2(139.0f, 5.2f), focusOrtho: 7.8f,
                useHighlight: true, highlightPos: new Vector2(139.0f, 4.65f), highlightSize: new Vector2(2.8f, 3.4f), highlightColor: goldHl,
                highlightTarget: chainsawB2.transform, highlightTargetOffset: new Vector2(0f, 1.65f));

            Stage1_1Builder.PlaceTutorialZone("Tut_S2_03a_PeatFire", "BAHAYA - GAMBUT MEMBARA", true,
                new Vector2(153.0f, 8.0f), new Vector2(2.0f, 10.0f),
                "HINDARI LANTAI API", "Api gambut tidak bisa dipogo dan langsung memicu status Terbakar (Burn). Lintasi lewat papan atau dahan di atasnya!",
                tutUi, useFocus: true, focusPoint: new Vector2(158.0f, 3.0f), focusOrtho: 7.4f,
                useHighlight: true, highlightPos: new Vector2(158.0f, 0.45f), highlightSize: new Vector2(8.2f, 1.3f), highlightColor: emberHl);

            Stage1_1Builder.PlaceTutorialZone("Tut_S2_03b_BurningBranch", "DAHAN TERBAKAR (1.5 DETIK)", true,
                new Vector2(220.5f, 4.5f + HighYf), new Vector2(3.6f, 6.0f),
                "KLIK KANAN (CEPAT)", "Dahan membara hanya kuat ditahan 1.5 detik sebelum meledak & membakar! Segera lepas dan ayun cepat ke dahan berikutnya.",
                tutUi, useFocus: true, focusPoint: new Vector2(228.5f, 6.8f + HighYf), focusOrtho: 8.2f,
                useHighlight: true, highlightPos: new Vector2(228.85f, 9.2f + HighYf), highlightSize: new Vector2(2.8f, 2.4f), highlightColor: emberHl);

            Stage1_1Builder.PlaceTutorialZone("Tut_S2_04_FreeHornbill", "PUNCAK MENARA - BEBASKAN ENGGANG", true,
                new Vector2(354.5f, 35.1f + HighYf), new Vector2(4.2f, 4.0f),
                "KLIK KIRI", "Hancurkan sangkar di puncak menara dengan [KLIK KIRI] untuk membebaskan Burung Enggang dan membuka skill Double Jump!",
                tutUi, useFocus: true, focusPoint: new Vector2(351.5f, 34.5f + HighYf), focusOrtho: 7.4f,
                useHighlight: true, highlightPos: new Vector2(351.5f, 35.6f + HighYf), highlightSize: new Vector2(2.95f, 3.55f), highlightColor: goldHl);

            Stage1_1Builder.PlaceTutorialZone("Tut_S2_05_DoubleJump", "SKILL BARU - DOUBLE JUMP", true,
                new Vector2(366.5f, 15.8f + HighYf), new Vector2(5.4f, 3.6f),
                "SPACE (DI UDARA)", "Kepak Enggang aktif! Dari atas tumpukan kayu ini, lompat lalu tekan [SPACE] sekali lagi di udara untuk melompati lautan api.",
                tutUi, useFocus: true, focusPoint: new Vector2(375.0f, 8.5f + HighYf), focusOrtho: 9.5f,
                useHighlight: true, highlightPos: new Vector2(375.5f, 0.45f + HighYf), highlightSize: new Vector2(11.2f, 1.3f), highlightColor: goldHl,
                requireHornbill: true);

            EditorSceneManager.SaveScene(scene, ScenePath);
            Stage1_1Builder.AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Stage1_2Builder] Built and saved Stage_1_2.unity (446 tiles, 36-tile open-lattice fire lookout tower + giant log barricade + Hornbill Double Jump) successfully.");
        }

        private static void PaintStage2Geometry(Tilemap ground, Tilemap oneWay, Tilemap structBack, Tilemap wallBack, Tilemap caveBack, Tilemap foliageBack, Dictionary<string, Tile> t)
        {
            static bool SkipFloorFoliage(int x)
            {
                if ((x >= 13 && x <= 24) || (x >= 35 && x <= 46) || x == 32 || x == 33) return true; // Zona A1 side-view 160x104 huts & charred tree
                if (x >= 57 && x <= 77) return true; // Bangunan 1
                if ((x >= 86 && x <= 98) || x >= 117) return true; // Zona B0..D1 props, buildings & peat
                return false;
            }

            void FillColumn(int x, int topY, string edgeTile = null)
            {
                for (int y = -14; y < topY; y++) ground.SetTile(new Vector3Int(x, y, 0), t["deep_earth"]);
                string topKey = edgeTile ?? ((Mathf.Abs(x) % 3) switch { 0 => "top_0", 1 => "top_1", _ => "top_2" });
                ground.SetTile(new Vector3Int(x, topY, 0), t[topKey]);
                if (edgeTile == null && !SkipFloorFoliage(x))
                {
                    int h = Mathf.Abs(x * 17 + topY * 31) % 10;
                    if (h <= 2)
                    {
                        foliageBack.SetTile(new Vector3Int(x, topY + 1, 0), t[h == 0 ? "grass_0" : "moss_bush_0"]);
                    }
                }
            }

            void PaintOpenTrussFramework(int roofY, int floorY, int[] postXs, int xStart, int xEnd)
            {
                foreach (int px in postXs)
                {
                    structBack.SetTile(new Vector3Int(px, floorY, 0), t["stilt_post_base"]);
                    for (int y = floorY + 1; y < roofY; y++) structBack.SetTile(new Vector3Int(px, y, 0), t["stilt_post"]);
                    if (px - 1 >= xStart + 1) structBack.SetTile(new Vector3Int(px - 1, roofY - 1, 0), t["stilt_brace_l"]);
                    if (px + 1 <= xEnd - 1) structBack.SetTile(new Vector3Int(px + 1, roofY - 1, 0), t["stilt_brace_r"]);
                }
                for (int x = xStart + 1; x <= xEnd - 1; x++) structBack.SetTile(new Vector3Int(x, roofY - 1, 0), t["deck_under_beam"]);
            }

            void PaintWallBack(int xStart, int xEnd, int yBot, int yTop, params (int winY, int[] winXs)[] windowRows)
            {
                var winLookup = new Dictionary<int, HashSet<int>>();
                foreach (var (winY, winXs) in windowRows)
                {
                    if (!winLookup.TryGetValue(winY, out var set))
                    {
                        set = new HashSet<int>();
                        winLookup[winY] = set;
                    }
                    foreach (int wx in winXs) set.Add(wx);
                }

                for (int x = xStart; x <= xEnd; x++)
                {
                    for (int y = yBot; y <= yTop; y++)
                    {
                        bool isWin = winLookup.TryGetValue(y, out var set) && set.Contains(x);
                        wallBack.SetTile(new Vector3Int(x, y, 0), t[isWin ? "house_bg_window" : "house_bg_wall"]);
                    }
                }
            }

            // 1. Seamless Left Entry Runway (-6..-1), Start Cliff (0..4, surface 3.0) & Zona A1 Camp Glade (5..86, surface 2.0)
            for (int x = -6; x <= -1; x++) FillColumn(x, 2, null);
            for (int x = 0; x <= 4; x++) FillColumn(x, 2, x == 4 ? "top_right_corner" : null);
            ground.SetTile(new Vector3Int(4, 1, 0), t["wall_right"]);
            for (int x = 5; x <= 86; x++) FillColumn(x, 1, null);

            // 2. Bangunan 1: Pos Jaga Pembakar (x = 58..77, floor surface 2.0, roof y = 12)
            for (int x = 58; x <= 77; x++) ground.SetTile(new Vector3Int(x, 12, 0), t["wood_deck"]);
            for (int y = 5; y <= 11; y++)
            {
                ground.SetTile(new Vector3Int(58, y, 0), t["wood_wall_mid"]);
            }
            for (int x = 62; x <= 72; x++) oneWay.SetTile(new Vector3Int(x, 6, 0), t["wood_stair_plank"]);
            for (int x = 60; x <= 61; x++) oneWay.SetTile(new Vector3Int(x, 4, 0), t["wood_stair_plank"]);
            Stage1_1Builder.PaintAbandonedWoodenBridge(structBack, foliageBack, t, 60, 61, 4, 2, groundedBase: true, addVines: false);
            Stage1_1Builder.PaintAbandonedWoodenBridge(structBack, foliageBack, t, 62, 72, 6, 2, groundedBase: true, addVines: false);
            PaintOpenTrussFramework(12, 2, new[] { 59, 65, 71, 77 }, 58, 77);
            PaintWallBack(59, 76, 2, 11, (4, new[] { 63, 72 }), (9, new[] { 65, 69, 73 }));

            // 3. Zona B0 Elevated Terrace & Chainsaw Corridor (87..115, topY = 2 -> surface 3.0) + Chasm (116..121)
            for (int x = 87; x <= 115; x++) FillColumn(x, 2, x == 87 ? "top_left_corner" : x == 115 ? "top_right_corner" : null);
            for (int y = -14; y <= 1; y++) ground.SetTile(new Vector3Int(115, y, 0), t["wall_right"]);
            foliageBack.SetTile(new Vector3Int(86, 2, 0), t["cliff_root_top_l"]);
            Stage1_1Builder.PaintAbandonedWoodenBridge(structBack, foliageBack, t, 117, 119, 2, -14, groundedBase: false, addVines: true);

            // 4. Bangunan 2: Kompleks Tungku Arang & Gudang Setengah Ambruk (x = 122..222)
            // Seksi 1: Kubah Tungku Arang (solid landing porch 122..125 + kiln yard 126..153, ground topY = 2)
            for (int x = 122; x <= 153; x++) FillColumn(x, 2, x == 122 ? "top_left_corner" : x == 153 ? "top_right_corner" : null);
            for (int y = -14; y <= 1; y++)
            {
                ground.SetTile(new Vector3Int(122, y, 0), t["wall_left"]);
                ground.SetTile(new Vector3Int(153, y, 0), t["wall_right"]);
            }
            // Cohesive Kiln Shed roof (y = 15) + Left exterior wall flush to roof + kiln right partition + clean walkway
            for (int x = 126; x <= 153; x++) ground.SetTile(new Vector3Int(x, 15, 0), t["wood_deck"]);
            for (int y = 6; y <= 14; y++) ground.SetTile(new Vector3Int(126, y, 0), t["wood_wall_mid"]);
            for (int y = 6; y <= 9; y++) ground.SetTile(new Vector3Int(151, y, 0), t["wood_wall_mid"]);
            for (int x = 128; x <= 130; x++) oneWay.SetTile(new Vector3Int(x, 5, 0), t["wood_stair_plank"]);
            for (int x = 131; x <= 133; x++) oneWay.SetTile(new Vector3Int(x, 8, 0), t["wood_stair_plank"]);
            Stage1_1Builder.PaintAbandonedWoodenBridge(structBack, foliageBack, t, 128, 130, 5, 3, groundedBase: true, addVines: false);
            Stage1_1Builder.PaintAbandonedWoodenBridge(structBack, foliageBack, t, 131, 133, 8, 3, groundedBase: true, addVines: false);
            for (int x = 134; x <= 151; x++)
            {
                oneWay.SetTile(new Vector3Int(x, 10, 0), t["wood_stair_plank"]);
            }
            PaintOpenTrussFramework(15, 3, new[] { 127, 134, 150, 153 }, 126, 153);
            PaintWallBack(127, 152, 3, 14, (12, new[] { 130, 138, 146 }));

            // Seksi 2: Tengah Ambruk Langit Terbuka (x = 154..175) — Fire pits + Pier (162..166) + Grounded Crane Gantry (y = 14)
            for (int x = 154; x <= 161; x++) FillColumn(x, -1, null);
            for (int x = 162; x <= 166; x++) FillColumn(x, 2, x == 162 ? "top_left_corner" : x == 166 ? "top_right_corner" : null);
            for (int y = -14; y <= 1; y++)
            {
                ground.SetTile(new Vector3Int(162, y, 0), t["wall_left"]);
                ground.SetTile(new Vector3Int(166, y, 0), t["wall_right"]);
            }
            for (int y = -1; y <= 1; y++) foliageBack.SetTile(new Vector3Int(161, y, 0), t["cliff_root_l"]);
            foliageBack.SetTile(new Vector3Int(161, 2, 0), t["cliff_root_top_l"]);

            for (int x = 167; x <= 175; x++) FillColumn(x, -1, null);
            for (int x = 154; x <= 176; x++) structBack.SetTile(new Vector3Int(x, 14, 0), t["wood_deck"]);
            foreach (int px in new[] { 162, 166, 176 })
            {
                structBack.SetTile(new Vector3Int(px, 3, 0), t["stilt_post_base"]);
                for (int y = 4; y <= 13; y++) structBack.SetTile(new Vector3Int(px, y, 0), t["stilt_post"]);
                if (px - 1 >= 154) structBack.SetTile(new Vector3Int(px - 1, 13, 0), t["stilt_brace_l"]);
                if (px + 1 <= 176) structBack.SetTile(new Vector3Int(px + 1, 13, 0), t["stilt_brace_r"]);
            }
            Stage1_1Builder.PaintAbandonedWoodenBridge(structBack, foliageBack, t, 156, 158, 2, 0, groundedBase: true, addVines: true);
            Stage1_1Builder.PaintAbandonedWoodenBridge(structBack, foliageBack, t, 170, 172, 2, 0, groundedBase: true, addVines: true);

            // Seksi 3: Rumah Pengeringan 2 Tingkat (176..203) + Bukit Gambut & Gua Bara (Pattern A: 204..216 -> Permanent High Plateau x=217..454 at +HighY!)
            for (int x = 176; x <= 203; x++) FillColumn(x, 2, x == 176 ? "top_left_corner" : null);
            for (int y = -14; y <= 1; y++) ground.SetTile(new Vector3Int(176, y, 0), t["wall_left"]);
            for (int y = -1; y <= 1; y++) foliageBack.SetTile(new Vector3Int(175, y, 0), t["cliff_root_l"]);
            foliageBack.SetTile(new Vector3Int(175, 2, 0), t["cliff_root_top_l"]);

            for (int x = 204; x <= 206; x++) FillColumn(x, 2, null);
            for (int x = 207; x <= 209; x++) FillColumn(x, 1, null);
            for (int x = 210; x <= 216; x++) FillColumn(x, 2, null);

            for (int x = 204; x <= 216; x++)
                for (int y = 3; y <= 7; y++)
                    caveBack.SetTile(new Vector3Int(x, y, 0), t["deep_earth"]);
            for (int x = 214; x <= 216; x++)
                for (int y = 8; y <= 2 + HighY; y++)
                    caveBack.SetTile(new Vector3Int(x, y, 0), t["deep_earth"]);

            // Organic sloped hill roof (204..205 flat brow y=8 -> 206..207 slope45_up y=9..10 -> 208..213 crest y=10)
            for (int x = 204; x <= 205; x++)
            {
                ground.SetTile(new Vector3Int(x, 7, 0), t[x == 204 ? "wall_left" : "bottom_ceiling"]);
                ground.SetTile(new Vector3Int(x, 8, 0), t[x == 204 ? "top_left_corner" : "top_0"]);
            }
            for (int x = 206; x <= 207; x++)
            {
                int slopeY = 8 + (x - 205);
                ground.SetTile(new Vector3Int(x, 7, 0), t["bottom_ceiling"]);
                for (int y = 8; y < slopeY; y++) ground.SetTile(new Vector3Int(x, y, 0), t["deep_earth"]);
                ground.SetTile(new Vector3Int(x, slopeY, 0), t["slope45_up"]);
            }
            for (int x = 208; x <= 213; x++)
            {
                ground.SetTile(new Vector3Int(x, 7, 0), t[x == 213 ? "wall_right" : "bottom_ceiling"]);
                for (int y = 8; y <= 9; y++) ground.SetTile(new Vector3Int(x, y, 0), t[x == 213 ? "wall_right" : "deep_earth"]);
                string crestKey = x == 213 ? "top_right_corner" : (Mathf.Abs(x) % 3 == 0 ? "top_0" : Mathf.Abs(x) % 3 == 1 ? "top_1" : "top_2");
                ground.SetTile(new Vector3Int(x, 10, 0), t[crestKey]);
                if (x >= 208 && x <= 212 && x != 209 && x != 211 && (x % 2 == 0))
                    foliageBack.SetTile(new Vector3Int(x, 11, 0), t["grass_0"]);
            }

            // Chimney right wall & Permanent Elevated Launch Ledge (217..222, topY = 2 + HighY = 10 -> surface 11.0, NO DROP!)
            for (int x = 217; x <= 222; x++)
                FillColumn(x, 2 + HighY, x == 217 ? "top_left_corner" : x == 222 ? "top_right_corner" : null);
            for (int y = 3; y <= 9; y++) ground.SetTile(new Vector3Int(217, y, 0), t["wall_left"]);
            for (int y = -14; y <= 9; y++) ground.SetTile(new Vector3Int(222, y, 0), t["wall_right"]);
            for (int y = 3; y <= 9; y++) foliageBack.SetTile(new Vector3Int(216, y, 0), t["cliff_root_l"]);
            foliageBack.SetTile(new Vector3Int(216, 10, 0), t["cliff_root_top_l"]);

            for (int x = 177; x <= 200; x++) ground.SetTile(new Vector3Int(x, 14, 0), t["wood_deck"]);
            for (int y = 3; y <= 8; y++) ground.SetTile(new Vector3Int(200, y, 0), t["wood_wall_mid"]);
            for (int y = 9; y <= 13; y++) structBack.SetTile(new Vector3Int(200, y, 0), t["stilt_post"]);
            for (int x = 178; x <= 183; x++) oneWay.SetTile(new Vector3Int(x, 8, 0), t["wood_stair_plank"]);
            for (int x = 184; x <= 199; x++) ground.SetTile(new Vector3Int(x, 8, 0), t["wood_deck"]); // 2F Dry-Kiln Loft
            for (int x = 178; x <= 180; x++) oneWay.SetTile(new Vector3Int(x, 5, 0), t["wood_stair_plank"]);
            for (int x = 181; x <= 183; x++) oneWay.SetTile(new Vector3Int(x, 7, 0), t["wood_stair_plank"]);
            Stage1_1Builder.PaintAbandonedWoodenBridge(structBack, foliageBack, t, 178, 180, 5, 3, groundedBase: true, addVines: false);
            Stage1_1Builder.PaintAbandonedWoodenBridge(structBack, foliageBack, t, 181, 183, 7, 3, groundedBase: true, addVines: false);
            PaintOpenTrussFramework(14, 3, new[] { 178, 185, 192, 199 }, 177, 200);
            PaintWallBack(178, 199, 3, 13, (6, new[] { 188, 195 }), (11, new[] { 181, 188, 193, 197 }));

            // 5. Zona C1 Peat Pit 1 (223..243), Mid-Island (244..258), Peat Pit 2 (259..282) [elevated +HighY]
            for (int x = 223; x <= 243; x++) FillColumn(x, -1 + HighY, null);
            for (int x = 244; x <= 258; x++) FillColumn(x, 2 + HighY, x == 244 ? "top_left_corner" : x == 258 ? "top_right_corner" : null);
            for (int y = -14; y <= 1 + HighY; y++)
            {
                ground.SetTile(new Vector3Int(244, y, 0), t["wall_left"]);
                ground.SetTile(new Vector3Int(258, y, 0), t["wall_right"]);
            }
            for (int y = -1 + HighY; y <= 1 + HighY; y++) foliageBack.SetTile(new Vector3Int(243, y, 0), t["cliff_root_l"]);
            foliageBack.SetTile(new Vector3Int(243, 2 + HighY, 0), t["cliff_root_top_l"]);
            for (int x = 259; x <= 282; x++) FillColumn(x, -1 + HighY, null);

            // 6. Zona C2 Ridge (283..292), Peat Pit 3 Bridge Span (293..322), Stilt Lookout & Tower Plateau (323..369) [elevated +HighY]
            for (int x = 283; x <= 292; x++) FillColumn(x, 2 + HighY, x == 283 ? "top_left_corner" : x == 292 ? "top_right_corner" : null);
            for (int y = -14; y <= 1 + HighY; y++)
            {
                ground.SetTile(new Vector3Int(283, y, 0), t["wall_left"]);
                ground.SetTile(new Vector3Int(292, y, 0), t["wall_right"]);
            }
            for (int y = -1 + HighY; y <= 1 + HighY; y++) foliageBack.SetTile(new Vector3Int(282, y, 0), t["cliff_root_l"]);
            foliageBack.SetTile(new Vector3Int(282, 2 + HighY, 0), t["cliff_root_top_l"]);

            for (int x = 293; x <= 322; x++) FillColumn(x, -1 + HighY, null);
            Stage1_1Builder.PaintAbandonedWoodenBridge(structBack, foliageBack, t, 296, 298, 2 + HighY, 0 + HighY, groundedBase: true, addVines: true);
            Stage1_1Builder.PaintAbandonedWoodenBridge(structBack, foliageBack, t, 304, 306, 3 + HighY, 0 + HighY, groundedBase: true, addVines: true);
            Stage1_1Builder.PaintAbandonedWoodenBridge(structBack, foliageBack, t, 313, 315, 2 + HighY, 0 + HighY, groundedBase: true, addVines: true);

            for (int x = 323; x <= 369; x++) FillColumn(x, 2 + HighY, x == 323 ? "top_left_corner" : x == 369 ? "top_right_corner" : null);
            for (int y = -14; y <= 1 + HighY; y++)
            {
                ground.SetTile(new Vector3Int(323, y, 0), t["wall_left"]);
                ground.SetTile(new Vector3Int(369, y, 0), t["wall_right"]);
            }
            for (int y = -1 + HighY; y <= 1 + HighY; y++) foliageBack.SetTile(new Vector3Int(322, y, 0), t["cliff_root_l"]);
            foliageBack.SetTile(new Vector3Int(322, 2 + HighY, 0), t["cliff_root_top_l"]);

            for (int x = 328; x <= 336; x++) oneWay.SetTile(new Vector3Int(x, 6 + HighY, 0), t["wood_stair_plank"]);
            Stage1_1Builder.PaintAbandonedWoodenBridge(structBack, foliageBack, t, 328, 336, 6 + HighY, 3 + HighY, groundedBase: true, addVines: true);

            // 7. Bangunan 3A: Tall Real-World Open-Lattice Menara Pantau Api (x = 343..363, height y = 3..39 + HighY)
            foreach (int px in new[] { 345, 353, 361 })
            {
                structBack.SetTile(new Vector3Int(px, 3 + HighY, 0), t["stilt_post_base"]);
                for (int y = 4 + HighY; y <= 32 + HighY; y++) structBack.SetTile(new Vector3Int(px, y, 0), t["stilt_post"]);
            }

            // Helper for OneWay switchback landings + timber under-beams
            void PaintTowerDeck(int xStart, int xEnd, int y)
            {
                for (int x = xStart; x <= xEnd; x++)
                {
                    oneWay.SetTile(new Vector3Int(x, y, 0), t["wood_stair_plank"]);
                    structBack.SetTile(new Vector3Int(x, y - 1, 0), t["deck_under_beam"]);
                }
            }

            void PaintTowerStep(int xStart, int xEnd, int y)
            {
                for (int x = xStart; x <= xEnd; x++)
                {
                    oneWay.SetTile(new Vector3Int(x, y, 0), t["wood_stair_plank"]);
                    structBack.SetTile(new Vector3Int(x, y - 1, 0), t["deck_under_beam"]);
                }
            }

            // 6 Switchback Tiers (each vertical step <= 3.0 tiles -> 100% climbable without Double Jump)
            PaintTowerStep(347, 349, 5 + HighY);
            PaintTowerDeck(351, 360, 7 + HighY);
            PaintTowerStep(357, 359, 10 + HighY);
            PaintTowerDeck(346, 355, 12 + HighY);
            PaintTowerStep(347, 349, 15 + HighY);
            PaintTowerDeck(351, 360, 17 + HighY);
            PaintTowerStep(357, 359, 20 + HighY);
            PaintTowerDeck(346, 355, 22 + HighY);
            PaintTowerStep(347, 349, 25 + HighY);
            PaintTowerDeck(351, 360, 27 + HighY);
            PaintTowerStep(357, 359, 30 + HighY);

            // Summit Observation Cab (Pos Pantau Puncak: open 4-tile stairwell hatch at x=356..359 above Step 6)
            for (int x = 343; x <= 363; x++)
            {
                if (x >= 356 && x <= 359) continue;
                oneWay.SetTile(new Vector3Int(x, 32 + HighY, 0), t["wood_stair_plank"]);
                if ((x >= 345 && x <= 355) || (x >= 360 && x <= 361))
                    structBack.SetTile(new Vector3Int(x, 31 + HighY, 0), t["deck_under_beam"]);
            }
            structBack.SetTile(new Vector3Int(344, 31 + HighY, 0), t["stilt_brace_l"]);
            structBack.SetTile(new Vector3Int(362, 31 + HighY, 0), t["stilt_brace_r"]);

            // Panoramic Lookout Cabin backdrop (pure structBack — left/right balcony exits 100% open!)
            foreach (int px in new[] { 346, 360 })
            {
                for (int y = 33 + HighY; y <= 37 + HighY; y++) structBack.SetTile(new Vector3Int(px, y, 0), t["stilt_post"]);
            }
            for (int x = 347; x <= 359; x++)
            {
                for (int y = 33 + HighY; y <= 37 + HighY; y++)
                {
                    bool isPanoramicWindow = (y == 35 + HighY || y == 36 + HighY) && x >= 348 && x <= 358;
                    wallBack.SetTile(new Vector3Int(x, y, 0), t[isPanoramicWindow ? "house_bg_window" : "house_bg_wall"]);
                }
            }
            for (int x = 344; x <= 363; x++) ground.SetTile(new Vector3Int(x, 38 + HighY, 0), t["wood_deck"]); // Overhanging Summit Roof
            for (int x = 345; x <= 362; x++) structBack.SetTile(new Vector3Int(x, 37 + HighY, 0), t["deck_under_beam"]);

            // 8. Summit Descent onto Giant Log Barricade -> Double-Jump Leap over Peat Fire Moat (370..380) -> Pre-Climax Rest (381..391)
            for (int x = 370; x <= 380; x++) FillColumn(x, -1 + HighY, null);

            for (int x = 381; x <= 446; x++) FillColumn(x, 2 + HighY, x == 381 ? "top_left_corner" : null);
            for (int x = 447; x <= 454; x++) FillColumn(x, 2 + HighY, null);
            for (int y = -14; y <= 1 + HighY; y++) ground.SetTile(new Vector3Int(381, y, 0), t["wall_left"]);
            for (int y = -1 + HighY; y <= 1 + HighY; y++) foliageBack.SetTile(new Vector3Int(380, y, 0), t["cliff_root_l"]);
            foliageBack.SetTile(new Vector3Int(380, 2 + HighY, 0), t["cliff_root_top_l"]);

            // 9. Bangunan 3B: Benteng Gerbang Kamp Akhir (x = 392..431, roof y = 14 + HighY, doorways 392 & 431)
            for (int x = 392; x <= 431; x++) ground.SetTile(new Vector3Int(x, 14 + HighY, 0), t["wood_deck"]);
            for (int y = 6 + HighY; y <= 13 + HighY; y++)
            {
                ground.SetTile(new Vector3Int(392, y, 0), t["wood_wall_mid"]);
            }
            for (int x = 414; x <= 428; x++) oneWay.SetTile(new Vector3Int(x, 6 + HighY, 0), t["wood_stair_plank"]);
            for (int x = 411; x <= 412; x++) oneWay.SetTile(new Vector3Int(x, 4 + HighY, 0), t["wood_stair_plank"]);
            Stage1_1Builder.PaintAbandonedWoodenBridge(structBack, foliageBack, t, 411, 412, 4 + HighY, 3 + HighY, groundedBase: true, addVines: false);
            Stage1_1Builder.PaintAbandonedWoodenBridge(structBack, foliageBack, t, 414, 428, 6 + HighY, 3 + HighY, groundedBase: true, addVines: true);
            PaintOpenTrussFramework(14 + HighY, 3 + HighY, new[] { 393, 398, 406, 414, 422, 431 }, 392, 431);
            PaintWallBack(393, 430, 3 + HighY, 13 + HighY,
                (6 + HighY, new[] { 397, 405, 421 }),
                (9 + HighY, new[] { 418, 422, 426 }),
                (10 + HighY, new[] { 397, 405 }));
        }

        private static void PlaceStage2BuildingDecor(Dictionary<string, Sprite> sprites, int groundLayer)
        {
            var parent = new GameObject("Stage2_BuildingDecor");

            var groundProps = new (string key, Vector3 pos, bool flip)[]
            {
                ("prop_stump", new Vector3(11.0f, 1.94f, 0f), false),
                ("warehouse_lumber_rack", new Vector3(64.0f, 1.94f, 0f), false),
                ("warehouse_lumber_rack", new Vector3(73.5f, 1.94f, 0f), true),
                ("prop_timber_pile", new Vector3(81.5f, 1.94f, 0f), false),
                ("warehouse_lumber_rack", new Vector3(181.0f, 2.94f, 0f), false),
                ("warehouse_lumber_rack", new Vector3(191.5f, 2.94f, 0f), true),
                ("prop_fallen_log", new Vector3(201.5f, 2.94f, 0f), false),
                ("prop_stump", new Vector3(209.5f, 10.94f, 0f), true),
                ("warehouse_lumber_rack", new Vector3(425.5f, 2.94f + HighYf, 0f), true),
            };
            for (int i = 0; i < groundProps.Length; i++)
            {
                var (key, pos, flip) = groundProps[i];
                var go = new GameObject($"{key}_{i}");
                go.transform.SetParent(parent.transform, false);
                go.transform.position = pos;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprites[key];
                sr.flipX = flip;
                sr.sortingOrder = -2;
            }

            void AddRoofTrussSpan(int xStart, int xEnd, float y)
            {
                for (float x = xStart; x <= xEnd; x += 4f)
                {
                    var roof = new GameObject($"RoofTruss_{x:F0}");
                    roof.transform.SetParent(parent.transform, false);
                    roof.transform.position = new Vector3(x, y, 0f);
                    var sr = roof.AddComponent<SpriteRenderer>();
                    sr.sprite = sprites["warehouse_corrugated_truss"];
                    sr.color = new Color(0.90f, 0.78f, 0.72f, 1f);
                    sr.sortingOrder = 1;
                }
            }

            AddRoofTrussSpan(60, 76, 12.0f);
            AddRoofTrussSpan(128, 152, 15.0f);
            AddRoofTrussSpan(179, 199, 14.0f);
            AddRoofTrussSpan(346, 362, 38.0f + HighYf);
            AddRoofTrussSpan(394, 430, 14.0f + HighYf);

            // Kompleks Tungku Arang & Runtuhan Atap Ambruk (Seksi 1-3)
            void AddBuildingPiece(string goName, string spriteKey, Vector3 pos, int order, bool flip = false)
            {
                var go = new GameObject(goName);
                go.transform.SetParent(parent.transform, false);
                go.transform.position = pos;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprites[spriteKey];
                sr.flipX = flip;
                sr.sortingOrder = order;
            }
            AddBuildingPiece("Kiln_Dome_Seksi1", "charcoal_kiln_dome", new Vector3(141.0f, 2.94f, 0f), -5);
            AddBuildingPiece("Collapsed_Roof_L", "collapsed_roof_ruin", new Vector3(155.9f, 13.0f, 0f), -2, false);
            AddBuildingPiece("Collapsed_Roof_R", "collapsed_roof_ruin", new Vector3(174.2f, 12.1f, 0f), -2, true);
            AddBuildingPiece("Kiln_Chimney_Stack", "kiln_chimney_stack", new Vector3(193.0f, 14.8f, 0f), -2);

            // Real-world Open-Lattice X-Bracing + Diagonal Switchback Stair Stringers + Balcony Guardrails
            var towerDecor = new GameObject("Menara_Pantau_Structure");
            towerDecor.transform.SetParent(parent.transform, false);
            for (int tier = 0; tier < 6; tier++)
            {
                float tierY = 3.0f + HighYf + tier * 5.0f;
                foreach (float bx in new[] { 349.5f, 357.5f })
                {
                    var brace = new GameObject($"Tower_XBrace_{tier}_{bx:F1}");
                    brace.transform.SetParent(towerDecor.transform, false);
                    brace.transform.position = new Vector3(bx, tierY, 0f);
                    var bsr = brace.AddComponent<SpriteRenderer>();
                    bsr.sprite = sprites["tower_xbrace"];
                    bsr.color = new Color(0.88f, 0.76f, 0.70f, 1f);
                    bsr.sortingOrder = -4;
                }

                bool reverse = (tier % 2 == 1);
                var stair = new GameObject($"Tower_StairFlight_{tier}");
                stair.transform.SetParent(towerDecor.transform, false);
                stair.transform.position = new Vector3(reverse ? 356.0f : 350.0f, tierY, 0f);
                var ssr = stair.AddComponent<SpriteRenderer>();
                ssr.sprite = sprites["tower_stair_flight"];
                ssr.flipX = reverse;
                ssr.color = new Color(0.94f, 0.82f, 0.74f, 1f);
                ssr.sortingOrder = -2;
            }

            foreach (float rx in new[] { 344.5f, 361.5f })
            {
                var rail = new GameObject($"Tower_BalconyRail_{rx:F1}");
                rail.transform.SetParent(towerDecor.transform, false);
                rail.transform.position = new Vector3(rx, 32.875f + HighYf, 0f);
                var rsr = rail.AddComponent<SpriteRenderer>();
                rsr.sprite = sprites["tower_railing"];
                rsr.color = new Color(0.92f, 0.80f, 0.72f, 1f);
                rsr.sortingOrder = 2;
            }

            // Massive impassable stacked-log ground barricade forcing upward climb through the lookout tower
            var barricade = new GameObject("Giant_Log_Barricade") { layer = groundLayer };
            barricade.transform.position = new Vector3(366.0f, 2.94f + HighYf, 0f);
            var barSr = barricade.AddComponent<SpriteRenderer>();
            barSr.sprite = sprites["giant_log_barricade"];
            barSr.color = new Color(0.90f, 0.78f, 0.70f, 1f);
            barSr.sortingOrder = 2;
            var barCol = barricade.AddComponent<BoxCollider2D>();
            barCol.offset = new Vector2(0f, 5.45f);
            barCol.size = new Vector2(7.6f, 10.9f);
        }

        private static void PlaceHornbillCage(Vector3 pos, int enemyLayer, Dictionary<string, Sprite> protoSprites)
        {
            var cageGo = new GameObject("Hornbill_Cage") { layer = enemyLayer };
            cageGo.transform.position = pos;
            var sr = cageGo.AddComponent<SpriteRenderer>();
            sr.sprite = Stage1_1Builder.LoadSprite(ArtRoot + "/Environment/hornbill_cage.png");
            sr.sortingOrder = 3;
            var col = cageGo.AddComponent<BoxCollider2D>();
            col.offset = new Vector2(0f, 1.75f);
            col.size = new Vector2(2.6f, 3.2f);

            // Hang birdcage from the watchtower summit roof beam (y = 38.05 + HighYf)
            if (protoSprites != null && protoSprites.TryGetValue("proto_rafter_chain", out var chainSpr) && chainSpr != null)
            {
                float topY = 38.05f + HighYf;
                float cageTopY = pos.y + 3.45f;
                float chainH = Mathf.Max(0.4f, topY - cageTopY);
                var chainGo = new GameObject("HangerChain");
                chainGo.transform.SetParent(cageGo.transform, false);
                chainGo.transform.localPosition = new Vector3(0f, (cageTopY + topY) * 0.5f - pos.y, 0f);
                var chainSr = chainGo.AddComponent<SpriteRenderer>();
                chainSr.sprite = chainSpr;
                chainSr.drawMode = SpriteDrawMode.Tiled;
                chainSr.size = new Vector2(0.40f, chainH);
                chainSr.sortingOrder = 2;
            }

            var birdGo = new GameObject("Borneo_Hornbill");
            birdGo.transform.SetParent(cageGo.transform, false);
            birdGo.transform.localPosition = new Vector3(0f, 1.35f, 0f);
            var birdSr = birdGo.AddComponent<SpriteRenderer>();
            birdSr.sprite = Stage1_1Builder.LoadSprite(ArtRoot + "/Environment/borneo_hornbill.png");
            birdSr.sortingOrder = 5;
            birdGo.SetActive(false);

            var cage = cageGo.AddComponent<AnimalCage>();
            var so = new SerializedObject(cage);
            so.FindProperty("skillReward").enumValueIndex = (int)AnimalCage.SkillReward.HornbillDoubleJump;
            so.FindProperty("closedSprite").objectReferenceValue = sr.sprite;
            so.FindProperty("openSprite").objectReferenceValue = Stage1_1Builder.LoadSprite(ArtRoot + "/Environment/hornbill_cage_open.png");
            so.FindProperty("pythonVisual").objectReferenceValue = birdGo;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static BurningBranch PlaceBurningRafterGrapple(string name, Vector3 worldPos, int grabLayer,
            Dictionary<string, Sprite> protoSprites, Sprite emberGlowSprite, float roofY = 14.0f, bool alwaysBurning = true)
        {
            var node = new GameObject(name) { layer = grabLayer };
            node.transform.position = worldPos;

            var sr = node.AddComponent<SpriteRenderer>();
            sr.sprite = protoSprites["proto_rafter_tie"];
            sr.color = new Color(1f, 0.72f, 0.52f, 1f);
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
                csr.color = new Color(1f, 0.72f, 0.52f, 1f);
                csr.sortingOrder = -4;
            }

            var glowGo = new GameObject("EmberGlow");
            glowGo.transform.SetParent(node.transform, false);
            var gSr = glowGo.AddComponent<SpriteRenderer>();
            gSr.sprite = emberGlowSprite;
            gSr.sortingOrder = 5;

            var bb = node.AddComponent<BurningBranch>();
            var so = new SerializedObject(bb);
            so.FindProperty("maxHoldDuration").floatValue = 1.5f;
            so.FindProperty("alwaysBurning").boolValue = alwaysBurning;
            so.FindProperty("emberGlowRenderer").objectReferenceValue = gSr;
            so.ApplyModifiedPropertiesWithoutUndo();
            return bb;
        }

        internal static void PlaceBurningBranchTree(string name, Vector3 pos, Sprite treeSprite, int grabLayer,
            Vector3[] branchOffsets, Sprite emberGlowSprite, bool flipX)
        {
            var tree = new GameObject(name);
            tree.transform.position = pos;

            var sr = tree.AddComponent<SpriteRenderer>();
            sr.sprite = treeSprite;
            sr.sortingOrder = -4;
            sr.flipX = flipX;
            sr.color = Color.white;

            for (int i = 0; i < branchOffsets.Length; i++)
            {
                Vector3 off = branchOffsets[i];
                if (flipX) off.x = -off.x;

                var branch = new GameObject($"BurningBranch_{i}") { layer = grabLayer };
                branch.transform.SetParent(tree.transform, false);
                branch.transform.localPosition = off;
                var cc = branch.AddComponent<CircleCollider2D>();
                cc.isTrigger = true;
                cc.radius = 0.72f;

                var glowGo = new GameObject("EmberGlow");
                glowGo.transform.SetParent(branch.transform, false);
                var gSr = glowGo.AddComponent<SpriteRenderer>();
                gSr.sprite = emberGlowSprite;
                gSr.sortingOrder = 5;

                var bb = branch.AddComponent<BurningBranch>();
                var so = new SerializedObject(bb);
                so.FindProperty("maxHoldDuration").floatValue = 1.5f;
                so.FindProperty("emberGlowRenderer").objectReferenceValue = gSr;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        internal static void PlacePeatFireCluster(string name, int xStart, int xEnd, float y, Sprite[] fireFrames)
        {
            if (fireFrames == null || fireFrames.Length == 0) return;

            var parent = new GameObject(name);
            parent.transform.position = new Vector3(xStart, y, 0f);
            for (int x = xStart; x <= xEnd; x++)
            {
                var fire = new GameObject($"PeatFire_{x}") { layer = 0 };
                fire.transform.SetParent(parent.transform, false);
                fire.transform.position = new Vector3(x + 0.5f, y, 0f);
                var sr = fire.AddComponent<SpriteRenderer>();
                sr.sprite = fireFrames[Mathf.Abs(x) % fireFrames.Length];
                sr.flipX = (x % 2 == 0);
                sr.sortingOrder = 3;

                var box = fire.AddComponent<BoxCollider2D>();
                box.isTrigger = true;
                box.offset = new Vector2(0f, 0.42f);
                box.size = new Vector2(0.95f, 0.80f);

                var hz = fire.AddComponent<Hazard>();
                var soHz = new SerializedObject(hz);
                soHz.FindProperty("knockbackForce").floatValue = 12f;
                soHz.FindProperty("inflictBurn").boolValue = true;
                soHz.FindProperty("allowPogo").boolValue = false;
                soHz.FindProperty("enableFireFlicker").boolValue = true;
                var framesProp = soHz.FindProperty("fireAnimFrames");
                framesProp.arraySize = fireFrames.Length;
                for (int f = 0; f < fireFrames.Length; f++)
                {
                    framesProp.GetArrayElementAtIndex(f).objectReferenceValue = fireFrames[f];
                }
                soHz.FindProperty("fireAnimFps").floatValue = 10f;
                soHz.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static GameObject BuildStage2FireProjectilePrefab()
        {
            Stage1_1Builder.EnsureDir("Assets/Project/Prefabs/Enemies");
            const string path = "Assets/Project/Prefabs/Enemies/Fire_Projectile_Stage2.prefab";

            var go = new GameObject("Fire_Projectile_Stage2") { layer = LayerMask.NameToLayer("Enemy") };
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Stage1_1Builder.LoadSprite(ArtRoot + "/Characters/Enemies/fire_projectile.png");
            sr.sortingOrder = 14;

            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.42f;

            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 1.6f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            go.AddComponent<FireProjectile>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static AnimatorController BuildTorchLoggerController(Sprite[] frames)
        {
            const string animDir = ArtRoot + "/Animations/Stage2_Mobs";
            Stage1_1Builder.EnsureDir(animDir);

            var idleClip = Stage1_1Builder.MakeSpriteClip(animDir, "torch_logger_Idle.anim", frames, new[] { 0, 1 }, 4f, true);
            var walkClip = Stage1_1Builder.MakeSpriteClip(animDir, "torch_logger_Walk.anim", frames, new[] { 2, 3, 4, 5 }, 8f, true);
            var windClip = Stage1_1Builder.MakeSpriteClip(animDir, "torch_logger_Windup.anim", frames, new[] { 6, 7 }, 5f, false);
            var throwClip = Stage1_1Builder.MakeSpriteClip(animDir, "torch_logger_Throw.anim", frames, new[] { 8, 9 }, 9f, false);
            var hurtClip = Stage1_1Builder.MakeSpriteClip(animDir, "torch_logger_Hurt.anim", frames, new[] { 10 }, 6f, false);
            var koFallClip = Stage1_1Builder.MakeSpriteClip(animDir, "torch_logger_KOFall.anim", frames, new[] { 11 }, 8f, false);
            var koLoopClip = Stage1_1Builder.MakeSpriteClip(animDir, "torch_logger_KOLoop.anim", frames, new[] { 12, 13 }, 5f, true);

            string ctrlPath = $"{animDir}/TorchLogger.controller";
            if (File.Exists(ctrlPath)) AssetDatabase.DeleteAsset(ctrlPath);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("IsWindingUp", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsDefeated", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Throw", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Hurt", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Defeat", AnimatorControllerParameterType.Trigger);

            var sm = ctrl.layers[0].stateMachine;
            var sIdle = sm.AddState("Idle"); sIdle.motion = idleClip; sm.defaultState = sIdle;
            var sWalk = sm.AddState("Walk"); sWalk.motion = walkClip;
            var sWind = sm.AddState("Windup"); sWind.motion = windClip;
            var sThrow = sm.AddState("Throw"); sThrow.motion = throwClip;
            var sHurt = sm.AddState("Hurt"); sHurt.motion = hurtClip;
            var sKOFall = sm.AddState("KO_Fall"); sKOFall.motion = koFallClip;
            var sKOLoop = sm.AddState("KO_Unconscious"); sKOLoop.motion = koLoopClip;

            Stage1_1Builder.SnapTransition(sIdle.AddTransition(sWalk)).AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
            Stage1_1Builder.SnapTransition(sWalk.AddTransition(sIdle)).AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

            var anyWind = Stage1_1Builder.SnapTransition(sm.AddAnyStateTransition(sWind));
            anyWind.canTransitionToSelf = false;
            anyWind.AddCondition(AnimatorConditionMode.If, 0f, "IsWindingUp");
            anyWind.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDefeated");
            Stage1_1Builder.SnapTransition(sWind.AddTransition(sIdle)).AddCondition(AnimatorConditionMode.IfNot, 0f, "IsWindingUp");

            var anyThrow = Stage1_1Builder.SnapTransition(sm.AddAnyStateTransition(sThrow));
            anyThrow.canTransitionToSelf = true;
            anyThrow.AddCondition(AnimatorConditionMode.If, 0f, "Throw");
            anyThrow.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDefeated");
            var throwExit = sThrow.AddTransition(sIdle);
            throwExit.hasExitTime = true; throwExit.exitTime = 1f; throwExit.duration = 0f;

            var anyHurt = Stage1_1Builder.SnapTransition(sm.AddAnyStateTransition(sHurt));
            anyHurt.canTransitionToSelf = true;
            anyHurt.AddCondition(AnimatorConditionMode.If, 0f, "Hurt");
            anyHurt.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDefeated");
            var hurtExit = sHurt.AddTransition(sIdle);
            hurtExit.hasExitTime = true; hurtExit.exitTime = 1f; hurtExit.duration = 0f;

            var anyKO = Stage1_1Builder.SnapTransition(sm.AddAnyStateTransition(sKOFall));
            anyKO.canTransitionToSelf = false;
            anyKO.AddCondition(AnimatorConditionMode.If, 0f, "Defeat");
            var koExit = sKOFall.AddTransition(sKOLoop);
            koExit.hasExitTime = true; koExit.exitTime = 1f; koExit.duration = 0f;

            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            return ctrl;
        }

        private static AnimatorController BuildChainsawLoggerController(Sprite[] frames)
        {
            const string animDir = ArtRoot + "/Animations/Stage2_Mobs";
            Stage1_1Builder.EnsureDir(animDir);

            var idleClip = Stage1_1Builder.MakeSpriteClip(animDir, "chainsaw_logger_Idle.anim", frames, new[] { 0, 1 }, 4f, true);
            var walkClip = Stage1_1Builder.MakeSpriteClip(animDir, "chainsaw_logger_Walk.anim", frames, new[] { 2, 3, 4, 5 }, 7f, true);
            var revClip = Stage1_1Builder.MakeSpriteClip(animDir, "chainsaw_logger_RevUp.anim", frames, new[] { 6, 7 }, 10f, true);
            var rushClip = Stage1_1Builder.MakeSpriteClip(animDir, "chainsaw_logger_Rush.anim", frames, new[] { 8, 9 }, 12f, true);
            var stallClip = Stage1_1Builder.MakeSpriteClip(animDir, "chainsaw_logger_Stall.anim", frames, new[] { 10, 11 }, 4f, true);
            var hurtClip = Stage1_1Builder.MakeSpriteClip(animDir, "chainsaw_logger_Hurt.anim", frames, new[] { 12 }, 6f, false);
            var koFallClip = Stage1_1Builder.MakeSpriteClip(animDir, "chainsaw_logger_KOFall.anim", frames, new[] { 13 }, 8f, false);
            var koLoopClip = Stage1_1Builder.MakeSpriteClip(animDir, "chainsaw_logger_KOLoop.anim", frames, new[] { 14, 15 }, 5f, true);

            string ctrlPath = $"{animDir}/ChainsawLogger.controller";
            if (File.Exists(ctrlPath)) AssetDatabase.DeleteAsset(ctrlPath);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("IsRevving", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsRushing", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsStalled", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsDefeated", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Hurt", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Defeat", AnimatorControllerParameterType.Trigger);

            var sm = ctrl.layers[0].stateMachine;
            var sIdle = sm.AddState("Idle"); sIdle.motion = idleClip; sm.defaultState = sIdle;
            var sWalk = sm.AddState("Walk"); sWalk.motion = walkClip;
            var sRev = sm.AddState("RevUp"); sRev.motion = revClip;
            var sRush = sm.AddState("Rush"); sRush.motion = rushClip;
            var sStall = sm.AddState("Stall"); sStall.motion = stallClip;
            var sHurt = sm.AddState("Hurt"); sHurt.motion = hurtClip;
            var sKOFall = sm.AddState("KO_Fall"); sKOFall.motion = koFallClip;
            var sKOLoop = sm.AddState("KO_Unconscious"); sKOLoop.motion = koLoopClip;

            Stage1_1Builder.SnapTransition(sIdle.AddTransition(sWalk)).AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
            Stage1_1Builder.SnapTransition(sWalk.AddTransition(sIdle)).AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

            var anyRev = Stage1_1Builder.SnapTransition(sm.AddAnyStateTransition(sRev));
            anyRev.canTransitionToSelf = false;
            anyRev.AddCondition(AnimatorConditionMode.If, 0f, "IsRevving");
            anyRev.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDefeated");
            Stage1_1Builder.SnapTransition(sRev.AddTransition(sIdle)).AddCondition(AnimatorConditionMode.IfNot, 0f, "IsRevving");

            var anyRush = Stage1_1Builder.SnapTransition(sm.AddAnyStateTransition(sRush));
            anyRush.canTransitionToSelf = false;
            anyRush.AddCondition(AnimatorConditionMode.If, 0f, "IsRushing");
            anyRush.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDefeated");
            Stage1_1Builder.SnapTransition(sRush.AddTransition(sIdle)).AddCondition(AnimatorConditionMode.IfNot, 0f, "IsRushing");

            var anyStall = Stage1_1Builder.SnapTransition(sm.AddAnyStateTransition(sStall));
            anyStall.canTransitionToSelf = false;
            anyStall.AddCondition(AnimatorConditionMode.If, 0f, "IsStalled");
            anyStall.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDefeated");
            Stage1_1Builder.SnapTransition(sStall.AddTransition(sIdle)).AddCondition(AnimatorConditionMode.IfNot, 0f, "IsStalled");

            var anyHurt = Stage1_1Builder.SnapTransition(sm.AddAnyStateTransition(sHurt));
            anyHurt.canTransitionToSelf = true;
            anyHurt.AddCondition(AnimatorConditionMode.If, 0f, "Hurt");
            anyHurt.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDefeated");
            var hurtExit = sHurt.AddTransition(sIdle);
            hurtExit.hasExitTime = true; hurtExit.exitTime = 1f; hurtExit.duration = 0f;

            var anyKO = Stage1_1Builder.SnapTransition(sm.AddAnyStateTransition(sKOFall));
            anyKO.canTransitionToSelf = false;
            anyKO.AddCondition(AnimatorConditionMode.If, 0f, "Defeat");
            var koExit = sKOFall.AddTransition(sKOLoop);
            koExit.hasExitTime = true; koExit.exitTime = 1f; koExit.duration = 0f;

            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            return ctrl;
        }

        private static GameObject PlaceTorchLogger(string name, Vector3 pos, int enemyLayer, Transform player, GameObject firePrefab,
            float patrolRange, Sprite idleSprite, AnimatorController controller)
        {
            var go = new GameObject(name) { layer = enemyLayer };
            go.transform.position = pos;

            var visualGo = new GameObject("Visual") { layer = enemyLayer };
            visualGo.transform.SetParent(go.transform, false);
            var sr = visualGo.AddComponent<SpriteRenderer>();
            sr.sprite = idleSprite != null ? idleSprite : Stage1_1Builder.LoadSprite(ArtRoot + "/Characters/Enemies/torch_logger.png");
            sr.sortingOrder = 6;
            if (controller != null)
            {
                var anim = visualGo.AddComponent<Animator>();
                anim.runtimeAnimatorController = controller;
            }

            var box = go.AddComponent<BoxCollider2D>();
            box.offset = new Vector2(0f, 1.6f);
            box.size = new Vector2(1.3f, 3.2f);

            var ai = go.AddComponent<TorchLogger>();
            var so = new SerializedObject(ai);
            so.FindProperty("patrolRange").floatValue = patrolRange;
            so.FindProperty("playerTorso").objectReferenceValue = player;
            if (firePrefab != null) so.FindProperty("fireProjectilePrefab").objectReferenceValue = firePrefab;
            so.ApplyModifiedPropertiesWithoutUndo();
            return go;
        }

        private static GameObject PlaceChainsawLogger(string name, Vector3 pos, int enemyLayer, Transform player,
            float patrolRange, Sprite idleSprite, AnimatorController controller)
        {
            var go = new GameObject(name) { layer = enemyLayer };
            go.transform.position = pos;

            var visualGo = new GameObject("Visual") { layer = enemyLayer };
            visualGo.transform.SetParent(go.transform, false);
            var sr = visualGo.AddComponent<SpriteRenderer>();
            sr.sprite = idleSprite != null ? idleSprite : Stage1_1Builder.LoadSprite(ArtRoot + "/Characters/Enemies/chainsaw_logger.png");
            sr.sortingOrder = 6;
            if (controller != null)
            {
                var anim = visualGo.AddComponent<Animator>();
                anim.runtimeAnimatorController = controller;
            }

            var box = go.AddComponent<BoxCollider2D>();
            box.offset = new Vector2(0f, 1.65f);
            box.size = new Vector2(1.5f, 3.3f);

            var ai = go.AddComponent<ChainsawLogger>();
            var so = new SerializedObject(ai);
            so.FindProperty("patrolRange").floatValue = patrolRange;
            so.FindProperty("playerTorso").objectReferenceValue = player;
            so.ApplyModifiedPropertiesWithoutUndo();
            return go;
        }

        public static void CaptureStage1_2Previews()
        {
            var cam = Camera.main;
            if (cam == null) return;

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

            void RenderAt(Vector3 pos, string fileName, float orthoSize = 8.4375f)
            {
                cam.orthographicSize = orthoSize;
                cam.transform.position = pos;
                cam.Render();
                var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(outDir, fileName), tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }

            RenderAt(new Vector3(24.0f, 5.5f, -10f), "unity_stage2_zonaA.png");
            RenderAt(new Vector3(67.0f, 6.5f, -10f), "unity_stage2_building1.png");
            RenderAt(new Vector3(123.5f, 5.5f, -10f), "unity_stage2_kiln_entry.png");
            RenderAt(new Vector3(163.0f, 9.5f, -10f), "unity_stage2_building2.png", 15.5f);
            RenderAt(new Vector3(141.0f, 7.5f, -10f), "unity_stage2_kiln_seksi1.png");
            RenderAt(new Vector3(164.0f, 7.5f, -10f), "unity_stage2_kiln_seksi2.png");
            RenderAt(new Vector3(234.0f, 5.5f, -10f), "unity_stage2_zonaC_trees.png");
            RenderAt(new Vector3(362.0f, 21.0f, -10f), "unity_stage2_tower_full.png", 21.0f);
            RenderAt(new Vector3(358.0f, 9.5f, -10f), "unity_stage2_tower_base.png");
            RenderAt(new Vector3(354.0f, 21.5f, -10f), "unity_stage2_tower_mid.png");
            RenderAt(new Vector3(360.0f, 34.5f, -10f), "unity_stage2_tower_summit.png");
            RenderAt(new Vector3(418.0f, 8.5f, -10f), "unity_stage2_building3b.png", 10.5f);

            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            cam.transform.position = origPos;
            cam.orthographicSize = origSize;
            if (ppc != null) ppc.enabled = ppcWasEnabled;
        }
    }
}
