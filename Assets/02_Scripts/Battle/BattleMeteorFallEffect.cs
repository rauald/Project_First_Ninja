using UnityEngine;

// 유성낙화의 두루마리, 낙하, 충돌, 불길을 전투 화면에
// 순서대로 그린다.
public sealed class BattleMeteorFallEffect : MonoBehaviour
{
    // 두루마리 끝
    private const float SCROLL_END = .75f;
    // FALL 시작
    private const float FALL_START = .9f;
    // 충돌
    private const float IMPACT = 1.8f;
    // 불 SPREAD
    private const float FIRE_SPREAD = 1.45f;
    // 지면 불 격자
    private const int GROUND_FIRE_GRID = 13;
    // FRAGMENT 개수
    private const int FRAGMENT_COUNT = 9;

    // amber 색상
    private static readonly Color _amber = new(1f, .53f, .12f);
    // hot 색상
    private static readonly Color _hot = new(1f, .91f, .63f);

    // 유성낙화 전용 스프라이트를 컷신 이후 시간에 맞춰
    // 이동하고 표시한다.
    // 두루마리
    private SpriteRenderer _scroll;
    // 연기
    private SpriteRenderer _smoke;
    // rock
    private SpriteRenderer _rock;
    // 섬광
    private SpriteRenderer _flash;
    // fragments 배열
    private readonly SpriteRenderer[] _fragments = new SpriteRenderer[FRAGMENT_COUNT];
    // 바닥 불길은 카메라와 독립된 맵 위치를 사용한다.
    // 지면 불 루트 트랜스폼
    private Transform _groundFireRoot;
    // 전장 중심 벡터
    private Vector3 _mapCenter;
    // 불 Cell 크기
    private float _fireCellSize;
    // 지면 불 배열
    private readonly GroundFirePatch[] _groundFire = new GroundFirePatch[GROUND_FIRE_GRID * GROUND_FIRE_GRID];

    private struct GroundFirePatch
    {
        // 표시객체
        public SpriteRenderer View;
        // Ignition 대기
        public float IgnitionDelay;
    }
    // shockwave
    private SpriteRenderer _shockwave;

    // 두루마리와 바위는 한 장씩 표시하며 충돌 뒤에만 파편과
    // 불꽃을 사용한다.
    /// <summary>
    /// 전투 운석 추락 효과 초기화
    /// </summary>
    /// <param name="scroll">
    /// 두루마리 스프라이트
    /// </param>
    /// <param name="smoke">
    /// 연기 스프라이트
    /// </param>
    /// <param name="meteorBody">
    /// 운석 몸체 스프라이트
    /// </param>
    /// <param name="debris">
    /// 파편 스프라이트
    /// </param>
    /// <param name="groundFire">
    /// 지면 불 배열
    /// </param>
    /// <param name="shockwave">
    /// 충격파 스프라이트
    /// </param>
    /// <param name="pixel">
    /// pixel 스프라이트
    /// </param>
    /// <param name="order">
    /// 순서
    /// </param>
    /// <param name="mapCenter">
    /// 전장 중심 벡터
    /// </param>
    /// <param name="mapHalfExtent">
    /// 전장 절반 영역
    /// </param>
    /// <param name="impactPoint">
    /// 충돌 지점
    /// </param>
    public void Initialize(Sprite scroll, Sprite smoke, Sprite meteorBody, Sprite debris, Sprite[] groundFire,
        Sprite shockwave, Sprite pixel, int order, Vector3 mapCenter, float mapHalfExtent, Vector3 impactPoint)
    {
        // 두루마리에 스프라이트 생성 설정
        _scroll = CreateSprite("Summoning_scroll", scroll, order);
        // 연기에 스프라이트 생성 설정
        _smoke = CreateSprite("Scroll_smoke", smoke, order + 2);
        // rock에 스프라이트 생성 설정
        _rock = CreateSprite("Meteor_core", meteorBody, order + 2);
        // 섬광에 스프라이트 생성 설정
        _flash = CreateSprite("Impact_flash", pixel, order + 3);

        // 반복인덱스 미만 fragments 길이 동안 반복
        // 반복인덱스
        for (int i = 0; i < _fragments.Length; i++)
        {
            // fragments 항목에 스프라이트 생성 설정
            _fragments[i] = CreateSprite("Meteor_fragment", debris, order + 1);
        }
        // 지면 불 준비
        PrepareGroundFire(groundFire, mapCenter, mapHalfExtent, impactPoint);

        // shockwave에 스프라이트 생성 설정
        _shockwave = CreateSprite("Meteor_impact_shockwave", shockwave, order + 2);
    }

    // 현재 카메라 위치를 기준으로 기존 불꽃의 점화 시각을
    // 다시 계산한다.
    /// <summary>
    /// 충돌 지점 설정
    /// </summary>
    /// <param name="impactPoint">
    /// 충돌 지점
    /// </param>
    internal void SetImpactPoint(Vector2 impactPoint)
    {
        // 지면 불 루트 같음 빈 참조 확인
        if (_groundFireRoot == null) return;
        // 시작점
        Vector2 origin = impactPoint - (Vector2)_mapCenter;
        // 절반
        float half = _fireCellSize * GROUND_FIRE_GRID * .5f;
        // farthest
        float farthest = new Vector2(half + Mathf.Abs(origin.x), half + Mathf.Abs(origin.y)).magnitude;
        // 반복인덱스 미만 지면 불 길이 동안 반복
        // 반복인덱스
        for (int i = 0; i < _groundFire.Length; i++)
        {
            // 표시객체
            var view = _groundFire[i].View;
            // 지면 불 항목 Ignition 대기에 거리 벡터 2
            // 나누기 farthest 곱하기 불 SPREAD 설정
            _groundFire[i].IgnitionDelay = Vector2.Distance(origin, view.transform.localPosition) / farthest * FIRE_SPREAD;
        }
    }

    // 화면 중앙을 낙하지점으로 삼아 각 단계의 표시 상태를
    // 갱신한다.
    /// <summary>
    /// 전투 운석 추락 효과 그리기
    /// </summary>
    /// <param name="age">
    /// 경과시간
    /// </param>
    /// <param name="width">
    /// 너비
    /// </param>
    /// <param name="height">
    /// 높이
    /// </param>
    public void Render(float age, float width, float height)
    {
        // 충돌 경과시간
        float impactAge = age - IMPACT;

        // 두루마리 하나를 좌우로 펼친 뒤 연기로 전환한다.
        _scroll.enabled = age < SCROLL_END && _scroll.sprite != null;
        // 두루마리 활성화 확인
        if (_scroll.enabled)
        {
            // opening
            float opening = Ease(age / .42f);
            // Place
            Place(_scroll, Vector2.zero, Mathf.Lerp(.1f, 1f, opening) * width * .71f,
                // 높이 곱하기 0.23 인수 전달
                height * .23f, 0f, Color.white);
        }
        // 연기 경과시간
        float smokeAge = age - SCROLL_END;
        // 연기 활성화에 연기 경과시간 패턴 일치 여부 그리고
        // 연기 스프라이트 다름 빈 참조 설정
        _smoke.enabled = smokeAge is >= 0f and < .60f && _smoke.sprite != null;
        // 연기 활성화 확인
        if (_smoke.enabled)
        {
            // puff
            float puff = Ease(smokeAge / .60f);
            // Place
            Place(_smoke, Vector2.up * puff * .55f, width * Mathf.Lerp(.48f, .93f, puff),
                // 높이 곱하기 보간 인수 전달
                height * Mathf.Lerp(.18f, .34f, puff), 0f, Fade(Color.white, 1f - puff));
        }

        // 불꽃 꼬리가 포함된 유성 한 개의 바위 중심이 화면
        // 중앙에 도달하도록 움직인다.
        // falling 여부
        bool falling = age is >= FALL_START and < IMPACT;
        // rock 활성화에 falling 그리고 rock
        // 스프라이트 다름 빈 참조 설정
        _rock.enabled = falling && _rock.sprite != null;
        // rock 활성화 확인
        if (_rock.enabled)
        {
            // 진행도
            float progress = (age - FALL_START) / (IMPACT - FALL_START);
            // 시작 벡터
            Vector2 start = new(width * .78f, height * .61f);
            // 벡터 2 보간 결과
            Vector2 position = Vector2.Lerp(start, Vector2.zero, progress * progress);
            // 방향
            Vector2 direction = start.normalized;
            // 크기
            float size = Mathf.Lerp(width * .23f, width * .38f, progress);
            // 각도
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 53f;
            // Place
            Place(_rock, position, size * 1.75f, size * 2.31f, angle, Color.white);
        }

        // 화면 충돌 섬광은 두루마리 소멸 때보다 강하게
        // 표시한다.
        // 섬광
        float flash = Mathf.Max(Flash(smokeAge, .14f) * .18f, Flash(impactAge, .26f) * .57f);
        // 섬광 활성화에 섬광 초과 0 설정
        _flash.enabled = flash > 0f;
        // 섬광 활성화 확인
        if (_flash.enabled)
        {
            // Place
            Place(_flash, Vector2.zero, width * 1.12f, height * 1.12f, 0f, Fade(_hot, flash));
        }

        // 충돌 그리기
        RenderImpact(impactAge, width, height);
        // 불 그리기
        RenderFire(impactAge);
    }

    // 충돌 지점에서 원형 충격파와 바위 파편을 퍼뜨린다.
    /// <summary>
    /// 충돌 그리기
    /// </summary>
    /// <param name="age">
    /// 경과시간
    /// </param>
    /// <param name="width">
    /// 너비
    /// </param>
    /// <param name="height">
    /// 높이
    /// </param>
    private void RenderImpact(float age, float width, float height)
    {
        // shockwave 활성화에 경과시간 패턴 일치 여부
        // 그리고 shockwave 스프라이트 다름 빈 참조 설정
        _shockwave.enabled = age is >= 0f and < .82f && _shockwave.sprite != null;
        // shockwave 활성화 확인
        if (_shockwave.enabled)
        {
            // 시간
            float time = age / .82f;
            // 반경
            float radius = Mathf.Lerp(.15f, Mathf.Sqrt(width * width + height * height) * .53f, Ease(time));
            // 색상
            Color color = Fade(Color.Lerp(_hot, _amber, time), (1f - time) * (1f - time));
            // Place
            Place(_shockwave, Vector2.zero, radius * 2.55f, radius * 3.06f, 0f, color);
        }

        // 반복인덱스 미만 fragments 길이 동안 반복
        // 반복인덱스
        for (int i = 0; i < _fragments.Length; i++)
        {
            // fragment
            SpriteRenderer fragment = _fragments[i];
            // fragment 활성화에 경과시간 패턴 일치 여부
            // 그리고 fragment 스프라이트 다름 빈 참조 설정
            fragment.enabled = age is >= 0f and < .95f && fragment.sprite != null;
            // 반대 fragment 활성화 확인
            if (!fragment.enabled)
            {
                // 다음 반복 항목으로 이동
                continue;
            }

            // 시간
            float time = age / .95f;
            // 위치
            Vector2 position = Direction(i * 2.4f) * (Ease(time) * (1.25f + i % 4 * .6f));
            // 크기
            float size = width * (.055f + i % 3 * .018f) * Mathf.Lerp(1f, .38f, time);
            // Place
            Place(fragment, position, size * 1.3f, size, i * 41f + time * 150f,
                // 페이드 인수 전달
                Fade(Color.Lerp(_amber, new Color(.41f, .25f, .21f), time), 1f - time));
        }
    }

    // 바닥 스프라이트 네 종류를 맵 격자에 나누고
    // 낙하지점과의 거리로 점화 시간을 정한다.
    /// <summary>
    /// 지면 불 준비
    /// </summary>
    /// <param name="sprites">
    /// 스프라이트목록
    /// </param>
    /// <param name="mapCenter">
    /// 전장 중심 벡터
    /// </param>
    /// <param name="halfExtent">
    /// 절반 영역
    /// </param>
    /// <param name="impactPoint">
    /// 충돌 지점
    /// </param>
    private void PrepareGroundFire(Sprite[] sprites, Vector3 mapCenter, float halfExtent, Vector3 impactPoint)
    {
        // 스프라이트목록 같음 빈 참조 또는 스프라이트목록 길이
        // 같음 0 확인
        if (sprites == null || sprites.Length == 0)
        {
            // 함수 실행 종료
            return;
        }

        // 지면 불 루트에 트랜스폼 설정
        _groundFireRoot = new GameObject("Meteor_map_ground_fire").transform;
        // 부모 설정
        _groundFireRoot.SetParent(transform, false);
        // 전장 중심에 전장 중심 설정
        _mapCenter = mapCenter;
        // 지면 불 루트 위치에 전장 중심 설정
        _groundFireRoot.position = _mapCenter;
        // 불 Cell 크기에 절반 영역 곱하기 2 나누기 지면
        // 불 격자 설정
        _fireCellSize = halfExtent * 2f / GROUND_FIRE_GRID;
        // 시작점
        Vector2 origin = impactPoint - _mapCenter;
        // 최대 거리
        float maxDistance = new Vector2(halfExtent + Mathf.Abs(origin.x), halfExtent + Mathf.Abs(origin.y)).magnitude;
        // 세로 미만 지면 불 격자 동안 반복
        // 세로 좌표
        for (int y = 0; y < GROUND_FIRE_GRID; y++)
        {
            // 가로 미만 지면 불 격자 동안 반복
            // 가로 좌표
            for (int x = 0; x < GROUND_FIRE_GRID; x++)
            {
                // 인덱스
                int index = y * GROUND_FIRE_GRID + x;
                // 표시객체
                var view = new GameObject("Ground_fire_patch").AddComponent<SpriteRenderer>();
                // 부모 설정
                view.transform.SetParent(_groundFireRoot, false);
                // 표시객체 스프라이트에 스프라이트목록 항목 설정
                view.sprite = sprites[(x + y * 3) % sprites.Length];
                // 표시객체 정렬 순서에 음수 10 설정
                view.sortingOrder = -10;
                // 표시객체 활성화에 거짓 설정
                view.enabled = false;

                // 불꽃이 규칙적인 격자로 보이지 않도록 셀 안에서 위치와
                // 회전을 조금 다르게 한다.
                // 오프셋
                Vector2 offset = new(Mathf.Sin(index * 5.37f), Mathf.Cos(index * 3.19f));
                // 위치
                Vector2 position = (new Vector2(x + .5f, y + .5f) + offset * .14f) * _fireCellSize
                    // 벡터 2 처리
                    - Vector2.one * halfExtent;
                // 트랜스폼 로컬 위치에 위치 설정
                view.transform.localPosition = position;
                // 트랜스폼 로컬 회전에 Euler Quaternion
                // 설정
                view.transform.localRotation = Quaternion.Euler(0f, 0f, index * 137.508f);
                // 대상 쪽을 보도록 좌우 방향 설정
                view.flipX = (x + y) % 2 == 0;
                // 대기
                float delay = Vector2.Distance(origin, position) / maxDistance * FIRE_SPREAD;
                // 지면 불 항목에 지면 불 Patch 생성 설정
                _groundFire[index] = new GroundFirePatch { View = view, IgnitionDelay = delay };
            }
        }
    }

    // 낙하지점에서 멀어지는 순서로 점화하고 이미 탄 곳에는
    // 낮은 불길을 남긴다.
    /// <summary>
    /// 불 그리기
    /// </summary>
    /// <param name="age">
    /// 경과시간
    /// </param>
    private void RenderFire(float age)
    {
        // 지면 불 루트 같음 빈 참조 확인
        if (_groundFireRoot == null)
        {
            // 함수 실행 종료
            return;
        }

        // 충돌 카메라가 움직여도 불길의 월드 좌표는 맵에
        // 고정한다.
        _groundFireRoot.position = _mapCenter;
        // 페이드
        float fade = Mathf.Clamp01((3.2f - age) / .55f);
        // 반복인덱스 미만 지면 불 길이 동안 반복
        // 반복인덱스
        for (int i = 0; i < _groundFire.Length; i++)
        {
            // patch
            GroundFirePatch patch = _groundFire[i];
            // flame
            SpriteRenderer flame = patch.View;
            // 경과시간
            float elapsed = age - patch.IgnitionDelay;
            // flame 활성화에 계산값 초과 계산값 그리고 계산값
            // 초과 계산값 그리고 flame 스프라이트 다름 빈 참조
            // 설정
            flame.enabled = elapsed > 0f && fade > 0f && flame.sprite != null;
            // 반대 flame 활성화 확인
            if (!flame.enabled)
            {
                // 다음 반복 항목으로 이동
                continue;
            }

            // grow
            float grow = Mathf.SmoothStep(0f, 1f, elapsed / .42f);
            // 맥동
            float pulse = 1f + .045f * Mathf.Sin(age * 13f + i * 1.37f);
            // 너비
            float width = _fireCellSize * Mathf.Lerp(.26f, 1.44f, grow) * pulse;
            // 경계
            Bounds bounds = flame.sprite.bounds;
            // 비율
            float scale = width / Mathf.Max(bounds.size.x, bounds.size.y);
            // 트랜스폼 로컬 비율에 벡터 3 one 곱하기 비율 설정
            flame.transform.localScale = Vector3.one * scale;
            // flame 색상에 페이드 설정
            flame.color = Fade(Color.white, Mathf.Lerp(.58f, 1f, 1f - Mathf.Clamp01(elapsed / 1.8f)) * grow * fade);
        }
    }


    // 충돌에 맞춰 카메라를 짧게 흔들며 후속 프레임에
    // 이동값을 남기지 않는다.
    /// <summary>
    /// 카메라 오프셋 조회
    /// </summary>
    /// <param name="age">
    /// 경과시간
    /// </param>
    /// <returns>
    /// 카메라 오프셋
    /// </returns>
    public Vector2 GetCameraOffset(float age)
    {
        // 시간
        float time = age - IMPACT;
        if (time is < 0f or >= .32f)
        {
            return Vector2.zero;
        }
        // 강도
        float strength = 1f - time / .32f;
        return new Vector2(Mathf.Sin(time * 112f), Mathf.Cos(time * 98f)) * (.2f * strength * strength);
    }

    // 장면에 놓을 스프라이트를 애니메이션 시작 전 비활성으로
    // 준비한다.
    /// <summary>
    /// 스프라이트 생성
    /// </summary>
    /// <param name="spriteName">
    /// 스프라이트 이름
    /// </param>
    /// <param name="sprite">
    /// 스프라이트
    /// </param>
    /// <param name="order">
    /// 순서
    /// </param>
    /// <returns>
    /// 스프라이트
    /// </returns>
    private SpriteRenderer CreateSprite(string spriteName, Sprite sprite, int order)
    {
        // 표시객체
        var view = new GameObject(spriteName).AddComponent<SpriteRenderer>();
        // 부모 설정
        view.transform.SetParent(transform, false);
        // 표시객체 스프라이트에 스프라이트 설정
        view.sprite = sprite;
        // 표시객체 정렬 순서에 순서 설정
        view.sortingOrder = order;
        // 표시객체 활성화에 거짓 설정
        view.enabled = false;
        // 표시객체 반환
        return view;
    }

    // 원본 픽셀 밀도에 관계없이 스프라이트에 월드 폭과
    // 높이를 적용한다.
    /// <summary>
    /// 배치
    /// </summary>
    /// <param name="view">
    /// 표시 객체
    /// </param>
    /// <param name="position">
    /// 위치
    /// </param>
    /// <param name="width">
    /// 너비
    /// </param>
    /// <param name="height">
    /// 높이
    /// </param>
    /// <param name="angle">
    /// 각도
    /// </param>
    /// <param name="color">
    /// 색상
    /// </param>
    private static void Place(SpriteRenderer view, Vector2 position, float width, float height, float angle, Color color)
    {
        // 반대 표시객체 활성화 확인
        if (!view.enabled)
        {
            // 함수 실행 종료
            return;
        }
        // 크기
        Vector3 size = view.sprite.bounds.size;
        // 트랜스폼 로컬 위치에 위치 설정
        view.transform.localPosition = position;
        // 트랜스폼 로컬 비율에 벡터 3 생성 설정
        view.transform.localScale = new Vector3(width / size.x, height / size.y, 1f);
        // 트랜스폼 로컬 회전에 Euler Quaternion
        // 설정
        view.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        // 표시객체 색상에 색상 설정
        view.color = color;
    }

    /// <summary>
    /// 섬광
    /// </summary>
    /// <param name="age">
    /// 경과시간
    /// </param>
    /// <param name="duration">
    /// 지속시간
    /// </param>
    /// <returns>
    /// 섬광 결과
    /// </returns>
    private static float Flash(float age, float duration)
    {
        return age >= 0f ? Mathf.Pow(Mathf.Clamp01(1f - age / duration), 2f) : 0f;
    }

    /// <summary>
    /// 완화
    /// </summary>
    /// <param name="value">
    /// 값
    /// </param>
    /// <returns>
    /// 완화 결과
    /// </returns>
    private static float Ease(float value) => 1f - Mathf.Pow(1f - Mathf.Clamp01(value), 3f);
    /// <summary>
    /// 방향
    /// </summary>
    /// <param name="angle">
    /// 각도
    /// </param>
    /// <returns>
    /// 방향 결과
    /// </returns>
    private static Vector2 Direction(float angle) => new(Mathf.Cos(angle), Mathf.Sin(angle));
    /// <summary>
    /// 페이드
    /// </summary>
    /// <param name="value">
    /// 값 색상
    /// </param>
    /// <param name="alpha">
    /// 불투명도
    /// </param>
    /// <returns>
    /// 페이드 결과
    /// </returns>
    private static Color Fade(Color value, float alpha) => new(value.r, value.g, value.b, alpha);
}
