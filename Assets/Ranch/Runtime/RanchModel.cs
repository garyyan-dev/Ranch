using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace BorderCollieRanch
{
    // X and Z are map axes. The camera projects 4/5 of Z, so stretch the root
    // by 5/4 to keep every ground point at its original screen coordinate.
    internal sealed class RanchStage : IDisposable
    {
        public readonly Transform Root;
        public readonly Material Material;
        readonly Dictionary<string, Mesh> meshes = new();
        const float Stretch = 1.25f;
        public static Vector3 At(Vector2 map, float height = 0) => new(map.x, height, map.y);
        public static Vector3 World(Vector2 map) => new(map.x, 0, map.y * Stretch);

        public static void Aim(Camera camera, Vector2 focus)
        {
            camera.orthographic = true;
            var rotation = Quaternion.LookRotation(new Vector3(0, -4, 3));
            camera.transform.SetPositionAndRotation(World(focus) - rotation * Vector3.forward * 24, rotation);
        }

        public static Vector2 Ground(Camera camera, Vector2 pixel)
        {
            Ray ray = camera.ScreenPointToRay(pixel);
            Vector3 hit = ray.GetPoint(-ray.origin.y / ray.direction.y);
            return new Vector2(hit.x, hit.z / Stretch);
        }

        public RanchStage(string name, Transform parent = null)
        {
            Root = Group(name, parent);
            Root.localScale = new Vector3(1, 1, Stretch);
            Material = new Material(Resources.Load<Shader>("RanchFacets"));
            var sun = Group("日光", Root).gameObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowBias = .35f;
            sun.shadowNormalBias = .35f;
            sun.transform.rotation = Quaternion.LookRotation(new Vector3(.54f, -1, .36f));
            sun.color = new Color(1, .957f, .86f);
            sun.intensity = .78f;
        }

        public static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        public Mesh Shape(string key, Action<RanchModel> build)
        {
            if (meshes.TryGetValue(key, out Mesh mesh)) return mesh;
            var model = new RanchModel();
            build(model);
            mesh = model.Bake(key);
            meshes.Add(key, mesh);
            return mesh;
        }

        public Transform Place(Mesh mesh, Transform parent = null, Vector3 at = default, bool shadows = true)
        {
            var part = Group(mesh.name, parent ? parent : Root);
            part.localPosition = at;
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Material;
            if (!shadows) renderer.shadowCastingMode = ShadowCastingMode.Off;
            return part;
        }

        public void Dispose()
        {
            foreach (var mesh in meshes.Values) Object.Destroy(mesh);
            Object.Destroy(Material);
            if (Root) Object.Destroy(Root.gameObject);
        }
    }

    // Bake one flat-shaded mesh per movable part, shared by repeated instances.
    internal sealed class RanchModel
    {
        public bool Occluder { get; set; }
        readonly List<Vector3> vertices = new();
        readonly List<int> indices = new();
        readonly List<Color32> colors = new();

        public Mesh Bake(string name)
        {
            var m = new Mesh { name = name };
            if (vertices.Count > 65535) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(vertices);
            m.SetColors(colors);
            m.SetTriangles(indices, 0);
            m.RecalculateNormals();
            m.UploadMeshData(true);
            return m;
        }

        public void Face(int rgb, Vector3 a, Vector3 b, Vector3 c, Vector3 d, byte tag = 255)
        {
            int k = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            var color = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, Occluder ? (byte)210 : tag);
            for (int j = 0; j < 4; j++) colors.Add(color);
            indices.Add(k); indices.Add(k + 1); indices.Add(k + 2);
            indices.Add(k); indices.Add(k + 2); indices.Add(k + 3);
        }

        public void Box(int rgb, float x, float h, float z, float w, float height, float depth,
            float pitch = 0, float yaw = 0, float roll = 0, byte tag = 255)
        {
            var center = new Vector3(x, h, z);
            var q = Quaternion.Euler(pitch, yaw, roll);
            var a = q * Vector3.right * (w / 2);
            var b = q * Vector3.up * (height / 2);
            var c = q * Vector3.forward * (depth / 2);
            Pair(a, b, c); Pair(b, c, a); Pair(c, a, b);
            void Pair(Vector3 u, Vector3 v, Vector3 n)
            {
                var p = center + n;
                Face(rgb, p - u - v, p + u - v, p + u + v, p - u + v, tag);
                p = center - n;
                Face(rgb, p - u - v, p - u + v, p + u + v, p + u - v, tag);
            }
        }

        public void Beam(int rgb, Vector3 from, Vector3 to, float width, float endWidth = -1, int sides = 6)
        {
            if (endWidth < 0) endWidth = width;
            var axis = Quaternion.FromToRotation(Vector3.up, to - from);
            Vector3 Point(int j)
            {
                float angle = j * (2 * Mathf.PI / sides);
                return axis * new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * .5f;
            }
            var u = Point(0);
            for (int i = 1; i <= sides; i++)
            {
                var v = Point(i);
                var a = from + u * width;
                var b = from + v * width;
                var c = to + v * endWidth;
                var d = to + u * endWidth;
                Face(rgb, a, d, c, b);
                Face(rgb, from, a, b, from);
                if (endWidth > 0) Face(rgb, to, c, d, to);
                u = v;
            }
        }

        public void Oval(int rgb, float x, float h, float z, float w, float height, float depth, int sides = 8, int rings = 5)
        {
            var center = new Vector3(x, h, z);
            Vector3 Point(int i, int j)
            {
                float a = i * (2 * Mathf.PI / sides);
                float b = j * (Mathf.PI / rings) - Mathf.PI / 2;
                float r = Mathf.Cos(b);
                return center + new Vector3(Mathf.Cos(a) * r * w, Mathf.Sin(b) * height, Mathf.Sin(a) * r * depth) * .5f;
            }
            for (int j = 0; j < rings; j++)
                for (int i = 0; i < sides; i++)
                    Face(rgb, Point(i, j), Point(i, j + 1), Point(i + 1, j + 1), Point(i + 1, j));
        }
    }
}
