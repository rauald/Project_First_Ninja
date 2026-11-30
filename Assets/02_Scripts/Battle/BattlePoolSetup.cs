using System.Collections;
using UnityEngine;

internal sealed class BattlePoolSetup
{
    // 몬스터 개수
    private const int MONSTER_COUNT = 200;
    // 경험치 색상 개수
    private const int EXPERIENCE_COLOR_COUNT = 5;
    // 경험치 개수 PER 색상
    private const int EXPERIENCE_COUNT_PER_COLOR = 50;
    // 은자 개수
    private const int SILVER_COUNT = 20;
    // 금자 개수
    private const int GOLD_COUNT = 10;
    // PREWARM PER 프레임
    private const int PREWARM_PER_FRAME = 20;
    // 몬스터 표식 이름
    internal const string MONSTER_MARK_NAME = "Kage_Mark";

    // pickups 배열
    private readonly ObjectPool<SpriteRenderer>[] _pickups = new ObjectPool<SpriteRenderer>[EXPERIENCE_COLOR_COUNT + 2];

    // 몬스터목록
    public ObjectPool<SpriteRenderer>[] Monsters { get; }
    // 상자목록
    public ObjectPool<SpriteRenderer> Chests { get; }

    /// <summary>
    /// 전투 풀 설정 초기화
    /// </summary>
    /// <param name="root">
    /// 루트 트랜스폼
    /// </param>
    /// <param name="markSprite">
    /// 표식 스프라이트
    /// </param>
    /// <param name="prefabs">
    /// 프리팹목록
    /// </param>
    public BattlePoolSetup(Transform root, Sprite markSprite, Monster[] prefabs)
    {
        // 매니저
        PoolManager manager = PoolManager.Instance;
        // 몬스터목록에 배열 생성 설정
        Monsters = new ObjectPool<SpriteRenderer>[prefabs.Length];
        // 프리팹 순회 항목
        foreach (Monster prefab in prefabs)
        {
            // 몬스터목록 항목에 씬 풀 생성 설정
            Monsters[prefab.DataId - 1] = manager.CreateScenePool(root,
                // 식의 값 인수 전달
                // 부모 입력
                parent => CreateMonster(parent, prefab, markSprite), 0);
        }
        // 상자목록에 씬 풀 생성 설정
        // 부모 입력
        Chests = manager.CreateScenePool(root, parent => CreateActor(parent), 0);
        // 인덱스 미만 pickups 길이 동안 반복
        // 인덱스
        for (int index = 0; index < _pickups.Length; index++)
        {
            // pickups 항목에 씬 풀 생성 설정
            // 부모 입력
            _pickups[index] = manager.CreateScenePool(root, parent => CreateActor(parent), 0);
        }
    }

    /// <summary>
    /// 전투 풀 설정 준비
    /// </summary>
    /// <param name="chestCount">
    /// 상자 개수
    /// </param>
    /// <returns>
    /// 처리 단계를 진행할 코루틴
    /// </returns>
    public IEnumerator Prepare(int chestCount)
    {
        // 풀 순회 항목
        foreach (ObjectPool<SpriteRenderer> pool in Monsters)
        {
            // 사전생성까지 대기
            yield return Prewarm(pool, MONSTER_COUNT / Monsters.Length);
        }
        // 사전생성까지 대기
        yield return Prewarm(Chests, chestCount);
        // 인덱스 미만 경험치 색상 개수 동안 반복
        // 인덱스
        for (int index = 0; index < EXPERIENCE_COLOR_COUNT; index++)
        {
            // 사전생성까지 대기
            yield return Prewarm(_pickups[index], EXPERIENCE_COUNT_PER_COLOR);
        }
        // 사전생성까지 대기
        yield return Prewarm(_pickups[EXPERIENCE_COLOR_COUNT], SILVER_COUNT);
        // 사전생성까지 대기
        yield return Prewarm(_pickups[EXPERIENCE_COLOR_COUNT + 1], GOLD_COUNT);
    }

    /// <summary>
    /// 획득 풀 조회
    /// </summary>
    /// <param name="type">
    /// 유형
    /// </param>
    /// <param name="amount">
    /// 수량
    /// </param>
    /// <returns>
    /// 획득 풀
    /// </returns>
    public ObjectPool<SpriteRenderer> GetPickupPool(int type, int amount)
    {
        // 인덱스
        int index = type == 0 ? GetExperienceIndex(amount) : EXPERIENCE_COLOR_COUNT + type - 1;
        return _pickups[index];
    }

    /// <summary>
    /// 경험치 인덱스 조회
    /// </summary>
    /// <param name="amount">
    /// 수량
    /// </param>
    /// <returns>
    /// 경험치 인덱스
    /// </returns>
    public static int GetExperienceIndex(int amount) => amount switch
    {
        2 => 1,
        3 => 2,
        5 => 3,
        200 => 4,
        _ => 0
    };

    // 전체 반환
    public void ReturnAll()
    {
        // 풀 순회 항목
        foreach (ObjectPool<SpriteRenderer> pool in Monsters)
        {
            pool.ReturnAll();
        }
        Chests.ReturnAll();
        // 풀 순회 항목
        foreach (ObjectPool<SpriteRenderer> pool in _pickups)
        {
            pool.ReturnAll();
        }
    }

    /// <summary>
    /// 전투 풀 설정 사전생성
    /// </summary>
    /// <param name="pool">
    /// 풀
    /// </param>
    /// <param name="count">
    /// 개수
    /// </param>
    /// <returns>
    /// 처리 단계를 진행할 코루틴
    /// </returns>
    private static IEnumerator Prewarm(ObjectPool<SpriteRenderer> pool, int count)
    {
        while (pool.AvailableCount < count)
        {
            pool.Prewarm(Mathf.Min(pool.AvailableCount + PREWARM_PER_FRAME, count));
            yield return null;
        }
    }

    /// <summary>
    /// 몬스터 생성
    /// </summary>
    /// <param name="parent">
    /// 부모 트랜스폼
    /// </param>
    /// <param name="prefab">
    /// 프리팹
    /// </param>
    /// <param name="markSprite">
    /// 표식 스프라이트
    /// </param>
    /// <returns>
    /// 몬스터
    /// </returns>
    private static SpriteRenderer CreateMonster(Transform parent, Monster prefab, Sprite markSprite)
    {
        // 몬스터
        SpriteRenderer monster = Object.Instantiate(prefab, parent).GetComponent<SpriteRenderer>();
        // 표식
        var marker = new GameObject(MONSTER_MARK_NAME);
        // 부모 설정
        marker.transform.SetParent(monster.transform, false);
        // 렌더러
        var renderer = marker.AddComponent<SpriteRenderer>();
        // 렌더러 스프라이트에 표식 스프라이트 설정
        renderer.sprite = markSprite;
        // 렌더러 정렬 순서에 9 설정
        renderer.sortingOrder = 9;
        // 표식 비활성화
        marker.SetActive(false);
        // 몬스터 반환
        return monster;
    }

    /// <summary>
    /// 액터 생성
    /// </summary>
    /// <param name="parent">
    /// 부모 트랜스폼
    /// </param>
    /// <returns>
    /// 액터
    /// </returns>
    private static SpriteRenderer CreateActor(Transform parent)
    {
        // 액터
        var actor = new GameObject("Pooled_Battle_Actor");
        actor.transform.SetParent(parent, false);
        return actor.AddComponent<SpriteRenderer>();
    }
}
