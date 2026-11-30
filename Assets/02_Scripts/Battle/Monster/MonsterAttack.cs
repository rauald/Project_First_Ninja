using UnityEngine;

public sealed class MonsterAttack : MonoBehaviour
{
    // 공격 전환신호
    private static readonly int _attackTrigger = Animator.StringToHash("Attack");
    // 남은
    private float _remaining;

    // 재사용대기 초기화
    internal void ResetCooldown() => _remaining = 0f;

    /// <summary>
    /// 피해주기
    /// </summary>
    /// <param name="delta">
    /// 이번 프레임 경과 시간
    /// </param>
    internal void Tick(float delta) => _remaining -= delta;

    /// <summary>
    /// 공격 시도
    /// </summary>
    /// <param name="monster">
    /// 몬스터
    /// </param>
    /// <param name="animator">
    /// 애니메이터
    /// </param>
    /// <returns>
    /// 공격 성공 여부
    /// </returns>
    internal bool TryAttack(Monster monster, Animator animator)
    {
        if (_remaining > 0f)
        {
            return false;
        }

        _remaining = Mathf.Max(.3f, monster.AttackInterval / 10f);
        animator.SetTrigger(_attackTrigger);
        return true;
    }

    /// <summary>
    /// 피해 확률계산
    /// </summary>
    /// <param name="monster">
    /// 몬스터
    /// </param>
    /// <param name="stage">
    /// 스테이지
    /// </param>
    /// <returns>
    /// 피해 확률계산 결과
    /// </returns>
    internal float RollDamage(Monster monster, int stage)
    {
        // 패턴
        int pattern = monster.Grade == 3 ? Random.Range(0, 3) : 0;
        // 피해
        float damage = monster.AttackPower * monster.GetAttackMultiplier(pattern) / 1000f * (1f + stage * .035f);
        if (Random.value * 1000f < monster.CriticalChance)
        {
            damage *= 1f + monster.CriticalDamage / 1000f;
        }
        return damage;
    }
}
