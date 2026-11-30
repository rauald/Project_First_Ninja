using System.Collections.Generic;
using UnityEngine;

internal sealed class BattlePlayerMovement
{
    // Moving Parameter 여부
    private static readonly int _isMovingParameter = Animator.StringToHash("IsMoving");
    // 충돌
    private readonly BattleBodyCollision _collision = new();

    // 방향
    public Vector2 Facing { get; private set; } = Vector2.right;

    // 전투 플레이어 이동 초기화
    public void Reset() => Facing = Vector2.right;

    /// <summary>
    /// 전투 플레이어 이동 이동
    /// </summary>
    /// <param name="player">
    /// 플레이어
    /// </param>
    /// <param name="animator">
    /// 애니메이터
    /// </param>
    /// <param name="input">
    /// 입력 벡터
    /// </param>
    /// <param name="distance">
    /// 거리
    /// </param>
    /// <param name="radius">
    /// 반경
    /// </param>
    /// <param name="map">
    /// 전장
    /// </param>
    /// <param name="enemies">
    /// 몬스터 목록
    /// </param>
    /// <returns>
    /// 전투 플레이어 이동 이동 결과
    /// </returns>
    public Vector2 Move(SpriteRenderer player, Animator animator, Vector2 input, float distance,
        float radius, BattleMap map, IReadOnlyList<BattleEnemyRoster.Enemy> enemies)
    {
        // 시작 위치
        Vector2 start = player.transform.position;
        // 플레이어 이동 결과
        Vector2 position = _collision.MovePlayer(start, start + input * distance, radius, map, enemies);
        // 트랜스폼 위치에 위치 설정
        player.transform.position = position;
        // Moving 여부
        bool isMoving = input.sqrMagnitude > .01f;
        // Bool 설정
        animator.SetBool(_isMovingParameter, isMoving);
        // 여부 Moving 확인
        if (isMoving)
        {
            // 방향에 입력 정규화 설정
            Facing = input.normalized;
        }
        // 절댓값 초과 0.01 확인
        if (Mathf.Abs(input.x) > .01f)
        {
            // 대상 쪽을 보도록 좌우 방향 설정
            player.flipX = input.x < 0;
        }
        // 위치 반환
        return position;
    }
}
