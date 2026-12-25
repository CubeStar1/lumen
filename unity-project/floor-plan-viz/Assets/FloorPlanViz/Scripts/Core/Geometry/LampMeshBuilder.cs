using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FloorPlanViz.Geometry
{
    /// <summary>Flush ceiling lights: a slim metal ring round a glowing disc.</summary>
    public static class LampMeshBuilder
    {
        const float Radius = 0.17f;
        const float Depth = 0.035f;
        const float Rim = 0.012f;

        public static (MeshData rings, MeshData discs) Flush(IEnumerable<Lamp> lamps, float ceiling)
        {
            var (rings, discs) = (new MeshData(), new MeshData());
            foreach (var lamp in lamps.Where(l => !l.Pendant))
            {
                var foot = new Vector3(lamp.Position.x, ceiling - Depth, lamp.Position.y);
                rings.AddLathe(foot, Quaternion.identity, new[]
                {
                    new Vector2(Radius - Rim, 0.004f), new Vector2(Radius - Rim, 0f), new Vector2(Radius, 0f), new Vector2(Radius, Depth),
                }, 40, Vector2.one);
                discs.AddLathe(foot, Quaternion.identity, new[] { new Vector2(0f, 0.004f), new Vector2(Radius - Rim, 0.004f) }, 40, Vector2.one);
            }
            return (rings, discs);
        }
    }
}
