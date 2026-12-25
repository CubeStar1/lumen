using System;
using System.Collections.Generic;
using UnityEngine;

namespace FloorPlanViz.Geometry
{
    /// <summary>Rounded shapes with smooth normals. Soft edges catch the light, which is most of what makes furniture look real.</summary>
    public static class MeshPrimitives
    {
        const int PuffDivisions = 4;
        const float Coincident = 1e-5f;
        const float CreaseCosine = 0.72f;

        static readonly (Vector3 normal, Vector3 up)[] BoxFaces =
        {
            (Vector3.right, Vector3.up), (Vector3.left, Vector3.up), (Vector3.forward, Vector3.up),
            (Vector3.back, Vector3.up), (Vector3.up, Vector3.forward), (Vector3.down, Vector3.forward),
        };

        /// <summary>A box with rounded edges whose faces can swell outwards by <paramref name="puff"/>, for cushions and mattresses.</summary>
        public static void AddRoundedBox(this MeshData mesh, Vector3 centre, Quaternion rotation, Vector3 size, float radius,
            Vector3 puff = default, int segments = 2)
        {
            var half = size / 2f;
            radius = Mathf.Min(radius, half.x, half.y, half.z);
            var core = half - Vector3.one * radius;

            foreach (var (normal, up) in BoxFaces)
            {
                var right = Vector3.Cross(normal, up);
                var (halfRight, halfUp, halfNormal) = (Extent(half, right), Extent(half, up), Extent(half, normal));
                var swell = Extent(puff, normal);
                var columns = Stops(halfRight, radius, segments, swell > 0f);
                var rows = Stops(halfUp, radius, segments, swell > 0f);

                mesh.AddPatch(columns.Count, rows.Count, (i, j) =>
                {
                    var (x, y) = (columns[i], rows[j]);
                    var onCube = right * x + up * y + normal * halfNormal;
                    var inner = Vector3.Max(-core, Vector3.Min(core, onCube));
                    var outward = (onCube - inner).normalized;
                    var position = inner + outward * radius;
                    if (swell > 0f)
                    {
                        var (bump, slopeX, slopeY) = Bump(x / halfRight, y / halfUp);
                        position += normal * (swell * bump);
                        outward = (outward - right * (swell * slopeX / halfRight) - up * (swell * slopeY / halfUp)).normalized;
                    }
                    return new SurfacePoint(centre + rotation * position, rotation * outward, new Vector2(x + halfRight, y + halfUp));
                });
            }
        }

        /// <summary>A shape turned on a lathe: <paramref name="profile"/> is (radius, height) from the bottom up, and <paramref name="stretch"/> makes it oval.</summary>
        public static void AddLathe(this MeshData mesh, Vector3 centre, Quaternion rotation, Vector2[] profile, int segments, Vector2 stretch)
        {
            Sweep(mesh, centre, rotation, profile, segments, (i, radius) =>
            {
                var angle = 2f * Mathf.PI * i / segments;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                return (Vector2.Scale(direction, stretch) * radius, new Vector2(direction.x / stretch.x, direction.y / stretch.y).normalized);
            });
        }

        /// <summary>
        /// A rounded rectangle carried up a profile of (offset outwards, height), for tubs, basins and car bodies.
        /// The last ring is closed with a flat, upward-facing lid when <paramref name="lid"/> is set.
        /// </summary>
        public static void AddLoft(this MeshData mesh, Vector3 centre, Quaternion rotation, Vector2 size, float corner, Vector2[] profile,
            bool lid = true, int cornerSegments = 4)
        {
            const float sharpest = 0.01f;
            var half = size / 2f;
            var perCorner = cornerSegments + 1;
            var count = perCorner * 4;

            (Vector2, Vector2) Ring(int i, float offset)
            {
                i %= count;
                var quarter = i / perCorner;
                var angle = Mathf.PI / 2f * (quarter + i % perCorner / (float)cornerSegments);
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var radius = Mathf.Max(corner + offset, sharpest);
                var pivot = new Vector2(half.x + offset - radius, half.y + offset - radius);
                var signs = new Vector2(quarter is 0 or 3 ? 1f : -1f, quarter is 0 or 1 ? 1f : -1f);
                return (Vector2.Scale(pivot, signs) + direction * radius, direction);
            }

            Sweep(mesh, centre, rotation, profile, count, Ring);
            if (!lid)
                return;
            var last = profile[^1];
            var normal = rotation * Vector3.up;
            mesh.AddPatch(count + 1, 2, (i, row) =>
            {
                var (point, _) = Ring(i, last.x);
                var position = row == 0 ? new Vector3(point.x, last.y, point.y) : new Vector3(0f, last.y, 0f);
                return new SurfacePoint(centre + rotation * position, normal, new Vector2(position.x, position.z));
            });
        }

        /// <summary>A flat ribbon that bends along a curve and tapers to a point, visible from both sides.</summary>
        public static void AddLeaf(this MeshData mesh, Vector3 root, Quaternion rotation, float length, float width, float droop)
        {
            const int steps = 5;
            foreach (var face in new[] { 1f, -1f })
            {
                mesh.AddPatch(2, steps + 1, (side, step) =>
                {
                    var t = step / (float)steps;
                    var bend = droop * t;
                    var spine = new Vector3(0f, length * t * Mathf.Cos(bend * 0.6f), length * t * Mathf.Sin(bend * 0.6f));
                    var breadth = width * Mathf.Max(Mathf.Sin(Mathf.PI * Mathf.Lerp(0.12f, 1f, t)), 0f) / 2f;
                    var across = (side == 0 ? -1f : 1f) * face * breadth;
                    var normal = new Vector3(0f, Mathf.Sin(bend), -Mathf.Cos(bend)) * face;
                    return new SurfacePoint(root + rotation * (spine + Vector3.right * across), rotation * normal, new Vector2(side * width, t * length));
                });
            }
        }

        /// <summary>Carries a closed outline of <paramref name="count"/> points up a profile, smoothing gentle bends and creasing sharp ones.
        /// Textures run along the profile, so wood grain follows a leg.</summary>
        static void Sweep(MeshData mesh, Vector3 centre, Quaternion rotation, Vector2[] profile, int count,
            Func<int, float, (Vector2 point, Vector2 outward)> ring)
        {
            var slopes = new Vector2[profile.Length - 1];
            for (var k = 0; k < slopes.Length; k++)
            {
                var along = profile[k + 1] - profile[k];
                slopes[k] = new Vector2(along.y, -along.x).normalized;
            }

            var travelled = 0f;
            for (var k = 0; k < slopes.Length; k++)
            {
                var (from, to) = (profile[k], profile[k + 1]);
                var step = Vector2.Distance(from, to);
                if (step < Coincident)
                    continue;
                var ends = new[] { Blend(slopes, k, k - 1), Blend(slopes, k, k + 1) };
                var start = travelled;
                var around = 2f * Mathf.PI * Mathf.Max(from.x, to.x) / count;
                mesh.AddPatch(count + 1, 2, (i, row) =>
                {
                    var level = row == 0 ? from : to;
                    var (point, outward) = ring(i, level.x);
                    var normal = new Vector3(outward.x * ends[row].x, ends[row].y, outward.y * ends[row].x).normalized;
                    return new SurfacePoint(centre + rotation * new Vector3(point.x, level.y, point.y), rotation * normal,
                        new Vector2(start + row * step, i * around));
                });
                travelled += step;
            }
        }

        static Vector2 Blend(Vector2[] slopes, int own, int neighbour)
        {
            if (neighbour < 0 || neighbour >= slopes.Length || Vector2.Dot(slopes[own], slopes[neighbour]) < CreaseCosine)
                return slopes[own];
            return (slopes[own] + slopes[neighbour]).normalized;
        }

        static float Extent(Vector3 size, Vector3 axis) => Mathf.Abs(Vector3.Dot(size, axis));

        /// <summary>Sample positions across a face: close together round the edges, and evenly through the middle if it swells.</summary>
        static List<float> Stops(float half, float radius, int segments, bool subdivide)
        {
            var edge = new List<float>();
            for (var k = segments; k >= 0; k--)
                edge.Add(half - radius + radius * Mathf.Tan(Mathf.PI / 4f * k / segments));

            var stops = new List<float>();
            foreach (var stop in edge)
                AddDistinct(stops, -stop);
            if (subdivide)
            {
                for (var k = 1; k < PuffDivisions; k++)
                    AddDistinct(stops, Mathf.Lerp(-(half - radius), half - radius, k / (float)PuffDivisions));
            }
            edge.Reverse();
            foreach (var stop in edge)
                AddDistinct(stops, stop);
            return stops;
        }

        static void AddDistinct(List<float> stops, float value)
        {
            if (stops.Count == 0 || value - stops[^1] > Coincident)
                stops.Add(value);
        }

        /// <summary>A smooth hill over the square from -1 to 1, flat along its rim, with its slopes.</summary>
        static (float height, float slopeX, float slopeY) Bump(float x, float y)
        {
            var (a, b) = (1f - x * x, 1f - y * y);
            return (a * a * b * b, -4f * x * a * b * b, -4f * y * b * a * a);
        }
    }
}
