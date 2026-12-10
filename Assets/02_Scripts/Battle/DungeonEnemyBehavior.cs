using System;
using UnityEngine;
using Enemy = BattleEnemyRoster.Enemy;

internal sealed class DungeonEnemyBehavior
{
    private float _elapsed;
    private float _attackDelay;
    private float _warning;
    private bool _hasUsedUltimate;
    private bool _useSecondAttack;
    private Vector2 _origin;
    private Vector2 _safePosition;
    private SpriteRenderer _safeZone;
    private SpriteRenderer _shield;
    private readonly DungeonAttackEffects _effects = new();
    private readonly DungeonUltimateVisual _ultimate = new();
    private int _ultimateCount;
    internal float SlowRemaining => _effects.SlowRemaining;
    internal DungeonAttackType LastAttack => _effects.LastAttack;
    internal int UltimateCount => _ultimateCount;

    internal void Reset()
    {
        HideSafeZone();
        _elapsed = 0f;
        _attackDelay = 1f;
        _warning = 0f;
        _hasUsedUltimate = _useSecondAttack = false;
        _ultimateCount = 0;
        _effects.Reset();
    }

    internal void Advance(Enemy enemy, Vector2 player, float delta, float slowMultiplier,
        float dodge, Action<Enemy, Vector2, Vector2> move, Action<Enemy> remove,
        Action<float> damage, Action lethal, Func<Vector2, Vector2> findSafePosition, BattleMap map, Camera camera)
    {
        if (_elapsed == 0f)
        {
            _origin = enemy.BodyPosition;
        }

        _elapsed += delta;
        _effects.Advance(delta, player, map, amount =>
        {
            if (UnityEngine.Random.value * 1000f >= dodge)
            {
                damage(amount);
            }
        });
        if (enemy.BurnTime > 0f)
        {
            enemy.Health -= enemy.BurnDamage * Mathf.Min(delta, enemy.BurnTime);
            enemy.BurnTime -= delta;
            if (enemy.Health <= 0f)
            {
                HideSafeZone();
                remove(enemy);
                return;
            }
        }

        float speed = enemy.Monster.MoveSpeed * .11f * (enemy.SlowTime > 0f ? 1f - slowMultiplier : 1f);
        enemy.SlowTime -= delta;
        if (enemy.Monster.DataId >= 27)
        {
            Vector2 offset = new(Mathf.Cos(_elapsed * .8f), Mathf.Sin(_elapsed * .8f));
            move(enemy, Vector2.MoveTowards(enemy.BodyPosition, _origin + offset * 2f, speed * delta), player);
            return;
        }

        if (_warning > 0f)
        {
            bool isProtected = Vector2.Distance(player, _safePosition) <= 1.25f;
            _shield.transform.position = player;
            _shield.gameObject.SetActive(isProtected);
            _safeZone.color = isProtected ? new Color(.5f, 1f, .85f, .85f) : new Color(.25f, .8f, 1f, .55f);
            _warning -= delta;
            _ultimate.Advance(Mathf.Clamp01(1f - _warning / 2.5f));
            if (_warning <= 0f)
            {
                _safeZone.gameObject.SetActive(false);
                _shield.gameObject.SetActive(false);
                _ultimate.Hide();
                enemy.Animator.SetTrigger("UltimateLand");
                if (!isProtected)
                {
                    lethal();
                }
            }
            return;
        }

        float healthRatio = enemy.Health / enemy.Monster.MaxHealth;
        if (!_hasUsedUltimate && healthRatio <= .3f)
        {
            _hasUsedUltimate = true;
            _ultimateCount++;
            _warning = 2.5f;
            _safePosition = findSafePosition(player);
            _safeZone.transform.position = _safePosition;
            _safeZone.gameObject.SetActive(true);
            _ultimate.Show(enemy.Monster.DataId, camera.transform.position,
                new Vector2(camera.orthographicSize * camera.aspect, camera.orthographicSize));
            enemy.Animator.SetTrigger("UltimateRise");
            return;
        }

        _attackDelay -= delta;
        bool isSecond = healthRatio <= .7f && _useSecondAttack;
        DungeonDragonAttack attack = DungeonDragonAttack.Get(enemy.Monster.DataId, isSecond);
        float range = Mathf.Max(attack.Range, enemy.BodyRadius + .45f);
        if (enemy.Controller.TryGetChaseDestination(player, range, speed, delta, enemy.View, out Vector2 destination))
        {
            move(enemy, destination, player);
            return;
        }

        if (_attackDelay > 0f)
        {
            return;
        }

        _attackDelay = Mathf.Max(.3f, enemy.Monster.AttackInterval / 10f);
        _useSecondAttack = healthRatio <= .7f && !isSecond;
        enemy.Animator.SetTrigger(isSecond ? "AttackSecond" : "Attack");
        _effects.Cast(attack, enemy.BodyPosition, player,
            enemy.Monster.AttackPower * enemy.Monster.GetAttackMultiplier(isSecond ? 1 : 0) / 1000f, map);
    }

    internal void Prepare(Transform parent, Sprite sprite, Sprite[] attackArt)
    {
        var marker = new GameObject("DungeonSafeZone");
        marker.transform.SetParent(parent, false);
        _safeZone = marker.AddComponent<SpriteRenderer>();
        _safeZone.sprite = sprite;
        _safeZone.sortingOrder = 8;
        marker.transform.localScale = Vector3.one * (2.5f / sprite.bounds.size.x);
        _shield = new GameObject("DungeonProtection").AddComponent<SpriteRenderer>();
        _shield.transform.SetParent(parent, false);
        _shield.sprite = sprite;
        _shield.color = new Color(.45f, .95f, 1f, .45f);
        _shield.sortingOrder = 9;
        _shield.transform.localScale = Vector3.one * (1.3f / sprite.bounds.size.x);
        _effects.Prepare(parent, sprite);
        _ultimate.Prepare(parent, attackArt);
        HideSafeZone();
    }

    internal void HideSafeZone()
    {
        if (_safeZone != null)
        {
            _safeZone.gameObject.SetActive(false);
            _shield.gameObject.SetActive(false);
        }
        _effects.Reset();
        _ultimate.Hide();
    }
}
