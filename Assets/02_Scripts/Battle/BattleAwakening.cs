using System;
using UnityEngine;

internal sealed class BattleAwakening
{
    // 효과
    private BattleAwakeningEffect _effect;
    // 풀
    private ObjectPool<BattleAwakeningEffect> _pool;
    // 경과시간
    private float _age;
    // 타격 Applied 여부
    private bool _hitApplied;

    // 시전 여부
    public bool HasCast { get; private set; }
    // Playing 여부
    public bool IsPlaying => _effect != null;
    // 카메라 오프셋
    public Vector2 CameraOffset => _effect != null ? _effect.CameraOffset : Vector2.zero;
    // 피해
    public float Damage { get; private set; }

    // 전투 각성기 초기화
    public void Reset()
    {
        _effect = null;
        _pool = null;
        HasCast = false;
    }

    /// <summary>
    /// 시작 시도
    /// </summary>
    /// <param name="pool">
    /// 풀
    /// </param>
    /// <param name="player">
    /// 플레이어 스프라이트
    /// </param>
    /// <param name="calculateDamage">
    /// 계산 피해 콜백
    /// </param>
    /// <returns>
    /// 시작 성공 여부
    /// </returns>
    public bool TryBegin(ObjectPool<BattleAwakeningEffect> pool, Sprite player, Func<float> calculateDamage)
    {
        // 효과에 풀 대여 설정
        _effect = pool.Rent(Vector3.zero, Quaternion.identity);
        // 효과 같음 빈 참조 확인
        if (_effect == null)
        {
            // 거짓 반환
            return false;
        }

        // 풀에 풀 설정
        _pool = pool;
        // 시전 시작
        _effect.BeginCast(player);
        // 보유 시전에 참 설정
        HasCast = true;
        // 소리 매니저 인스턴스 존재 시 각성기 재생
        SoundManager.Instance?.PlayAwakening();
        // 경과시간에 0 설정
        _age = 0f;
        // 타격 Applied에 거짓 설정
        _hitApplied = false;
        // 피해에 피해 계산 설정
        Damage = calculateDamage();
        // 참 반환
        return true;
    }

    /// <summary>
    /// 전투 각성기 진행
    /// </summary>
    /// <param name="delta">
    /// 이번 프레임 경과 시간
    /// </param>
    /// <param name="hitTargets">
    /// 타격 대상목록 콜백
    /// </param>
    /// <param name="allowRepeat">
    /// allow Repeat 여부
    /// </param>
    /// <returns>
    /// 전투 각성기 진행 여부
    /// </returns>
    public bool Advance(float delta, Action hitTargets, bool allowRepeat)
    {
        // 경과시간에 프레임경과시간 추가
        _age += delta;
        // Playing 여부
        bool isPlaying = _age < BattleAwakeningEffect.CUTSCENE_DURATION + BattleAwakeningEffect.EFFECT_DURATION;
        // 여부 Playing 확인
        if (isPlaying)
        {
            // 효과 그리기
            _effect.Render(_age, delta);
        }
        // 반대 타격 Applied 그리고 경과시간 이상 효과
        // 충돌 경과시간 확인
        if (!_hitApplied && _age >= _effect.ImpactAge)
        {
            // 타격 Applied에 참 설정
            _hitApplied = true;
            // Targets 타격
            hitTargets();
        }
        // 여부 Playing 확인
        if (isPlaying)
        {
            // 거짓 반환
            return false;
        }

        // 풀 반환
        _pool.Return(_effect);
        // 풀에 빈 참조 설정
        _pool = null;
        // 효과에 빈 참조 설정
        _effect = null;
        // 보유 시전에 반대 allow Repeat 설정
        HasCast = !allowRepeat;
        // 참 반환
        return true;
    }
}
