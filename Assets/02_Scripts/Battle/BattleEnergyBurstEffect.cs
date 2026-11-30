using System.Collections.Generic;
using UnityEngine;

// 진기폭발의 기 흡수, 공전, 확산과 동시 폭발을 하나의
// 메시로 그린다.
public sealed class BattleEnergyBurstEffect : MonoBehaviour
{
    // MOTE 개수
    private const int MOTE_COUNT = 76;
    // GATHER 끝
    private const float GATHER_END = 1f;
    // ORBIT 끝
    private const float ORBIT_END = 1.5f;
    // SPREAD 끝
    private const float SPREAD_END = 2.4f;
    // DETONATION
    private const float DETONATION = 2.9f;
    // AFTERSHOCK 지속시간
    private const float AFTERSHOCK_DURATION = 1.1f;

    // 어두운 전장에서도 검은 기를 읽을 수 있도록 밝은
    // 외곽을 함께 그린다.
    // 색상목록
    private static readonly Color[] _colors =
    {
        new(.67f, .64f, .73f), new(.045f, .025f, .066f), new(.68f, .27f, 1f)
    };

    // 매 프레임 같은 버퍼를 재사용해 입자별 오브젝트 생성을
    // 피한다.
    // 정점목록
    private readonly List<Vector3> _vertices = new(8192);
    // 정점 색상목록
    private readonly List<Color> _vertexColors = new(8192);
    // 삼각형목록
    private readonly List<int> _triangles = new(12288);
    // 메시
    private Mesh _mesh;
    // 머티리얼
    private Material _material;

    // 진기폭발 전용 메시와 머티리얼을 만든다.
    /// <summary>
    /// 전투 기운 폭발 효과 초기화
    /// </summary>
    /// <param name="sortingOrder">
    /// 정렬 순서
    /// </param>
    public void Initialize(int sortingOrder)
    {
        // 렌더러
        var renderer = gameObject.AddComponent<MeshRenderer>();
        // filter
        var filter = gameObject.AddComponent<MeshFilter>();
        // 메시에 메시 생성 설정
        _mesh = new Mesh { name = "Energy burst" };
        // 표식 Dynamic
        _mesh.MarkDynamic();
        // filter shared 메시에 메시 설정
        filter.sharedMesh = _mesh;
        // 머티리얼에 머티리얼 생성 설정
        _material = new Material(Shader.Find("Sprites/Default"));
        // 렌더러 shared 머티리얼에 머티리얼 설정
        renderer.sharedMaterial = _material;
        // 렌더러 정렬 순서에 정렬 순서 설정
        renderer.sortingOrder = sortingOrder;
    }

    // 컷신을 제외한 각성 시간으로 모든 입자의 위치와
    // 충격파를 평가한다.
    /// <summary>
    /// 전투 기운 폭발 효과 그리기
    /// </summary>
    /// <param name="age">
    /// 경과시간
    /// </param>
    /// <param name="origin">
    /// 시작점
    /// </param>
    /// <param name="width">
    /// 너비
    /// </param>
    /// <param name="height">
    /// 높이
    /// </param>
    public void Render(float age, Vector2 origin, float width, float height)
    {
        // 정점목록 비우기
        _vertices.Clear();
        // 정점 색상목록 비우기
        _vertexColors.Clear();
        // 삼각형목록 비우기
        _triangles.Clear();

        // 중앙 폭발은 기가 바깥으로 출발하는 순간에만 짧게
        // 그린다.
        // middle Blast
        float middleBlast = age - ORBIT_END;
        // middle Blast 패턴 일치 여부 확인
        if (middleBlast is >= 0f and < .65f)
        {
            // 진행도
            float progress = middleBlast / .65f;
            // 고리
            Ring(origin, Mathf.Lerp(.12f, height * .45f, Ease(progress)), .16f * (1f - progress),
                // With 불투명도 인수 전달
                WithAlpha(_colors[2], (1f - progress) * .85f), 40);
        }

        // 마지막 폭발이 시작되면 흩어진 모든 지점이 같은 시계로
        // 터진다.
        // 충돌 경과시간
        float impactAge = age - DETONATION;
        // 충돌 경과시간 패턴 일치 여부 확인
        if (impactAge is >= 0f and < .28f)
        {
            // 섬광
            float flash = 1f - impactAge / .28f;
            // tint 색상
            Color tint = WithAlpha(_colors[2], .43f * flash * flash);
            // Quad
            Quad(new Vector2(-width, -height), new Vector2(width, -height),
                // 벡터 2 생성 인수 전달
                new Vector2(width, height), new Vector2(-width, height), tint);
        }
        // 반복인덱스 미만 MOTE 개수 동안 반복
        // 반복인덱스
        for (int i = 0; i < MOTE_COUNT; i++)
        {
            // Mote 추첨
            DrawMote(i, age, impactAge, origin, width, height);
        }

        // 밝기와 위치를 갱신한 뒤 카메라 컬링에 쓰는 메시
        // 범위를 다시 계산한다.
        _mesh.Clear();
        // 정점목록 설정
        _mesh.SetVertices(_vertices);
        // 색상목록 설정
        _mesh.SetColors(_vertexColors);
        // 삼각형목록 설정
        _mesh.SetTriangles(_triangles, 0);
    }

    // 짧은 화면 흔들림은 동시 폭발 시점에서만 적용한다.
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
        // 충돌
        float impact = age - DETONATION;
        if (impact < 0f || impact >= .28f)
        {
            return Vector2.zero;
        }

        // 강도
        float strength = 1f - impact / .28f;
        return new Vector2(Mathf.Sin(impact * 101f), Mathf.Cos(impact * 119f)) * (.15f * strength * strength);
    }

    // 각 기의 출발점과 정지점을 고정해 정지 구간에서 잔상이
    // 이동하지 않게 한다.
    /// <summary>
    /// Mote 추첨
    /// </summary>
    /// <param name="index">
    /// 인덱스
    /// </param>
    /// <param name="age">
    /// 경과시간
    /// </param>
    /// <param name="impact">
    /// 충돌
    /// </param>
    /// <param name="origin">
    /// 시작점
    /// </param>
    /// <param name="width">
    /// 너비
    /// </param>
    /// <param name="height">
    /// 높이
    /// </param>
    private void DrawMote(int index, float age, float impact, Vector2 origin, float width, float height)
    {
        // 각도
        float angle = (index + Seed(index)) * Mathf.PI * 2f / MOTE_COUNT;
        // spin
        float spin = Seed(index + 273) * 1.15f;
        // spread
        float spread = Mathf.Lerp(.42f, .97f, Seed(index + 180));
        // 크기
        float size = Mathf.Lerp(.035f, .092f, Seed(index + 341));
        // orbit 반경
        float orbitRadius = .62f + spread * .62f;
        // 최종 각도
        float finalAngle = angle + spin * .72f + 2.25f;
        // 최종 방향
        Vector2 finalDirection = Direction(finalAngle);
        // stop 벡터
        Vector2 stop = new(finalDirection.x * width * .48f * spread, finalDirection.y * height * .48f * spread);
        // launch 벡터
        Vector2 launch = origin + finalDirection * (orbitRadius * .64f);
        // 위치
        Vector2 position = stop;
        // 끝점
        Vector2 tail = Vector2.zero;
        // 색상
        Color color = _colors[index % _colors.Length];

        // 경과시간 미만 GATHER 끝 확인
        if (age < GATHER_END)
        {
            // 진행도
            float progress = age / GATHER_END;
            // inward 벡터
            Vector2 inward = Direction(angle + spin * progress * .72f);
            // 시작 벡터
            Vector2 from = new(inward.x * width * .58f, inward.y * height * .58f);
            // 시작에 보간 곱함
            from *= Mathf.Lerp(.95f, 1.3f, Seed(index + 92));
            // near 벡터
            Vector2 near = origin + inward * orbitRadius;
            // 위치에 Unclamped 보간 설정
            position = Vector2.LerpUnclamped(from, near, Ease(progress));
            // 끝점에 inward 곱하기 계산값 더하기 계산값 설정
            tail = inward * (.12f + .44f * Mathf.Sin(progress * Mathf.PI));
        }
        // 앞선 조건과 다른 경우
        else if (age < ORBIT_END)
        {
            // 진행도
            float progress = (age - GATHER_END) / (ORBIT_END - GATHER_END);
            // outward 벡터
            Vector2 outward = Direction(angle + spin * .72f + progress * 2.25f);
            // 위치에 시작점 더하기 outward 곱하기 보간 설정
            position = origin + outward * Mathf.Lerp(orbitRadius, orbitRadius * .64f, progress);
            // 끝점에 벡터 2 생성 곱하기 보간 설정
            tail = new Vector2(outward.y, -outward.x) * Mathf.Lerp(.12f, .4f, progress);
        }
        // 앞선 조건과 다른 경우
        else if (age < SPREAD_END)
        {
            // 진행도
            float progress = (age - ORBIT_END) / (SPREAD_END - ORBIT_END);
            // 위치에 Unclamped 보간 설정
            position = Vector2.LerpUnclamped(launch, stop, Ease(progress));
            // 끝점에 정규화 곱하기 계산값 곱하기 계산값 설정
            tail = (launch - stop).normalized * (.58f * (1f - progress));
        }

        // 2.4~2.9초 동안 멈춘 점을 표시한 뒤 충격파와
        // 파편으로 교체한다.
        if (impact < 0f)
        {
            // edge 색상
            Color edge = index % 3 == 1 ? _colors[0] : color;
            // 끝점 제곱 길이 초과 0.001 확인
            if (tail.sqrMagnitude > .001f)
            {
                // Stroke
                Stroke(position, position + tail, size * .75f, WithAlpha(edge, .62f));
            }
            // Diamond
            Diamond(position, size * 1.45f, WithAlpha(edge, .42f));
            // Diamond
            Diamond(position, size, color);
        }
        // 앞선 조건과 다른 경우
        else if (impact < AFTERSHOCK_DURATION)
        {
            // Aftershock 추첨
            DrawAftershock(stop, finalAngle, size, index % 3 == 1 ? _colors[0] : color, impact);
        }
    }

    // 정지한 자리에서 바로 섬광을 표시하고 바깥으로 퍼지는
    // 고리와 파편을 그린다.
    /// <summary>
    /// Aftershock 추첨
    /// </summary>
    /// <param name="position">
    /// 위치
    /// </param>
    /// <param name="angle">
    /// 각도
    /// </param>
    /// <param name="size">
    /// 크기
    /// </param>
    /// <param name="color">
    /// 색상
    /// </param>
    /// <param name="impact">
    /// 충돌
    /// </param>
    private void DrawAftershock(Vector2 position, float angle, float size, Color color, float impact)
    {
        // 진행도
        float progress = impact / AFTERSHOCK_DURATION;
        // 반경
        float radius = .05f + Ease(progress) * (.52f + size * 3f);
        // 페이드
        float fade = (1f - progress) * (1f - progress);
        // 고리
        Ring(position, radius, Mathf.Lerp(.065f, .018f, progress), WithAlpha(color, .86f * fade), 12);

        // 충돌 미만 0.28 확인
        if (impact < .28f)
        {
            // flare
            float flare = 1f - impact / .28f;
            // Diamond
            Diamond(position, size + .09f + Ease(impact / .28f) * .16f,
                // With 불투명도 인수 전달
                WithAlpha(Color.Lerp(color, Color.white, .80f), flare * flare));
        }

        // 반복인덱스 미만 5 동안 반복
        // 반복인덱스
        for (int i = 0; i < 5; i++)
        {
            // ray 벡터
            Vector2 ray = Direction(angle + i * Mathf.PI * .4f);
            // Stroke
            Stroke(position + ray * radius * .54f, position + ray * radius * 1.2f, .025f,
                // With 불투명도 인수 전달
                WithAlpha(color, .85f * fade));
        }
    }

    // 원형 충격파를 얇은 사각형 띠로 묶는다.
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
    /// <param name="segments">
    /// 구간목록
    /// </param>
    private void Ring(Vector2 center, float radius, float width, Color color, int segments)
    {
        // 반복인덱스
        for (int i = 0; i < segments; i++)
        {
            // 첫번째 벡터
            Vector2 a = Direction(i * Mathf.PI * 2f / segments);
            // 두번째 벡터
            Vector2 b = Direction((i + 1) * Mathf.PI * 2f / segments);
            Quad(center + a * (radius - width), center + a * radius,
                center + b * radius, center + b * (radius - width), color);
        }
    }

    // 이동 궤적과 폭발 파편을 그린다.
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
    private void Stroke(Vector2 start, Vector2 end, float width, Color color)
    {
        // 방향
        Vector2 direction = (end - start).normalized;
        // 측면 벡터
        Vector2 side = new Vector2(-direction.y, direction.x) * (width * .5f);
        Quad(start - side, start + side, end + side * .25f, end - side * .25f, color);
    }

    // 축에 맞춘 네 꼭짓점으로 기의 핵과 섬광을 그린다.
    /// <summary>
    /// Diamond
    /// </summary>
    /// <param name="center">
    /// 중심 벡터
    /// </param>
    /// <param name="radius">
    /// 반경
    /// </param>
    /// <param name="color">
    /// 색상
    /// </param>
    private void Diamond(Vector2 center, float radius, Color color)
    {
        Quad(center + Vector2.left * radius, center + Vector2.up * radius,
            center + Vector2.right * radius, center + Vector2.down * radius, color);
    }

    // 색이 같은 두 삼각형을 메시 버퍼에 추가한다.
    /// <summary>
    /// Quad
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
    /// <param name="d">
    /// d 벡터
    /// </param>
    /// <param name="color">
    /// 색상
    /// </param>
    private void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
    {
        // 시작 개수
        int start = _vertices.Count;
        // 정점목록 첫번째 추가
        _vertices.Add(a);
        // 정점목록 두번째 추가
        _vertices.Add(b);
        // 정점목록 세번째 추가
        _vertices.Add(c);
        // 정점목록 d 추가
        _vertices.Add(d);
        // 반복인덱스 미만 4 동안 반복
        // 반복인덱스
        for (int i = 0; i < 4; i++)
        {
            // 정점 색상목록 색상 추가
            _vertexColors.Add(color);
        }
        // 삼각형목록 시작 추가
        _triangles.Add(start);
        // 삼각형목록 시작 더하기 1 추가
        _triangles.Add(start + 1);
        // 삼각형목록 시작 더하기 2 추가
        _triangles.Add(start + 2);
        // 삼각형목록 시작 추가
        _triangles.Add(start);
        // 삼각형목록 시작 더하기 2 추가
        _triangles.Add(start + 2);
        // 삼각형목록 시작 더하기 3 추가
        _triangles.Add(start + 3);
    }

    // 각 입자의 배치를 재현할 수 있도록 프레임과 독립된
    // 값을 반환한다.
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
    // 두 축의 단위 방향 벡터를 구한다.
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
    // 확산·충격파가 출발 직후 빠르게 움직이고 점차 멈추도록
    // 한다.
    /// <summary>
    /// 완화
    /// </summary>
    /// <param name="progress">
    /// 진행도
    /// </param>
    /// <returns>
    /// 완화 결과
    /// </returns>
    private static float Ease(float progress)
    {
        // 남은
        float remaining = 1f - Mathf.Clamp01(progress);
        return 1f - remaining * remaining * remaining;
    }

    // 같은 색을 유지하고 현재 재생 구간의 투명도를
    // 적용한다.
    /// <summary>
    /// 함께 불투명도
    /// </summary>
    /// <param name="color">
    /// 색상
    /// </param>
    /// <param name="alpha">
    /// 불투명도
    /// </param>
    /// <returns>
    /// 함께 불투명도 결과
    /// </returns>
    private static Color WithAlpha(Color color, float alpha) => new(color.r, color.g, color.b, alpha);

    // 각성 연출이 끝나면 런타임 렌더링 자원을 해제한다.
    // 전투 기운 Burst 효과 종료 시 자원 해제
    private void OnDestroy()
    {
        Destroy(_mesh);
        Destroy(_material);
    }
}
