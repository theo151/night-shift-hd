using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NightShift
{
    /// <summary>Screen-space linework and clipped tinted glass for the dispatch interface.</summary>
    public sealed class DispatchDrawing : MaskableGraphic
    {
        readonly List<(Vector2[] points, Color start, Color end)> faces = new();

        public static DispatchDrawing Attach(Transform parent, string name)
        {
            var drawing = UI.Fill(parent, name).gameObject.AddComponent<DispatchDrawing>();
            drawing.raycastTarget = false;
            return drawing;
        }

        public void Face(Color tint, params Vector2[] points) => Gradient(tint, tint, points);

        public void Gradient(Color left, Color right, params Vector2[] points)
        {
            faces.Add((points, left, right));
            SetVerticesDirty();
        }

        public void Stroke(Color tint, float width, params Vector2[] points)
        {
            for (int i = 1; i < points.Length; i++)
            {
                var a = points[i - 1];
                var b = points[i];
                var direction = (b - a).normalized;
                var normal = new Vector2(-direction.y, direction.x) * (.5f * width);
                var overlap = direction * (.25f * width);
                Face(tint, a - overlap + normal, a - overlap - normal, b + overlap - normal, b + overlap + normal);
            }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var origin = new Vector2(rectTransform.rect.xMin, rectTransform.rect.yMax);
            foreach (var (points, start, end) in faces)
            {
                int first = mesh.currentVertCount;
                float min = points[0].x, max = min;
                foreach (var point in points) { min = Mathf.Min(min, point.x); max = Mathf.Max(max, point.x); }
                foreach (var point in points)
                    mesh.AddVert(origin + new Vector2(point.x, -point.y),
                        Color.Lerp(start, end, Mathf.InverseLerp(min, max, point.x)) * color, Vector2.zero);
                for (int i = 1; i < points.Length - 1; i++)
                    mesh.AddTriangle(first, first + i, first + i + 1);
            }
        }
    }
}
