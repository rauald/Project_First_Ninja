using UnityEngine;
using UnityEngine.UI;

public sealed class ShopScrollLightning : MaskableGraphic
{
    internal static readonly (float Time, Vector2 Origin, Vector2 Impact)[] Strikes =
    {
        (.11f, new(.04f, .90f), new(.36f, .87f)),
        (.24f, new(.96f, .78f), new(.68f, .61f)),
        (.375f, new(.04f, .18f), new(.33f, .27f)),
        (.51f, new(.98f, .10f), new(.64f, .17f)),
        (.665f, new(.52f, 1.02f), new(.51f, .76f)),
        (.735f, new(.98f, .49f), new(.67f, .51f))
    };

    private static readonly Color _glow = new(1f, .49f, .12f);
    private static readonly Color _edge = new(1f, .75f, .32f);
    private static readonly Color _core = new(1f, .96f, .80f);
    private readonly Vector2[] _bolt = new Vector2[13];
    private RectTransform _scroll;
    private Rect _scrollRect;
    private float _time;

    internal void Render(RectTransform scroll, Rect scrollRect, float time)
    {
        _scroll = scroll;
        _scrollRect = scrollRect;
        _time = time;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (_scroll == null)
        {
            return;
        }
        Rect canvas = rectTransform.rect;
        float scale = Mathf.Min(canvas.width, canvas.height) / 520f;
        for (int i = 0; i < Strikes.Length; i++)
        {
            var strike = Strikes[i];
            float age = _time - strike.Time;
            if (age < 0f)
            {
                break;
            }
            if (age >= .32f)
            {
                continue;
            }
            Vector2 impact = rectTransform.InverseTransformPoint(_scroll.TransformPoint(At(_scrollRect, strike.Impact)));
            if (age < .08f)
            {
                float alpha = 1f - age / .08f;
                DrawBolt(mesh, At(canvas, strike.Origin), impact, i, scale, alpha);
                DrawImpact(mesh, impact, scale * Mathf.Lerp(6f, 23f, 1f - alpha), alpha);
            }
            DrawSparks(mesh, impact, i, scale, age);
        }
    }

    private void DrawBolt(VertexHelper mesh, Vector2 origin, Vector2 impact, int seed, float scale, float alpha)
    {
        Vector2 direction = (impact - origin).normalized;
        Vector2 normal = new(-direction.y, direction.x);
        _bolt[0] = origin;
        _bolt[^1] = impact;
        for (int i = 1; i < _bolt.Length - 1; i++)
        {
            float t = (float)i / (_bolt.Length - 1);
            float offset = Noise(seed, i) * 35f * Mathf.Sin(t * Mathf.PI);
            _bolt[i] = Vector2.Lerp(origin, impact, t) + normal * offset * scale;
        }
        for (int i = 1; i < _bolt.Length; i++)
        {
            AddLine(mesh, _bolt[i - 1], _bolt[i], 5f * scale, _glow, alpha * .24f, true);
            AddLine(mesh, _bolt[i - 1], _bolt[i], 1.9f * scale, _edge, alpha * .85f, false);
            AddLine(mesh, _bolt[i - 1], _bolt[i], .72f * scale, _core, alpha, false);
        }
        for (int i = 3; i <= 9; i += 3)
        {
            float side = Noise(seed, i + 21) > 0f ? 1f : -1f;
            Vector2 start = _bolt[i];
            Vector2 elbow = start + (direction * 23f + normal * side * 19f) * scale;
            Vector2 end = elbow + (direction * 17f + normal * side * 40f) * scale;
            AddLine(mesh, start, elbow, .85f * scale, _edge, alpha * .72f, true);
            AddLine(mesh, elbow, end, .65f * scale, _core, alpha * .58f, true);
        }
    }

    private static void DrawImpact(VertexHelper mesh, Vector2 center, float radius, float alpha)
    {
        int start = mesh.currentVertCount;
        AddVertex(mesh, center, _core, alpha);
        for (int i = 0; i < 12; i++)
        {
            float angle = i * Mathf.PI / 6f;
            Vector2 direction = new(Mathf.Cos(angle), Mathf.Sin(angle));
            AddVertex(mesh, center + direction * radius, _glow, 0f);
            mesh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % 12);
        }
    }

    private static void DrawSparks(VertexHelper mesh, Vector2 impact, int seed, float scale, float age)
    {
        for (int i = 0; i < 17; i++)
        {
            float angle = (i + Noise(seed, i + 40)) * 2.4f;
            Vector2 direction = new(Mathf.Cos(angle), Mathf.Sin(angle));
            float speed = 130f + Noise(seed, i + 72) * 85f;
            Vector2 tip = impact + (direction * (speed * age * 2f) + Vector2.down * (240f * age * age)) * scale;
            float alpha = Mathf.Clamp01(1f - age / (.23f + Noise(seed, i + 90) * .08f));
            AddLine(mesh, tip, tip - direction * (5f * scale), .9f * scale, _edge, alpha, true);
        }
    }

    private static void AddLine(VertexHelper mesh, Vector2 start, Vector2 end, float width,
        Color tint, float alpha, bool hasSoftEdges)
    {
        Vector2 delta = (end - start).normalized;
        Vector2 side = new Vector2(-delta.y, delta.x) * width;
        int index = mesh.currentVertCount;
        float edgeAlpha = hasSoftEdges ? 0f : alpha;
        AddVertex(mesh, start - side, tint, edgeAlpha);
        AddVertex(mesh, end - side, tint, edgeAlpha);
        AddVertex(mesh, end, tint, alpha);
        AddVertex(mesh, start, tint, alpha);
        AddVertex(mesh, end + side, tint, edgeAlpha);
        AddVertex(mesh, start + side, tint, edgeAlpha);
        mesh.AddTriangle(index, index + 1, index + 2);
        mesh.AddTriangle(index, index + 2, index + 3);
        mesh.AddTriangle(index + 3, index + 2, index + 4);
        mesh.AddTriangle(index + 3, index + 4, index + 5);
    }

    private static void AddVertex(VertexHelper mesh, Vector2 position, Color tint, float alpha)
    {
        tint.a = alpha;
        mesh.AddVert(position, tint, Vector2.zero);
    }

    private static Vector2 At(Rect rect, Vector2 position) =>
        rect.min + Vector2.Scale(rect.size, position);

    private static float Noise(int seed, int index)
    {
        uint hash = unchecked((uint)(seed * 31337 + index * 374761393));
        hash = unchecked((hash ^ (hash >> 13)) * 1274126177u);
        return (hash & 1023) / 511.5f - 1f;
    }
}
