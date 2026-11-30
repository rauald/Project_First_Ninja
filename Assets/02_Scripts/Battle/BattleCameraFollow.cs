using UnityEngine;

internal static class BattleCameraFollow
{
    /// <summary>
    /// 전투 카메라 Follow 추적
    /// </summary>
    /// <param name="camera">
    /// 카메라
    /// </param>
    /// <param name="map">
    /// 전장
    /// </param>
    /// <param name="target">
    /// 대상 위치
    /// </param>
    /// <param name="offset">
    /// 오프셋
    /// </param>
    public static void Follow(Camera camera, BattleMap map, Vector3 target, Vector2 offset)
    {
        // 추적 좌표를 매 프레임 새로 계산해 각성 흔들림이
        // 누적되지 않게 한다.
        // 중심 벡터
        Vector2 center = map.FollowPosition(target, camera) + offset;
        camera.transform.position = new Vector3(center.x, center.y, camera.transform.position.z);
    }
}
