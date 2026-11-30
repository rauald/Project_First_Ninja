using System.Collections;
using System.Collections.Generic;
using UnityEngine;

internal sealed class BattleEnemyRoster
{
    // death 전환신호
    private static readonly int _deathTrigger = Animator.StringToHash("Death");
    // 몬스터목록
    private readonly List<Enemy> _enemies = new();
    // coroutine 소유자
    private readonly MonoBehaviour _coroutineOwner;
    // 풀목록
    private readonly BattlePoolSetup _pools;
    // 전장
    private readonly BattleMap _map;
    // 프리팹목록
    private readonly Monster[] _prefabs;
    // 스테이지목록
    private readonly CsvTable _stages;
    // 몬스터목록
    private readonly CsvTable _monsters;
    // defaults
    private readonly CsvTable _defaults;

    public sealed class Enemy
    {
        // 표시객체
        public SpriteRenderer View;
        // 애니메이터
        public Animator Animator;
        // 풀
        public ObjectPool<SpriteRenderer> Pool;
        // 상자 체력
        private float _chestHealth;
        // 체력
        public float Health
        {
            get => IsChest ? _chestHealth : Monster.Health;
            set
            {
                if (IsChest)
                {
                    _chestHealth = value;
                }
                else
                {
                    Monster.Health = value;
                }
            }
        }
        // 몬스터
        public Monster Monster;
        // 컨트롤러
        public MonsterController Controller;
        // 공격
        public MonsterAttack Attack;
        // 감속 시간
        public float SlowTime { get => Monster.SlowTime; set => Monster.SlowTime = value; }
        // 화상 시간
        public float BurnTime { get => Monster.BurnTime; set => Monster.BurnTime = value; }
        // 화상 피해
        public float BurnDamage { get => Monster.BurnDamage; set => Monster.BurnDamage = value; }
        // Marked By
        public int MarkedBy { get; private set; }
        // 표식 표시객체
        public GameObject MarkView;
        // 상자 여부
        public bool IsChest;
        // 경험치 보상
        public int ExperienceReward;
        // 파동
        public int Wave;
        // 몸체 반경
        public float BodyRadius;
        // 몸체 위치
        public Vector2 BodyPosition;

        /// <summary>
        /// 표식 설정
        /// </summary>
        /// <param name="skillId">
        /// 스킬 ID
        /// </param>
        public void SetMark(int skillId)
        {
            MarkedBy = skillId;
            MarkView.SetActive(skillId != 0);
        }
    }

    // 몬스터목록
    public IReadOnlyList<Enemy> Enemies => _enemies;

    /// <summary>
    /// 전투 몬스터 목록 초기화
    /// </summary>
    /// <param name="coroutineOwner">
    /// 코루틴 소유자
    /// </param>
    /// <param name="pools">
    /// 풀목록
    /// </param>
    /// <param name="map">
    /// 전장
    /// </param>
    /// <param name="prefabs">
    /// 프리팹목록
    /// </param>
    /// <param name="stages">
    /// 스테이지목록
    /// </param>
    /// <param name="monsters">
    /// 몬스터 목록
    /// </param>
    /// <param name="defaults">
    /// defaults
    /// </param>
    public BattleEnemyRoster(MonoBehaviour coroutineOwner, BattlePoolSetup pools, BattleMap map, Monster[] prefabs, CsvTable stages, CsvTable monsters, CsvTable defaults)
    {
        // coroutine 소유자에 coroutine 소유자
        // 설정
        _coroutineOwner = coroutineOwner;
        // 풀목록에 풀목록 설정
        _pools = pools;
        // 전장에 전장 설정
        _map = map;
        // 프리팹목록에 프리팹목록 설정
        _prefabs = prefabs;
        // 스테이지목록에 스테이지목록 설정
        _stages = stages;
        // 몬스터목록에 몬스터목록 설정
        _monsters = monsters;
        // defaults에 defaults 설정
        _defaults = defaults;
    }

    // 전투 몬스터 목록 초기화
    public void Reset()
    {
        // 몬스터 순회 항목
        foreach (Enemy enemy in _enemies)
        {
            if (!enemy.IsChest)
            {
                enemy.SetMark(0);
            }
        }
        _pools.ReturnAll();
        _enemies.Clear();
    }

    /// <summary>
    /// 상자목록 소환
    /// </summary>
    /// <param name="count">
    /// 개수
    /// </param>
    /// <param name="sprite">
    /// 스프라이트
    /// </param>
    public void SpawnChests(int count, Sprite sprite)
    {
        // 반복인덱스 미만 개수 동안 반복
        // 반복인덱스
        for (int i = 0; i < count; i++)
        {
            // 위치
            Vector2 position = Random.insideUnitCircle * (_map.HalfExtent - 1f);
            // 위치에 위치 정규화 곱하기 최댓값 설정
            position = position.normalized * Mathf.Max(2f, position.magnitude);
            // 풀
            var pool = _pools.Chests;
            // 상자
            var chest = RentActor(pool, "Chest", sprite, position, .7f, 1);
            // 상자 다름 빈 참조 확인
            if (chest != null)
            {
                // 몬스터목록 몬스터 생성 추가
                _enemies.Add(new Enemy { View = chest, Pool = pool, IsChest = true, Health = 12f });
            }
        }
    }

    /// <summary>
    /// 소환 시도
    /// </summary>
    /// <param name="stage">
    /// 스테이지
    /// </param>
    /// <param name="field">
    /// 열
    /// </param>
    /// <param name="experienceRow">
    /// 경험치 행
    /// </param>
    /// <param name="wave">
    /// 파동
    /// </param>
    /// <param name="player">
    /// 플레이어 위치
    /// </param>
    /// <param name="playerRadius">
    /// 플레이어 반경
    /// </param>
    /// <returns>
    /// 소환 성공 여부
    /// </returns>
    public bool TrySpawn(int stage, int field, int experienceRow, int wave, Vector2 player, float playerRadius)
    {
        // ID
        int id = _stages.GetInt(stage, field);
        // 스프라이트
        Sprite sprite = _prefabs[id - 1].GetComponent<SpriteRenderer>().sprite;
        // 높이
        float height = .72f + (field - 2) * .13f;
        // 반경
        float radius = BattleBodyCollision.GetRadius(sprite, height);
        // edge
        float edge = Mathf.Max(0f, _map.HalfExtent - Mathf.Max(1f, radius));
        // 기존 무작위 후보가 막혀 있으면 같은 생성 구역의 다른
        // 위치를 확인한다.
        // attempt
        for (int attempt = 0; attempt < 8; attempt++)
        {
            // along Edge
            float alongEdge = Random.Range(-edge, edge);
            // 위치
            Vector2 position = Random.Range(0, 4) switch
            {
                // 벡터 2 생성 선택
                0 => new Vector2(-edge, alongEdge),
                // 벡터 2 생성 선택
                1 => new Vector2(edge, alongEdge),
                // 벡터 2 생성 선택
                2 => new Vector2(alongEdge, -edge),
                // 벡터 2 생성 선택
                _ => new Vector2(alongEdge, edge)
            // 이어진 식을 마무리
            };
            // 반대 Occupy 가능여부 확인
            if (!BattleBodyCollision.CanOccupy(position, radius, _enemies, player, playerRadius))
            {
                // 다음 반복 항목으로 이동
                continue;
            }

            // 풀
            var pool = _pools.Monsters[id - 1];
            // 표시객체
            SpriteRenderer view = RentActor(pool, $"Monster_{id:00}", sprite, position, height, 2);
            // 표시객체 같음 빈 참조 확인
            if (view == null)
            {
                // 거짓 반환
                return false;
            }

            // 애니메이터
            Animator animator = view.GetComponent<Animator>();
            // 몬스터
            Monster monster = view.GetComponent<Monster>();
            // 스탯목록 불러오기
            monster.LoadStats(_monsters);
            // 공격
            MonsterAttack attack = view.GetComponent<MonsterAttack>();
            // 재사용대기 초기화
            attack.ResetCooldown();
            // 다시연결 애니메이터
            animator.Rebind();
            // 표식 트랜스폼
            Transform mark = view.transform.Find(BattlePoolSetup.MONSTER_MARK_NAME);
            // 표식 로컬 위치에 벡터 3 위 곱하기 계산값 더하기
            // 계산값 설정
            mark.localPosition = Vector3.up * (sprite.bounds.max.y + sprite.bounds.size.y * .20f);
            // 표식 스프라이트
            Sprite markSprite = mark.GetComponent<SpriteRenderer>().sprite;
            // 표식 로컬 비율에 벡터 3 one 곱하기 계산값 나누기
            // 계산값 설정
            mark.localScale = Vector3.one * (.24f / (view.transform.localScale.y * markSprite.bounds.size.y));
            // 게임 객체 비활성화
            mark.gameObject.SetActive(false);
            // 몬스터목록 몬스터 생성 추가
            _enemies.Add(new Enemy
            {
                // 표시객체 계산
                View = view, Animator = animator, Pool = pool,
                // 몬스터 계산
                Monster = monster, Controller = view.GetComponent<MonsterController>(), Attack = attack,
                // 파동 계산
                Wave = wave, ExperienceReward = _defaults.GetInt(experienceRow, 0),
                // 몸체 반경 계산
                BodyRadius = radius, BodyPosition = position, MarkView = mark.gameObject
            // 이어진 식을 마무리
            });
            // 참 반환
            return true;
        }
        // 거짓 반환
        return false;
    }

    /// <summary>
    /// 전투 몬스터 목록 진행
    /// </summary>
    /// <param name="delta">
    /// 이번 프레임 경과 시간
    /// </param>
    /// <param name="player">
    /// 플레이어 위치
    /// </param>
    /// <param name="playerRadius">
    /// 플레이어 반경
    /// </param>
    /// <param name="stage">
    /// 스테이지
    /// </param>
    /// <param name="slowMultiplier">
    /// 감속 배율
    /// </param>
    /// <param name="dodge">
    /// 회피
    /// </param>
    /// <param name="removeEnemy">
    /// 제거 몬스터
    /// </param>
    /// <param name="applyHit">
    /// 적용 타격
    /// </param>
    public void Advance(float delta, Vector2 player, float playerRadius, int stage, float slowMultiplier, float dodge,
        System.Action<Enemy> removeEnemy, System.Action<float> applyHit)
    {
        // 반복인덱스
        for (int i = _enemies.Count - 1; i >= 0; i--)
        {
            // 몬스터
            Enemy enemy = _enemies[i];
            if (!enemy.IsChest)
            {
                AdvanceEnemy(enemy, delta, player, playerRadius, stage, slowMultiplier, dodge, removeEnemy, applyHit);
            }
        }
    }

    /// <summary>
    /// 몬스터 진행
    /// </summary>
    /// <param name="enemy">
    /// 몬스터
    /// </param>
    /// <param name="delta">
    /// 이번 프레임 경과 시간
    /// </param>
    /// <param name="player">
    /// 플레이어 위치
    /// </param>
    /// <param name="playerRadius">
    /// 플레이어 반경
    /// </param>
    /// <param name="stage">
    /// 스테이지
    /// </param>
    /// <param name="slowMultiplier">
    /// 감속 배율
    /// </param>
    /// <param name="dodge">
    /// 회피
    /// </param>
    /// <param name="removeEnemy">
    /// 제거 몬스터
    /// </param>
    /// <param name="applyHit">
    /// 적용 타격
    /// </param>
    private void AdvanceEnemy(Enemy enemy, float delta, Vector2 player, float playerRadius,
        int stage, float slowMultiplier, float dodge,
        System.Action<Enemy> removeEnemy, System.Action<float> applyHit)
    {
        // 몬스터 화상 시간 초과 0 확인
        if (enemy.BurnTime > 0f)
        {
            // 몬스터 체력에서 몬스터 화상 피해 곱하기 최솟값 차감
            enemy.Health -= enemy.BurnDamage * Mathf.Min(delta, enemy.BurnTime);
            // 몬스터 체력 이하 0 확인
            if (enemy.Health <= 0f)
            {
                // 몬스터 제거
                removeEnemy(enemy);
                // 함수 실행 종료
                return;
            }
            // 몬스터 화상 시간에서 프레임경과시간 차감
            enemy.BurnTime -= delta;
        }
        // 속도
        float speed = enemy.SlowTime > 0f ? 1f - slowMultiplier : 1f;
        // 몬스터 감속 시간에서 프레임경과시간 차감
        enemy.SlowTime -= delta;
        // 피해주기 공격
        enemy.Attack.Tick(delta);
        // 공격 거리
        float attackDistance = Mathf.Max(.48f, enemy.BodyRadius + playerRadius + .01f);
        // 추적 목적지 조회 시도 확인
        if (enemy.Controller.TryGetChaseDestination(player, attackDistance, enemy.Monster.MoveSpeed * .11f * speed,
            // 프레임경과시간 인수 전달
            // 목적지 추출 값
            delta, enemy.View, out Vector2 destination))
        {
            // 컨트롤러 이동
            enemy.Controller.Move(enemy, destination, player, playerRadius, _map, _enemies);
            // 함수 실행 종료
            return;
        }
        // 반대 공격 시도 확인
        if (!enemy.Attack.TryAttack(enemy.Monster, enemy.Animator))
        {
            // 함수 실행 종료
            return;
        }
        // 값 곱하기 1000 이상 회피 확인
        if (Random.value * 1000f >= dodge)
        {
            // 타격 적용
            applyHit(enemy.Attack.RollDamage(enemy.Monster, stage));
        }
    }

    /// <summary>
    /// 생존 몬스터 목록 존재여부
    /// </summary>
    /// <param name="wave">
    /// 파동
    /// </param>
    /// <returns>
    /// 생존 몬스터 목록 존재여부
    /// </returns>
    public bool HasLivingMonsters(int wave)
    {
        // 몬스터 순회 항목
        foreach (Enemy enemy in _enemies)
        {
            if (!enemy.IsChest && enemy.Wave == wave)
            {
                return true;
            }
        }
        return false;
    }

    // 몬스터목록 비우기
    public void ClearMonsters()
    {
        // 인덱스
        for (int index = _enemies.Count - 1; index >= 0; index--)
        {
            // 몬스터
            Enemy enemy = _enemies[index];
            if (!enemy.IsChest)
            {
                _enemies.RemoveAt(index);
                PlayEnemyDeath(enemy);
            }
        }
    }

    /// <summary>
    /// 전투 몬스터 목록 제거
    /// </summary>
    /// <param name="enemy">
    /// 몬스터
    /// </param>
    public void Remove(Enemy enemy)
    {
        _enemies.Remove(enemy);
        if (enemy.IsChest)
        {
            enemy.Pool.Return(enemy.View);
        }
        else
        {
            PlayEnemyDeath(enemy);
        }
    }

    /// <summary>
    /// 몬스터 Death 재생
    /// </summary>
    /// <param name="enemy">
    /// 몬스터
    /// </param>
    private void PlayEnemyDeath(Enemy enemy)
    {
        enemy.SetMark(0);
        enemy.Animator.SetTrigger(_deathTrigger);
        enemy.View.sortingOrder = 0;
        _coroutineOwner.StartCoroutine(ReturnAfterDeath(enemy));
    }

    // 사망 연출이 끝나면 같은 슬롯을 다시 사용할 수 있다.
    /// <summary>
    /// 이후 Death 반환
    /// </summary>
    /// <param name="enemy">
    /// 몬스터
    /// </param>
    /// <returns>
    /// 처리 단계를 진행할 코루틴
    /// </returns>
    private IEnumerator ReturnAfterDeath(Enemy enemy)
    {
        yield return new WaitForSeconds(.65f);
        enemy.Pool.Return(enemy.View);
    }

    /// <summary>
    /// 액터 대여
    /// </summary>
    /// <param name="pool">
    /// 풀
    /// </param>
    /// <param name="actorName">
    /// 액터 이름
    /// </param>
    /// <param name="sprite">
    /// 스프라이트
    /// </param>
    /// <param name="position">
    /// 위치
    /// </param>
    /// <param name="height">
    /// 높이
    /// </param>
    /// <param name="sortingOrder">
    /// 정렬 순서
    /// </param>
    /// <returns>
    /// 액터 대여 결과
    /// </returns>
    public static SpriteRenderer RentActor(ObjectPool<SpriteRenderer> pool, string actorName, Sprite sprite,
        Vector2 position, float height, int sortingOrder)
    {
        // 표시객체
        var view = pool.Rent(position, Quaternion.identity);
        // 표시객체 같음 빈 참조 확인
        if (view == null)
            // 빈 참조 반환
            return null;

        // 게임 객체 이름에 액터 이름 설정
        view.gameObject.name = actorName;
        // 트랜스폼 로컬 비율에 벡터 3 one 곱하기 계산값
        // 나누기 계산값 설정
        view.transform.localScale = Vector3.one * (height / sprite.bounds.size.y);
        // 표시객체 스프라이트에 스프라이트 설정
        view.sprite = sprite;
        // 표시객체 색상에 색상 white 설정
        view.color = Color.white;
        // 표시객체 flip 가로에 표시객체 flip 세로 설정값
        // 거짓 설정
        view.flipX = view.flipY = false;
        // 표시객체 정렬 순서에 정렬 순서 설정
        view.sortingOrder = sortingOrder;
        // 표시객체 반환
        return view;
    }
}
