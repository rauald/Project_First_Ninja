using System;
using System.Collections.Generic;
using UnityEngine;

internal sealed class DungeonAttackEffects
{
    private const float TICK_SECONDS = .6f;
    private readonly List<Effect> _active = new();
    private readonly Stack<SpriteRenderer> _available = new();
    private Transform _parent;
    private Sprite _sprite;

    private sealed class Effect
    {
        internal DungeonDragonAttack Attack;
        internal SpriteRenderer View;
        internal Vector2 Position;
        internal Vector2 Target;
        internal Vector2 Direction;
        internal float Damage;
        internal float Age;
        internal float NextHit;
    }

    internal float SlowRemaining { get; private set; }
    internal DungeonAttackType LastAttack { get; private set; } = DungeonAttackType.None;

    internal void Prepare(Transform parent, Sprite sprite)
    {
        _parent = parent;
        _sprite = sprite;
    }

    internal void Reset()
    {
        for (int index = _active.Count - 1; index >= 0; index--)
        {
            Release(index);
        }
        SlowRemaining = 0f;
        LastAttack = DungeonAttackType.None;
    }

    internal void Cast(DungeonDragonAttack attack, Vector2 origin, Vector2 player, float damage, BattleMap map)
    {
        LastAttack = attack.Type;
        switch (attack.Type)
        {
            case DungeonAttackType.Puddles:
                for (int index = 0; index < 3; index++)
                {
                    float angle = index * Mathf.PI * 2f / 3f;
                    Vector2 offset = new(Mathf.Cos(angle), Mathf.Sin(angle));
                    Spawn(attack, map.ClampInside(player + offset * 2.4f, attack.Radius), player, damage);
                }
                break;
            case DungeonAttackType.Scorch:
            case DungeonAttackType.PoisonFog:
                Spawn(attack, player, player, damage);
                break;
            default:
                Spawn(attack, origin, player, damage);
                break;
        }
    }

    internal void Advance(float delta, Vector2 player, BattleMap map, Action<float> damage)
    {
        SlowRemaining = Mathf.Max(0f, SlowRemaining - delta);
        for (int index = _active.Count - 1; index >= 0; index--)
        {
            Effect effect = _active[index];
            effect.Age += delta;
            if (AdvanceEffect(effect, delta, player, map, damage))
            {
                Release(index);
            }
        }
    }

    private bool AdvanceEffect(Effect effect, float delta, Vector2 player, BattleMap map, Action<float> damage)
    {
        DungeonDragonAttack attack = effect.Attack;
        Vector2 before = effect.Position;
        float radius = attack.Radius;
        bool expired = effect.Age >= attack.Duration;
        switch (attack.Type)
        {
            case DungeonAttackType.EnergyBall:
            case DungeonAttackType.WindBlade:
            case DungeonAttackType.StoneWeapon:
                effect.Position += effect.Direction * (attack.Type == DungeonAttackType.WindBlade ? 9f : 6f) * delta;
                if (DistanceToSegment(player, before, effect.Position) <= radius)
                {
                    damage(effect.Damage);
                    return true;
                }
                break;
            case DungeonAttackType.WaterBomb:
                effect.Position = Vector2.MoveTowards(before, effect.Target, 8f * delta);
                if (effect.Position == effect.Target || expired)
                {
                    Explode(effect.Position, radius, player, effect.Damage, damage);
                    return true;
                }
                break;
            case DungeonAttackType.ExplodingFlower:
                effect.Position = Vector2.MoveTowards(before, player, 2f * delta);
                if (expired)
                {
                    Vector2 center = effect.Position;
                    foreach (Effect fog in _active)
                    {
                        if (fog.Attack.Type == DungeonAttackType.PoisonFog
                            && Vector2.Distance(fog.Position, center) <= fog.Attack.Radius)
                        {
                            center = fog.Position;
                            radius = fog.Attack.Radius;
                            break;
                        }
                    }
                    Explode(center, radius, player, effect.Damage, damage);
                    return true;
                }
                break;
            case DungeonAttackType.Hurricane:
                effect.Position = map.ClampInside(Vector2.MoveTowards(before, player, 2.6f * delta), radius);
                TickArea(effect, player, damage);
                break;
            case DungeonAttackType.Claw:
            case DungeonAttackType.EarthWave:
                if (expired && IsInsideCone(effect, player))
                {
                    damage(effect.Damage);
                }
                break;
            case DungeonAttackType.Breath:
                if (effect.Age >= effect.NextHit && IsInsideCone(effect, player))
                {
                    effect.NextHit = effect.Age + TICK_SECONDS;
                    damage(effect.Damage * .4f);
                }
                break;
            default:
                TickArea(effect, player, damage);
                break;
        }

        bool cone = attack.Type is DungeonAttackType.Claw or DungeonAttackType.Breath or DungeonAttackType.EarthWave;
        effect.View.transform.position = cone ? effect.Position + effect.Direction * radius * .45f : effect.Position;
        if (attack.Type == DungeonAttackType.Hurricane)
        {
            effect.View.transform.Rotate(0f, 0f, delta * 240f);
        }
        return expired;
    }

    private void TickArea(Effect effect, Vector2 player, Action<float> damage)
    {
        if (effect.Age < effect.NextHit || Vector2.Distance(player, effect.Position) > effect.Attack.Radius)
        {
            return;
        }

        effect.NextHit = effect.Age + TICK_SECONDS;
        if (effect.Attack.Type == DungeonAttackType.Puddles)
        {
            SlowRemaining = 1.25f;
        }
        damage(effect.Damage * .35f);
    }

    private void Spawn(DungeonDragonAttack attack, Vector2 position, Vector2 target, float damage)
    {
        Vector2 direction = (target - position).normalized;
        SpriteRenderer view = Rent();
        bool cone = attack.Type is DungeonAttackType.Claw or DungeonAttackType.Breath or DungeonAttackType.EarthWave;
        float size = (cone ? attack.Radius : attack.Radius * 2f) / _sprite.bounds.size.x;
        view.transform.SetPositionAndRotation(cone ? position + direction * attack.Radius * .45f : position,
            Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg));
        view.transform.localScale = new Vector3(size, size * (cone ? .65f : 1f), size);
        Color color = attack.Color;
        color.a = .72f;
        view.color = color;
        _active.Add(new Effect
        {
            Attack = attack, View = view, Position = position, Target = target, Direction = direction,
            Damage = damage, NextHit = .35f
        });
    }

    private SpriteRenderer Rent()
    {
        if (!_available.TryPop(out SpriteRenderer view))
        {
            view = new GameObject("DungeonAttackEffect").AddComponent<SpriteRenderer>();
            view.transform.SetParent(_parent, false);
            view.sprite = _sprite;
            view.sortingOrder = 7;
        }
        view.gameObject.SetActive(true);
        return view;
    }

    private void Release(int index)
    {
        SpriteRenderer view = _active[index].View;
        view.gameObject.SetActive(false);
        _available.Push(view);
        _active.RemoveAt(index);
    }

    private static bool IsInsideCone(Effect effect, Vector2 player)
    {
        Vector2 offset = player - effect.Position;
        return offset.sqrMagnitude <= effect.Attack.Radius * effect.Attack.Radius
            && (offset.sqrMagnitude < .01f || Vector2.Dot(offset.normalized, effect.Direction) >= .65f);
    }

    private static void Explode(Vector2 position, float radius, Vector2 player, float amount, Action<float> damage)
    {
        if (Vector2.Distance(position, player) <= radius)
        {
            damage(amount);
        }
    }

    private static float DistanceToSegment(Vector2 point, Vector2 first, Vector2 last)
    {
        Vector2 segment = last - first;
        float ratio = segment.sqrMagnitude > 0f
            ? Mathf.Clamp01(Vector2.Dot(point - first, segment) / segment.sqrMagnitude) : 0f;
        return Vector2.Distance(point, first + segment * ratio);
    }
}
