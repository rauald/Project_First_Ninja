using UnityEngine;

internal sealed class DungeonUltimateVisual
{
    private readonly SpriteRenderer[] _marks = new SpriteRenderer[12];
    private Sprite[] _art;
    private int _element;
    private int _count;
    private Vector2 _center;
    private Vector2 _extent;

    internal void Prepare(Transform parent, Sprite[] art)
    {
        _art = art;
        for (int index = 0; index < _marks.Length; index++)
        {
            SpriteRenderer mark = new GameObject("DungeonUltimateEffect").AddComponent<SpriteRenderer>();
            mark.transform.SetParent(parent, false);
            mark.sortingOrder = 7;
            mark.gameObject.SetActive(false);
            _marks[index] = mark;
        }
    }

    internal void Show(int monsterId, Vector2 center, Vector2 extent)
    {
        _element = monsterId - 21;
        _center = center;
        _extent = extent;
        _count = _element == 0 ? 1 : _marks.Length;
        Color tint = DungeonDragonAttack.Get(monsterId, false).Color;
        tint.a = .73f;
        for (int index = 0; index < _count; index++)
        {
            SpriteRenderer mark = _marks[index];
            mark.sprite = _art[6 + _element * 2];
            mark.color = tint;
            mark.gameObject.SetActive(true);
        }
        Advance(0f);
    }

    internal void Advance(float progress)
    {
        for (int index = 0; index < _count; index++)
        {
            SpriteRenderer mark = _marks[index];
            float angle = index * Mathf.PI * 2f / _count;
            Vector2 ring = new(Mathf.Cos(angle) * _extent.x, Mathf.Sin(angle) * _extent.y);
            Vector2 grid = new((index % 3 - 1) * _extent.x * .73f, (index / 3 - 1.5f) * _extent.y * .5f);
            float size = _element == 0 ? Mathf.Lerp(.7f, 3.5f, progress) : 1.1f;
            float fall = 1f - Mathf.Clamp01(progress * 1.3f - index % 3 * .10f);
            float spin = 0f;
            Vector2 offset = _element switch
            {
                0 => Vector2.up * _extent.y * Mathf.Max(0f, 1f - progress * 1.2f),
                1 => grid + new Vector2(_extent.x * fall * .6f, _extent.y * fall),
                2 => grid + Vector2.up * _extent.y * fall,
                3 => grid + Vector2.down * (1f - progress) * .5f,
                4 => new Vector2(Mathf.Cos(angle + progress * 7f) * _extent.x,
                    Mathf.Sin(angle + progress * 7f) * _extent.y) * Mathf.Lerp(.96f, .35f, progress),
                _ => ring * .65f + Vector2.up * _extent.y * Mathf.Sin(progress * Mathf.PI)
            };
            if (_element is 1 or 2)
            {
                spin = _element == 1 ? -43f : -90f;
            }
            else if (_element == 4)
            {
                spin = progress * 600f + index * 30f;
            }
            mark.transform.SetPositionAndRotation(_center + offset, Quaternion.Euler(0f, 0f, spin));
            mark.transform.localScale = Vector3.one * (size / mark.sprite.bounds.size.x);
        }
    }

    internal void Hide()
    {
        for (int index = 0; index < _count; index++)
        {
            _marks[index].gameObject.SetActive(false);
        }
        _count = 0;
    }
}
