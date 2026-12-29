using System.Collections.Generic;
using System.Linq;
using System.Threading;
using FloorPlanViz.Data;
using FloorPlanViz.Geometry;
using FloorPlanViz.Lighting;
using UnityEngine;
using UnityEngine.Rendering;

namespace FloorPlanViz.Model
{
    /// <summary>Turns building geometry into a <see cref="FloorPlanModel"/> hierarchy at 1 unit = 1 metre, one child per level.</summary>
    public sealed class FloorPlanBuilder : MonoBehaviour
    {
        const float LabelLift = 0.5f;
        const float BaseMargin = 0.4f;
        /// <summary>How far the plan's ground floor is above what the model stands on, in metres.</summary>
        public const float BaseThickness = 0.12f;
        const float GroundMargin = 9f;
        const float WalkableMargin = 30f;

        [SerializeField] MaterialPalette palette;
        [SerializeField] RoomLabel labelPrefab;
        [SerializeField] ScannedLibrary scanned;

        /// <summary>How long building may hold up each frame, in seconds.</summary>
        const float FrameShare = 0.005f;

        /// <summary>A model that is being put together.</summary>
        sealed class Site
        {
            public Transform Root;
            public FloorPlanModel Model;
            public readonly List<Mesh> Meshes = new();
        }

        public FloorPlanModel Build(BuildingGeometry geometry, Transform parent)
        {
            var site = new Site();
            foreach (var _ in Assemble(geometry, parent, site)) { }
            return site.Model;
        }

        /// <summary>Builds a model a little in each frame, so nothing on the screen stops meanwhile. Returns null if it is cancelled.</summary>
        public async Awaitable<FloorPlanModel> BuildAsync(BuildingGeometry geometry, Transform parent, CancellationToken cancellation)
        {
            var site = new Site();
            var until = Time.realtimeSinceStartup + FrameShare;
            foreach (var _ in Assemble(geometry, parent, site))
            {
                if (Time.realtimeSinceStartup < until)
                    continue;
                await Awaitable.NextFrameAsync();
                if (cancellation.IsCancellationRequested)
                {
                    if (site.Root != null)
                        Destroy(site.Root.gameObject);
                    site.Meshes.ForEach(Destroy);
                    return null;
                }
                until = Time.realtimeSinceStartup + FrameShare;
            }
            return site.Model;
        }

        /// <summary>Puts a model together, pausing after each piece of the work.</summary>
        IEnumerable<object> Assemble(BuildingGeometry geometry, Transform parent, Site site)
        {
            var root = new GameObject("FloorPlan").transform;
            root.SetParent(parent, false);
            site.Root = root;
            var meshes = site.Meshes;
            var levels = geometry.Levels.OrderBy(l => l.Elevation).ToList();

            var light = root.gameObject.AddComponent<PlanLight>();
            light.Initialize(geometry, levels);
            var doors = root.gameObject.AddComponent<DoorSet>();
            var levelRoots = new List<Transform>();
            var furniture = new List<GameObject>();
            var (interiors, lids, roofs) = (new List<GameObject>(), new List<GameObject>(), new List<GameObject>());
            yield return null;
            foreach (var level in levels)
            {
                var levelRoot = new GameObject(level.Name).transform;
                levelRoot.SetParent(root, false);
                levelRoot.localPosition = Vector3.up * level.Elevation;
                levelRoots.Add(levelRoot);
                foreach (var pause in AddLevel(levelRoot, level, doors, meshes))
                    yield return pause;
                furniture.Add(Group("Furniture", levelRoot));
                foreach (var pause in AddFurniture(furniture[^1], level, meshes))
                    yield return pause;
                interiors.Add(AddInterior(levelRoot, level, level == levels[^1], meshes));
                yield return null;
                lids.Add(AddLid(levelRoot, level, meshes));
                roofs.Add(AddRoof(levelRoot, level, level == levels[^1], meshes));
                yield return null;
            }

            var labels = new GameObject("Labels").transform;
            labels.SetParent(root, false);
            var labelGroups = new List<LabelGroup>();
            foreach (var level in levels)
            {
                labelGroups.Add(AddLabels(labels, level));
                yield return null;
            }

            var board = AddPart(root, "Base", PlanMeshBuilder.Base(geometry.Bounds, BaseMargin, BaseThickness), palette.BaseBoard, meshes);
            var ground = AddPart(root, "ShadowCatcher", PlanMeshBuilder.Ground(geometry.Bounds, GroundMargin, -BaseThickness - 0.003f),
                palette.ShadowCatcher, meshes, castShadows: false);
            AddWalkableGround(root, geometry.Bounds);

            var model = root.gameObject.AddComponent<FloorPlanModel>();
            var parts = new ModelParts
            {
                Roofs = roofs.ToArray(),
                Levels = levelRoots.ToArray(),
                Furniture = furniture.ToArray(),
                Interiors = interiors.ToArray(),
                Lids = lids.ToArray(),
                Labels = labels,
                LabelGroups = labelGroups.ToArray(),
                Base = new[] { board, ground },
                BaseThickness = BaseThickness,
                Doors = doors,
                Light = light,
            };
            model.Initialize(geometry, levels, parts, meshes);
            model.RoofVisible = false;
            model.IsBoardDark = Appearance.IsDark;
            root.gameObject.AddComponent<ModelEffects>();
            root.gameObject.AddComponent<RoomFocus>();
            site.Model = model;
        }

        IEnumerable<object> AddLevel(Transform levelRoot, LevelGeometry level, DoorSet doors, List<Mesh> meshes)
        {
            var walls = WallMeshBuilder.Build(level);
            yield return null;
            AddPart(levelRoot, "ExteriorWalls", walls.Exterior, palette.ExteriorWall, meshes, solid: true);
            yield return null;
            AddPart(levelRoot, "InteriorWalls", walls.Interior, palette.InteriorWall, meshes, solid: true);
            yield return null;
            AddPart(levelRoot, "WallCaps", walls.Caps, palette.WallCap, meshes);
            AddPart(levelRoot, "Skirting", walls.Skirting, palette.Trim, meshes, castShadows: false);
            yield return null;
            AddPart(levelRoot, "Trim", OpeningMeshBuilder.Trim(level.Walls), palette.Trim, meshes);
            AddPart(levelRoot, "Thresholds", OpeningMeshBuilder.Thresholds(level.Walls), palette.Threshold, meshes, castShadows: false);
            yield return null;
            AddPart(levelRoot, "Sashes", OpeningMeshBuilder.Sashes(level.Walls), palette.Frame, meshes);
            AddPart(levelRoot, "Glass", OpeningMeshBuilder.Panes(level.Walls), palette.Glass, meshes, castShadows: false, solid: true);
            foreach (var rooms in level.Rooms.GroupBy(r => r.Type))
            {
                AddPart(levelRoot, $"Floor_{rooms.Key}", PlanMeshBuilder.Floors(rooms), palette.Floor(rooms.Key), meshes, solid: true);
                yield return null;
            }
            AddPart(levelRoot, "Stairs", PlanMeshBuilder.Treads(level.Stairs), palette.Stair, meshes, solid: true);
            AddPart(levelRoot, "Railings", PlanMeshBuilder.Railings(level.Stairs), palette.Railing, meshes, solid: true);
            AddPart(levelRoot, "Columns", PlanMeshBuilder.Columns(level.Columns), palette.Column, meshes, solid: true);
            AddPart(levelRoot, "Slab", PlanMeshBuilder.Slabs(level.Slabs), palette.Slab, meshes, solid: true);
            AddPart(levelRoot, "SlabFaces", PlanMeshBuilder.SlabFaces(level.Slabs), palette.ExteriorWall, meshes);
            yield return null;
            foreach (var pause in AddDoors(levelRoot, level, doors, meshes))
                yield return pause;
        }

        IEnumerable<object> AddDoors(Transform levelRoot, LevelGeometry level, DoorSet doors, List<Mesh> meshes)
        {
            foreach (var plan in DoorPlanner.Plan(level))
            {
                var leaf = new GameObject("Door").transform;
                leaf.SetParent(levelRoot, false);
                var door = DoorMeshBuilder.Build(plan.Size, plan.Glazed);
                AddPart(leaf, "Leaf", door.Body, plan.Glazed ? palette.Frame : palette.Trim, meshes);
                AddPart(leaf, "Handles", door.Handles, palette.DoorHandle, meshes, castShadows: false);
                AddPart(leaf, "Glass", door.Glass, palette.Glass, meshes, castShadows: false);
                doors.Add(leaf, plan);
                yield return null;
            }
        }

        IEnumerable<object> AddFurniture(GameObject group, LevelGeometry level, List<Mesh> meshes)
        {
            foreach (var (slot, mesh) in FurnitureMeshBuilder.Build(level.Fixtures, f => ScannedFurnisher.Fits(scanned, f)))
            {
                AddPart(group.transform, slot.ToString(), mesh, palette.Furniture(slot), meshes, castShadows: slot != FurnitureSlot.Glass);
                yield return null;
            }
            foreach (var pause in new ScannedFurnisher(scanned, group.transform).Furnish(level))
                yield return pause;
            if (level.Fixtures.Count > 0)
            {
                var (cloth, rods) = SoftFurnishings.Curtains(level);
                AddPart(group.transform, "Curtains", cloth, palette.Curtain, meshes);
                AddPart(group.transform, "CurtainRods", rods, palette.DoorHandle, meshes, castShadows: false);
            }
            foreach (var fixture in level.Fixtures.Where(f => f.Type.IsObstacle()))
                AddObstacle(group.transform, fixture);
        }

        GameObject AddRoof(Transform levelRoot, LevelGeometry level, bool isTop, List<Mesh> meshes)
        {
            var group = Group("Roof", levelRoot);
            AddPart(group.transform, "Flat", PlanMeshBuilder.Roofs(PlanMeshBuilder.RoofsOf(level, isTop), level.Height), palette.Roof, meshes);
            AddPart(group.transform, "Pitched", PlanMeshBuilder.PitchedRoofs(level.Pitched), palette.RoofTile, meshes);
            return group;
        }

        /// <summary>Unseen, but it casts a shadow over the rooms of a level that is open from above.</summary>
        GameObject AddLid(Transform levelRoot, LevelGeometry level, List<Mesh> meshes)
        {
            var lid = AddPart(levelRoot, "Lid", PlanMeshBuilder.Shade(level.Rooms.Where(r => !r.Outdoor), level.Height), palette.Ceiling, meshes);
            lid.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            return lid;
        }

        /// <summary>What is only there to be seen from inside: lamps, and ceilings where no floor above provides one.</summary>
        GameObject AddInterior(Transform levelRoot, LevelGeometry level, bool isTop, List<Mesh> meshes)
        {
            var group = Group("Interior", levelRoot);
            var roofs = PlanMeshBuilder.RoofsOf(level, isTop);
            AddPart(group.transform, "Ceilings", PlanMeshBuilder.Ceilings(roofs, level.Height), palette.Ceiling, meshes, castShadows: false);
            AddPart(group.transform, "Lids", PlanMeshBuilder.Lids(roofs, level.Height), palette.Ceiling, meshes)
                .GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            var lamps = LampPlanner.Plan(level);
            var (rings, discs) = LampMeshBuilder.Flush(lamps, level.Height);
            AddPart(group.transform, "LampRings", rings, palette.Trim, meshes, castShadows: false);
            AddPart(group.transform, "LampDiscs", discs, palette.LampGlow, meshes, castShadows: false);
            var furnisher = new ScannedFurnisher(scanned, group.transform);
            foreach (var lamp in lamps.Where(l => l.Pendant))
                furnisher.HangPendant(new Vector3(lamp.Position.x, level.Height, lamp.Position.y));
            group.SetActive(false);
            return group;
        }

        static GameObject Group(string name, Transform parent)
        {
            var group = new GameObject(name);
            group.transform.SetParent(parent, false);
            return group;
        }

        /// <summary>A plain box for a first-person walker to bump into, much cheaper than the modelled shape.</summary>
        static void AddObstacle(Transform parent, FixtureData fixture)
        {
            var obstacle = new GameObject(fixture.Type.ToString(), typeof(BoxCollider));
            obstacle.transform.SetParent(parent, false);
            obstacle.transform.SetLocalPositionAndRotation(fixture.Position.ToWorld(fixture.Height / 2f), FurnitureMeshBuilder.Rotation(fixture));
            obstacle.GetComponent<BoxCollider>().size = fixture.Size;
        }

        LabelGroup AddLabels(Transform labels, LevelGeometry level)
        {
            var group = new GameObject(level.Name).transform;
            group.SetParent(labels, false);
            var defaultHeight = level.Height + LabelLift;
            group.localPosition = Vector3.up * (level.Elevation + defaultHeight);
            foreach (var room in level.Rooms)
                Instantiate(labelPrefab, group).Show(room);
            return new LabelGroup(group, level.Elevation, defaultHeight);
        }

        /// <summary>An invisible floor around the building, so a first-person walker can step outside without falling.</summary>
        static void AddWalkableGround(Transform root, PlanBounds bounds)
        {
            var ground = new GameObject("WalkableGround", typeof(BoxCollider));
            ground.transform.SetParent(root, false);
            var size = bounds.Size + Vector2.one * (WalkableMargin * 2f);
            var centre = (bounds.Min.ToVector2() + bounds.Max.ToVector2()) / 2f;
            var box = ground.GetComponent<BoxCollider>();
            box.center = new Vector3(centre.x, -0.5f, centre.y);
            box.size = new Vector3(size.x, 1f, size.y);
        }

        static GameObject AddPart(Transform root, string name, MeshData data, Material material, List<Mesh> meshes, bool castShadows = true,
            bool solid = false)
        {
            var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(root, false);
            part.SetActive(!data.IsEmpty);

            var mesh = data.ToMesh(name);
            meshes.Add(mesh);
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (solid && mesh.vertexCount > 0)
                part.AddComponent<MeshCollider>().sharedMesh = mesh;
            return part;
        }
    }
}
