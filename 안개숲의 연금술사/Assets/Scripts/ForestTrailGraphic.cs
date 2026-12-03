using UnityEngine;
using UnityEngine.UI;

// 원화가 없어도 갈림길의 위치를 확인할 수 있는 임시 오솔길 표시다.
[RequireComponent(typeof(CanvasRenderer))]
public class ForestTrailGraphic : MaskableGraphic
{
    [SerializeField, Range(1, 3)] private int pathCount = 2;
    [SerializeField] private Color trailColor = new Color(.50f, .44f, .32f, .48f);
    public void SetRoutes(int count) { pathCount = Mathf.Clamp(count, 1, 3); SetVerticesDirty(); }
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear(); Rect rect = rectTransform.rect;
        for (int p = 0; p < pathCount; p++)
        {
            float end = pathCount == 1 ? .5f : pathCount == 2 ? (p == 0 ? .23f : .77f) : .20f + .30f * p;
            for (int i = 0; i < 40; i++)
            {
                float t0 = i / 40f, t1 = (i + 1) / 40f;
                Vector2 a = Point(rect, end, t0), b = Point(rect, end, t1);
                Vector2 normal = new Vector2(-(b - a).y, (b - a).x).normalized;
                float w0 = Mathf.Lerp(28f, 9f, t0), w1 = Mathf.Lerp(28f, 9f, t1);
                int start = vh.currentVertCount;
                Color32 tint = trailColor;
                vh.AddVert(a + normal * w0, tint, Vector2.zero); vh.AddVert(a - normal * w0, tint, Vector2.zero);
                vh.AddVert(b - normal * w1, tint, Vector2.zero); vh.AddVert(b + normal * w1, tint, Vector2.zero);
                vh.AddTriangle(start, start + 1, start + 2); vh.AddTriangle(start, start + 2, start + 3);
            }
        }
    }
    private static Vector2 Point(Rect r, float end, float t)
    { return new Vector2(r.xMin + r.width * Mathf.Lerp(.5f, end, Mathf.SmoothStep(0f, 1f, t)), r.yMin + r.height * Mathf.Lerp(.04f, .66f, t)); }
}
