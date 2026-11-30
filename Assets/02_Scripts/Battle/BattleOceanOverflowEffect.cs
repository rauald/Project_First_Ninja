using UnityEngine;

// 창해범람의 물과 수룡을 각성기 풀에서 한 번 준비한다.
internal sealed class BattleOceanOverflowEffect : MonoBehaviour
{
    // RIM 구간목록
    private const int RIM_SEGMENTS = 96;
    // 소용돌이 격자
    private const int WHIRLPOOL_GRID = 7;
    // FLOOD 끝
    private const float FLOOD_END = 1.05f;
    // 소용돌이 시작
    private const float WHIRLPOOL_START = 1.55f;
    // 수룡 시작
    private const float DRAGON_START = 2.85f;
    // 수룡 열목록
    private const int DRAGON_COLUMNS = 4;
    // 수룡 프레임 개수
    private const int DRAGON_FRAME_COUNT = 16;
    // SHADOW 프레임
    private const int SHADOW_FRAME = 8;
    // 마지막 프레임 시작
    private const float LAST_FRAME_START = 4.86f;

    // 매 프레임 정점만 바꿔 범람 영역을 맵 경계 안에
    // 유지한다.
    // 정점목록
    private readonly Vector3[] _vertices = new Vector3[1 + RIM_SEGMENTS * 2];
    // UV목록
    private readonly Vector2[] _uvs = new Vector2[1 + RIM_SEGMENTS * 2];
    // 색상목록
    private readonly Color32[] _colors = new Color32[1 + RIM_SEGMENTS * 2];
    // whirlpools 배열
    private readonly SpriteRenderer[] _whirlpools = new SpriteRenderer[WHIRLPOOL_GRID * WHIRLPOOL_GRID];

    // 겉물과 안쪽 포말을 다른 속도로 돌려 물이 중심으로
    // 빨려드는 모양을 만든다.
    // 내부 Whirlpools 배열
    private readonly SpriteRenderer[] _innerWhirlpools = new SpriteRenderer[WHIRLPOOL_GRID * WHIRLPOOL_GRID];

    // 물 메시
    private Mesh _waterMesh;
    // 물 머티리얼
    private Material _waterMaterial;
    // 물 텍스처
    private Texture2D _waterTexture;
    // 소용돌이 텍스처
    private Texture2D _whirlpoolTexture;
    // generated 소용돌이 스프라이트
    private Sprite _generatedWhirlpoolSprite;
    // generated Eye 스프라이트
    private Sprite _generatedEyeSprite;
    // shadow
    private SpriteRenderer _shadow;
    // 왼쪽 Eye
    private SpriteRenderer _leftEye;
    // 오른쪽 Eye
    private SpriteRenderer _rightEye;
    // eye 텍스처
    private Texture2D _eyeTexture;
    // 수룡
    private SpriteRenderer _dragon;
    // 그림자와 부상·회전·돌진 스프라이트를 전투 풀에서
    // 공유한다.
    // 수룡 Frames 배열
    private readonly Sprite[] _dragonFrames = new Sprite[DRAGON_FRAME_COUNT];

    // mouth Occlusion
    private SpriteRenderer _mouthOcclusion;
    // 전장 중심 벡터
    private Vector2 _mapCenter;
    // 전장 절반 영역
    private float _mapHalfExtent;

    // 물 레이어와 소용돌이, 수룡의 세 장면을 풀 생성 시
    // 준비한다.
    /// <summary>
    /// 전투 바다 초과 효과 초기화
    /// </summary>
    /// <param name="dragonSheet">
    /// 수룡 시트 텍스처
    /// </param>
    /// <param name="pixel">
    /// pixel 스프라이트
    /// </param>
    /// <param name="map">
    /// 전장
    /// </param>
    /// <param name="order">
    /// 순서
    /// </param>
    /// <param name="surfaceTexture">
    /// 표면 텍스처
    /// </param>
    /// <param name="whirlpoolSprite">
    /// 소용돌이 스프라이트
    /// </param>
    /// <param name="eyeSprite">
    /// 눈 스프라이트
    /// </param>
    public void Initialize(Texture2D dragonSheet, Sprite pixel, BattleMap map, int order, Texture2D surfaceTexture,
        Sprite whirlpoolSprite, Sprite eyeSprite)
    {
        // 전장 중심에 트랜스폼 위치 설정
        _mapCenter = map.transform.position;
        // 전장 절반 영역에 전장 절반 영역 설정
        _mapHalfExtent = map.HalfExtent;
        // 물 준비
        PrepareWater(-20, surfaceTexture);

        // 소용돌이 스프라이트 같음 빈 참조 확인
        if (whirlpoolSprite == null)
        {
            // 소용돌이 텍스처에 소용돌이 텍스처 생성 설정
            _whirlpoolTexture = CreateWhirlpoolTexture();
            // generated 소용돌이 스프라이트에 스프라이트 생성
            // 설정
            _generatedWhirlpoolSprite = Sprite.Create(_whirlpoolTexture, new Rect(0, 0, 128, 128),
                // 벡터 2 생성 인수 전달
                new Vector2(.5f, .5f), 128);
            // 소용돌이 스프라이트에 generated 소용돌이
            // 스프라이트 설정
            whirlpoolSprite = _generatedWhirlpoolSprite;
        }
        // 반복인덱스 미만 whirlpools 길이 동안 반복
        // 반복인덱스
        for (int i = 0; i < _whirlpools.Length; i++)
        {
            // whirlpools 항목에 표시객체 생성 설정
            _whirlpools[i] = CreateView("Ocean_whirlpool_water", whirlpoolSprite, -19);
            // 내부 Whirlpools 항목에 표시객체 생성 설정
            _innerWhirlpools[i] = CreateView("Ocean_whirlpool_foam", whirlpoolSprite, -18);
        }

        // 프레임 미만 수룡 Frames 길이 동안 반복
        // 프레임
        for (int frame = 0; frame < _dragonFrames.Length; frame++)
            // 수룡 Frames 항목에 프레임 읽기 설정
            _dragonFrames[frame] = ReadFrame(dragonSheet, frame);

        // shadow에 표시객체 생성 설정
        _shadow = CreateView("Submerged_dragon", _dragonFrames[SHADOW_FRAME], order + 2);
        // eye 스프라이트 같음 빈 참조 확인
        if (eyeSprite == null)
        {
            // eye 텍스처에 Eye 텍스처 생성 설정
            _eyeTexture = CreateEyeTexture();
            // generated Eye 스프라이트에 스프라이트 생성
            // 설정
            _generatedEyeSprite = Sprite.Create(_eyeTexture, new Rect(0, 0, 32, 32), new Vector2(.5f, .5f), 32);
            // eye 스프라이트에 generated Eye 스프라이트
            // 설정
            eyeSprite = _generatedEyeSprite;
        }
        // 왼쪽 Eye에 표시객체 생성 설정
        _leftEye = CreateView("Dragon_left_eye_flash", eyeSprite, order + 3);
        // 오른쪽 Eye에 표시객체 생성 설정
        _rightEye = CreateView("Dragon_right_eye_flash", eyeSprite, order + 3);
        // 수룡에 표시객체 생성 설정
        _dragon = CreateView("Animated_water_dragon", _dragonFrames[0], order + 5);
        // mouth Occlusion에 표시객체 생성 설정
        _mouthOcclusion = CreateView("Water_dragon_mouth_interior", pixel, order + 4);
    }

    // 전투 시계에서 현재 장면을 계산해 반복 시전에도 이전
    // 프레임이 남지 않게 한다.
    /// <summary>
    /// 전투 바다 초과 효과 그리기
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
    public void Render(float age, Vector2 caster, Vector2 cameraCenter, float width, float height)
    {
        // 물 그리기
        RenderWater(age, caster);
        // Whirlpools 그리기
        RenderWhirlpools(age, caster);

        // 잠긴 그림자의 눈빛을 두 번 짧게 밝힌 뒤 부상 직전에
        // 걷어낸다.
        // shadow 경과시간
        float shadowAge = age - .8f;
        // eye 섬광
        float eyeFlash = Mathf.Exp(-Mathf.Pow((age - 1.4f) / .12f, 2f))
            // Mathf 처리
            + .55f * Mathf.Exp(-Mathf.Pow((age - 1.67f) / .15f, 2f));
        // shadow 불투명도
        float shadowAlpha = Ease(shadowAge / .52f) * (1f - Ease((age - DRAGON_START + .14f) / .57f));
        // shadow 크기
        float shadowSize = Mathf.Min(width * 1.12f, height * .74f);
        // Place
        Place(_shadow, cameraCenter, shadowSize, shadowAlpha * .71f);
        // shadow 색상에 색상 생성 설정
        _shadow.color = new Color(.05f, .15f, .32f, shadowAlpha * .71f);
        // 섬광
        float flash = shadowAlpha * Mathf.Clamp01(eyeFlash);
        // shadow 높이
        float shadowHeight = _shadow.sprite.bounds.size.y * shadowSize;
        // Place
        Place(_leftEye, cameraCenter + new Vector2(-.142f * shadowSize, -.119f * shadowHeight),
            // shadow 크기 곱하기 0.125 인수 전달
            shadowSize * .125f, flash);
        // Place
        Place(_rightEye, cameraCenter + new Vector2(-.093f * shadowSize, -.108f * shadowHeight),
            // shadow 크기 곱하기 0.125 인수 전달
            shadowSize * .125f, flash);

        // 수룡 그리기
        RenderDragon(age, cameraCenter, width, height);

    }

    // 전투 시계에 맞춰 프레임을 고르고 돌진 마지막 장면을
    // 피해 판정까지 유지한다.
    /// <summary>
    /// 수룡 그리기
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
    private void RenderDragon(float age, Vector2 center, float width, float height)
    {
        // 경과시간 미만 수룡 시작 확인
        if (age < DRAGON_START)
        {
            // 수룡 활성화에 거짓 설정
            _dragon.enabled = false;
            // mouth Occlusion 활성화에 거짓 설정
            _mouthOcclusion.enabled = false;
            // 함수 실행 종료
            return;
        }

        // 물을 뚫고 솟으며 원을 그리는 동작은 시트의 각
        // 프레임에 직접 그려져 있다.
        // 진행도
        float progress = Mathf.InverseLerp(DRAGON_START, LAST_FRAME_START, age);
        // 프레임
        int frame = Mathf.Min(DRAGON_FRAME_COUNT - 1, Mathf.FloorToInt(progress * (DRAGON_FRAME_COUNT - 1)));
        // 수룡 스프라이트에 수룡 Frames 항목 설정
        _dragon.sprite = _dragonFrames[frame];

        // 원을 그릴 때 몸통이 보일 크기를 유지하고 정면 돌진이
        // 시작되면 화면 크기까지 다가온다.
        // 크기
        float size = Mathf.Min(width * 1.19f, height * .84f);
        // 닫기 위
        float closeUp = Ease((progress - .76f) / .24f);
        // 화면 크기
        float screenSize = Mathf.Max(width, height) * 1.05f;
        // Place
        Place(_dragon, center, Mathf.Lerp(size, screenSize, closeUp), 1f);

        // 마지막 입 프레임 뒤의 남색 레이어가 투명
        // 가장자리에서도 전장을 덮는다.
        _mouthOcclusion.enabled = frame == DRAGON_FRAME_COUNT - 1;
        // 트랜스폼 위치에 중심 설정
        _mouthOcclusion.transform.position = center;
        // 트랜스폼 로컬 비율에 벡터 3 생성 설정
        _mouthOcclusion.transform.localScale = new Vector3(width + .1f, height + .1f, 1f);
        // mouth Occlusion 색상에 색상 생성 설정
        _mouthOcclusion.color = new Color(.016f, .036f, .14f, 1f);
    }

    // 수면 중앙, 거품 띠, 바깥 경계를 잇는 삼각형을
    // 준비한다.
    /// <summary>
    /// 물 준비
    /// </summary>
    /// <param name="order">
    /// 순서
    /// </param>
    /// <param name="surfaceTexture">
    /// 표면 텍스처
    /// </param>
    private void PrepareWater(int order, Texture2D surfaceTexture)
    {
        // 호스트
        var host = new GameObject("Ocean_surface");
        // 부모 설정
        host.transform.SetParent(transform, false);
        // 물 메시에 메시 생성 설정
        _waterMesh = new Mesh { name = "Ocean flood mesh" };
        // 표식 Dynamic
        _waterMesh.MarkDynamic();
        // 물 메시 정점목록에 정점목록 설정
        _waterMesh.vertices = _vertices;
        // 인덱스목록
        var indices = new int[RIM_SEGMENTS * 9];
        // 반복인덱스 미만 RIM 구간목록 동안 반복
        // 반복인덱스
        for (int i = 0; i < RIM_SEGMENTS; i++)
        {
            // 첫
            int first = 1 + i * 2;
            // 다음
            int next = 1 + (i + 1) % RIM_SEGMENTS * 2;
            // 인덱스
            int index = i * 9;
            // 인덱스목록 항목에 0 설정
            indices[index] = 0;
            // 인덱스목록 항목에 다음 설정
            indices[index + 1] = next;
            // 인덱스목록 항목에 첫 설정
            indices[index + 2] = first;
            // 인덱스목록 항목에 첫 설정
            indices[index + 3] = first;
            // 인덱스목록 항목에 다음 설정
            indices[index + 4] = next;
            // 인덱스목록 항목에 첫 더하기 1 설정
            indices[index + 5] = first + 1;
            // 인덱스목록 항목에 첫 더하기 1 설정
            indices[index + 6] = first + 1;
            // 인덱스목록 항목에 다음 설정
            indices[index + 7] = next;
            // 인덱스목록 항목에 다음 더하기 1 설정
            indices[index + 8] = next + 1;
        }
        // 물 메시 삼각형목록에 인덱스목록 설정
        _waterMesh.triangles = indices;

        // 표면 텍스처 같음 빈 참조 확인
        if (surfaceTexture == null)
        {
            // 물 텍스처에 물 텍스처 생성 설정
            _waterTexture = CreateWaterTexture();
            // 표면 텍스처에 물 텍스처 설정
            surfaceTexture = _waterTexture;
        }
        // 물 머티리얼에 머티리얼 생성 설정
        _waterMaterial = new Material(Shader.Find("Sprites/Default")) { mainTexture = surfaceTexture };
        // shared 메시에 물 메시 설정
        host.AddComponent<MeshFilter>().sharedMesh = _waterMesh;
        // 렌더러
        var renderer = host.AddComponent<MeshRenderer>();
        // 렌더러 shared 머티리얼에 물 머티리얼 설정
        renderer.sharedMaterial = _waterMaterial;
        // 렌더러 정렬 순서에 순서 설정
        renderer.sortingOrder = order;
    }

    // 물결 중심은 시전자에 고정하고, 가장 먼 맵 모서리까지
    // 반지름을 늘린다.
    /// <summary>
    /// 물 그리기
    /// </summary>
    /// <param name="age">
    /// 경과시간
    /// </param>
    /// <param name="caster">
    /// 시전자 벡터
    /// </param>
    private void RenderWater(float age, Vector2 caster)
    {
        // 영역 벡터
        Vector2 extent = Vector2.one * _mapHalfExtent;
        // 오프셋
        Vector2 offset = caster - _mapCenter;
        // 최대 거리
        float maxDistance = (extent + new Vector2(Mathf.Abs(offset.x), Mathf.Abs(offset.y))).magnitude;
        // 반경
        float radius = Mathf.Lerp(.05f, maxDistance * 1.12f, 1f - Mathf.Pow(1f - Mathf.Clamp01(age / FLOOD_END), 2f));
        // 물
        Color32 water = new(85, 172, 233, 238);
        // foam
        Color32 foam = new(229, 251, 255, 250);
        // 물 정점 기록
        WriteWaterVertex(0, caster, water, age);
        // 반복인덱스 미만 RIM 구간목록 동안 반복
        // 반복인덱스
        for (int i = 0; i < RIM_SEGMENTS; i++)
        {
            // 각도
            float angle = i * (Mathf.PI * 2f / RIM_SEGMENTS);
            // 방향
            Vector2 direction = new(Mathf.Cos(angle), Mathf.Sin(angle));
            // swell
            float swell = 1f + .035f * Mathf.Sin(angle * 7f - age * 12f);
            // edge 벡터
            Vector2 edge = ClampToMap(caster + direction * radius * swell);
            // 내부 벡터
            Vector2 inner = ClampToMap(caster + direction * Mathf.Max(0f, radius * swell - .55f));
            // 물 정점 기록
            WriteWaterVertex(1 + i * 2, inner, water, age);
            // 물 정점 기록
            WriteWaterVertex(2 + i * 2, edge, foam, age);
        }
        // 물 메시 정점목록에 정점목록 설정
        _waterMesh.vertices = _vertices;
        // 물 메시 UV에 UV목록 설정
        _waterMesh.uv = _uvs;
        // 물 메시 색상목록 32에 색상목록 설정
        _waterMesh.colors32 = _colors;
        // Recalculate 경계
        _waterMesh.RecalculateBounds();
    }

    // 월드 위치로 UV를 계산해 카메라가 움직여도 파도가
    // 바닥에 붙어 보이게 한다.
    /// <summary>
    /// 물 정점 기록
    /// </summary>
    /// <param name="index">
    /// 인덱스
    /// </param>
    /// <param name="world">
    /// 월드 벡터
    /// </param>
    /// <param name="color">
    /// 색상
    /// </param>
    /// <param name="age">
    /// 경과시간
    /// </param>
    private void WriteWaterVertex(int index, Vector2 world, Color32 color, float age)
    {
        _vertices[index] = world - (Vector2)transform.position;
        _uvs[index] = world * .19f + new Vector2(age * .17f, age * -.09f);
        _colors[index] = color;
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
        Mathf.Clamp(point.x, _mapCenter.x - _mapHalfExtent, _mapCenter.x + _mapHalfExtent),
        Mathf.Clamp(point.y, _mapCenter.y - _mapHalfExtent, _mapCenter.y + _mapHalfExtent));

    // 맵에 고정된 소용돌이를 시전자와 가까운 곳부터
    // 순차적으로 연다.
    /// <summary>
    /// 소용돌이목록 그리기
    /// </summary>
    /// <param name="age">
    /// 경과시간
    /// </param>
    /// <param name="caster">
    /// 시전자 벡터
    /// </param>
    private void RenderWhirlpools(float age, Vector2 caster)
    {
        // cell
        float cell = _mapHalfExtent * 2f / WHIRLPOOL_GRID;
        // 반복인덱스 미만 whirlpools 길이 동안 반복
        // 반복인덱스
        for (int i = 0; i < _whirlpools.Length; i++)
        {
            // jitter 벡터
            Vector2 jitter = new(Mathf.Sin(i * 7.19f), Mathf.Cos(i * 4.33f));
            // 지점
            Vector2 point = _mapCenter - Vector2.one * _mapHalfExtent +
                // 벡터 2 생성 더하기 계산값 곱하기 계산값 계산
                (new Vector2(i % WHIRLPOOL_GRID + .5f, i / WHIRLPOOL_GRID + .5f) + jitter * .24f) * cell;
            // 대기
            float delay = Mathf.Clamp01(Vector2.Distance(caster, point) / (_mapHalfExtent * 2.8f)) * .9f;
            // 열기
            float open = Ease((age - WHIRLPOOL_START - delay) / .4f);
            // 표시객체
            SpriteRenderer view = _whirlpools[i];
            // life
            float life = Mathf.Max(0f, age - WHIRLPOOL_START - delay);
            // 크기
            float size = cell * (.86f + .22f * Mathf.Sin(i * 2.9f)) * open;
            // spin
            float spin = i * 137.5f - (68f * life + 42f * life * life);
            // Place
            Place(view, point, size, open * .89f);
            // 트랜스폼 회전에 Euler Quaternion 설정
            view.transform.rotation = Quaternion.Euler(0f, 0f, spin);

            // 안쪽 포말이 더 빠르게 감기고 크기가 맥동하며 깊이를
            // 만든다.
            // 내부
            SpriteRenderer inner = _innerWhirlpools[i];
            // 맥동
            float pulse = .56f + .06f * Mathf.Sin(life * 7f + i);
            // Place
            Place(inner, point, size * pulse, open * .57f);
            // 트랜스폼 회전에 Euler Quaternion 설정
            inner.transform.rotation = Quaternion.Euler(0f, 0f, spin - 68f * life - 32f);
        }
    }

    // 수면을 빈틈 없이 타일링하도록 두 방향의 물결 무늬를
    // 만든다.
    /// <summary>
    /// 물 텍스처 생성
    /// </summary>
    /// <returns>
    /// 물 텍스처
    /// </returns>
    private static Texture2D CreateWaterTexture()
    {
        // 크기
        const int size = 128;
        // 텍스처
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat };
        // pixels
        var pixels = new Color[size * size];
        // deep 색상
        Color deep = new(.055f, .29f, .57f);
        // shallow 색상
        Color shallow = new(.49f, .93f, 1f);
        // 세로 미만 크기 동안 반복
        // 세로 좌표
        for (int y = 0; y < size; y++)
        // 가로 미만 크기 동안 반복
        // 가로 좌표
        for (int x = 0; x < size; x++)
        {
            // 가로UV
            float u = x * Mathf.PI * 2f / size;
            // 세로UV
            float v = y * Mathf.PI * 2f / size;
            // ridge
            float ridge = Mathf.Abs(Mathf.Sin(2f * u + Mathf.Sin(2f * v)) + Mathf.Cos(3f * v - .55f * Mathf.Sin(u)));
            // crest
            float crest = Mathf.Pow(1f - Mathf.Clamp01(ridge), 7f);
            // pixels 항목에 색상 보간 설정
            pixels[y * size + x] = Color.Lerp(deep, shallow, .15f + .68f * crest);
        }
        // Pixels 설정
        texture.SetPixels(pixels);
        // 텍스처 적용
        texture.Apply(false, true);
        // 텍스처 반환
        return texture;
    }

    // 넓은 청록 물살 위로 흰 포말과 잔물결을 겹쳐 소용돌이
    // 텍스처를 만든다.
    /// <summary>
    /// 소용돌이 텍스처 생성
    /// </summary>
    /// <returns>
    /// 소용돌이 텍스처
    /// </returns>
    private static Texture2D CreateWhirlpoolTexture()
    {
        // 크기
        const int size = 128;
        // 텍스처
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        // pixels
        var pixels = new Color[size * size];
        // 세로 미만 크기 동안 반복
        // 세로 좌표
        for (int y = 0; y < size; y++)
        // 가로 미만 크기 동안 반복
        // 가로 좌표
        for (int x = 0; x < size; x++)
        {
            // 지점
            Vector2 point = new((x + .5f) / 64f - 1f, (y + .5f) / 64f - 1f);
            // 반경
            float radius = point.magnitude;
            // 각도
            float angle = Mathf.Atan2(point.y, point.x);
            // 단계
            float phase = angle * 3f + radius * 18f + .8f * Mathf.Sin(angle * 4f - radius * 12f);
            // 현재
            float current = .5f + .5f * Mathf.Cos(phase);
            // foam
            float foam = Mathf.Pow(.5f + .5f * Mathf.Cos(phase + .65f), 6f);
            // ripples
            float ripples = .5f + .5f * Mathf.Sin(angle * 13f - radius * 41f);
            // edge
            float edge = Ease((1f - radius) * 4.5f);
            // eye
            float eye = Ease((radius - .07f) * 6f);
            // white
            float white = foam * (.58f + .42f * ripples);
            // 물 색상
            Color water = Color.Lerp(new Color(.015f, .15f, .39f), new Color(.09f, .78f, .94f), current * eye);
            // 색상
            Color color = Color.Lerp(water, new Color(.89f, .98f, 1f), white * eye);
            // 색상 첫번째에 edge 곱하기 계산값 더하기 계산값
            // 설정
            color.a = edge * (.55f + current * .26f + white * .19f);
            // pixels 항목에 색상 설정
            pixels[y * size + x] = color;
        }
        // Pixels 설정
        texture.SetPixels(pixels);
        // 텍스처 적용
        texture.Apply(false, true);
        // 텍스처 반환
        return texture;
    }

    // 시트에 그려진 눈 위로 빠르게 사라지는 청백색 빛을
    // 얹는다.
    /// <summary>
    /// 눈 텍스처 생성
    /// </summary>
    /// <returns>
    /// 눈 텍스처
    /// </returns>
    private static Texture2D CreateEyeTexture()
    {
        // 크기
        const int size = 32;
        // 텍스처
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        // pixels
        var pixels = new Color[size * size];
        // 세로 미만 크기 동안 반복
        // 세로 좌표
        for (int y = 0; y < size; y++)
        // 가로 미만 크기 동안 반복
        // 가로 좌표
        for (int x = 0; x < size; x++)
        {
            // 지점
            Vector2 point = new((x + .5f) / 16f - 1f, (y + .5f) / 16f - 1f);
            // 불투명도
            float alpha = Mathf.Pow(Mathf.Clamp01(1f - point.magnitude), 3f);
            // pixels 항목에 색상 생성 설정
            pixels[y * size + x] = new Color(.56f, .98f, 1f, alpha);
        }
        // Pixels 설정
        texture.SetPixels(pixels);
        // 텍스처 적용
        texture.Apply(false, true);
        // 텍스처 반환
        return texture;
    }

    // 위에서 아래로 읽는 시트의 행을 Unity 텍스처
    // 좌표로 바꾼다.
    /// <summary>
    /// 프레임 읽기
    /// </summary>
    /// <param name="sheet">
    /// 시트 텍스처
    /// </param>
    /// <param name="index">
    /// 인덱스
    /// </param>
    /// <returns>
    /// 프레임 읽기 결과
    /// </returns>
    private static Sprite ReadFrame(Texture2D sheet, int index)
    {
        // cell
        int cell = sheet.width / DRAGON_COLUMNS;
        // 가로 좌표
        int x = index % DRAGON_COLUMNS * cell;
        // 세로 좌표
        int y = sheet.height - (index / DRAGON_COLUMNS + 1) * cell;
        return Sprite.Create(sheet, new Rect(x, y, cell, cell), new Vector2(.5f, .5f), cell, 0, SpriteMeshType.FullRect);
    }

    /// <summary>
    /// 표시 객체 생성
    /// </summary>
    /// <param name="objectName">
    /// 객체 이름
    /// </param>
    /// <param name="sprite">
    /// 스프라이트
    /// </param>
    /// <param name="order">
    /// 순서
    /// </param>
    /// <returns>
    /// 표시 객체
    /// </returns>
    private SpriteRenderer CreateView(string objectName, Sprite sprite, int order)
    {
        // 표시객체
        var view = new GameObject(objectName).AddComponent<SpriteRenderer>();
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

    /// <summary>
    /// 배치
    /// </summary>
    /// <param name="view">
    /// 표시 객체
    /// </param>
    /// <param name="world">
    /// 월드 벡터
    /// </param>
    /// <param name="size">
    /// 크기
    /// </param>
    /// <param name="alpha">
    /// 불투명도
    /// </param>
    private static void Place(SpriteRenderer view, Vector2 world, float size, float alpha)
    {
        view.enabled = alpha > .001f;
        if (!view.enabled) return;

        view.transform.position = world;
        view.transform.localScale = Vector3.one * size;
        view.color = new Color(1f, 1f, 1f, alpha);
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
    private static float Ease(float value) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(value));

    // 시전마다 그대로 재사용하고 전투 씬이 닫힐 때 런타임
    // 리소스를 해제한다.
    // 전투 바다 Overflow 효과 종료 시 자원 해제
    private void OnDestroy()
    {
        // 제거
        Destroy(_generatedEyeSprite);
        // 제거
        Destroy(_eyeTexture);
        // 프레임 스프라이트 순회 항목
        foreach (Sprite frame in _dragonFrames) Destroy(frame);
        // 제거
        Destroy(_generatedWhirlpoolSprite);
        // 제거
        Destroy(_whirlpoolTexture);
        // 제거
        Destroy(_waterTexture);
        // 제거
        Destroy(_waterMaterial);
        // 제거
        Destroy(_waterMesh);
    }
}
