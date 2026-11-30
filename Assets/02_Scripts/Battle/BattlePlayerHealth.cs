using UnityEngine;

internal sealed class BattlePlayerHealth
{
    // 현재
    public float Current { get; private set; }
    // 보호막
    private float _shield;

    /// <summary>
    /// 전투 플레이어 체력 초기화
    /// </summary>
    /// <param name="health">
    /// 체력
    /// </param>
    /// <param name="shield">
    /// 보호막
    /// </param>
    public void Reset(float health, float shield)
    {
        Current = health;
        _shield = shield;
    }

    /// <summary>
    /// 피해 적용
    /// </summary>
    /// <param name="damage">
    /// 피해
    /// </param>
    /// <returns>
    /// 피해 적용 결과
    /// </returns>
    public float ApplyDamage(float damage)
    {
        // absorbed
        float absorbed = Mathf.Min(_shield, damage);
        _shield -= absorbed;
        damage -= absorbed;
        Current = Mathf.Max(0f, Current - damage);
        return damage;
    }

    /// <summary>
    /// 회복
    /// </summary>
    /// <param name="amount">
    /// 수량
    /// </param>
    /// <param name="maxHealth">
    /// 최대 체력
    /// </param>
    /// <param name="maxShield">
    /// 최대 보호막
    /// </param>
    public void Heal(float amount, float maxHealth, float maxShield)
    {
        // healed
        float healed = Current + amount;
        _shield = Mathf.Min(_shield + Mathf.Max(0f, healed - maxHealth), maxShield);
        Current = Mathf.Min(maxHealth, healed);
    }

    /// <summary>
    /// Increase
    /// </summary>
    /// <param name="amount">
    /// 수량
    /// </param>
    public void Increase(float amount) => Current += amount;
}
