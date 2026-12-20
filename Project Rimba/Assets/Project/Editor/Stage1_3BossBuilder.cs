using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using ProjectRimba.Enemy;
using ProjectRimba.Systems;

namespace ProjectRimba.Editor
{
    public static class Stage1_3BossBuilder
    {
        private const string ArtRoot = Stage1_1Builder.ArtRoot;
        private const string ScenePath = "Assets/Project/Scenes/Stage_1_3_Boss.unity";

        private static readonly (string name, int rootX, int topY)[] PitExitCliffRoots =
        {
            ("CliffRoot_O1_Intro", 25, 2),
            ("CliffRoot_O1_Pogo", 44, 4),
            ("CliffRoot_O2_Chasm", 66, 2),
            ("CliffRoot_O3_Tree1", 98, 2),
            ("CliffRoot_O4_Canyon", 132, 2),
            ("CliffRoot_O5_Climb", 164, 7),
            ("CliffRoot_O6_Giant", 196, 2),
            ("CliffRoot_O7_Sawmill", 268, 2),
            ("CliffRoot_O8_TripleL", 283, 2),
            ("CliffRoot_O9_TripleR", 296, 2),
            ("CliffRoot_O10_Launch", 344, 9),
            ("CliffRoot_O11_Bastion", 371, 5),
            ("CliffRoot_Firebreak", 388, 2),
        };

        [MenuItem("Project Rimba/Build Stage 1-3 (Fire Chase & Boss)")]
        public static void BuildStage1_3()
        {
            Stage1_1Builder.EnsureDir(Stage1_2Builder.Stage2TilesDir);
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Characters/Hero/orangutan_idle.png", new Vector2(0.5f, 0.5f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Characters/Boss/arsonist_boss.png", new Vector2(0.5f, 0f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Characters/Enemies/fire_projectile.png", new Vector2(0.5f, 0.5f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Backgrounds/bg_stage3_plate.png", new Vector2(0.5f, 0.5f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Environment/borneo_tall_tree_abyss_charred.png", new Vector2(0.5f, 0f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Environment/borneo_giant_canopy_tree_abyss_charred.png", new Vector2(0.5f, 0f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Environment/stilt_hut_charred.png", new Vector2(0.5f, 0f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Environment/checkpoint_totem.png", new Vector2(0.5f, 0f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Environment/checkpoint_flame.png", new Vector2(0.5f, 0.5f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Environment/breakable_door.png", new Vector2(0.5f, 0.5f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Environment/peat_fire.png", new Vector2(0.5f, 0f));
            Stage1_1Builder.ConfigureSingleSprite(ArtRoot + "/Environment/burning_branch_glow.png", new Vector2(0.5f, 0.5f));

            Stage1_1Builder.ConfigureUiAssets();
            Stage1_1Builder.RebuildHudCanvasPrefab();

            var whSprites = Stage1_1Builder.LoadBatch2HibitSprites();
            var protoSprites = Stage1_1Builder.BuildWarehouseProtoSprites();
            foreach (var kv in whSprites) protoSprites[kv.Key] = kv.Value;

            var heroFrames = Stage1_1Builder.SliceHeroAnimSheet(ArtRoot + "/Characters/Hero/orangutan_anim_sheet.png");
            var heroController = Stage1_1Builder.BuildHeroAnimatorController(heroFrames);
            var bossFrames = SliceBossAnimSheet112(ArtRoot + "/Characters/Boss/arsonist_boss_anim.png", 18);
            var bossCtrl = BuildArsonistBossController(bossFrames);

            var sprites = Stage1_1Builder.SliceAndConfigureGrid16(ArtRoot + "/Tiles/rimba_tileset_16x16_ash.png", Stage1_1Builder.TileCoords, 4, true);
            var foliageSprites = Stage1_1Builder.SliceAndConfigureGrid16(ArtRoot + "/Tiles/rimba_foliage_16x16_ash.png", Stage1_1Builder.FoliageCoords, 3, true);
            foreach (var kv in foliageSprites) sprites[kv.Key] = kv.Value;
            Stage1_1Builder.CreateTileAssets(sprites, Stage1_2Builder.Stage2TilesDir);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var tiles = Stage1_1Builder.LoadTileAssets(sprites.Keys, Stage1_2Builder.Stage2TilesDir);

            int groundLayer = LayerMask.NameToLayer("Ground");
            int playerLayer = LayerMask.NameToLayer("PlayerBody");
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            int grabLayer = LayerMask.NameToLayer("Grabbable");

            // --- Grid & Tilemaps (Karhutla Inferno Unlit URP 2D Path) ---
            var gridGo = new GameObject("Stage_Grid");
            var grid = gridGo.AddComponent<Grid>();
            grid.cellSize = Vector3.one;

            var wallBackGo = Stage1_1Builder.CreateTilemapLayer("Building_Wall_Tilemap", gridGo.transform, 0, -6);
            var wallBackTm = wallBackGo.GetComponent<Tilemap>();
            wallBackTm.color = new Color(0.64f, 0.54f, 0.52f, 1f);
            var structBackGo = Stage1_1Builder.CreateTilemapLayer("Structure_Back_Tilemap", gridGo.transform, 0, -3);
            var structBackTm = structBackGo.GetComponent<Tilemap>();
            structBackTm.color = new Color(0.90f, 0.80f, 0.76f, 1f);
            var foliageBackGo = Stage1_1Builder.CreateTilemapLayer("Foliage_Back_Tilemap", gridGo.transform, 0, -1);
            foliageBackGo.transform.localPosition = new Vector3(0f, -0.0625f, 0f);
            var foliageBackTm = foliageBackGo.GetComponent<Tilemap>();

            var groundGo = Stage1_1Builder.CreateTilemapLayer("Ground_Tilemap", gridGo.transform, groundLayer, 0);
            var groundTm = groundGo.GetComponent<Tilemap>();
            var groundRb = groundGo.AddComponent<Rigidbody2D>();
            groundRb.bodyType = RigidbodyType2D.Static;
            var groundTc = groundGo.AddComponent<TilemapCollider2D>();
            groundTc.compositeOperation = Collider2D.CompositeOperation.Merge;
            var groundCc = groundGo.AddComponent<CompositeCollider2D>();
            groundCc.geometryType = CompositeCollider2D.GeometryType.Polygons;

            var oneWayGo = Stage1_1Builder.CreateTilemapLayer("OneWay_Tilemap", gridGo.transform, groundLayer, -1);
            var oneWayTm = oneWayGo.GetComponent<Tilemap>();
            oneWayTm.color = new Color(0.95f, 0.86f, 0.82f, 1f);
            var oneWayRb = oneWayGo.AddComponent<Rigidbody2D>();
            oneWayRb.bodyType = RigidbodyType2D.Static;
            var oneWayTc = oneWayGo.AddComponent<TilemapCollider2D>();
            oneWayTc.compositeOperation = Collider2D.CompositeOperation.Merge;
            var oneWayCc = oneWayGo.AddComponent<CompositeCollider2D>();
            oneWayCc.usedByEffector = true;
            var pe = oneWayGo.AddComponent<PlatformEffector2D>();
            pe.useOneWay = true;
            pe.surfaceArc = 160f;

            PaintStage3Geometry(groundTm, oneWayTm, structBackTm, wallBackTm, foliageBackTm, tiles);
            foreach (var tm in new[] { groundTm, oneWayTm, structBackTm, wallBackTm, foliageBackTm })
            {
                tm.CompressBounds();
                tm.RefreshAllTiles();
                EditorUtility.SetDirty(tm);
            }
            Stage1_1Builder.SyncTilemapCollider(groundTc, groundCc, useEffector: false);
            Stage1_1Builder.SyncTilemapCollider(oneWayTc, oneWayCc, useEffector: true);
            EditorSceneManager.MarkSceneDirty(scene);

            // --- Camera + Warm Karhutla Background ---
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.position = new Vector3(15f, 5f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 8.4375f;
            cam.backgroundColor = new Color(0.145f, 0.068f, 0.075f, 1f);
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>();

            var ppc = camGo.AddComponent<PixelPerfectCamera>();
            ppc.assetsPPU = 16;
            ppc.refResolutionX = 480;
            ppc.refResolutionY = 270;
            ppc.gridSnapping = PixelPerfectCamera.GridSnapping.UpscaleRenderTexture;

            var camFollow = camGo.AddComponent<CameraFollow2D>();
            camFollow.SetBounds(15f, 433f, 3.5f, 22f);

            var bgSprite = Stage1_1Builder.LoadSprite(ArtRoot + "/Backgrounds/bg_stage3_plate.png");
            for (int i = -1; i <= 1; i++)
            {
                var bgTile = new GameObject($"BG_Plate_{i + 1}");
                bgTile.transform.SetParent(camGo.transform, false);
                bgTile.transform.localPosition = new Vector3(i * 30f, 0f, 12f);
                var sr = bgTile.AddComponent<SpriteRenderer>();
                sr.sprite = bgSprite;
                sr.color = Color.white;
                sr.sortingOrder = -20;
            }

            // --- Player (starts with Python Grapple + Hornbill Double Jump unlocked!) ---
            var heroGo = Stage1_1Builder.BuildPlayer(playerLayer, groundLayer, enemyLayer, grabLayer, heroFrames[0], heroController,
                startWithPythonUnlocked: true, startWithHornbillUnlocked: true);
            heroGo.transform.position = new Vector3(4.5f, 3.2f, 0f);
            camFollow.SetTarget(heroGo.transform);

            // --- Charred BurningBranch Trees across the 4-Act Escape Obby ---
            var tallTreeAbyssSprite = Stage1_1Builder.LoadSprite(ArtRoot + "/Environment/borneo_tall_tree_abyss_charred.png");
            var giantTreeAbyssSprite = Stage1_1Builder.LoadSprite(ArtRoot + "/Environment/borneo_giant_canopy_tree_abyss_charred.png");
            var emberGlowSprite = Stage1_1Builder.LoadSprite(ArtRoot + "/Environment/burning_branch_glow.png");

            Stage1_2Builder.PlaceBurningBranchTree("Tree_Burn_O1", new Vector3(92.5f, -12.1f, 0f), tallTreeAbyssSprite, grabLayer,
                new Vector3[] { new Vector3(-2.65f, 21.305f, 0f) }, emberGlowSprite, flipX: false);
            Stage1_2Builder.PlaceBurningBranchTree("Tree_Burn_O2", new Vector3(117.0f, -12.1f, 0f), tallTreeAbyssSprite, grabLayer,
                new Vector3[] { new Vector3(-2.65f, 21.305f, 0f) }, emberGlowSprite, flipX: false);
            Stage1_2Builder.PlaceBurningBranchTree("Tree_Burn_O3", new Vector3(126.5f, -12.1f, 0f), tallTreeAbyssSprite, grabLayer,
                new Vector3[] { new Vector3(-2.65f, 21.305f, 0f) }, emberGlowSprite, flipX: false);
            Stage1_2Builder.PlaceBurningBranchTree("Tree_Burn_O4_Giant", new Vector3(186.0f, -9.1f, 0f), giantTreeAbyssSprite, grabLayer,
                new Vector3[] { new Vector3(-4.372f, 20.183f, 0f), new Vector3(1.275f, 21.367f, 0f), new Vector3(4.434f, 20.308f, 0f) },
                emberGlowSprite, flipX: false);
            Stage1_2Builder.PlaceBurningBranchTree("Tree_Burn_O5", new Vector3(291.5f, -12.1f, 0f), tallTreeAbyssSprite, grabLayer,
                new Vector3[] { new Vector3(-2.65f, 21.305f, 0f) }, emberGlowSprite, flipX: false);
            Stage1_2Builder.PlaceBurningBranchTree("Tree_Burn_O6", new Vector3(361.0f, -6.1f, 0f), tallTreeAbyssSprite, grabLayer,
                new Vector3[] { new Vector3(-2.65f, 21.305f, 0f) }, emberGlowSprite, flipX: false);
            Stage1_2Builder.PlaceBurningBranchTree("Tree_Burn_O7", new Vector3(367.5f, -6.1f, 0f), tallTreeAbyssSprite, grabLayer,
                new Vector3[] { new Vector3(-2.65f, 21.305f, 0f) }, emberGlowSprite, flipX: false);

            // --- Climbable Cliff Roots on all pit exit walls ---
            foreach (var (rootName, rootX, topY) in PitExitCliffRoots)
            {
                Stage1_1Builder.PlaceClimbableCliffRoots(
                    rootName,
                    new Vector2(rootX + 0.55f, (topY + 1) * 0.5f),
                    new Vector2(1.1f, topY + 2.7f),
                    1);
            }

            // --- Doors, Track Buzzsaws, Crumbling Platforms, Thorns, Peat Fires, Rafters & Huts ---
            var doorSprite = Stage1_1Builder.LoadSprite(ArtRoot + "/Environment/breakable_door.png");
            Stage1_1Builder.PlaceBreakableBarrier("Breakable_Door_O1", new Vector3(30.5f, 4.5f, 0f), doorSprite,
                enemyLayer, groundLayer, maxHp: 50f, breakOnDash: true, new Vector2(1.3f, 3.0f), new Vector2(0.85f, 3.0f));
            Stage1_1Builder.PlaceBreakableBarrier("Breakable_Door_O2", new Vector3(71.5f, 4.5f, 0f), doorSprite,
                enemyLayer, groundLayer, maxHp: 50f, breakOnDash: true, new Vector2(1.3f, 3.0f), new Vector2(0.85f, 3.0f));
            Stage1_1Builder.PlaceBreakableBarrier("Breakable_Door_O3", new Vector3(209.5f, 4.5f, 0f), doorSprite,
                enemyLayer, groundLayer, maxHp: 50f, breakOnDash: true, new Vector2(1.3f, 3.0f), new Vector2(0.85f, 3.0f));
            Stage1_1Builder.PlaceBreakableBarrier("Breakable_Door_O4", new Vector3(241.5f, 4.5f, 0f), doorSprite,
                enemyLayer, groundLayer, maxHp: 50f, breakOnDash: true, new Vector2(1.3f, 3.0f), new Vector2(0.85f, 3.0f));
            Stage1_1Builder.PlaceBreakableBarrier("Breakable_Door_O5", new Vector3(302.5f, 4.5f, 0f), doorSprite,
                enemyLayer, groundLayer, maxHp: 50f, breakOnDash: true, new Vector2(1.3f, 3.0f), new Vector2(0.85f, 3.0f));

            var hutSprite = Stage1_1Builder.LoadSprite(ArtRoot + "/Environment/stilt_hut_charred.png");
            Stage1_1Builder.PlaceStiltHut("StiltHut_O1", new Vector3(79.0f, 2.92f, 0f), hutSprite, groundLayer, flipX: false, scale: 1.0f, roofOffsetY: 5.82f, roofWidth: 8.6f);

            Sprite thornA = sprites["sawit_thorns"];
            Sprite thornB = sprites["sawit_thorns_b"];
            Stage1_1Builder.PlaceThornCluster("Thorns_O1_Pogo", 36, 44, 1f, thornA, thornB);

            Sprite plankSprite = tiles["wood_stair_plank"].sprite;
            Stage1_1Builder.PlaceCrumblingPlatform("Crumble_O1", new Vector3(62.5f, 4.79f, 0f), 3, plankSprite, groundLayer);
            Stage1_1Builder.PlaceCrumblingPlatform("Crumble_O2", new Vector3(145.5f, 4.79f, 0f), 3, plankSprite, groundLayer);
            Stage1_1Builder.PlaceCrumblingPlatform("Crumble_O3", new Vector3(152.5f, 6.79f, 0f), 3, plankSprite, groundLayer);
            Stage1_1Builder.PlaceCrumblingPlatform("Crumble_O4", new Vector3(159.5f, 8.79f, 0f), 3, plankSprite, groundLayer);
            Stage1_1Builder.PlaceCrumblingPlatform("Crumble_O5", new Vector3(250.5f, 3.79f, 0f), 3, plankSprite, groundLayer);
            Stage1_1Builder.PlaceCrumblingPlatform("Crumble_O6", new Vector3(262.5f, 3.79f, 0f), 3, plankSprite, groundLayer);
            Stage1_1Builder.PlaceCrumblingPlatform("Crumble_O7", new Vector3(329.5f, 10.79f, 0f), 3, plankSprite, groundLayer);
            Stage1_1Builder.PlaceCrumblingPlatform("Crumble_O8", new Vector3(341.0f, 10.79f, 0f), 3, plankSprite, groundLayer);

            Stage1_1Builder.PlaceTrackBuzzsaw("TrackBuzzsaw_O1", new Vector3(219.0f, 3.3f, 0f), new Vector2(-4.0f, 0f), new Vector2(4.0f, 0f), 6.5f, protoSprites);
            Stage1_1Builder.PlaceTrackBuzzsaw("TrackBuzzsaw_O2", new Vector3(232.0f, 3.3f, 0f), new Vector2(-4.0f, 0f), new Vector2(4.0f, 0f), 7.0f, protoSprites);
            Stage1_1Builder.PlaceTrackBuzzsaw("TrackBuzzsaw_O3", new Vector3(287.0f, 3.3f, 0f), new Vector2(-2.5f, 0f), new Vector2(2.5f, 0f), 5.8f, protoSprites);

            Stage1_2Builder.PlaceBurningRafterGrapple("BurningRafter_O1", new Vector3(226.5f, 10.6f, 0f), grabLayer, protoSprites, emberGlowSprite, roofY: 14.0f);
            Stage1_2Builder.PlaceBurningRafterGrapple("BurningRafter_O2", new Vector3(256.5f, 9.6f, 0f), grabLayer, protoSprites, emberGlowSprite, roofY: 14.0f);
            Stage1_2Builder.PlaceBurningRafterGrapple("BurningRafter_O3", new Vector3(317.5f, 12.8f, 0f), grabLayer, protoSprites, emberGlowSprite, roofY: 14.0f);

            var peatFireFrames = Stage1_1Builder.SliceHorizontalAnimStrip(ArtRoot + "/FX/peat_fire_anim.png", 4, new Vector2(0.5f, 0f), "peat_fire_");
            var wildfireWallFrames = Stage1_1Builder.SliceHorizontalAnimStrip(ArtRoot + "/FX/wildfire_wall_anim.png", 4, new Vector2(0.5f, 0f), "wildfire_wall_");
            var flamethrowerJetFrames = Stage1_1Builder.SliceHorizontalAnimStrip(ArtRoot + "/FX/flamethrower_jet_anim.png", 4, new Vector2(0.01042f, 0.96324f), "flamethrower_jet_");

            Stage1_2Builder.PlacePeatFireCluster("PeatFire_O1_Intro", 17, 25, 0f, peatFireFrames);
            Stage1_2Builder.PlacePeatFireCluster("PeatFire_O2_Chasm", 59, 66, 0f, peatFireFrames);
            Stage1_2Builder.PlacePeatFireCluster("PeatFire_O3_Tree1", 87, 98, 0f, peatFireFrames);
            Stage1_2Builder.PlacePeatFireCluster("PeatFire_O4_Canyon", 109, 132, 0f, peatFireFrames);
            Stage1_2Builder.PlacePeatFireCluster("PeatFire_O5_Climb", 141, 164, 0f, peatFireFrames);
            Stage1_2Builder.PlacePeatFireCluster("PeatFire_O6_Giant", 176, 196, 0f, peatFireFrames);
            Stage1_2Builder.PlacePeatFireCluster("PeatFire_O7_SawmillGap", 245, 268, 0f, peatFireFrames);
            Stage1_2Builder.PlacePeatFireCluster("PeatFire_O8_TripleL", 278, 283, 0f, peatFireFrames);
            Stage1_2Builder.PlacePeatFireCluster("PeatFire_O9_TripleR", 291, 296, 0f, peatFireFrames);
            Stage1_2Builder.PlacePeatFireCluster("PeatFire_O10_Scaffold", 309, 344, 0f, peatFireFrames);
            Stage1_2Builder.PlacePeatFireCluster("PeatFire_O11_Finale", 355, 371, 0f, peatFireFrames);

            // --- Resource Crates (Zero Checkpoints inside Obby!) ---
            Stage1_1Builder.PlaceBreakableCrate("Crate_O1_Act1", new Vector3(102.5f, 2.94f, 0f), protoSprites["prop_logger_crate"], enemyLayer, adrenaline: 45f, heal: true);
            Stage1_1Builder.PlaceBreakableCrate("Crate_O2_Act2", new Vector3(200.5f, 2.94f, 0f), protoSprites["prop_logger_crate"], enemyLayer, adrenaline: 50f, heal: true);
            Stage1_1Builder.PlaceBreakableCrate("Crate_O3_Act3", new Vector3(273.0f, 2.94f, 0f), protoSprites["prop_logger_crate"], enemyLayer, adrenaline: 50f, heal: true);

            // --- Pre-Boss Sanctuary (Only Checkpoint in Stage 1-3!) ---
            Stage1_1Builder.PlaceCheckpointTotem("Checkpoint_Boss_Gate", new Vector3(392.0f, 2.94f, 0f), protoSprites);
            Stage1_1Builder.PlaceBreakableCrate("Crate_PreBoss_1", new Vector3(395.0f, 2.94f, 0f), protoSprites["prop_logger_crate"], enemyLayer, adrenaline: 60f, heal: true);
            Stage1_1Builder.PlaceBreakableCrate("Crate_PreBoss_2", new Vector3(396.5f, 2.94f, 0f), protoSprites["prop_logger_crate"], enemyLayer, adrenaline: 60f, heal: true);

            // --- Advancing Wildfire Wall (2-Hit KO = 3 HP damage per touch) ---
            PlaceFireChaseWall(heroGo.transform, wildfireWallFrames);

            // --- Building & Scaffolds Visual Decor ---
            PlaceStage3Decor(protoSprites);

            // --- Boss Arena: Si Pembakar Hutan (Mandor Kaleng Api, x = 399..448) ---
            var entryGate = new GameObject("BossArena_EntryGate") { layer = groundLayer };
            entryGate.transform.position = new Vector3(399.5f, 6.0f, 0f);
            var gateCol = entryGate.AddComponent<BoxCollider2D>();
            gateCol.size = new Vector2(1.2f, 8.0f);
            for (int gy = -2; gy <= 2; gy += 2)
            {
                var vis = new GameObject($"GateBar_{gy}");
                vis.transform.SetParent(entryGate.transform, false);
                vis.transform.localPosition = new Vector3(0f, gy, 0f);
                var gsr = vis.AddComponent<SpriteRenderer>();
                gsr.sprite = doorSprite;
                gsr.color = new Color(0.85f, 0.55f, 0.35f, 1f);
                gsr.sortingOrder = 5;
            }
            entryGate.SetActive(false);

            var branchLeft = Stage1_2Builder.PlaceBurningRafterGrapple("Boss_Rafter_Left", new Vector3(409.5f, 9.8f, 0f), grabLayer, protoSprites, emberGlowSprite, roofY: 14.0f, alwaysBurning: false);
            var branchMid = Stage1_2Builder.PlaceBurningRafterGrapple("Boss_Rafter_Mid", new Vector3(422.5f, 10.4f, 0f), grabLayer, protoSprites, emberGlowSprite, roofY: 14.0f, alwaysBurning: false);
            var branchRight = Stage1_2Builder.PlaceBurningRafterGrapple("Boss_Rafter_Right", new Vector3(435.5f, 9.8f, 0f), grabLayer, protoSprites, emberGlowSprite, roofY: 14.0f, alwaysBurning: false);

            var aerosolPrefab = BuildAerosolBombPrefab();

            var goalGo = new GameObject("Goal_Zone");
            goalGo.transform.position = new Vector3(446.0f, 4.5f, 0f);
            var goalCol = goalGo.AddComponent<BoxCollider2D>();
            goalCol.isTrigger = true;
            goalCol.size = new Vector2(3f, 5f);
            goalCol.enabled = false; // Cleared via Boss victory!
            var goalZone = goalGo.AddComponent<GoalZone>();

            Stage1_1Builder.WireHudAndFlow(heroGo, goalZone, nextSceneName: "MainMenu", nextButtonLabel: "KEMBALI KE LOBBY");
            Stage1_1Builder.PlaceMapBoundaries(0.0f, 448.0f, groundLayer);

            var flow = Object.FindAnyObjectByType<StageFlowManager>();
            var (bossHudRoot, bossHpFill, bossNameText) = BuildBossHudPanel();

            var bossGo = new GameObject("Mandor_Kaleng_Api") { layer = enemyLayer };
            bossGo.transform.position = new Vector3(432.0f, 3.0f, 0f);
            var bossVis = new GameObject("Visual") { layer = enemyLayer };
            bossVis.transform.SetParent(bossGo.transform, false);
            var bossSr = bossVis.AddComponent<SpriteRenderer>();
            bossSr.sprite = bossFrames != null && bossFrames.Length > 0 ? bossFrames[0] : Stage1_1Builder.LoadSprite(ArtRoot + "/Characters/Boss/arsonist_boss.png");
            bossSr.sortingOrder = 7;
            var bossAnim = bossVis.AddComponent<Animator>();
            bossAnim.runtimeAnimatorController = bossCtrl;

            var bossCol = bossGo.AddComponent<BoxCollider2D>();
            bossCol.offset = new Vector2(0f, 2.5f);
            bossCol.size = new Vector2(2.2f, 5.0f);

            var boss = bossGo.AddComponent<ArsonistBoss>();
            var soBoss = new SerializedObject(boss);
            soBoss.FindProperty("maxHp").floatValue = 780f;
            soBoss.FindProperty("activateAtX").floatValue = 402.5f;
            soBoss.FindProperty("arenaMinX").floatValue = 401.5f;
            soBoss.FindProperty("arenaMaxX").floatValue = 444.5f;
            soBoss.FindProperty("playerTransform").objectReferenceValue = heroGo.transform;
            soBoss.FindProperty("entryGate").objectReferenceValue = entryGate;
            var branchesProp = soBoss.FindProperty("arenaBranches");
            branchesProp.arraySize = 3;
            branchesProp.GetArrayElementAtIndex(0).objectReferenceValue = branchLeft;
            branchesProp.GetArrayElementAtIndex(1).objectReferenceValue = branchMid;
            branchesProp.GetArrayElementAtIndex(2).objectReferenceValue = branchRight;
            soBoss.FindProperty("aerosolBombPrefab").objectReferenceValue = aerosolPrefab;
            soBoss.FindProperty("firePoolSprite").objectReferenceValue = peatFireFrames.Length > 0 ? peatFireFrames[0] : null;
            soBoss.FindProperty("jetGlowSprite").objectReferenceValue = emberGlowSprite;
            var poolFramesProp = soBoss.FindProperty("firePoolAnimFrames");
            poolFramesProp.arraySize = peatFireFrames.Length;
            for (int i = 0; i < peatFireFrames.Length; i++)
            {
                poolFramesProp.GetArrayElementAtIndex(i).objectReferenceValue = peatFireFrames[i];
            }
            var jetFramesProp = soBoss.FindProperty("jetAnimFrames");
            jetFramesProp.arraySize = flamethrowerJetFrames.Length;
            for (int i = 0; i < flamethrowerJetFrames.Length; i++)
            {
                jetFramesProp.GetArrayElementAtIndex(i).objectReferenceValue = flamethrowerJetFrames[i];
            }
            if (bossHudRoot != null) soBoss.FindProperty("bossHudRoot").objectReferenceValue = bossHudRoot;
            if (bossHpFill != null) soBoss.FindProperty("bossHpFillImage").objectReferenceValue = bossHpFill;
            if (bossNameText != null) soBoss.FindProperty("bossNameText").objectReferenceValue = bossNameText;
            if (flow != null) soBoss.FindProperty("stageFlow").objectReferenceValue = flow;
            soBoss.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
            Stage1_1Builder.AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Stage1_3BossBuilder] Built and saved Stage_1_3_Boss.unity (FireChaseWall obby + Firebreak + Mandor Kaleng Api Boss Arena) successfully.");
        }

        private static GameObject BuildAerosolBombPrefab()
        {
            Stage1_1Builder.EnsureDir("Assets/Project/Prefabs/Enemies");
            const string path = "Assets/Project/Prefabs/Enemies/Aerosol_Bomb_Boss.prefab";

            var go = new GameObject("Aerosol_Bomb_Boss") { layer = LayerMask.NameToLayer("Enemy") };
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Stage1_1Builder.LoadSprite(ArtRoot + "/Characters/Enemies/fire_projectile.png");
            sr.color = new Color(1f, 0.85f, 0.55f, 1f);
            sr.sortingOrder = 14;

            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.48f;

            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 1.5f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            go.AddComponent<AerosolBombProjectile>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static void PlaceFireChaseWall(Transform player, Sprite[] wildfireWallFrames)
        {
            var wall = new GameObject("Fire_Chase_Wall");
            wall.transform.position = new Vector3(-10.5f, 3.0f, 0f);

            var box = wall.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.offset = new Vector2(-1.5f, 8.0f);
            box.size = new Vector2(8.0f, 32.0f);

            float[] colXs = { 1.6f, -1.8f, -5.2f };
            float[] scales = { 3.1f, 3.4f, 3.7f };
            for (int col = 0; col < colXs.Length; col++)
            {
                var flame = new GameObject($"WallFlame_{col}");
                flame.transform.SetParent(wall.transform, false);
                flame.transform.localPosition = new Vector3(colXs[col], -1.6f, 0f);
                flame.transform.localScale = new Vector3(2.3f + col * 0.25f, scales[col], 1f);
                var sr = flame.AddComponent<SpriteRenderer>();
                sr.sprite = wildfireWallFrames[col % wildfireWallFrames.Length];
                sr.sortingOrder = 15 - col;
                sr.color = col == 0 ? Color.white : new Color(0.92f, 0.72f, 0.62f, 0.96f);
            }

            var chase = wall.AddComponent<FireChaseWall>();
            var so = new SerializedObject(chase);
            so.FindProperty("playerTransform").objectReferenceValue = player;
            so.FindProperty("activateAtPlayerX").floatValue = 8.0f;
            so.FindProperty("stopAtX").floatValue = 382.0f;
            so.FindProperty("baseSpeed").floatValue = 7.2f;
            so.FindProperty("minSpeed").floatValue = 6.0f;
            so.FindProperty("catchUpSpeed").floatValue = 10.5f;
            so.FindProperty("wallDamage").floatValue = 3f;
            var animProp = so.FindProperty("wallAnimFrames");
            animProp.arraySize = wildfireWallFrames.Length;
            for (int f = 0; f < wildfireWallFrames.Length; f++)
            {
                animProp.GetArrayElementAtIndex(f).objectReferenceValue = wildfireWallFrames[f];
            }
            so.FindProperty("wallAnimFps").floatValue = 10f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static (GameObject root, Image fill, Text title) BuildBossHudPanel()
        {
            var canvas = Object.FindAnyObjectByType<Canvas>();
            if (canvas == null) return (null, null, null);

            Font fontBold = Stage1_1Builder.LoadPixelFont(ArtRoot + "/UI/Fonts/Silkscreen-Bold.ttf");
            Sprite frameSpr = Stage1_1Builder.LoadSprite(ArtRoot + "/UI/ui_bar_frame.png");
            Sprite fillSpr = Stage1_1Builder.LoadSprite(ArtRoot + "/UI/ui_bar_fill_trail.png");

            var panel = new GameObject("Boss_HP_Panel");
            panel.transform.SetParent(canvas.transform, false);
            var rt = panel.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -20f);
            rt.sizeDelta = new Vector2(620f, 68f);

            var titleGo = new GameObject("Boss_Name");
            titleGo.transform.SetParent(panel.transform, false);
            var titleRt = titleGo.AddComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.5f, 1f);
            titleRt.anchorMax = new Vector2(0.5f, 1f);
            titleRt.pivot = new Vector2(0.5f, 1f);
            titleRt.anchoredPosition = new Vector2(0f, 0f);
            titleRt.sizeDelta = new Vector2(600f, 28f);
            var titleTxt = titleGo.AddComponent<Text>();
            titleTxt.font = fontBold;
            titleTxt.fontSize = 18;
            titleTxt.alignment = TextAnchor.MiddleCenter;
            titleTxt.text = "MANDOR KALENG API";
            titleTxt.color = new Color(1f, 0.847f, 0.459f, 1f);
            var sh = titleGo.AddComponent<Shadow>();
            sh.effectColor = new Color(0.161f, 0.110f, 0.102f, 0.95f);
            sh.effectDistance = new Vector2(2f, -2f);

            var barFrame = new GameObject("Boss_Bar_Frame");
            barFrame.transform.SetParent(panel.transform, false);
            var frameRt = barFrame.AddComponent<RectTransform>();
            frameRt.anchorMin = new Vector2(0.5f, 0f);
            frameRt.anchorMax = new Vector2(0.5f, 0f);
            frameRt.pivot = new Vector2(0.5f, 0f);
            frameRt.anchoredPosition = new Vector2(0f, 4f);
            frameRt.sizeDelta = new Vector2(600f, 32f);
            var frameImg = barFrame.AddComponent<Image>();
            frameImg.sprite = frameSpr;
            frameImg.type = Image.Type.Sliced;
            frameImg.raycastTarget = false;

            var fillGo = new GameObject("Boss_HP_Fill");
            fillGo.transform.SetParent(barFrame.transform, false);
            var fillRt = fillGo.AddComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = new Vector2(8f, 6f);
            fillRt.offsetMax = new Vector2(-8f, -6f);
            var fillImg = fillGo.AddComponent<Image>();
            fillImg.sprite = fillSpr;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillAmount = 1f;
            fillImg.color = new Color(0.90f, 0.30f, 0.22f, 1f);
            fillImg.raycastTarget = false;

            panel.SetActive(false);
            return (panel, fillImg, titleTxt);
        }

        private static void PaintStage3Geometry(Tilemap ground, Tilemap oneWay, Tilemap structBack, Tilemap wallBack, Tilemap foliageBack, Dictionary<string, Tile> t)
        {
            void FillColumn(int x, int topY, string edgeTile = null, bool decorate = true)
            {
                for (int y = -14; y < topY; y++) ground.SetTile(new Vector3Int(x, y, 0), t["deep_earth"]);
                string topKey = edgeTile ?? ((Mathf.Abs(x) % 3) switch { 0 => "top_0", 1 => "top_1", _ => "top_2" });
                ground.SetTile(new Vector3Int(x, topY, 0), t[topKey]);
                if (decorate && edgeTile == null)
                {
                    int h = Mathf.Abs(x * 17 + topY * 31) % 10;
                    if (h == 0) foliageBack.SetTile(new Vector3Int(x, topY + 1, 0), t["grass_0"]);
                    else if (h == 1) foliageBack.SetTile(new Vector3Int(x, topY + 1, 0), t["moss_bush_0"]);
                }
            }

            void PaintWallRight(int x, int yMin, int yMax)
            {
                for (int y = yMin; y <= yMax; y++) ground.SetTile(new Vector3Int(x, y, 0), t["wall_right"]);
            }

            void PaintWallLeft(int x, int yMin, int yMax)
            {
                for (int y = yMin; y <= yMax; y++) ground.SetTile(new Vector3Int(x, y, 0), t["wall_left"]);
            }

            void PaintRoofAndPosts(int xStart, int xEnd, int roofY, int floorY, int[] postXs)
            {
                for (int x = xStart; x <= xEnd; x++) ground.SetTile(new Vector3Int(x, roofY, 0), t["wood_deck"]);
                for (int x = xStart + 1; x <= xEnd - 1; x++) structBack.SetTile(new Vector3Int(x, roofY - 1, 0), t["deck_under_beam"]);
                foreach (int px in postXs)
                {
                    structBack.SetTile(new Vector3Int(px, floorY, 0), t["stilt_post_base"]);
                    for (int y = floorY + 1; y < roofY; y++) structBack.SetTile(new Vector3Int(px, y, 0), t["stilt_post"]);
                    if (px - 1 >= xStart + 1) structBack.SetTile(new Vector3Int(px - 1, roofY - 1, 0), t["stilt_brace_l"]);
                    if (px + 1 <= xEnd - 1) structBack.SetTile(new Vector3Int(px + 1, roofY - 1, 0), t["stilt_brace_r"]);
                }
            }

            // ACT 1 (-6..108): Inferno Entry, Peat Double-Jump, Door Dash, Sawit Pogo, Ridge, Crumble & Burn Tree
            for (int x = -6; x <= 16; x++) FillColumn(x, 2, x == 16 ? "top_right_corner" : null, x >= 0 && x <= 15);
            PaintWallRight(16, -14, 1);

            for (int x = 17; x <= 25; x++) FillColumn(x, -1, null, false); // PeatFire_O1_Intro

            for (int x = 26; x <= 35; x++) FillColumn(x, 2, x == 26 ? "top_left_corner" : x == 35 ? "top_right_corner" : null, x > 26 && x < 35);
            PaintWallLeft(26, -14, 1);
            PaintWallRight(35, -14, 1);
            for (int x = 29; x <= 32; x++) ground.SetTile(new Vector3Int(x, 6, 0), t["wood_deck"]);
            for (int x = 30; x <= 31; x++) structBack.SetTile(new Vector3Int(x, 5, 0), t["deck_under_beam"]);
            structBack.SetTile(new Vector3Int(29, 3, 0), t["stilt_post_base"]);
            for (int y = 4; y <= 5; y++) structBack.SetTile(new Vector3Int(29, y, 0), t["stilt_post"]);
            structBack.SetTile(new Vector3Int(32, 3, 0), t["stilt_post_base"]);
            for (int y = 4; y <= 5; y++) structBack.SetTile(new Vector3Int(32, y, 0), t["stilt_post"]);

            for (int x = 36; x <= 44; x++) FillColumn(x, 0, null, false); // Thorns_O1_Pogo

            for (int x = 45; x <= 58; x++) FillColumn(x, 4, x == 45 ? "top_left_corner" : x == 58 ? "top_right_corner" : null);
            PaintWallLeft(45, -14, 3);
            PaintWallRight(58, -14, 3);

            for (int x = 59; x <= 66; x++) FillColumn(x, -1, null, false); // Crumble_O1 over fire
            Stage1_1Builder.PaintAbandonedWoodenBridge(structBack, foliageBack, t, 61, 63, 4, 0, groundedBase: true, addVines: true);

            for (int x = 67; x <= 86; x++) FillColumn(x, 2, x == 67 ? "top_left_corner" : x == 86 ? "top_right_corner" : null, x > 72 && x < 85);
            PaintWallLeft(67, -14, 1);
            PaintWallRight(86, -14, 1);
            for (int y = 6; y <= 8; y++) ground.SetTile(new Vector3Int(71, y, 0), t["wood_wall_mid"]);
            PaintRoofAndPosts(69, 73, 9, 3, new[] { 70, 73 });

            for (int x = 87; x <= 98; x++) FillColumn(x, -1, null, false); // Tree_Burn_O1 over fire

            for (int x = 99; x <= 108; x++) FillColumn(x, 2, x == 99 ? "top_left_corner" : x == 108 ? "top_right_corner" : null);
            PaintWallLeft(99, -14, 1);
            PaintWallRight(108, -14, 1);

            // ACT 2 (109..204): Dual BurningBranch Canyon -> 3-Step Crumble Climb -> High Ridge -> Giant Canopy Swing
            for (int x = 109; x <= 132; x++) FillColumn(x, -1, null, false);
            for (int x = 133; x <= 140; x++) FillColumn(x, 2, x == 133 ? "top_left_corner" : x == 140 ? "top_right_corner" : null);
            PaintWallLeft(133, -14, 1);
            PaintWallRight(140, -14, 1);

            for (int x = 141; x <= 164; x++) FillColumn(x, -1, null, false); // 3-step crumble climb
            Stage1_1Builder.PaintAbandonedWoodenBridge(structBack, foliageBack, t, 144, 146, 4, 0, groundedBase: true, addVines: true);
            Stage1_1Builder.PaintAbandonedWoodenBridge(structBack, foliageBack, t, 151, 153, 6, 0, groundedBase: true, addVines: true);
            Stage1_1Builder.PaintAbandonedWoodenBridge(structBack, foliageBack, t, 158, 160, 8, 0, groundedBase: true, addVines: true);
            for (int x = 165; x <= 175; x++) FillColumn(x, 7, x == 165 ? "top_left_corner" : x == 175 ? "top_right_corner" : null);
            PaintWallLeft(165, -14, 6);
            PaintWallRight(175, -14, 6);

            for (int x = 176; x <= 196; x++) FillColumn(x, -1, null, false); // Giant canopy swing
            for (int x = 197; x <= 204; x++) FillColumn(x, 2, x == 197 ? "top_left_corner" : null);
            PaintWallLeft(197, -14, 1);

            // ACT 3 (205..296): Burning Sawmill Corridor -> Collapsed Rafter Chasm -> Triple-Hazard Pit
            for (int x = 205; x <= 244; x++) FillColumn(x, 2, x == 244 ? "top_right_corner" : null, false);
            PaintWallRight(244, -14, 1);
            for (int y = 6; y <= 13; y++)
            {
                ground.SetTile(new Vector3Int(209, y, 0), t["wood_wall_mid"]);
                ground.SetTile(new Vector3Int(241, y, 0), t["wood_wall_mid"]);
            }
            for (int x = 216; x <= 224; x++) oneWay.SetTile(new Vector3Int(x, 7, 0), t["wood_stair_plank"]);
            for (int x = 229; x <= 236; x++) oneWay.SetTile(new Vector3Int(x, 7, 0), t["wood_stair_plank"]);
            Stage1_1Builder.PaintAbandonedWoodenBridge(structBack, foliageBack, t, 216, 224, 7, 3, groundedBase: true, addVines: false);
            Stage1_1Builder.PaintAbandonedWoodenBridge(structBack, foliageBack, t, 229, 236, 7, 3, groundedBase: true, addVines: false);
            PaintRoofAndPosts(208, 243, 14, 3, new[] { 209, 217, 222, 230, 235, 242 });
            for (int x = 210; x <= 240; x++)
            {
                for (int y = 3; y <= 13; y++)
                {
                    bool isWin = y == 10 && (x == 214 || x == 220 || x == 232 || x == 238);
                    wallBack.SetTile(new Vector3Int(x, y, 0), t[isWin ? "house_bg_window" : "house_bg_wall"]);
                }
            }

            for (int x = 245; x <= 268; x++) FillColumn(x, -1, null, false);
            Stage1_1Builder.PaintAbandonedWoodenBridge(structBack, foliageBack, t, 249, 251, 3, 0, groundedBase: true, addVines: true);
            Stage1_1Builder.PaintAbandonedWoodenBridge(structBack, foliageBack, t, 261, 263, 3, 0, groundedBase: true, addVines: true);
            for (int x = 244; x <= 269; x++) structBack.SetTile(new Vector3Int(x, 14, 0), t["wood_deck"]);
            foreach (int px in new[] { 244, 269 })
            {
                structBack.SetTile(new Vector3Int(px, 3, 0), t["stilt_post_base"]);
                for (int y = 4; y <= 13; y++) structBack.SetTile(new Vector3Int(px, y, 0), t["stilt_post"]);
            }
            structBack.SetTile(new Vector3Int(245, 13, 0), t["stilt_brace_r"]);
            structBack.SetTile(new Vector3Int(268, 13, 0), t["stilt_brace_l"]);

            for (int x = 269; x <= 277; x++) FillColumn(x, 2, x == 269 ? "top_left_corner" : x == 277 ? "top_right_corner" : null);
            PaintWallLeft(269, -14, 1);
            PaintWallRight(277, -14, 1);

            for (int x = 278; x <= 283; x++) FillColumn(x, -1, null, false);
            for (int x = 284; x <= 290; x++) FillColumn(x, 2, x == 284 ? "top_left_corner" : x == 290 ? "top_right_corner" : null);
            PaintWallLeft(284, -14, 1);
            PaintWallRight(290, -14, 1);
            for (int x = 291; x <= 296; x++) FillColumn(x, -1, null, false);

            // ACT 4 (297..388): Stepped Scaffolds -> High Catwalk -> Dual-Branch Finale -> Firebreak Bastion -> Firebreak Trench
            for (int x = 297; x <= 308; x++) FillColumn(x, 2, x == 297 ? "top_left_corner" : x == 308 ? "top_right_corner" : null);
            PaintWallLeft(297, -14, 1);
            PaintWallRight(308, -14, 1);
            for (int y = 6; y <= 8; y++) ground.SetTile(new Vector3Int(302, y, 0), t["wood_wall_mid"]);
            PaintRoofAndPosts(300, 304, 9, 3, new[] { 301, 304 });

            for (int x = 309; x <= 344; x++) FillColumn(x, -1, null, false);
            for (int x = 310; x <= 314; x++) oneWay.SetTile(new Vector3Int(x, 5, 0), t["wood_stair_plank"]);
            for (int x = 316; x <= 320; x++) oneWay.SetTile(new Vector3Int(x, 8, 0), t["wood_stair_plank"]);
            for (int x = 322; x <= 325; x++) oneWay.SetTile(new Vector3Int(x, 10, 0), t["wood_stair_plank"]);
            for (int x = 334; x <= 337; x++) oneWay.SetTile(new Vector3Int(x, 10, 0), t["wood_stair_plank"]);

            // Full grounded abandoned logging trestle bridges + crumbling bridges in Act 4
            Stage1_1Builder.PaintAbandonedWoodenBridge(structBack, foliageBack, t, 310, 314, 5, 0, groundedBase: true, addVines: true);
            Stage1_1Builder.PaintAbandonedWoodenBridge(structBack, foliageBack, t, 316, 320, 8, 0, groundedBase: true, addVines: true);
            Stage1_1Builder.PaintAbandonedWoodenBridge(structBack, foliageBack, t, 322, 325, 10, 0, groundedBase: true, addVines: true);
            Stage1_1Builder.PaintAbandonedWoodenBridge(structBack, foliageBack, t, 328, 330, 10, 0, groundedBase: true, addVines: true);
            Stage1_1Builder.PaintAbandonedWoodenBridge(structBack, foliageBack, t, 334, 337, 10, 0, groundedBase: true, addVines: true);
            Stage1_1Builder.PaintAbandonedWoodenBridge(structBack, foliageBack, t, 340, 342, 10, 0, groundedBase: true, addVines: true);

            // Overhead BurningRafter_O3 support rising cleanly from the (316, 320) bridge posts (zero floating sticks)
            for (int x = 316; x <= 320; x++) structBack.SetTile(new Vector3Int(x, 14, 0), t["wood_deck"]);
            foreach (int px in new[] { 316, 320 })
            {
                for (int y = 9; y <= 13; y++) structBack.SetTile(new Vector3Int(px, y, 0), t["stilt_post"]);
            }

            for (int x = 345; x <= 354; x++) FillColumn(x, 9, x == 345 ? "top_left_corner" : x == 354 ? "top_right_corner" : null);
            PaintWallLeft(345, -14, 8);
            PaintWallRight(354, -14, 8);

            for (int x = 355; x <= 371; x++) FillColumn(x, -1, null, false); // Finale swing
            for (int x = 372; x <= 383; x++) FillColumn(x, 5, x == 372 ? "top_left_corner" : x == 383 ? "top_right_corner" : null);
            PaintWallLeft(372, -14, 4);
            PaintWallRight(383, -14, 4);

            for (int x = 384; x <= 388; x++) FillColumn(x, -1, null, false); // Firebreak Trench (no fire)

            // Pre-Boss Sanctuary (389..398) + Boss Arena (399..448) + Exit Runway (449..456)
            for (int x = 389; x <= 456; x++) FillColumn(x, 2, x == 389 ? "top_left_corner" : null, x >= 390 && x <= 398);
            PaintWallLeft(389, -14, 1);

            foreach (var (_, rootX, topY) in PitExitCliffRoots)
            {
                for (int y = -1; y < topY; y++) foliageBack.SetTile(new Vector3Int(rootX, y, 0), t["cliff_root_l"]);
                foliageBack.SetTile(new Vector3Int(rootX, topY, 0), t["cliff_root_top_l"]);
            }

            // Boss Arena Overhead Timber Gantry (y = 14) supporting 3 toggleable grapple rafters
            for (int x = 400; x <= 446; x++) structBack.SetTile(new Vector3Int(x, 14, 0), t["wood_deck"]);
            foreach (int px in new[] { 400, 415, 430, 446 })
            {
                structBack.SetTile(new Vector3Int(px, 3, 0), t["stilt_post_base"]);
                for (int y = 4; y <= 13; y++) structBack.SetTile(new Vector3Int(px, y, 0), t["stilt_post"]);
                if (px - 1 >= 401) structBack.SetTile(new Vector3Int(px - 1, 13, 0), t["stilt_brace_l"]);
                if (px + 1 <= 445) structBack.SetTile(new Vector3Int(px + 1, 13, 0), t["stilt_brace_r"]);
            }
        }

        private static void PlaceStage3Decor(Dictionary<string, Sprite> sprites)
        {
            var parent = new GameObject("Stage3_BuildingDecor");

            void AddRoofTrussSpan(int xStart, int xEnd, float y)
            {
                for (float x = xStart; x <= xEnd; x += 4f)
                {
                    var roof = new GameObject($"RoofTruss_{x:F0}");
                    roof.transform.SetParent(parent.transform, false);
                    roof.transform.position = new Vector3(x, y, 0f);
                    var sr = roof.AddComponent<SpriteRenderer>();
                    sr.sprite = sprites["warehouse_corrugated_truss"];
                    sr.color = new Color(0.90f, 0.76f, 0.70f, 1f);
                    sr.sortingOrder = 1;
                }
            }

            AddRoofTrussSpan(210, 241, 14.0f);

            var props = new (string key, Vector3 pos, bool flip)[]
            {
                ("prop_stump", new Vector3(9.5f, 2.94f, 0f), false),
                ("warehouse_lumber_rack", new Vector3(213.0f, 2.94f, 0f), false),
                ("warehouse_lumber_rack", new Vector3(238.5f, 2.94f, 0f), true),
                ("prop_fallen_log", new Vector3(275.0f, 2.94f, 0f), false),
                ("prop_stump", new Vector3(394.0f, 2.94f, 0f), true),
            };
            for (int i = 0; i < props.Length; i++)
            {
                var (key, pos, flip) = props[i];
                var go = new GameObject($"{key}_{i}");
                go.transform.SetParent(parent.transform, false);
                go.transform.position = pos;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprites[key];
                sr.flipX = flip;
                sr.sortingOrder = -2;
            }
        }

        private static Sprite[] SliceBossAnimSheet112(string assetPath, int frameCount)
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
                    name = $"boss_{i:00}",
                    spriteID = GUID.Generate(),
                    rect = new Rect(i * 112, 0, 112, 112),
                    alignment = SpriteAlignment.Custom,
                    pivot = new Vector2(0.5f, 7.0f / 112f)
                });
            }
            dp.SetSpriteRects(rects.ToArray());
            dp.Apply();
            importer.SaveAndReimport();

            var loaded = new List<Sprite>();
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(assetPath))
            {
                if (obj is Sprite sp) loaded.Add(sp);
            }
            loaded.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return loaded.ToArray();
        }

        private static AnimatorController BuildArsonistBossController(Sprite[] frames)
        {
            const string animDir = ArtRoot + "/Animations/Stage3_Boss";
            Stage1_1Builder.EnsureDir(animDir);

            var idleClip = Stage1_1Builder.MakeSpriteClip(animDir, "boss_Idle.anim", frames, new[] { 0, 1 }, 4f, true);
            var walkClip = Stage1_1Builder.MakeSpriteClip(animDir, "boss_Walk.anim", frames, new[] { 2, 3, 4, 5 }, 7f, true);
            var jetTelClip = Stage1_1Builder.MakeSpriteClip(animDir, "boss_JetTelegraph.anim", frames, new[] { 6 }, 6f, true);
            var jetActClip = Stage1_1Builder.MakeSpriteClip(animDir, "boss_JetActive.anim", frames, new[] { 7 }, 8f, true);
            var bombWindClip = Stage1_1Builder.MakeSpriteClip(animDir, "boss_BombWindup.anim", frames, new[] { 8 }, 6f, true);
            var bombThrowClip = Stage1_1Builder.MakeSpriteClip(animDir, "boss_BombThrow.anim", frames, new[] { 9 }, 6f, false);
            var canopyClip = Stage1_1Builder.MakeSpriteClip(animDir, "boss_CanopySweep.anim", frames, new[] { 10, 11 }, 6f, true);
            var reloadClip = Stage1_1Builder.MakeSpriteClip(animDir, "boss_Reload.anim", frames, new[] { 12, 13 }, 5f, true);
            var staggerClip = Stage1_1Builder.MakeSpriteClip(animDir, "boss_Stagger.anim", frames, new[] { 14 }, 6f, true);
            var hurtClip = Stage1_1Builder.MakeSpriteClip(animDir, "boss_Hurt.anim", frames, new[] { 14 }, 8f, false);
            var koFallClip = Stage1_1Builder.MakeSpriteClip(animDir, "boss_KOFall.anim", frames, new[] { 15 }, 8f, false);
            var koLoopClip = Stage1_1Builder.MakeSpriteClip(animDir, "boss_KOLoop.anim", frames, new[] { 16, 17 }, 4f, true);

            string ctrlPath = $"{animDir}/ArsonistBoss.controller";
            if (File.Exists(ctrlPath)) AssetDatabase.DeleteAsset(ctrlPath);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("IsJetTelegraph", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsJetActive", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsBombWindup", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsCanopySweep", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsReloading", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsStaggered", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsDefeated", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Throw", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Hurt", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Defeat", AnimatorControllerParameterType.Trigger);

            var sm = ctrl.layers[0].stateMachine;
            var sIdle = sm.AddState("Idle"); sIdle.motion = idleClip; sm.defaultState = sIdle;
            var sWalk = sm.AddState("Walk"); sWalk.motion = walkClip;
            var sJetTel = sm.AddState("JetTelegraph"); sJetTel.motion = jetTelClip;
            var sJetAct = sm.AddState("JetActive"); sJetAct.motion = jetActClip;
            var sBombWind = sm.AddState("BombWindup"); sBombWind.motion = bombWindClip;
            var sBombThrow = sm.AddState("BombThrow"); sBombThrow.motion = bombThrowClip;
            var sCanopy = sm.AddState("CanopySweep"); sCanopy.motion = canopyClip;
            var sReload = sm.AddState("Reload"); sReload.motion = reloadClip;
            var sStagger = sm.AddState("Stagger"); sStagger.motion = staggerClip;
            var sHurt = sm.AddState("Hurt"); sHurt.motion = hurtClip;
            var sKOFall = sm.AddState("KO_Fall"); sKOFall.motion = koFallClip;
            var sKOLoop = sm.AddState("KO_Unconscious"); sKOLoop.motion = koLoopClip;

            Stage1_1Builder.SnapTransition(sIdle.AddTransition(sWalk)).AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
            Stage1_1Builder.SnapTransition(sWalk.AddTransition(sIdle)).AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

            void WireBoolState(AnimatorState st, string paramName)
            {
                var any = Stage1_1Builder.SnapTransition(sm.AddAnyStateTransition(st));
                any.canTransitionToSelf = false;
                any.AddCondition(AnimatorConditionMode.If, 0f, paramName);
                any.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDefeated");
                Stage1_1Builder.SnapTransition(st.AddTransition(sIdle)).AddCondition(AnimatorConditionMode.IfNot, 0f, paramName);
            }

            WireBoolState(sJetTel, "IsJetTelegraph");
            WireBoolState(sJetAct, "IsJetActive");
            WireBoolState(sBombWind, "IsBombWindup");
            WireBoolState(sCanopy, "IsCanopySweep");
            WireBoolState(sReload, "IsReloading");
            WireBoolState(sStagger, "IsStaggered");

            var anyThrow = Stage1_1Builder.SnapTransition(sm.AddAnyStateTransition(sBombThrow));
            anyThrow.canTransitionToSelf = true;
            anyThrow.AddCondition(AnimatorConditionMode.If, 0f, "Throw");
            anyThrow.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDefeated");
            var throwExit = sBombThrow.AddTransition(sIdle);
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

        public static void CaptureStage1_3Previews()
        {
            var cam = Camera.main;
            if (cam == null) return;

            var ppc = cam.GetComponent<PixelPerfectCamera>();
            bool ppcWasEnabled = ppc != null && ppc.enabled;
            if (ppc != null) ppc.enabled = false;

            Vector3 origPos = cam.transform.position;
            float origSize = cam.orthographicSize;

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

            RenderAt(new Vector3(6.0f, 6.0f, -10f), "unity_stage3_start.png", 9.5f);
            RenderAt(new Vector3(150.0f, 7.0f, -10f), "unity_stage3_act2_canopy.png", 10.5f);
            RenderAt(new Vector3(226.0f, 7.5f, -10f), "unity_stage3_act3_sawmill.png", 9.5f);
            RenderAt(new Vector3(381.0f, 6.5f, -10f), "unity_stage3_firebreak.png", 9.5f);
            RenderAt(new Vector3(423.0f, 7.5f, -10f), "unity_stage3_boss_arena.png", 10.5f);

            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            cam.transform.position = origPos;
            cam.orthographicSize = origSize;
            if (ppc != null) ppc.enabled = ppcWasEnabled;
        }
    }
}
