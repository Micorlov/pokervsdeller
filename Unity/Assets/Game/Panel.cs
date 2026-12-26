using UnityEngine;
using UnityEngine.UI;

namespace Dealer
{
    // One mesh for rounded panels, tinted photographs and gradients.
    public sealed class Panel : MaskableGraphic
    {
        public float radius;
        public Texture picture;
        public Rect crop = new Rect(0, 0, 1, 1);
        public Color top, bottom;
        public bool horizontal;
        public override Texture mainTexture => picture ? picture : Texture2D.whiteTexture;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            float rad = Mathf.Min(radius, Mathf.Min(r.width, r.height) * .5f);
            void Point(float x, float y)
            {
                float u = (x - r.xMin) / r.width, v = (y - r.yMin) / r.height;
                vh.AddVert(new Vector3(x, y), Color.Lerp(bottom, top, horizontal ? u : v) * color,
                    new Vector2(crop.x + u * crop.width, crop.y + v * crop.height));
            }
            Point(r.center.x, r.center.y);
            for (int i = 0; i < 4; i++)
            {
                float cx = i == 0 || i == 3 ? r.xMax - rad : r.xMin + rad;
                float cy = i < 2 ? r.yMax - rad : r.yMin + rad;
                for (int j = 0; j <= (rad == 0 ? 0 : 10); j++)
                {
                    float angle = (i + j / 10f) * Mathf.PI / 2;
                    Point(cx + Mathf.Cos(angle)*rad, cy + Mathf.Sin(angle)*rad);
                }
            }
            int count = vh.currentVertCount;
            for (int i = 1; i < count; i++) vh.AddTriangle(0, i == count-1 ? 1 : i+1, i);
        }
    }
}
