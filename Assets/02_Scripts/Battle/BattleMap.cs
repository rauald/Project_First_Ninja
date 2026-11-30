using UnityEngine;

public sealed class BattleMap : MonoBehaviour
{
    // 타일 개수
    private const int TILE_COUNT = 10;
    // 타일 크기
    [SerializeField, Min(.1f)] private float _tileSize = 2f;
    // floors 배열
    [SerializeField] private Sprite[] _floors;

    // tiles 배열
    private SpriteRenderer[] _tiles;
    // 절반 영역
    public float HalfExtent => TILE_COUNT * _tileSize * .5f;

    /// <summary>
    /// 지형 설정
    /// </summary>
    /// <param name="type">
    /// 유형
    /// </param>
    public void SetTerrain(int type)
    {
        // tiles 같음 빈 참조 확인
        if (_tiles == null)
        {
            // tiles에 배열 생성 설정
            _tiles = new SpriteRenderer[TILE_COUNT * TILE_COUNT];
            // 세로 미만 타일 개수 동안 반복
            // 세로 좌표
            for (int y = 0; y < TILE_COUNT; y++)
            {
                // 가로 미만 타일 개수 동안 반복
                // 가로 좌표
                for (int x = 0; x < TILE_COUNT; x++)
                {
                    // cell
                    GameObject cell = new($"Tile {x}, {y}");
                    // 부모 설정
                    cell.transform.SetParent(transform, false);
                    // 타일
                    SpriteRenderer tile = cell.AddComponent<SpriteRenderer>();
                    // 타일 정렬 순서에 음수 100 설정
                    tile.sortingOrder = -100;
                    // tiles 항목에 타일 설정
                    _tiles[y * TILE_COUNT + x] = tile;
                }
            }
        }

        // floor 스프라이트
        Sprite floor = _floors[Mathf.Clamp(type - 1, 0, _floors.Length - 1)];
        // 크기
        Vector2 size = floor.bounds.size;
        // 반복인덱스 미만 tiles 길이 동안 반복
        // 반복인덱스
        for (int i = 0; i < _tiles.Length; i++)
        {
            // 타일
            SpriteRenderer tile = _tiles[i];
            // 타일 스프라이트에 floor 설정
            tile.sprite = floor;
            // 비율 벡터
            Vector3 scale = new(_tileSize / size.x, _tileSize / size.y, 1f);
            // 트랜스폼 로컬 비율에 비율 설정
            tile.transform.localScale = scale;
            // 트랜스폼 로컬 위치에 벡터 3 생성 빼기 비율 벡터 3
            // 설정
            tile.transform.localPosition = new Vector3((i % TILE_COUNT + .5f) * _tileSize - HalfExtent,
                // 계산값 곱하기 타일 크기 빼기 절반 영역 인수 전달
                (i / TILE_COUNT + .5f) * _tileSize - HalfExtent) - Vector3.Scale(floor.bounds.center, scale);
        }
    }

    /// <summary>
    /// Inside 제한
    /// </summary>
    /// <param name="position">
    /// 위치
    /// </param>
    /// <param name="margin">
    /// 여백
    /// </param>
    /// <returns>
    /// Inside 제한 결과
    /// </returns>
    public Vector2 ClampInside(Vector2 position, float margin)
    {
        // 제한
        float limit = Mathf.Max(0f, HalfExtent - margin);
        return new Vector2(Mathf.Clamp(position.x, -limit, limit), Mathf.Clamp(position.y, -limit, limit));
    }

    /// <summary>
    /// 위치 추적
    /// </summary>
    /// <param name="position">
    /// 위치
    /// </param>
    /// <param name="camera">
    /// 카메라
    /// </param>
    /// <returns>
    /// 위치 추적 결과
    /// </returns>
    public Vector2 FollowPosition(Vector2 position, Camera camera)
    {
        // 가로 좌표
        float x = Mathf.Max(0f, HalfExtent - camera.orthographicSize * camera.aspect);
        // 세로 좌표
        float y = Mathf.Max(0f, HalfExtent - camera.orthographicSize);
        return new Vector2(Mathf.Clamp(position.x, -x, x), Mathf.Clamp(position.y, -y, y));
    }
}
