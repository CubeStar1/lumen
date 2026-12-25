using System;
using System.Collections.Generic;
using FloorPlanViz.Data;
using UnityEngine;

namespace FloorPlanViz.Model
{
    /// <summary>Scanned models that stand in for modelled furniture. Each prefab faces +z with its origin at the centre of its base.</summary>
    [CreateAssetMenu(menuName = "Floor Plan Viz/Scanned Library")]
    public sealed class ScannedLibrary : ScriptableObject
    {
        [Serializable]
        public struct Piece
        {
            public FixtureType type;
            public GameObject prefab;
            public Vector3 size;
        }

        [SerializeField] List<Piece> furniture = new();
        [SerializeField] Piece pendant;
        [SerializeField] List<Piece> pictures = new();
        [SerializeField] List<Piece> ornaments = new();

        public IReadOnlyList<Piece> Furniture => furniture;
        public Piece Pendant => pendant;
        public IReadOnlyList<Piece> Pictures => pictures;
        public IReadOnlyList<Piece> Ornaments => ornaments;
    }
}
