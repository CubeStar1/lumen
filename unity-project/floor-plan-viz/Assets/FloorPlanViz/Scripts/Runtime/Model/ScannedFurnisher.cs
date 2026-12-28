using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using FloorPlanViz.Geometry;
using UnityEngine;

namespace FloorPlanViz.Model
{
    /// <summary>Places scanned models in a level, stretched a little to fill the footprint drawn on the plan.</summary>
    sealed class ScannedFurnisher
    {
        const float MaxStretch = 1.75f;

        readonly ScannedLibrary library;
        readonly Transform parent;

        public ScannedFurnisher(ScannedLibrary library, Transform parent)
        {
            this.library = library;
            this.parent = parent;
        }

        public static bool Fits(ScannedLibrary library, FixtureData fixture) => library != null && PieceFor(library, fixture) != null;

        /// <summary>Furnishes a level, pausing after each piece.</summary>
        public IEnumerable<object> Furnish(LevelGeometry level)
        {
            if (library == null)
                yield break;
            foreach (var fixture in level.Fixtures)
            {
                if (PieceFor(library, fixture) is { } piece)
                    Place(piece, fixture.Position.ToWorld(), FurnitureMeshBuilder.Rotation(fixture), Stretch(piece, ModelSize(fixture)));
                AddOrnament(fixture);
                yield return null;
            }
            if (library.Pictures.Count == 0)
                yield break;
            var spots = PicturePlanner.Plan(level);
            for (var i = 0; i < spots.Count; i++)
            {
                Place(library.Pictures[i % library.Pictures.Count], spots[i].Position, spots[i].Rotation, Vector3.one);
                yield return null;
            }
        }

        public void HangPendant(Vector3 ceiling)
        {
            if (library != null && library.Pendant.prefab != null)
                Place(library.Pendant, ceiling, Quaternion.identity, Vector3.one);
        }

        /// <summary>Something on each table, varied by position but the same every time.</summary>
        void AddOrnament(FixtureData fixture)
        {
            if (library.Ornaments.Count == 0 || fixture.Type is not (FixtureType.CoffeeTable or FixtureType.DiningTable or FixtureType.Dresser))
                return;
            var piece = library.Ornaments[Variant(fixture, library.Ornaments.Count)];
            var side = fixture.Type == FixtureType.DiningTable ? 0f : fixture.Width * 0.24f;
            var rotation = FurnitureMeshBuilder.Rotation(fixture);
            Place(piece, fixture.Position.ToWorld(fixture.Height) + rotation * new Vector3(side, 0f, 0f), rotation, Vector3.one);
        }

        static ScannedLibrary.Piece? PieceFor(ScannedLibrary library, FixtureData fixture)
        {
            var options = library.Furniture.Where(p => p.type == fixture.Type && p.prefab != null && IsNatural(Stretch(p, ModelSize(fixture)))).ToList();
            return options.Count == 0 ? null : options[Variant(fixture, options.Count)];
        }

        static bool IsNatural(Vector3 stretch) =>
            Mathf.Max(stretch.x, stretch.y, stretch.z) < MaxStretch * Mathf.Min(stretch.x, stretch.y, stretch.z);

        /// <summary>The size of the part a scanned model draws, without what stands on it.</summary>
        static Vector3 ModelSize(FixtureData fixture)
        {
            var size = fixture.Size;
            size.y = fixture.Type switch
            {
                FixtureType.TvUnit => FurnitureMeshBuilder.TvUnitTop,
                FixtureType.Nightstand => size.y - BedroomRecipes.LampHeight,
                _ => size.y,
            };
            return size;
        }

        static Vector3 Stretch(ScannedLibrary.Piece piece, Vector3 size)
        {
            var stretch = new Vector3(size.x / piece.size.x, size.y / piece.size.y, size.z / piece.size.z);
            return piece.type == FixtureType.Plant ? Vector3.one * Mathf.Min(stretch.x, stretch.y, stretch.z) : stretch;
        }

        static int Variant(FixtureData fixture, int count) =>
            Mathf.Abs(Mathf.RoundToInt(fixture.Position.X * 7f + fixture.Position.Y * 13f)) % count;

        void Place(ScannedLibrary.Piece piece, Vector3 position, Quaternion rotation, Vector3 scale)
        {
            var instance = Object.Instantiate(piece.prefab, parent);
            instance.transform.SetLocalPositionAndRotation(position, rotation);
            instance.transform.localScale = scale;
        }
    }
}
