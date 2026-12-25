using System.Collections.Generic;
using System.IO;
using System.Linq;
using FloorPlanViz.Data;
using FloorPlanViz.Model;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace FloorPlanViz.Editor
{
    /// <summary>Turns the scanned models into prefabs with our materials, standing on their origin and facing +z.</summary>
    public static class ScannedLibraryBuilder
    {
        enum Origin
        {
            Base,
            Top,
            Back,
        }

        static readonly (FixtureType type, string model, float turn)[] Furniture =
        {
            (FixtureType.Armchair, "Armchair", 0f),
            (FixtureType.CoffeeTable, "CoffeeTable", 0f),
            (FixtureType.Nightstand, "SideTable", 180f),
            (FixtureType.TvUnit, "TvCabinet", 180f),
            (FixtureType.Bookshelf, "Shelves", 180f),
            (FixtureType.Plant, "PlantLarge", 0f),
        };

        const string Glowing = "Pendant";
        static readonly Color LampGlow = new Color(1f, 0.84f, 0.64f) * 1.7f;

        const int TriangleBudget = 9000;

        static readonly string[] Pictures = { "Picture", "PictureTall" };
        static readonly string[] Ornaments = { "Bowl", "Vase", "PlantSmall", "VaseWide" };

        [MenuItem("Floor Plan Viz/Build Scanned Library")]
        public static ScannedLibrary Build()
        {
            var library = AssetBuilder.LoadOrCreate<ScannedLibrary>($"{ProjectPaths.Settings}/ScannedLibrary.asset");
            var serialized = new SerializedObject(library);
            Fill(serialized.FindProperty("furniture"), Furniture.Select(f => (f.type, f.model, f.turn, Origin.Base)).ToList());
            Fill(serialized.FindProperty("pictures"), Pictures.Select(p => (FixtureType.Other, p, 0f, Origin.Back)).ToList());
            Fill(serialized.FindProperty("ornaments"), Ornaments.Select(o => (FixtureType.Other, o, 0f, Origin.Base)).ToList());
            Write(serialized.FindProperty("pendant"), FixtureType.Other, "Pendant", 0f, Origin.Top);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return library;
        }

        static void Fill(SerializedProperty list, List<(FixtureType type, string model, float turn, Origin origin)> pieces)
        {
            list.arraySize = pieces.Count;
            for (var i = 0; i < pieces.Count; i++)
                Write(list.GetArrayElementAtIndex(i), pieces[i].type, pieces[i].model, pieces[i].turn, pieces[i].origin);
        }

        static void Write(SerializedProperty entry, FixtureType type, string model, float turn, Origin origin)
        {
            var (prefab, size) = Prefab(model, turn, origin);
            entry.FindPropertyRelative("type").enumValueIndex = (int)type;
            entry.FindPropertyRelative("prefab").objectReferenceValue = prefab;
            entry.FindPropertyRelative("size").vector3Value = size;
        }

        static (GameObject prefab, Vector3 size) Prefab(string model, float turn, Origin origin)
        {
            var folder = $"{ProjectPaths.ScannedModels}/{model}";
            var source = AssetDatabase.LoadAssetAtPath<GameObject>($"{folder}/{model}.fbx");
            var root = new GameObject(model);
            var body = Object.Instantiate(source, root.transform);
            body.name = "Body";
            body.transform.localRotation = Quaternion.Euler(0f, turn, 0f) * body.transform.localRotation;

            var materials = Materials(model, folder);
            foreach (var renderer in body.GetComponentsInChildren<MeshRenderer>())
            {
                renderer.sharedMaterials = renderer.sharedMaterials.Select(m => Match(model, materials, m != null ? m.name.ToLowerInvariant() : "")).ToArray();
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.forceMeshLod = (short)DetailLevel(renderer.GetComponent<MeshFilter>().sharedMesh);
            }

            var bounds = Bounds(body);
            var pivot = origin switch
            {
                Origin.Top => new Vector3(bounds.center.x, bounds.max.y, bounds.center.z),
                Origin.Back => new Vector3(bounds.center.x, bounds.center.y, bounds.min.z),
                _ => new Vector3(bounds.center.x, bounds.min.y, bounds.center.z),
            };
            body.transform.localPosition -= pivot;
            return (AssetBuilder.SaveAsPrefab(root, $"{ProjectPaths.Prefabs}/Scanned/{model}.prefab"), bounds.size);
        }

        /// <summary>The finest of the mesh's simplified versions that fits the triangle budget. Scans are far denser than a phone needs.</summary>
        static int DetailLevel(Mesh mesh)
        {
            for (var level = 0; level < mesh.lodCount; level++)
            {
                var triangles = Enumerable.Range(0, mesh.subMeshCount).Sum(i => mesh.GetLod(i, level).indexCount / 3);
                if (triangles <= TriangleBudget)
                    return level;
            }
            return Mathf.Max(0, mesh.lodCount - 1);
        }

        /// <summary>The model's materials by layer name, such as "leaves", with "" for a model that has only one.</summary>
        static Dictionary<string, Material> Materials(string model, string folder)
        {
            var materials = new Dictionary<string, Material>();
            foreach (var path in Directory.GetFiles(folder, "*_Color.*").Where(p => !p.EndsWith(".meta")))
            {
                var set = Path.GetFileNameWithoutExtension(path)[..^"_Color".Length];
                var layer = set.Length > model.Length ? set[(model.Length + 1)..].ToLowerInvariant() : "";
                materials[layer] = MaterialFactory.Scanned($"Scanned_{set}", $"{folder}/{set}", model == Glowing ? LampGlow : Color.black);
            }
            return materials;
        }

        static Material Match(string model, Dictionary<string, Material> materials, string name)
        {
            if (name.Contains("glass"))
                return AssetDatabase.LoadAssetAtPath<Material>($"{ProjectPaths.Materials}/Glass.mat");
            if (name.Contains("artwork"))
                return Artwork(model);
            return materials.FirstOrDefault(m => m.Key.Length > 0 && name.Contains(m.Key)).Value ?? materials.Values.First();
        }

        /// <summary>The scanned frames come empty, so they get a print of our own.</summary>
        static Material Artwork(string model)
        {
            var seed = System.Array.IndexOf(Pictures, model);
            var print = TextureFactory.Surface($"Print_{model}", 512, (x, y, size) => Procedural.Print(x, y, size, seed));
            return MaterialFactory.Textured($"Print_{model}", print, roughness: 0.9f);
        }

        static Bounds Bounds(GameObject body)
        {
            var renderers = body.GetComponentsInChildren<MeshRenderer>();
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers.Skip(1))
                bounds.Encapsulate(renderer.bounds);
            return bounds;
        }
    }
}
