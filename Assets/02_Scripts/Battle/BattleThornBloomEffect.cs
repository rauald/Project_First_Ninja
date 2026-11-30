using System.Collections.Generic;
using UnityEngine;

// 넝쿨과 가시의 끝점을 전투 시계에 맞춰 움직이고 폭발
// 파편까지 같은 풀 객체에서 그린다.
internal sealed class BattleThornBloomEffect : MonoBehaviour
{
    // BURST 시간
    internal const float BURST_TIME = 4.34f;
    // RAYS
    private const int RAYS = 18;
    // 구간목록
    private const int SEGMENTS = 42;
    // bark 색상
    private static readonly Color _bark = new(.10f, .24f, .055f);
    // vine 색상
    private static readonly Color _vine = new(.47f, .79f, .14f);
    // tip 색상
    private static readonly Color _tip = new(.77f, .94f, .29f);
    // amber 색상
    private static readonly Color _amber = new(1f, .65f, .08f);
    // white 금자 색상
    private static readonly Color _whiteGold = new(1f, .97f, .65f);

    // 두 메시를 사용해 바닥 넝쿨은 캐릭터 뒤에, 가시와
    // 열매는 앞에 보이게 한다.
    // 지면
    private Geometry _ground;
    // canopy
    private Geometry _canopy;
    // 머티리얼
    private Material _material;
    // splinters
    private ParticleSystem _splinters;
    // spawn Splinters 여부
    private bool _spawnSplinters;
    // 마지막 경과시간
    private float _lastAge;
    // 전장 중심 벡터
    private Vector2 _mapCenter;
    // 절반
    private float _half;

    /// <summary>
    /// 전투 가시 만개 효과 초기화
    /// </summary>
    /// <param name="map">
    /// 전장
    /// </param>
    /// <param name="order">
    /// 순서
    /// </param>
    internal void Initialize(BattleMap map, int order)
    {
        // 전장 중심에 트랜스폼 위치 설정
        _mapCenter = map.transform.position;
        // 절반에 전장 절반 영역 설정
        _half = map.HalfExtent;
        // 머티리얼에 머티리얼 생성 설정
        _material = new Material(Shader.Find("Sprites/Default")) { mainTexture = Texture2D.whiteTexture };
        // 지면에 Geometry 생성 설정
        _ground = new Geometry(transform, "Creeping_thorn_vines", _material, -15);
        // canopy에 Geometry 생성 설정
        _canopy = new Geometry(transform, "Thorn_columns_and_fruit", _material, order);

        // 작은 잎과 씨앗은 한 시스템이 월드 좌표에서 한꺼번에
        // 방출한다.
        // emitter 인스턴스
        var emitter = new GameObject("Fruit_splinters");
        // emitter 비활성화
        emitter.SetActive(false);
        // 부모 설정
        emitter.transform.SetParent(transform, false);
        // splinters에 컴포넌트 추가 설정
        _splinters = emitter.AddComponent<ParticleSystem>();
        // main
        var main = _splinters.main;
        // main play 시점 Awake에 거짓 설정
        main.playOnAwake = false;
        // main simulation Space에 입자 시스템
        // Simulation Space 월드 설정
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        // main 최대 입자목록에 480 설정
        main.maxParticles = 480;
        // main gravity Modifier에 0.4 설정
        main.gravityModifier = .4f;
        // emission
        var emission = _splinters.emission;
        // emission 활성화에 거짓 설정
        emission.enabled = false;
        // 렌더러
        var renderer = emitter.GetComponent<ParticleSystemRenderer>();
        // 렌더러 shared 머티리얼에 머티리얼 설정
        renderer.sharedMaterial = _material;
        // 렌더러 정렬 순서에 순서 더하기 1 설정
        renderer.sortingOrder = order + 1;
        // emitter 활성화
        emitter.SetActive(true);
    }

    // 시전 시작
    internal void BeginCast()
    {
        _lastAge = 0f;
        _splinters.Clear(false);
    }

    /// <summary>
    /// 전투 가시 만개 효과 그리기
    /// </summary>
    /// <param name="age">
    /// 경과시간
    /// </param>
    /// <param name="caster">
    /// 시전자 벡터
    /// </param>
    internal void Render(float age, Vector2 caster)
    {
        // spawn Splinters에 경과시간 이상 BURST
        // 시간 그리고 마지막 경과시간 미만 BURST 시간 설정
        _spawnSplinters = age >= BURST_TIME && _lastAge < BURST_TIME;
        // 지면 비우기
        _ground.Clear();
        // canopy 비우기
        _canopy.Clear();
        // dissolve
        float dissolve = Ramp((age - BURST_TIME) / .59f);
        // ray 미만 RAYS 동안 반복
        // ray
        for (int ray = 0; ray < RAYS; ray++)
        {
            // 각도
            float angle = ray * (Mathf.PI * 2f / RAYS);
            // 방향
            Vector2 direction = Direction(angle);
            // 범위
            float range = MapReach(caster, direction);
            // 성장
            float growth = Ramp((age - .04f * (ray % 5)) / 1.23f);
            // Vine 추첨
            DrawVine(ray, caster, direction, range, growth * (1f - dissolve), 1f - dissolve);

            // 가시는 바닥 넝쿨의 실제 위치와 연결한다.
            // node
            for (int node = 0; node < 4; node++)
            {
                // 시드
                int seed = ray * 4 + node;
                // at
                float at = .21f + node * .218f + .036f * Noise(seed);
                // 앵커 벡터
                Vector2 anchor = VinePoint(caster, direction, range, ray, at);
                // 가시 추첨
                DrawThorn(age, seed, anchor, dissolve);
            }
        }
        // Upload 지면
        _ground.Upload();
        // Upload canopy
        _canopy.Upload();
        // 경과시간 이상 BURST 시간 확인
        if (age >= BURST_TIME)
            // Simulate splinters
            _splinters.Simulate(age - Mathf.Max(_lastAge, BURST_TIME), false, false, false);
        // 마지막 경과시간에 경과시간 설정
        _lastAge = age;
    }

    // 맵 경계까지만 뻗고, 넝쿨 끝과 잎은 시간에 따라 그
    // 위치에서 자란다.
    /// <summary>
    /// Vine 추첨
    /// </summary>
    /// <param name="ray">
    /// 광선
    /// </param>
    /// <param name="caster">
    /// 시전자 벡터
    /// </param>
    /// <param name="direction">
    /// 방향
    /// </param>
    /// <param name="range">
    /// 범위
    /// </param>
    /// <param name="growth">
    /// 성장
    /// </param>
    /// <param name="opacity">
    /// 불투명도
    /// </param>
    private void DrawVine(int ray, Vector2 caster, Vector2 direction, float range, float growth, float opacity)
    {
        // 성장 이하 0 확인
        if (growth <= 0f) return;
        // pieces
        int pieces = Mathf.CeilToInt(growth * SEGMENTS);
        // 이전 벡터
        Vector2 previous = caster;
        // 반복인덱스 이하 pieces 동안 반복
        // 반복인덱스
        for (int i = 1; i <= pieces; i++)
        {
            // 보간에 사용하는 진행 비율
            float t = Mathf.Min((float)i / SEGMENTS, growth);
            // 지점
            Vector2 point = VinePoint(caster, direction, range, ray, t);
            // thick
            float thick = Mathf.Lerp(.24f, .075f, t) * Mathf.Lerp(.55f, 1f, Mathf.Clamp01((growth - t) * 12f));
            // Stroke 지면
            _ground.Stroke(previous, point, thick, Fade(_bark, opacity));
            // highlight 벡터
            Vector2 highlight = Vector2.up * thick * .13f;
            // Stroke 지면
            _ground.Stroke(previous + highlight, point + highlight, thick * .56f, Fade(_vine, opacity));

            // 반복인덱스 나머지 3 같음 0 확인
            if (i % 3 == 0)
            {
                // along 벡터
                Vector2 along = (point - previous).normalized;
                // 측면 벡터
                Vector2 side = new Vector2(-along.y, along.x) * (i % 2 == 0 ? 1f : -1f);
                // 열기
                float open = Ramp((growth - t) * 22f);
                // leaf 벡터
                Vector2 leaf = Vector2.Lerp(along, side, .8f).normalized * (.35f + .23f * Noise(i + ray * 11)) * open;
                // Leaf 지면
                _ground.Leaf(point, leaf, Fade(_vine, opacity), Fade(_tip, opacity));

                // 긴 줄기에서 뻗는 곁가지를 짧은 곡선으로 이어 그린다.
                if (i % 9 == 0)
                {
                    // elbow 벡터
                    Vector2 elbow = ClampToMap(point + (along + side * .48f) * range * .061f * open);
                    // tip 벡터
                    Vector2 tip = ClampToMap(elbow + (along * .25f + side * .77f) * range * .064f * open);
                    // Stroke 지면
                    _ground.Stroke(point, elbow, .12f, Fade(_bark, opacity));
                    // Stroke 지면
                    _ground.Stroke(elbow, tip, .08f, Fade(_vine, opacity));
                    // Leaf 지면
                    _ground.Leaf(tip, side * .24f * open, Fade(_vine, opacity), Fade(_tip, opacity));
                }
            }
            // 이전에 지점 설정
            previous = point;
        }
    }

    /// <summary>
    /// 가시 추첨
    /// </summary>
    /// <param name="age">
    /// 경과시간
    /// </param>
    /// <param name="seed">
    /// 시드
    /// </param>
    /// <param name="anchor">
    /// 앵커 벡터
    /// </param>
    /// <param name="dissolve">
    /// dissolve
    /// </param>
    private void DrawThorn(float age, int seed, Vector2 anchor, float dissolve)
    {
        // 시작
        float start = 1.33f + Noise(seed + 3) * .32f;
        // emerge
        float emerge = Ramp((age - start) / .49f);
        // emerge 이하 0 확인
        if (emerge <= 0f) return;
        // 크기
        float size = .85f + .95f * Noise(seed + 37);
        // 높이
        float height = size * emerge * (1f - dissolve);
        // bend
        float bend = (Noise(seed + 77) - .5f) * size * .62f;
        // 불투명도
        float opacity = 1f - dissolve;
        // tip 벡터
        Vector2 tip = anchor + new Vector2(bend * emerge, height);

        // 돌출된 어두운 가시에 밝은 능선과 얇은 끝을 더한다.
        if (height > .01f)
        {
            // 왼쪽 벡터
            Vector2 left = anchor + Vector2.left * size * .23f * emerge;
            // 오른쪽 벡터
            Vector2 right = anchor + Vector2.right * size * .23f * emerge;
            // ridge 벡터
            Vector2 ridge = anchor + Vector2.up * height * .12f;
            // 삼각형 canopy
            _canopy.Triangle(left, ridge, tip, Fade(_bark, opacity));
            // 삼각형 canopy
            _canopy.Triangle(ridge, right, tip, Fade(new Color(.25f, .43f, .08f), opacity));
            // Stroke canopy
            _canopy.Stroke(ridge, tip, .045f * emerge, Fade(_tip, opacity * .68f));
        }

        // 새 덩굴은 가시 아래에서부터 세 바퀴를 따라
        // 기어오른다.
        // wrap
        float wrap = Ramp((age - start - .48f) / .96f);
        // 이전 벡터
        Vector2 previous = Coil(anchor, height, bend, size, 0f);
        // loops
        int loops = Mathf.CeilToInt(wrap * 32f);
        // 반복인덱스 이하 loops 그리고 높이 초과 0.01
        // 동안 반복
        // 반복인덱스
        for (int i = 1; i <= loops && height > .01f; i++)
        {
            // 보간에 사용하는 진행 비율
            float t = Mathf.Min(wrap, i / 32f);
            // 지점
            Vector2 point = Coil(anchor, height, bend, size, t);
            // Stroke canopy
            _canopy.Stroke(previous, point, .13f * size * (1f - t * .57f), Fade(_bark, opacity));
            // Stroke canopy
            _canopy.Stroke(previous, point + Vector2.up * .012f, .074f * size * (1f - t * .57f), Fade(_vine, opacity));
            // 이전에 지점 설정
            previous = point;
        }

        // fruit 미만 2 동안 반복
        // fruit
        for (int fruit = 0; fruit < 2; fruit++)
        {
            // at
            float at = fruit == 0 ? .34f : .68f;
            // 지점
            Vector2 point = Coil(anchor, size, bend, size, at) + Vector2.down * .12f;
            // ripen
            float ripen = Ramp((age - 3.05f - Noise(seed + fruit) * .23f) / .61f);
            // 경과시간 미만 BURST 시간 그리고 ripen 초과
            // 0 확인
            if (age < BURST_TIME && ripen > 0f)
                // Fruit 추첨
                DrawFruit(point, size * .18f * ripen, ripen);
            // 경과시간 이상 BURST 시간 확인
            if (age >= BURST_TIME)
                // Burst 추첨
                DrawBurst(age - BURST_TIME, point, size, seed * 2 + fruit);
            // spawn Splinters 확인
            if (_spawnSplinters)
                // Emit Splinters
                EmitSplinters(point, size, seed * 2 + fruit);
        }
    }

    /// <summary>
    /// Emit 가시조각
    /// </summary>
    /// <param name="center">
    /// 중심 벡터
    /// </param>
    /// <param name="size">
    /// 크기
    /// </param>
    /// <param name="seed">
    /// 시드
    /// </param>
    private void EmitSplinters(Vector2 center, float size, int seed)
    {
        // 반복인덱스 미만 3 동안 반복
        // 반복인덱스
        for (int i = 0; i < 3; i++)
        {
            // 방향
            Vector2 direction = Direction((Noise(seed) + i / 3f) * 2f * Mathf.PI);
            // 입자
            var particle = new ParticleSystem.EmitParams
            {
                // 위치 계산
                position = center,
                // velocity 계산
                velocity = direction * (1.9f + size),
                // 시작 수명 계산
                startLifetime = .34f + .19f * Noise(seed + i),
                // 시작 색상 계산
                startColor = i == 1 ? _amber : _tip,
                // 시작 크기 계산
                startSize = size * (.045f + .027f * i)
            // 이어진 식을 마무리
            };
            // Emit splinters
            _splinters.Emit(particle, 1);
        }
    }

    /// <summary>
    /// 열매 추첨
    /// </summary>
    /// <param name="center">
    /// 중심 벡터
    /// </param>
    /// <param name="radius">
    /// 반경
    /// </param>
    /// <param name="ripe">
    /// ripe
    /// </param>
    private void DrawFruit(Vector2 center, float radius, float ripe)
    {
        _canopy.Disc(center, new Vector2(radius * 1.45f, radius * 1.48f), Fade(_vine, ripe * .22f), 10);
        _canopy.Disc(center, new Vector2(radius, radius * 1.08f), Color.Lerp(_vine, _amber, ripe), 10);
        _canopy.Disc(center + new Vector2(-radius * .22f, radius * .24f),
            new Vector2(radius * .52f, radius * .50f), Fade(_whiteGold, .93f), 8);
    }

    // 모든 열매에 같은 시작 시간을 사용하고 빛과 잎은 서로
    // 다른 속도로 흩어진다.
    /// <summary>
    /// 폭발 추첨
    /// </summary>
    /// <param name="elapsed">
    /// 경과시간
    /// </param>
    /// <param name="center">
    /// 중심 벡터
    /// </param>
    /// <param name="size">
    /// 크기
    /// </param>
    /// <param name="seed">
    /// 시드
    /// </param>
    private void DrawBurst(float elapsed, Vector2 center, float size, int seed)
    {
        // 보간에 사용하는 진행 비율
        float t = Mathf.Clamp01(elapsed / .58f);
        // 불투명도
        float alpha = (1f - t) * (1f - t);
        // reach
        float reach = size * (.25f + 1.15f * Ramp(t));
        // Disc canopy
        _canopy.Disc(center, Vector2.one * reach * .55f, Fade(_amber, alpha * .38f), 12);
        // Disc canopy
        _canopy.Disc(center, Vector2.one * reach * .34f, Fade(_whiteGold, alpha), 10);
        // 반복인덱스 미만 7 동안 반복
        // 반복인덱스
        for (int i = 0; i < 7; i++)
        {
            // 방향
            Vector2 direction = Direction((i + Noise(seed)) * (Mathf.PI * 2f / 7f));
            // 오프셋
            Vector2 offset = direction * reach;
            // 삼각형 canopy
            _canopy.Triangle(center + Vector2.Perpendicular(direction) * reach * .15f,
                // 중심 빼기 계산값 곱하기 계산값 곱하기 0.15 인수
                // 전달
                center - Vector2.Perpendicular(direction) * reach * .15f, center + offset,
                // 페이드 인수 전달
                Fade(i % 2 == 0 ? _amber : _whiteGold, alpha));
            // Leaf canopy
            _canopy.Leaf(center + offset * (1f + t * 1.4f), direction * size * .16f,
                // 페이드 인수 전달
                Fade(_vine, 1f - t), Fade(_tip, 1f - t));
        }
    }

    /// <summary>
    /// Vine 지점
    /// </summary>
    /// <param name="caster">
    /// 시전자 벡터
    /// </param>
    /// <param name="direction">
    /// 방향
    /// </param>
    /// <param name="range">
    /// 범위
    /// </param>
    /// <param name="ray">
    /// 광선
    /// </param>
    /// <param name="t">
    /// 보간에 사용하는 진행 비율
    /// </param>
    /// <returns>
    /// Vine 지점 결과
    /// </returns>
    private Vector2 VinePoint(Vector2 caster, Vector2 direction, float range, int ray, float t)
    {
        // sway
        float sway = Mathf.Sin(t * 17f + ray * 1.2f) * Mathf.Sin(t * Mathf.PI) * Mathf.Min(range * .09f, 1.25f);
        return ClampToMap(caster + direction * (range * t) + Vector2.Perpendicular(direction) * sway);
    }

    /// <summary>
    /// 전장 Reach
    /// </summary>
    /// <param name="caster">
    /// 시전자 벡터
    /// </param>
    /// <param name="direction">
    /// 방향
    /// </param>
    /// <returns>
    /// 전장 Reach 결과
    /// </returns>
    private float MapReach(Vector2 caster, Vector2 direction)
    {
        // 로컬 벡터
        Vector2 local = caster - _mapCenter;
        // 가로
        float horizontal = Mathf.Abs(direction.x) < .001f ? float.MaxValue :
            // 절반 빼기 계산값 곱하기 계산값 계산
            (_half - local.x * Mathf.Sign(direction.x)) / Mathf.Abs(direction.x);
        // 세로
        float vertical = Mathf.Abs(direction.y) < .001f ? float.MaxValue :
            // 절반 빼기 계산값 곱하기 계산값 계산
            (_half - local.y * Mathf.Sign(direction.y)) / Mathf.Abs(direction.y);
        // 최댓값 반환
        return Mathf.Max(0f, Mathf.Min(horizontal, vertical));
    }

    /// <summary>
    /// 끝 전장 제한
    /// </summary>
    /// <param name="point">
    /// 지점
    /// </param>
    /// <returns>
    /// 끝 전장 제한 결과
    /// </returns>
    private Vector2 ClampToMap(Vector2 point) => new(
        Mathf.Clamp(point.x, _mapCenter.x - _half, _mapCenter.x + _half),
        Mathf.Clamp(point.y, _mapCenter.y - _half, _mapCenter.y + _half));

    /// <summary>
    /// Coil
    /// </summary>
    /// <param name="anchor">
    /// 앵커 벡터
    /// </param>
    /// <param name="height">
    /// 높이
    /// </param>
    /// <param name="bend">
    /// bend
    /// </param>
    /// <param name="width">
    /// 너비
    /// </param>
    /// <param name="t">
    /// 보간에 사용하는 진행 비율
    /// </param>
    /// <returns>
    /// Coil 결과
    /// </returns>
    private static Vector2 Coil(Vector2 anchor, float height, float bend, float width, float t) =>
        anchor + new Vector2(bend * t + Mathf.Sin(t * Mathf.PI * 6f) * width * (.27f - .17f * t), height * t * .89f);

    /// <summary>
    /// Ramp
    /// </summary>
    /// <param name="t">
    /// 보간에 사용하는 진행 비율
    /// </param>
    /// <returns>
    /// Ramp 결과
    /// </returns>
    private static float Ramp(float t) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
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
    /// 잡음
    /// </summary>
    /// <param name="seed">
    /// 시드
    /// </param>
    /// <returns>
    /// 잡음 결과
    /// </returns>
    private static float Noise(int seed) => Mathf.Repeat(Mathf.Sin(seed * 57.731f + 8.7f) * 42315.47f, 1f);
    /// <summary>
    /// 페이드
    /// </summary>
    /// <param name="color">
    /// 색상
    /// </param>
    /// <param name="opacity">
    /// 불투명도
    /// </param>
    /// <returns>
    /// 페이드 결과
    /// </returns>
    private static Color Fade(Color color, float opacity) => new(color.r, color.g, color.b, opacity);

    // 전투 가시 만개 효과 종료 시 자원 해제
    private void OnDestroy()
    {
        _ground?.Dispose();
        _canopy?.Dispose();
        Destroy(_material);
    }

    // 정점 배열을 재사용해 개별 넝쿨, 가시, 파편 오브젝트
    // 생성을 피한다.
    private sealed class Geometry
    {
        // 메시
        private readonly Mesh _mesh;
        // 루트 트랜스폼
        private readonly Transform _root;
        // 정점목록
        private readonly List<Vector3> _vertices = new(32768);
        // 색상목록
        private readonly List<Color32> _colors = new(32768);
        // 인덱스목록
        private readonly List<int> _indices = new(32768);
        // 시작점
        private Vector2 _origin;

        /// <summary>
        /// Geometry 초기화
        /// </summary>
        /// <param name="parent">
        /// 부모 트랜스폼
        /// </param>
        /// <param name="name">
        /// 이름
        /// </param>
        /// <param name="material">
        /// 머티리얼
        /// </param>
        /// <param name="order">
        /// 순서
        /// </param>
        internal Geometry(Transform parent, string name, Material material, int order)
        {
            // 호스트
            var host = new GameObject(name);
            // 부모 설정
            host.transform.SetParent(parent, false);
            // 루트에 호스트 트랜스폼 설정
            _root = host.transform;
            // 메시에 메시 생성 설정
            _mesh = new Mesh { name = name };
            // 표식 Dynamic
            _mesh.MarkDynamic();
            // shared 메시에 메시 설정
            host.AddComponent<MeshFilter>().sharedMesh = _mesh;
            // 렌더러
            var renderer = host.AddComponent<MeshRenderer>();
            // 렌더러 shared 머티리얼에 머티리얼 설정
            renderer.sharedMaterial = material;
            // 렌더러 정렬 순서에 순서 설정
            renderer.sortingOrder = order;
        }

        // Geometry 비우기
        internal void Clear()
        {
            _origin = _root.position;
            _vertices.Clear();
            _colors.Clear();
            _indices.Clear();
        }

        /// <summary>
        /// 삼각형
        /// </summary>
        /// <param name="a">
        /// 첫번째 벡터
        /// </param>
        /// <param name="b">
        /// 두번째 벡터
        /// </param>
        /// <param name="c">
        /// 세번째 벡터
        /// </param>
        /// <param name="color">
        /// 색상
        /// </param>
        internal void Triangle(Vector2 a, Vector2 b, Vector2 c, Color color)
        {
            // 인덱스
            int index = _vertices.Count;
            // 정점목록 첫번째 빼기 시작점 추가
            _vertices.Add(a - _origin);
            // 정점목록 두번째 빼기 시작점 추가
            _vertices.Add(b - _origin);
            // 정점목록 세번째 빼기 시작점 추가
            _vertices.Add(c - _origin);
            // tint
            Color32 tint = color;
            // 색상목록 tint 추가
            _colors.Add(tint);
            // 색상목록 tint 추가
            _colors.Add(tint);
            // 색상목록 tint 추가
            _colors.Add(tint);
            // 인덱스목록 인덱스 추가
            _indices.Add(index);
            // 인덱스목록 인덱스 더하기 1 추가
            _indices.Add(index + 1);
            // 인덱스목록 인덱스 더하기 2 추가
            _indices.Add(index + 2);
        }

        /// <summary>
        /// 획
        /// </summary>
        /// <param name="start">
        /// 시작 벡터
        /// </param>
        /// <param name="end">
        /// 끝 벡터
        /// </param>
        /// <param name="width">
        /// 너비
        /// </param>
        /// <param name="color">
        /// 색상
        /// </param>
        internal void Stroke(Vector2 start, Vector2 end, float width, Color color)
        {
            // 방향
            Vector2 direction = (end - start).normalized;
            // 측면 벡터
            Vector2 side = Vector2.Perpendicular(direction) * (width * .5f);
            // 이어지는 줄기 구간이 각도 때문에 벌어지지 않도록 끝을
            // 조금 겹친다.
            // overlap 벡터
            Vector2 overlap = direction * (width * .24f);
            // 시작에서 overlap 차감
            start -= overlap;
            // 끝에 overlap 추가
            end += overlap;
            // 삼각형
            Triangle(start - side, start + side, end + side, color);
            // 삼각형
            Triangle(start - side, end + side, end - side, color);
        }

        /// <summary>
        /// Leaf
        /// </summary>
        /// <param name="start">
        /// 시작 벡터
        /// </param>
        /// <param name="reach">
        /// reach 벡터
        /// </param>
        /// <param name="shade">
        /// shade 색상
        /// </param>
        /// <param name="light">
        /// light 색상
        /// </param>
        internal void Leaf(Vector2 start, Vector2 reach, Color shade, Color light)
        {
            // middle 벡터
            Vector2 middle = start + reach * .49f;
            // 측면 벡터
            Vector2 side = Vector2.Perpendicular(reach) * .26f;
            Triangle(start, middle + side, start + reach, shade);
            Triangle(start, start + reach, middle - side, light);
        }

        /// <summary>
        /// Disc
        /// </summary>
        /// <param name="center">
        /// 중심 벡터
        /// </param>
        /// <param name="radius">
        /// 반경 벡터
        /// </param>
        /// <param name="color">
        /// 색상
        /// </param>
        /// <param name="sides">
        /// sides
        /// </param>
        internal void Disc(Vector2 center, Vector2 radius, Color color, int sides)
        {
            // 이전 벡터
            Vector2 previous = center + Vector2.right * radius.x;
            // 반복인덱스
            for (int i = 1; i <= sides; i++)
            {
                // 지점
                Vector2 point = center + Vector2.Scale(Direction(i * Mathf.PI * 2f / sides), radius);
                Triangle(center, previous, point, color);
                previous = point;
            }
        }

        // Upload
        internal void Upload()
        {
            _mesh.Clear(false);
            _mesh.SetVertices(_vertices);
            _mesh.SetColors(_colors);
            _mesh.SetTriangles(_indices, 0);
        }

        // 해제
        internal void Dispose() => Object.Destroy(_mesh);
    }
}
