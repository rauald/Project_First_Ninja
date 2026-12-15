using UnityEngine;

public sealed class LobbyCharacterAnimation : MonoBehaviour
{
    // 공격 연출 주기
    private const float ATTACK_INTERVAL = 5f;
    // 공격 애니메이션 트리거
    private static readonly int ATTACK_TRIGGER = Animator.StringToHash("Attack");
    // 로비 캐릭터의 애니메이터
    [SerializeField] private Animator _characterAnimator;

    // 공격 연출 경과 시간
    private float _attackTimer;

    // 로비 진입 시 애니메이터를 초기화한다.
    private void OnEnable()
    {
        _attackTimer = 0f;
        _characterAnimator.Rebind();
        _characterAnimator.speed = 1.5f;
        _characterAnimator.Update(0f);
    }

    // 일정 시간마다 공격 연출을 재생한다.
    private void Update()
    {
        // 일시정지와 관계없이 시간을 누적한다.
        _attackTimer += Time.unscaledDeltaTime;
        // 공격 주기에 도달했는지 확인한다.
        if (_attackTimer < ATTACK_INTERVAL)
        {
            // 아직 공격할 시점이 아니다.
            return;
        }

        // 다음 공격에 남은 시간을 보존한다.
        _attackTimer %= ATTACK_INTERVAL;
        // 공격 애니메이션을 시작한다.
        _characterAnimator.SetTrigger(ATTACK_TRIGGER);
    }
}
