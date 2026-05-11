using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SuperTower.Runtime.UI
{
    public sealed class PixelTextEffect : BaseMeshEffect
    {
        private static readonly Vector2[] OutlineDirections =
        {
            new Vector2(-1f, 0f),
            new Vector2(1f, 0f),
            new Vector2(0f, -1f),
            new Vector2(0f, 1f),
            new Vector2(-1f, -1f),
            new Vector2(-1f, 1f),
            new Vector2(1f, -1f),
            new Vector2(1f, 1f),
        };

        public Color OutlineColor = new Color(0.025f, 0.018f, 0.012f, 1f);
        public Color ShadowColor = new Color(0f, 0f, 0f, 0.42f);
        public Vector2 OutlineDistance = new Vector2(2f, 2f);
        public Vector2 ShadowDistance = new Vector2(2f, -2f);
        public bool UseShadow = true;

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive())
            {
                return;
            }

            var source = new List<UIVertex>();
            vh.GetUIVertexStream(source);
            if (source.Count == 0)
            {
                return;
            }

            var output = new List<UIVertex>(source.Count * (OutlineDirections.Length + 2));
            for (var i = 0; i < OutlineDirections.Length; i++)
            {
                var direction = OutlineDirections[i];
                AppendVertices(output, source, new Vector2(direction.x * OutlineDistance.x, direction.y * OutlineDistance.y), OutlineColor);
            }

            if (UseShadow)
            {
                AppendVertices(output, source, ShadowDistance, ShadowColor);
            }

            output.AddRange(source);
            vh.Clear();
            vh.AddUIVertexTriangleStream(output);
        }

        public void Refresh()
        {
            if (graphic != null)
            {
                graphic.SetVerticesDirty();
            }
        }

        private static void AppendVertices(List<UIVertex> output, List<UIVertex> source, Vector2 offset, Color color)
        {
            for (var i = 0; i < source.Count; i++)
            {
                var vertex = source[i];
                vertex.position += new Vector3(offset.x, offset.y, 0f);
                var finalColor = color;
                finalColor.a *= vertex.color.a / 255f;
                vertex.color = finalColor;
                output.Add(vertex);
            }
        }
    }
}
