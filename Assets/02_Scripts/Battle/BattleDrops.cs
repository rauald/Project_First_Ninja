using System;
using System.Collections.Generic;
using UnityEngine;

internal sealed class BattleDrops
{
    private sealed class Drop
    {
        // 위치
        public Vector2 Position;
        // 스프라이트
        public Sprite Sprite;
        // 표시객체
        public SpriteRenderer View;
        // 유형
        public int Type;
        // 수량
        public int Amount;
        // Attracted 여부
        public bool IsAttracted;
        // Collect At 여부
        public float CanCollectAt;
    }

    // 드롭목록
    private readonly List<Drop> _drops = new();

    // 은자
    public long Silver { get; private set; }
    // 금자
    public long Gold { get; private set; }
    // 금자 나머지
    private int _goldRemainder;

    /// <summary>
    /// 은자 수집
    /// </summary>
    /// <param name="amount">
    /// 수량
    /// </param>
    /// <param name="bonus">
    /// 보너스
    /// </param>
    public void CollectSilver(int amount, int bonus)
    {
        Silver += Mathf.RoundToInt(amount * (1f + bonus / 1000f));
    }

    /// <summary>
    /// 금자 수집
    /// </summary>
    /// <param name="amount">
    /// 수량
    /// </param>
    /// <param name="bonus">
    /// 보너스
    /// </param>
    public void CollectGold(int amount, int bonus)
    {
        // 단위
        int units = amount * (1000 + bonus) + _goldRemainder;
        Gold += units / 1000;
        _goldRemainder = units % 1000;
    }

    // 대기중 획득 여부
    // 드롭 입력
    public bool HasPendingPickup => _drops.Exists(drop => drop.IsAttracted || Time.time < drop.CanCollectAt);

    // 전투 드롭목록 초기화
    public void Reset()
    {
        _drops.Clear();
        Silver = Gold = 0;
        _goldRemainder = 0;
    }

    /// <summary>
    /// 전투 드롭목록 소환
    /// </summary>
    /// <param name="pools">
    /// 풀목록
    /// </param>
    /// <param name="type">
    /// 유형
    /// </param>
    /// <param name="amount">
    /// 수량
    /// </param>
    /// <param name="position">
    /// 위치
    /// </param>
    /// <param name="experienceSprites">
    /// 경험치 스프라이트목록
    /// </param>
    /// <param name="silverSprite">
    /// 은자 스프라이트
    /// </param>
    /// <param name="goldSprite">
    /// 금자 스프라이트
    /// </param>
    public void Spawn(BattlePoolSetup pools, int type, int amount, Vector2 position,
        Sprite[] experienceSprites, Sprite silverSprite, Sprite goldSprite)
    {
        // 스프라이트
        Sprite sprite = type == 0 ? experienceSprites[BattlePoolSetup.GetExperienceIndex(amount)] : type == 1 ? silverSprite : goldSprite;
        // 드롭목록 드롭 생성 추가
        _drops.Add(new Drop
        {
            // 유형 계산
            Type = type, Amount = amount,
            // 위치 계산
            Position = position, Sprite = sprite,
            // 표시객체 계산
            View = BattleEnemyRoster.RentActor(pools.GetPickupPool(type, amount), "Pickup", sprite, position, .25f, 1),
            // 가능 Collect At 계산
            CanCollectAt = Time.time + (type == 0 ? .2f : 0f)
        // 이어진 식을 마무리
        });
    }

    /// <summary>
    /// 전투 드롭목록 수집
    /// </summary>
    /// <param name="pools">
    /// 풀목록
    /// </param>
    /// <param name="delta">
    /// 이번 프레임 경과 시간
    /// </param>
    /// <param name="player">
    /// 플레이어 위치
    /// </param>
    /// <param name="pickupRadius">
    /// 획득 반경
    /// </param>
    /// <param name="applyPickup">
    /// 적용 획득 콜백
    /// </param>
    public void Collect(BattlePoolSetup pools, float delta, Vector2 player, float pickupRadius,
        Func<int, int, bool> applyPickup)
    {
        // 반복인덱스 이상 0 동안 반복
        // 반복인덱스
        for (int i = _drops.Count - 1; i >= 0; i--)
        {
            // 드롭
            Drop drop = _drops[i];
            // 위치 위치
            Vector2 position = drop.Position;
            // 표시 슬롯이 꽉 차도 보상은 위치를 유지하며 정상적으로
            // 수집된다.
            if (drop.View == null)
                // 드롭 표시객체에 액터 대여 설정
                drop.View = BattleEnemyRoster.RentActor(pools.GetPickupPool(drop.Type, drop.Amount), "Pickup", drop.Sprite, position, .25f, 1);
            // 드롭 여부 Attracted 연산 제곱 길이 미만
            // 계산값 곱하기 계산값
            drop.IsAttracted |= (position - player).sqrMagnitude < pickupRadius * pickupRadius;
            // 반대 드롭 여부 Attracted 또는 시간 미만 드롭
            // 가능 Collect At 확인
            if (!drop.IsAttracted || Time.time < drop.CanCollectAt)
            {
                // 다음 반복 항목으로 이동
                continue;
            }
            // 드롭 위치에 대상 쪽 다음 위치 계산 설정
            drop.Position = Vector2.MoveTowards(position, player, 8f * delta);
            // 드롭 표시객체 다름 빈 참조 확인
            if (drop.View != null)
                // 트랜스폼 위치에 드롭 위치 설정
                drop.View.transform.position = drop.Position;
            // 제곱 길이 초과 0.09 확인
            if ((drop.Position - player).sqrMagnitude > .09f)
            {
                // 다음 반복 항목으로 이동
                continue;
            }

            // 드롭목록 지정 위치 항목 제거
            _drops.RemoveAt(i);
            // 드롭 표시객체 다름 빈 참조 확인
            if (drop.View != null)
                // 반환
                pools.GetPickupPool(drop.Type, drop.Amount).Return(drop.View);
            // 획득 적용 확인
            if (applyPickup(drop.Type, drop.Amount))
            {
                // 함수 실행 종료
                return;
            }
        }
    }
}
