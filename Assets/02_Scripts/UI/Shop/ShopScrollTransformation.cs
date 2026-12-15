using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

public sealed class ShopScrollTransformation : MaskableGraphic
{
    internal const float DURATION = 1f;
    private const int GRID_SIZE = 20;
    private Sprite _silver;
    private Sprite _gold;
    private float _time;

    public override Texture mainTexture => _gold != null ? _gold.texture : base.mainTexture;
    internal Rect GoldRect => GetSpriteRect(_gold);

    internal void Render(Sprite silver, Sprite gold, float time)
    {
        bool hasChangedTexture = _gold != gold;
        _silver = silver;
        _gold = gold;
        _time = time;
        if (hasChangedTexture)
        {
            SetMaterialDirty();
        }
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (_silver == null || _gold == null)
        {
            return;
        }

        AddSilver(mesh);
        AddGold(mesh);
    }

    private void AddSilver(VertexHelper mesh)
    {
        Rect rect = GetSpriteRect(_silver);
        Vector4 uv = DataUtility.GetOuterUV(_silver);
        Color tint = new(1f, 1f, 1f, 1f - Smooth(.66f, .88f, _time));
        mesh.AddVert(new Vector3(rect.xMin, rect.yMin), tint, new Vector2(uv.x, uv.y));
        mesh.AddVert(new Vector3(rect.xMax, rect.yMin), tint, new Vector2(uv.z, uv.y));
        mesh.AddVert(new Vector3(rect.xMax, rect.yMax), tint, new Vector2(uv.z, uv.w));
        mesh.AddVert(new Vector3(rect.xMin, rect.yMax), tint, new Vector2(uv.x, uv.w));
        mesh.AddTriangle(0, 1, 2);
        mesh.AddTriangle(0, 2, 3);
    }

    private void AddGold(VertexHelper mesh)
    {
        Rect rect = GoldRect;
        Vector4 uv = DataUtility.GetOuterUV(_gold);
        float globalReveal = Smooth(.565f, .885f, _time);
        float sweep = Mathf.Lerp(1.15f, -.15f, Smooth(.75f, .94f, _time));
        float sweepOpacity = Smooth(.75f, .79f, _time) * (1f - Smooth(.91f, .95f, _time));
        Color goldTint = Color.Lerp(new Color(1f, .90f, .72f), Color.white, Smooth(.89f, .98f, _time));
        int start = mesh.currentVertCount;
        for (int y = 0; y <= GRID_SIZE; y++)
        {
            for (int x = 0; x <= GRID_SIZE; x++)
            {
                Vector2 point = new((float)x / GRID_SIZE, (float)y / GRID_SIZE);
                float alpha = globalReveal;
                foreach (var strike in ShopScrollLightning.Strikes)
                {
                    float age = _time - strike.Time;
                    if (age < 0f)
                    {
                        break;
                    }
                    Vector2 offset = point - strike.Impact;
                    offset.x *= .68f;
                    float radius = Mathf.Lerp(.12f, .34f, Smooth(0f, .24f, age));
                    float coverage = 1f - Smooth(radius - .09f, radius, offset.magnitude);
                    alpha = Mathf.Max(alpha, coverage * .93f * Smooth(0f, .10f, age));
                }

                float glint = (1f - Smooth(.015f, .12f, Mathf.Abs(point.y + (point.x - .5f) * .27f - sweep))) * sweepOpacity;
                Color tint = Color.Lerp(goldTint, Color.white, glint);
                tint.a = alpha;
                mesh.AddVert(new Vector3(Mathf.Lerp(rect.xMin, rect.xMax, point.x),
                        Mathf.Lerp(rect.yMin, rect.yMax, point.y)), tint,
                    new Vector2(Mathf.Lerp(uv.x, uv.z, point.x), Mathf.Lerp(uv.y, uv.w, point.y)));
                if (x > 0 && y > 0)
                {
                    int top = start + y * (GRID_SIZE + 1) + x;
                    int bottom = top - GRID_SIZE - 1;
                    mesh.AddTriangle(bottom - 1, bottom, top);
                    mesh.AddTriangle(bottom - 1, top, top - 1);
                }
            }
        }
    }

    private Rect GetSpriteRect(Sprite sprite)
    {
        Rect rect = GetPixelAdjustedRect();
        float scale = Mathf.Min(rect.width / sprite.rect.width, rect.height / sprite.rect.height);
        Vector2 size = sprite.rect.size * scale;
        return new Rect(rect.center - size * .5f, size);
    }

    private static float Smooth(float from, float to, float value)
    {
        float progress = Mathf.InverseLerp(from, to, value);
        return progress * progress * (3f - 2f * progress);
    }
}
