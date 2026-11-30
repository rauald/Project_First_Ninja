using System.Collections.Generic;
using UnityEngine;

public sealed class MonsterController : MonoBehaviour
{
    /// <summary>
    /// 접촉 거리 밖이면 추적 목적지를 계산
    /// </summary>
    /// <param name="target">
    /// 대상 위치
    /// </param>
    /// <param name="contactDistance">
    /// 접촉 거리
    /// </param>
    /// <param name="speed">
    /// 속도
    /// </param>
    /// <param name="delta">
    /// 이번 프레임 경과 시간
    /// </param>
    /// <param name="view">
    /// 표시 객체
    /// </param>
    /// <param name="destination">
    /// 이동 목표 위치를 출력
    /// </param>
    /// <returns>
    /// 추적할 목적지가 있는지 여부
    /// </returns>
    internal bool TryGetChaseDestination(Vector2 target, float contactDistance, float speed, float delta,
        SpriteRenderer view, out Vector2 destination)
    {
        // 현재 위치
        Vector2 current = transform.position;
        // 대상이 접촉 거리 안인지 확인
        if ((target - current).sqrMagnitude <= contactDistance * contactDistance)
        {
            // 목적지에 현재 설정
            destination = current;
            // 거짓 반환
            return false;
        }

        // 대상 쪽을 보도록 좌우 방향 설정
        view.flipX = target.x < current.x;
        // 목적지에 대상 쪽 다음 위치 계산 설정
        destination = Vector2.MoveTowards(current, target, speed * delta);
        // 참 반환
        return true;
    }

    /// <summary>
    /// 충돌 범위 안에서 몬스터 이동
    /// </summary>
    /// <param name="enemy">
    /// 몬스터
    /// </param>
    /// <param name="destination">
    /// 이동 목표 위치
    /// </param>
    /// <param name="player">
    /// 플레이어 위치
    /// </param>
    /// <param name="playerRadius">
    /// 플레이어 반경
    /// </param>
    /// <param name="map">
    /// 전장
    /// </param>
    /// <param name="enemies">
    /// 몬스터 목록
    /// </param>
    internal void Move(BattleEnemyRoster.Enemy enemy, Vector2 destination, Vector2 player, float playerRadius,
        BattleMap map, IReadOnlyList<BattleEnemyRoster.Enemy> enemies)
    {
        enemy.BodyPosition = BattleBodyCollision.Move(enemy.BodyPosition, destination,
            enemy.BodyRadius, map, enemies, enemy, player, playerRadius);
        transform.position = enemy.BodyPosition;
    }
}
