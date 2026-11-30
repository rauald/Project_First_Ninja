using System.Collections.Generic;
using UnityEngine;

// 진기폭발과 유성낙화를 Particle System으로
// 비교 재생한다.
public sealed class BattleAwakeningParticleEffect : MonoBehaviour
{
    // 기운 개수
    private const int ENERGY_COUNT = 76;
    // 전장 격자
    private const int MAP_GRID = 13;
    // GATHER 끝
    private const float GATHER_END = 1f;
    // ORBIT 끝
    private const float ORBIT_END = 1.5f;
    // SPREAD 끝
    private const float SPREAD_END = 2.4f;
    // 기운 충돌
    private const float ENERGY_IMPACT = 2.9f;
    // 두루마리 끝
    private const float SCROLL_END = .75f;
    // 운석 시작
    private const float METEOR_START = .9f;
    // 운석 충돌
    private const float METEOR_IMPACT = 1.8f;
    // 불 SPREAD
    private const float FIRE_SPREAD = 1.45f;

    // purple 색상
    private static readonly Color _purple = new(.68f, .27f, 1f);
    // amber 색상
    private static readonly Color _amber = new(1f, .53f, .12f);
    // hot 색상
    private static readonly Color _hot = new(1f, .91f, .63f);
    // 기운 색상목록
    private static readonly Color[] _energyColors = { new(.67f, .64f, .73f), new(.045f, .025f, .066f), _purple };

    // 발동 중 사용할 입자 시스템을 스프라이트와 렌더
    // 순서별로 나눈다.
    // 레이어목록
    private readonly List<Layer> _layers = new();
    // 기운
    private Layer _energy;
    // 섬광
    private Layer _flash;
    // 두루마리
    private Layer _scroll;
    // 연기
    private Layer _smoke;
    // 운석
    private Layer _meteor;
    // 파편
    private Layer _debris;
    // shockwave
    private Layer _shockwave;
    // 지면 불 배열
    private Layer[] _groundFire;
    // patches 배열
    private readonly GroundPatch[] _patches = new GroundPatch[MAP_GRID * MAP_GRID];

    private struct GroundPatch
    {
        // 위치
        public Vector2 Position;
        // Ignition 대기
        public float IgnitionDelay;
        // 이미지 인덱스
        public int ImageIndex;
    }

    // 기 조각과 섬광용 파티클 시스템을 준비한다.
    /// <summary>
    /// 기운 설정
    /// </summary>
    /// <param name="pixel">
    /// pixel 스프라이트
    /// </param>
    /// <param name="material">
    /// 머티리얼
    /// </param>
    /// <param name="order">
    /// 순서
    /// </param>
    public void ConfigureEnergy(Sprite pixel, Material material, int order)
    {
        _energy = AddLayer("Energy_Qi", pixel, material, order, 1500);
        _flash = AddLayer("Energy_flash", pixel, material, order - 1, 1);
    }

    // 유성낙화에 쓰는 기존 스프라이트와 맵 전체 불길의 점화
    // 위치를 준비한다.
    /// <summary>
    /// 운석 설정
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
    /// <param name="material">
    /// 머티리얼
    /// </param>
    /// <param name="order">
    /// 순서
    /// </param>
    /// <param name="map">
    /// 전장
    /// </param>
    /// <param name="impact">
    /// 충돌 벡터
    /// </param>
    public void ConfigureMeteor(Sprite scroll, Sprite smoke, Sprite meteorBody, Sprite debris, Sprite[] groundFire,
        Sprite shockwave, Sprite pixel, Material material, int order, BattleMap map, Vector2 impact)
    {
        // 두루마리에 레이어 추가 설정
        _scroll = AddLayer("Scroll", scroll, material, order, 1);
        // 연기에 레이어 추가 설정
        _smoke = AddLayer("Smoke", smoke, material, order + 2, 1);
        // 운석에 레이어 추가 설정
        _meteor = AddLayer("Single_meteor", meteorBody, material, order + 2, 1);
        // 파편에 레이어 추가 설정
        _debris = AddLayer("Debris", debris, material, order + 1, 9);
        // shockwave에 레이어 추가 설정
        _shockwave = AddLayer("Shockwave", shockwave, material, order + 2, 1);
        // 섬광에 레이어 추가 설정
        _flash = AddLayer("Meteor_flash", pixel, material, order + 3, 1);
        // 지면 불에 배열 생성 설정
        _groundFire = new Layer[groundFire.Length];
        // 반복인덱스 미만 지면 불 길이 동안 반복
        // 반복인덱스
        for (int i = 0; i < groundFire.Length; i++)
        {
            // 지면 불 항목에 레이어 추가 설정
            _groundFire[i] = AddLayer($"Ground_fire_{i}", groundFire[i], material, -10,
                // 계산값 나누기 지면 불 길이 더하기 전장 격자 인수
                // 전달
                (MAP_GRID * MAP_GRID + groundFire.Length - 1) / groundFire.Length + MAP_GRID);
        }

        // 점화 시각은 충돌 지점과 각 바닥 위치 사이의 실제
        // 거리로 구한다.
        // 중심 벡터
        Vector2 center = _mapCenter = map.transform.position;
        // 절반
        float half = map.HalfExtent;
        // cell
        float cell = half * 2f / MAP_GRID;
        // 로컬 충돌 벡터
        Vector2 localImpact = impact - center;
        // farthest
        float farthest = new Vector2(half + Mathf.Abs(localImpact.x), half + Mathf.Abs(localImpact.y)).magnitude;
        // 세로 미만 전장 격자 동안 반복
        // 세로 좌표
        for (int y = 0; y < MAP_GRID; y++)
        {
            // 가로 미만 전장 격자 동안 반복
            // 가로 좌표
            for (int x = 0; x < MAP_GRID; x++)
            {
                // 반복인덱스
                int i = y * MAP_GRID + x;
                // jitter 벡터
                Vector2 jitter = new(Mathf.Sin(i * 5.37f), Mathf.Cos(i * 3.19f));
                // 위치
                Vector2 position = center + (new Vector2(x + .5f, y + .5f) + jitter * .14f) * cell - Vector2.one * half;
                // patches 항목에 지면 Patch 생성 설정
                _patches[i] = new GroundPatch
                {
                    // 위치 계산
                    Position = position,
                    // Ignition 대기 계산
                    IgnitionDelay = Vector2.Distance(impact, position) / farthest * FIRE_SPREAD,
                    // 이미지 인덱스 계산
                    ImageIndex = (x + y * 3) % groundFire.Length
                // 이어진 식을 마무리
                };
            }
        }
        // 불 Cell에 cell 설정
        _fireCell = cell;
    }

    // 불 Cell
    private float _fireCell;
    // 전장 중심 벡터
    private Vector2 _mapCenter;

    // 파티클 시스템을 유지한 채 이번 충돌 위치에 맞춰 점화
    // 시각을 초기화한다.
    /// <summary>
    /// 충돌 지점 설정
    /// </summary>
    /// <param name="impact">
    /// 충돌 벡터
    /// </param>
    internal void SetImpactPoint(Vector2 impact)
    {
        // 지면 불 같음 빈 참조 확인
        if (_groundFire == null) return;
        // 시작점
        Vector2 origin = impact - _mapCenter;
        // 절반
        float half = _fireCell * MAP_GRID * .5f;
        // farthest
        float farthest = new Vector2(half + Mathf.Abs(origin.x), half + Mathf.Abs(origin.y)).magnitude;
        // 반복인덱스 미만 patches 길이 동안 반복
        // 반복인덱스
        for (int i = 0; i < _patches.Length; i++)
            // patches 항목 Ignition 대기에 거리 벡터
            // 2 나누기 farthest 곱하기 불 SPREAD 설정
            _patches[i].IgnitionDelay = Vector2.Distance(impact, _patches[i].Position) / farthest * FIRE_SPREAD;
    }

    // 파티클을 전투 시계에 맞춰 갱신한다. 두 연출 모두
    // 같은 프레임에서 정지와 타격 시점을 맞춘다.
    /// <summary>
    /// 전투 각성기 입자 효과 그리기
    /// </summary>
    /// <param name="age">
    /// 경과시간
    /// </param>
    /// <param name="caster">
    /// 시전자 벡터
    /// </param>
    /// <param name="cameraCenter">
    /// 카메라 중심 벡터
    /// </param>
    /// <param name="width">
    /// 너비
    /// </param>
    /// <param name="height">
    /// 높이
    /// </param>
    /// <returns>
    /// 전투 각성기 입자 효과 그리기 결과
    /// </returns>
    public Vector2 Render(float age, Vector2 caster, Vector2 cameraCenter, float width, float height)
    {
        // 레이어 순회 항목
        foreach (Layer layer in _layers)
        {
            // 레이어 비우기
            layer.Clear();
        }

        // 흔들림 벡터
        Vector2 shake = _energy != null
            // 조건이 참일 때 사용할 값
            ? RenderEnergy(age, caster, cameraCenter, width, height)
            // 조건이 거짓일 때 사용할 값
            : RenderMeteor(age, cameraCenter, width, height);

        // 레이어 순회 항목
        foreach (Layer layer in _layers)
        {
            // 레이어 적용
            layer.Apply();
        }
        // 흔들림 반환
        return shake;
    }

    // 회색·검은색·보라색 기를 모으고, 공전과 확산 이후
    // 같은 시각에 터뜨린다.
    /// <summary>
    /// 기운 그리기
    /// </summary>
    /// <param name="age">
    /// 경과시간
    /// </param>
    /// <param name="caster">
    /// 시전자 벡터
    /// </param>
    /// <param name="center">
    /// 중심 벡터
    /// </param>
    /// <param name="width">
    /// 너비
    /// </param>
    /// <param name="height">
    /// 높이
    /// </param>
    /// <returns>
    /// 기운 그리기 결과
    /// </returns>
    private Vector2 RenderEnergy(float age, Vector2 caster, Vector2 center, float width, float height)
    {
        // 충돌
        float impact = age - ENERGY_IMPACT;
        // middle
        float middle = age - ORBIT_END;
        // middle 패턴 일치 여부 확인
        if (middle is >= 0f and < .65f)
        {
            // 보간에 사용하는 진행 비율
            float t = middle / .65f;
            // 고리
            Ring(caster, Mathf.Lerp(.12f, height * .45f, Ease(t)), .14f, Fade(_purple, .9f * (1f - t)), 48);
        }
        // 충돌 패턴 일치 여부 확인
        if (impact is >= 0f and < .28f)
        {
            // 섬광 중심 추가
            _flash.Add(center, width * 1.12f, height * 1.12f, 0f, Fade(_purple, .43f * Decay(impact, .28f)));
        }

        // 반복인덱스 미만 기운 개수 동안 반복
        // 반복인덱스
        for (int i = 0; i < ENERGY_COUNT; i++)
        {
            // 각도
            float angle = (i + Seed(i)) * 2f * Mathf.PI / ENERGY_COUNT;
            // spin
            float spin = Seed(i + 273) * 1.15f;
            // spread
            float spread = Mathf.Lerp(.42f, .97f, Seed(i + 180));
            // 크기
            float size = Mathf.Lerp(.075f, .16f, Seed(i + 341));
            // orbit
            float orbit = .62f + spread * .62f;
            // 끝 각도
            float endAngle = angle + spin * .72f + 2.25f;
            // 끝 Ray 벡터
            Vector2 endRay = Direction(endAngle);
            // stop 벡터
            Vector2 stop = center + new Vector2(endRay.x * width, endRay.y * height) * (.48f * spread);
            // launch 벡터
            Vector2 launch = caster + endRay * orbit * .64f;
            // 위치
            Vector2 position = stop;
            // 끝점
            Vector2 tail = Vector2.zero;
            // 색상
            Color color = _energyColors[i % _energyColors.Length];
            // edge 색상
            Color edge = i % 3 == 1 ? _energyColors[0] : color;

            // 경과시간 미만 GATHER 끝 확인
            if (age < GATHER_END)
            {
                // 보간에 사용하는 진행 비율
                float t = age / GATHER_END;
                // ray 벡터
                Vector2 ray = Direction(angle + spin * t * .72f);
                // 시작 벡터
                Vector2 start = center + new Vector2(ray.x * width, ray.y * height) * Mathf.Lerp(.54f, .74f, Seed(i + 92));
                // 위치에 벡터 2 보간 설정
                position = Vector2.Lerp(start, caster + ray * orbit, Ease(t));
                // 끝점에 ray 곱하기 계산값 더하기 계산값 설정
                tail = ray * (.12f + .44f * Mathf.Sin(t * Mathf.PI));
            }
            // 앞선 조건과 다른 경우
            else if (age < ORBIT_END)
            {
                // 보간에 사용하는 진행 비율
                float t = (age - GATHER_END) / (ORBIT_END - GATHER_END);
                // ray 벡터
                Vector2 ray = Direction(angle + spin * .72f + t * 2.25f);
                // 위치에 caster 더하기 ray 곱하기 보간 설정
                position = caster + ray * Mathf.Lerp(orbit, orbit * .64f, t);
                // 끝점에 벡터 2 생성 곱하기 보간 설정
                tail = new Vector2(ray.y, -ray.x) * Mathf.Lerp(.12f, .4f, t);
            }
            // 앞선 조건과 다른 경우
            else if (age < SPREAD_END)
            {
                // 보간에 사용하는 진행 비율
                float t = (age - ORBIT_END) / (SPREAD_END - ORBIT_END);
                // 위치에 벡터 2 보간 설정
                position = Vector2.Lerp(launch, stop, Ease(t));
                // 끝점에 정규화 곱하기 계산값 곱하기 계산값 설정
                tail = (launch - stop).normalized * (.58f * (1f - t));
            }

            // 충돌 미만 0 확인
            if (impact < 0f)
            {
                // 잔상
                Trail(position, tail, size * .50f, Fade(edge, .55f));
                // 기운 위치 추가
                _energy.Add(position, size * 1.35f, size * 1.35f, 45f, Fade(edge, .60f));
                // 기운 위치 추가
                _energy.Add(position, size, size, 45f, color);
            }
            // 앞선 조건과 다른 경우
            else if (impact < 1.1f)
            {
                // 페이드
                float fade = Decay(impact, 1.1f);
                // 반경
                float radius = .06f + Ease(impact / 1.1f) * (.52f + size * 2f);
                // 고리
                Ring(stop, radius, .06f, Fade(edge, .85f * fade), 12);
                // 충돌 미만 0.28 확인
                if (impact < .28f)
                {
                    // flare
                    float flare = size + .16f + Ease(impact / .28f) * .25f;
                    // 기운 stop 추가
                    _energy.Add(stop, flare, flare, 45f, Fade(Color.Lerp(edge, Color.white, .72f), Decay(impact, .28f)));
                }
                // ray 미만 5 동안 반복
                // ray
                for (int ray = 0; ray < 5; ray++)
                {
                    // 방향
                    Vector2 direction = Direction(endAngle + ray * Mathf.PI * .4f);
                    // 잔상
                    Trail(stop + direction * radius * .55f, direction * radius * .62f, .025f, Fade(edge, fade));
                }
            }
        }
        // 흔들림 반환
        return Shake(impact, .28f, .15f);
    }

    // 두루마리 하나, 유성 한 개와 충돌 이후의 맵 전체
    // 불길을 별개 파티클로 표시한다.
    /// <summary>
    /// 운석 그리기
    /// </summary>
    /// <param name="age">
    /// 경과시간
    /// </param>
    /// <param name="center">
    /// 중심 벡터
    /// </param>
    /// <param name="width">
    /// 너비
    /// </param>
    /// <param name="height">
    /// 높이
    /// </param>
    /// <returns>
    /// 운석 그리기 결과
    /// </returns>
    private Vector2 RenderMeteor(float age, Vector2 center, float width, float height)
    {
        // 연기 경과시간
        float smokeAge = age - SCROLL_END;
        // 충돌
        float impact = age - METEOR_IMPACT;
        // 경과시간 미만 두루마리 끝 확인
        if (age < SCROLL_END)
        {
            // 두루마리 중심 추가
            _scroll.Add(center, width * .71f * Mathf.Lerp(.1f, 1f, Ease(age / .42f)), height * .23f, 0f, Color.white);
        }
        // 연기 경과시간 패턴 일치 여부 확인
        if (smokeAge is >= 0f and < .60f)
        {
            // puff
            float puff = Ease(smokeAge / .60f);
            // 연기 중심 더하기 계산값 곱하기 계산값 곱하기 0.55
            // 추가
            _smoke.Add(center + Vector2.up * puff * .55f, width * Mathf.Lerp(.48f, .93f, puff),
                // 높이 곱하기 보간 인수 전달
                height * Mathf.Lerp(.18f, .34f, puff), 0f, Fade(Color.white, 1f - puff));
        }
        // 경과시간 패턴 일치 여부 확인
        if (age is >= METEOR_START and < METEOR_IMPACT)
        {
            // 보간에 사용하는 진행 비율
            float t = (age - METEOR_START) / (METEOR_IMPACT - METEOR_START);
            // 시작 벡터
            Vector2 from = new(width * .78f, height * .61f);
            // 크기
            float size = Mathf.Lerp(width * .23f, width * .38f, t);
            // 회전
            float rotation = Mathf.Atan2(from.y, from.x) * Mathf.Rad2Deg - 53f;
            // 운석 중심 더하기 시작 곱하기 계산값 추가
            _meteor.Add(center + from * (1f - t * t), size * 1.75f, size * 2.31f, rotation, Color.white);
        }
        // 섬광
        float flash = Mathf.Max(Decay(smokeAge, .14f) * .18f, Decay(impact, .26f) * .57f);
        // 섬광 초과 0 확인
        if (flash > 0f)
        {
            // 섬광 중심 추가
            _flash.Add(center, width * 1.12f, height * 1.12f, 0f, Fade(_hot, flash));
        }
        // 충돌 패턴 일치 여부 확인
        if (impact is >= 0f and < .82f)
        {
            // 보간에 사용하는 진행 비율
            float t = impact / .82f;
            // 반경
            float radius = Mathf.Lerp(.15f, new Vector2(width, height).magnitude * .53f, Ease(t));
            // shockwave 중심 추가
            _shockwave.Add(center, radius * 2.55f, radius * 3.06f, 0f,
                // 페이드 인수 전달
                Fade(Color.Lerp(_hot, _amber, t), Decay(impact, .82f)));
        }
        // 충돌 패턴 일치 여부 확인
        if (impact is >= 0f and < .95f)
        {
            // 보간에 사용하는 진행 비율
            float t = impact / .95f;
            // 반복인덱스 미만 9 동안 반복
            // 반복인덱스
            for (int i = 0; i < 9; i++)
            {
                // 크기
                float size = width * (.055f + i % 3 * .018f) * Mathf.Lerp(1f, .38f, t);
                // 위치
                Vector2 position = center + Direction(i * 2.4f) * (Ease(t) * (1.25f + i % 4 * .6f));
                // 파편 위치 추가
                _debris.Add(position, size * 1.3f, size, i * 41f + t * 150f, Fade(_amber, 1f - t));
            }
        }
        // 지면 불 길이 초과 0 그리고 충돌 패턴 일치 여부
        // 확인
        if (_groundFire.Length > 0 && impact is > 0f and < 3.2f)
        {
            // 페이드
            float fade = Mathf.Clamp01((3.2f - impact) / .55f);
            // 반복인덱스 미만 patches 길이 동안 반복
            // 반복인덱스
            for (int i = 0; i < _patches.Length; i++)
            {
                // patch
                GroundPatch patch = _patches[i];
                // 경과시간
                float elapsed = impact - patch.IgnitionDelay;
                // 경과시간 이하 0 확인
                if (elapsed <= 0f)
                {
                    // 다음 반복 항목으로 이동
                    continue;
                }
                // grow
                float grow = Mathf.SmoothStep(0f, 1f, elapsed / .42f);
                // 맥동
                float pulse = 1f + .045f * Mathf.Sin(impact * 13f + i * 1.37f);
                // 크기
                float size = _fireCell * Mathf.Lerp(.26f, 1.44f, grow) * pulse;
                // 불투명도
                float opacity = Mathf.Lerp(1f, .58f, Mathf.Clamp01(elapsed / 1.8f)) * grow * fade;
                // 지면 불 항목 patch 위치 추가
                _groundFire[patch.ImageIndex].Add(patch.Position, size, size, i * 137.508f, Fade(Color.white, opacity));
            }
        }
        // 흔들림 반환
        return Shake(impact, .32f, .2f);
    }

    // 특정 스프라이트를 쓰는 Particle System과
    // 프레임 버퍼를 등록한다.
    /// <summary>
    /// 레이어 추가
    /// </summary>
    /// <param name="layerName">
    /// 레이어 이름
    /// </param>
    /// <param name="sprite">
    /// 스프라이트
    /// </param>
    /// <param name="material">
    /// 머티리얼
    /// </param>
    /// <param name="sortingOrder">
    /// 정렬 순서
    /// </param>
    /// <param name="capacity">
    /// 용량
    /// </param>
    /// <returns>
    /// 레이어 추가 결과
    /// </returns>
    private Layer AddLayer(string layerName, Sprite sprite, Material material, int sortingOrder, int capacity)
    {
        // 호스트
        var host = new GameObject(layerName);
        host.transform.SetParent(transform, false);
        // 레이어
        var layer = new Layer(host, sprite, material, sortingOrder, capacity);
        _layers.Add(layer);
        return layer;
    }

    // 고리의 둘레를 짧은 파티클로 그려 충격파가 퍼지는
    // 형태를 만든다.
    /// <summary>
    /// 고리
    /// </summary>
    /// <param name="center">
    /// 중심 벡터
    /// </param>
    /// <param name="radius">
    /// 반경
    /// </param>
    /// <param name="width">
    /// 너비
    /// </param>
    /// <param name="color">
    /// 색상
    /// </param>
    /// <param name="count">
    /// 개수
    /// </param>
    private void Ring(Vector2 center, float radius, float width, Color color, int count)
    {
        // 반복인덱스
        for (int i = 0; i < count; i++)
        {
            // 각도
            float angle = i * Mathf.PI * 2f / count;
            _energy.Add(center + Direction(angle) * radius, radius * Mathf.PI * 2f / count * 1.12f,
                width, angle * Mathf.Rad2Deg + 90f, color);
        }
    }

    // 움직이는 기와 폭발 파편의 길쭉한 입자를 방향에
    // 맞춘다.
    /// <summary>
    /// 잔상
    /// </summary>
    /// <param name="position">
    /// 위치
    /// </param>
    /// <param name="tail">
    /// 끝점
    /// </param>
    /// <param name="width">
    /// 너비
    /// </param>
    /// <param name="color">
    /// 색상
    /// </param>
    private void Trail(Vector2 position, Vector2 tail, float width, Color color)
    {
        if (tail.sqrMagnitude > .001f)
        {
            _energy.Add(position + tail * .5f, tail.magnitude, width, Mathf.Atan2(tail.y, tail.x) * Mathf.Rad2Deg, color);
        }
    }

    /// <summary>
    /// 흔들림
    /// </summary>
    /// <param name="age">
    /// 경과시간
    /// </param>
    /// <param name="duration">
    /// 지속시간
    /// </param>
    /// <param name="strength">
    /// 강도
    /// </param>
    /// <returns>
    /// 흔들림 결과
    /// </returns>
    private static Vector2 Shake(float age, float duration, float strength) =>
        new Vector2(Mathf.Sin(age * 101f), Mathf.Cos(age * 119f)) * (strength * Decay(age, duration));

    /// <summary>
    /// 시드
    /// </summary>
    /// <param name="index">
    /// 인덱스
    /// </param>
    /// <returns>
    /// 시드 결과
    /// </returns>
    private static float Seed(int index) => Mathf.Repeat(Mathf.Sin(index * 71.971f + 13.75f) * 49731.776f, 1f);
    /// <summary>
    /// 완화
    /// </summary>
    /// <param name="x">
    /// 가로 좌표
    /// </param>
    /// <returns>
    /// 완화 결과
    /// </returns>
    private static float Ease(float x) => 1f - Mathf.Pow(1f - Mathf.Clamp01(x), 3f);
    /// <summary>
    /// Decay
    /// </summary>
    /// <param name="age">
    /// 경과시간
    /// </param>
    /// <param name="duration">
    /// 지속시간
    /// </param>
    /// <returns>
    /// Decay 결과
    /// </returns>
    private static float Decay(float age, float duration) => age < 0f ? 0f : Mathf.Pow(Mathf.Clamp01(1f - age / duration), 2f);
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
    /// <param name="color">
    /// 색상
    /// </param>
    /// <param name="alpha">
    /// 불투명도
    /// </param>
    /// <returns>
    /// 페이드 결과
    /// </returns>
    private static Color Fade(Color color, float alpha) => new(color.r, color.g, color.b, alpha);

    // 레이어 전용 머티리얼을 반환한다.
    // 전투 각성기 입자 효과 종료 시 자원 해제
    private void OnDestroy()
    {
        // 레이어 순회 항목
        foreach (Layer layer in _layers)
        {
            Destroy(layer.Material);
        }
    }

    // 입자 시스템에 현재 프레임의 월드 좌표와 스프라이트별
    // 크기를 전달한다.
    private sealed class Layer
    {
        // 시스템
        private readonly ParticleSystem _system;
        // 입자목록
        private readonly ParticleSystem.Particle[] _particles;
        // 피벗 오프셋
        private readonly Vector2 _pivotOffset;
        // 개수
        private int _count;
        // 머티리얼
        public Material Material { get; }

        /// <summary>
        /// 레이어 초기화
        /// </summary>
        /// <param name="host">
        /// 호스트
        /// </param>
        /// <param name="sprite">
        /// 스프라이트
        /// </param>
        /// <param name="material">
        /// 머티리얼
        /// </param>
        /// <param name="sortingOrder">
        /// 정렬 순서
        /// </param>
        /// <param name="capacity">
        /// 용량
        /// </param>
        public Layer(GameObject host, Sprite sprite, Material material, int sortingOrder, int capacity)
        {
            // 입자목록에 배열 생성 설정
            _particles = new ParticleSystem.Particle[capacity];
            // 호스트 비활성화
            host.SetActive(false);
            // 시스템에 컴포넌트 추가 설정
            _system = host.AddComponent<ParticleSystem>();
            // main
            var main = _system.main;
            // main play 시점 Awake에 거짓 설정
            main.playOnAwake = false;
            // main 시작 크기 3 D에 참 설정
            main.startSize3D = true;
            // main simulation Space에 입자 시스템
            // Simulation Space 월드 설정
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            // main 최대 입자목록에 용량 설정
            main.maxParticles = capacity;
            // emission
            var emission = _system.emission;
            // emission 활성화에 거짓 설정
            emission.enabled = false;
            // 모양
            var shape = _system.shape;
            // 모양 활성화에 거짓 설정
            shape.enabled = false;

            // 머티리얼에 머티리얼 생성 설정
            Material = new Material(material) { mainTexture = sprite.texture };
            // sheet
            var sheet = _system.textureSheetAnimation;
            // sheet 활성화에 참 설정
            sheet.enabled = true;
            // sheet 모드에 입자 시스템 애니메이션 모드
            // 스프라이트목록 설정
            sheet.mode = ParticleSystemAnimationMode.Sprites;
            // 스프라이트 추가
            sheet.AddSprite(sprite);
            // 렌더러
            var renderer = host.GetComponent<ParticleSystemRenderer>();
            // 렌더러 shared 머티리얼에 머티리얼 설정
            renderer.sharedMaterial = Material;
            // 렌더러 정렬 순서에 정렬 순서 설정
            renderer.sortingOrder = sortingOrder;
            // 렌더러 최대 입자 크기에 2 설정
            renderer.maxParticleSize = 2f;
            // 피벗 오프셋에 벡터 2 생성 설정
            _pivotOffset = new Vector2(.5f - sprite.pivot.x / sprite.rect.width, .5f - sprite.pivot.y / sprite.rect.height);
            // 호스트 활성화
            host.SetActive(true);
            // 시스템 재생
            _system.Play(false);
            // 일시정지 시스템
            _system.Pause(false);
        }

        // 레이어 비우기
        public void Clear() => _count = 0;

        /// <summary>
        /// 레이어 추가
        /// </summary>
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
        public void Add(Vector2 position, float width, float height, float angle, Color color)
        {
            // 개수 이상 입자목록 길이 또는 색상 첫번째 이하 0
            // 확인
            if (_count >= _particles.Length || color.a <= 0f)
            {
                // 함수 실행 종료
                return;
            }
            // 오프셋
            Vector2 offset = Vector2.Scale(_pivotOffset, new Vector2(width, height));
            // rotated 벡터
            Vector3 rotated = Quaternion.Euler(0f, 0f, angle) * offset;
            // 입자목록 항목에 입자 시스템 입자 생성 설정
            _particles[_count++] = new ParticleSystem.Particle
            {
                // 위치 계산
                position = (Vector3)position + rotated,
                // 시작 크기 3 D 계산
                startSize3D = new Vector3(width, height, 1f),
                // 회전 계산
                rotation = angle,
                // 시작 색상 계산
                startColor = color,
                // 시작 수명 계산
                startLifetime = 1f,
                // 남은 수명 계산
                remainingLifetime = 1f,
                // 무작위 시드 계산
                randomSeed = (uint)(_count + 1)
            // 이어진 식을 마무리
            };
        }

        // 레이어 적용
        public void Apply() => _system.SetParticles(_particles, _count);
    }
}
