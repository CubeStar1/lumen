using System;
using System.Collections.Generic;
using FloorPlanViz.Data;
using FloorPlanViz.Geometry;
using UnityEngine;

namespace FloorPlanViz.Model
{
    [CreateAssetMenu(menuName = "Floor Plan Viz/Material Palette")]
    public sealed class MaterialPalette : ScriptableObject
    {
        [Serializable]
        public struct FloorMaterial
        {
            public RoomType type;
            public Material material;
        }

        [Serializable]
        public struct FurnitureMaterial
        {
            public FurnitureSlot slot;
            public Material material;
        }

        [SerializeField] Material exteriorWall;
        [SerializeField] Material interiorWall;
        [SerializeField] Material wallCap;
        [SerializeField] Material frame;
        [SerializeField] Material glass;
        [SerializeField] Material roof;
        [SerializeField] Material roofTile;
        [SerializeField] Material baseBoard;
        [SerializeField] Material shadowCatcher;
        [SerializeField] Material stair;
        [SerializeField] Material railing;
        [SerializeField] Material slab;
        [SerializeField] Material column;
        [SerializeField] Material defaultFloor;
        [SerializeField] Material trim;
        [SerializeField] Material doorHandle;
        [SerializeField] Material threshold;
        [SerializeField] Material ceiling;
        [SerializeField] Material lampGlow;
        [SerializeField] Material curtain;
        [SerializeField] List<FloorMaterial> floors = new();
        [SerializeField] List<FurnitureMaterial> furniture = new();

        public Material ExteriorWall => exteriorWall;
        public Material InteriorWall => interiorWall;
        public Material WallCap => wallCap;
        public Material Frame => frame;
        public Material Glass => glass;
        public Material Roof => roof;
        public Material RoofTile => roofTile ? roofTile : roof;
        public Material BaseBoard => baseBoard;
        public Material ShadowCatcher => shadowCatcher;
        public Material Stair => stair ? stair : interiorWall;
        public Material Railing => railing ? railing : frame;
        public Material Slab => slab ? slab : roof;
        public Material Column => column ? column : exteriorWall;
        /// <summary>White joinery: door leaves and linings, skirting and window boards.</summary>
        public Material Trim => trim;
        public Material DoorHandle => doorHandle;
        public Material Threshold => threshold;
        public Material Ceiling => ceiling;
        public Material LampGlow => lampGlow;
        public Material Curtain => curtain;

        public Material Floor(RoomType type) => Find(type) ?? Find(type.Base()) ?? defaultFloor;

        public Material Furniture(FurnitureSlot slot)
        {
            foreach (var entry in furniture)
            {
                if (entry.slot == slot)
                    return entry.material;
            }
            return slot == FurnitureSlot.Glass ? glass : interiorWall;
        }

        Material Find(RoomType type)
        {
            foreach (var floor in floors)
            {
                if (floor.type == type)
                    return floor.material;
            }
            return null;
        }
    }
}
