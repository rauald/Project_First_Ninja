using System.Collections.Generic;
using UnityEngine;

internal sealed class BattleBodyCollision
{
    // 접촉 여백
    private const float CONTACT_MARGIN = .002f;
    // 접선 허용오차
    private const float TANGENT_TOLERANCE = .000001f;
    // 최대 밀기 이동단위
    private const float MAX_PUSH_STEP = .08f;
    // 밀기 여유거리
    private const float PUSH_CLEARANCE = CONTACT_MARGIN + .0001f;
    // 대각선
    private const float DIAGONAL = .70710678f;
    // 측면 전방
    private const float SIDE_FORWARD = .25881905f;
    // 측면 LATERAL
    private const float SIDE_LATERAL = .96592583f;

    // pushed 조회표
    private readonly Dictionary<BattleEnemyRoster.Enemy, Vector2> _pushed = new();

    /// <summary>
    /// 플레이어 이동
    /// </summary>
    /// <param name="start">
    /// 시작 벡터
    /// </param>
    /// <param name="destination">
    /// 이동 목표 위치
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
    /// 플레이어 이동 결과
    /// </returns>
    public Vector2 MovePlayer(Vector2 start, Vector2 destination, float radius, BattleMap map,
        IReadOnlyList<BattleEnemyRoster.Enemy> enemies)
    {
        // 경계
        float border = Mathf.Max(.4f, radius);
        // 이동량
        Vector2 motion = map.ClampInside(destination, border) - start;
        // 거리
        float distance = motion.magnitude;
        // 거리 미만 0.0001 확인
        if (distance < .0001f)
        {
            // 시작 반환
            return start;
        }

        // steps
        int steps = Mathf.CeilToInt(distance / MAX_PUSH_STEP);
        // 이동단위
        Vector2 step = motion * (1f / steps);
        // 측면 벡터
        Vector2 side = new(-step.y, step.x);
        // 위치
        Vector2 position = start;
        // 인덱스 미만 steps 동안 반복
        // 인덱스
        for (int index = 0; index < steps; index++)
        {
            // 계산값 또는 계산값 또는 플레이어 이동 시도 또는
            // 플레이어 이동 시도 확인
            if (TryMovePlayer(ref position, step, radius, map, enemies)
                // 시도 이동 플레이어도 대안으로 검사
                || TryMovePlayer(ref position, (step + side) * DIAGONAL, radius, map, enemies)
                // 시도 이동 플레이어도 대안으로 검사
                || TryMovePlayer(ref position, (step - side) * DIAGONAL, radius, map, enemies)
                // 시도 이동 플레이어도 대안으로 검사
                || TryMovePlayer(ref position, step * SIDE_FORWARD + side * SIDE_LATERAL, radius, map, enemies)
                // 시도 이동 플레이어도 대안으로 검사
                || TryMovePlayer(ref position, step * SIDE_FORWARD - side * SIDE_LATERAL, radius, map, enemies)
                // 시도 이동 플레이어도 대안으로 검사
                || TryMovePlayer(ref position, step * SIDE_FORWARD + side * SIDE_LATERAL,
                    // 반경 인수 전달
                    radius, map, enemies, side.normalized * -1f)
                // 시도 이동 플레이어도 대안으로 검사
                || TryMovePlayer(ref position, step * SIDE_FORWARD - side * SIDE_LATERAL,
                    // 반경 인수 전달
                    radius, map, enemies, side.normalized))
            {
                // 다음 반복 항목으로 이동
                continue;
            }

            // 위치에 이동 설정
            position = Move(position, position + step, radius, map, enemies);
        }
        // 위치 반환
        return position;
    }

    /// <summary>
    /// 플레이어 이동 시도
    /// </summary>
    /// <param name="position">
    /// 위치
    /// </param>
    /// <param name="step">
    /// 이동단위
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
    /// <param name="pushDirection">
    /// 밀기 방향
    /// </param>
    /// <returns>
    /// 이동 플레이어 성공 여부
    /// </returns>
    private bool TryMovePlayer(ref Vector2 position, Vector2 step, float radius, BattleMap map,
        IReadOnlyList<BattleEnemyRoster.Enemy> enemies, Vector2 pushDirection = default)
    {
        // 목적지 벡터
        Vector2 destination = map.ClampInside(position + step, Mathf.Max(.4f, radius));
        // 방향
        Vector2 direction = (destination - position).normalized;
        // 방향 제곱 길이 같음 0 확인
        if (direction.sqrMagnitude == 0f)
        {
            // 거짓 반환
            return false;
        }

        // 막힌 방향에 쓰인 위치는 버리고 가능한 방향의 위치만
        // 전장에 반영한다.
        _pushed.Clear();
        // 반대 Make Room 시도 확인
        if (!TryMakeRoom(position, destination, radius, pushDirection.sqrMagnitude > 0f ? pushDirection : direction,
                // 전장 인수 전달
                map, enemies, null))
        {
            // pushed 비우기
            _pushed.Clear();
            // 거짓 반환
            return false;
        }

        // 밀기 순회 항목
        foreach (var push in _pushed)
        {
            // 키 몸체 위치에 밀기 값 설정
            push.Key.BodyPosition = push.Value;
            // 트랜스폼 위치에 밀기 값 설정
            push.Key.View.transform.position = push.Value;
        }
        // pushed 비우기
        _pushed.Clear();
        // 위치에 목적지 설정
        position = destination;
        // 참 반환
        return true;
    }

    /// <summary>
    /// Make Room 시도
    /// </summary>
    /// <param name="origin">
    /// 시작점
    /// </param>
    /// <param name="destination">
    /// 이동 목표 위치
    /// </param>
    /// <param name="radius">
    /// 반경
    /// </param>
    /// <param name="direction">
    /// 방향
    /// </param>
    /// <param name="map">
    /// 전장
    /// </param>
    /// <param name="enemies">
    /// 몬스터 목록
    /// </param>
    /// <param name="mover">
    /// mover
    /// </param>
    /// <returns>
    /// Make Room 성공 여부
    /// </returns>
    private bool TryMakeRoom(Vector2 origin, Vector2 destination, float radius, Vector2 direction, BattleMap map,
        IReadOnlyList<BattleEnemyRoster.Enemy> enemies, BattleEnemyRoster.Enemy mover)
    {
        // 인덱스 미만 몬스터목록 개수 동안 반복
        // 인덱스
        for (int index = 0; index < enemies.Count; index++)
        {
            // 몬스터
            var enemy = enemies[index];
            // 몬스터 같음 mover 또는 몬스터 여부 상자 확인
            if (enemy == mover || enemy.IsChest)
            {
                // 다음 반복 항목으로 이동
                continue;
            }

            // 현재 벡터
            // planned 추출 값
            Vector2 current = _pushed.TryGetValue(enemy, out Vector2 planned) ? planned : enemy.BodyPosition;
            // 오프셋
            Vector2 offset = current - destination;
            // 여유거리
            float clearance = radius + enemy.BodyRadius + PUSH_CLEARANCE;
            // 오프셋 제곱 길이 이상 여유거리 곱하기 여유거리 확인
            if (offset.sqrMagnitude >= clearance * clearance)
            {
                // 다음 반복 항목으로 이동
                continue;
            }

            // 원래 앞에 있던 몸체만 연쇄적으로 민다. 원래 위치
            // 순서가 재귀의 순환을 막는다.
            // 순서
            float order = Vector2.Dot(enemy.BodyPosition - origin, direction);
            // mover 다름 빈 참조에 따라 값 선택 확인
            if (mover != null ? order <= 0f : order < -TANGENT_TOLERANCE)
            {
                // 거짓 반환
                return false;
            }

            // 전방
            float forward = Vector2.Dot(offset, direction);
            // lateral Squared
            float lateralSquared = Mathf.Max(0f, offset.sqrMagnitude - forward * forward);
            // 밀기
            float push = Mathf.Sqrt(clearance * clearance - lateralSquared) - forward;
            // 대상 벡터
            Vector2 target = current + direction * push;
            // bounded 벡터
            Vector2 bounded = map.ClampInside(target, Mathf.Max(.4f, enemy.BodyRadius));
            // 제곱 길이 초과 계산값 곱하기 계산값 또는 반대
            // Make Room 시도 확인
            if ((bounded - target).sqrMagnitude > TANGENT_TOLERANCE * TANGENT_TOLERANCE
                // 반대 Make Room 시도도 대안으로 검사
                || !TryMakeRoom(enemy.BodyPosition, bounded, enemy.BodyRadius, direction, map, enemies, enemy))
            {
                // 거짓 반환
                return false;
            }
            // pushed 항목에 bounded 설정
            _pushed[enemy] = bounded;
        }
        // 참 반환
        return true;
    }

    // 반경은 기본 스프라이트에서 한 번 정해 애니메이션
    // 프레임에 따라 변하지 않게 한다.
    /// <summary>
    /// 반경 조회
    /// </summary>
    /// <param name="sprite">
    /// 스프라이트
    /// </param>
    /// <param name="height">
    /// 높이
    /// </param>
    /// <returns>
    /// 반경
    /// </returns>
    public static float GetRadius(Sprite sprite, float height)
    {
        // 크기
        Vector3 size = sprite.bounds.size;
        return .5f * height * Mathf.Min(1f, size.x / size.y);
    }

    /// <summary>
    /// Occupy 가능여부
    /// </summary>
    /// <param name="position">
    /// 위치
    /// </param>
    /// <param name="radius">
    /// 반경
    /// </param>
    /// <param name="enemies">
    /// 몬스터 목록
    /// </param>
    /// <param name="player">
    /// 플레이어 위치
    /// </param>
    /// <param name="playerRadius">
    /// 플레이어 반경
    /// </param>
    /// <returns>
    /// Occupy 가능여부
    /// </returns>
    public static bool CanOccupy(Vector2 position, float radius, IReadOnlyList<BattleEnemyRoster.Enemy> enemies,
        Vector2 player, float playerRadius)
    {
        // Overlaps 확인
        if (Overlaps(position, radius, player, playerRadius))
        {
            // 거짓 반환
            return false;
        }
        // 인덱스 미만 몬스터목록 개수 동안 반복
        // 인덱스
        for (int index = 0; index < enemies.Count; index++)
        {
            // 몬스터
            var enemy = enemies[index];
            // 반대 몬스터 여부 상자 그리고 Overlaps 확인
            if (!enemy.IsChest && Overlaps(position, radius, enemy.BodyPosition, enemy.BodyRadius))
            {
                // 거짓 반환
                return false;
            }
        }
        // 참 반환
        return true;
    }

    /// <summary>
    /// Overlaps
    /// </summary>
    /// <param name="first">
    /// 첫 벡터
    /// </param>
    /// <param name="firstRadius">
    /// 첫 반경
    /// </param>
    /// <param name="second">
    /// second 벡터
    /// </param>
    /// <param name="secondRadius">
    /// second 반경
    /// </param>
    /// <returns>
    /// Overlaps 여부
    /// </returns>
    private static bool Overlaps(Vector2 first, float firstRadius, Vector2 second, float secondRadius)
    {
        // 여유거리
        float clearance = firstRadius + secondRadius + CONTACT_MARGIN;
        return (first - second).sqrMagnitude < clearance * clearance;
    }

    /// <summary>
    /// 전투 몸체 충돌 이동
    /// </summary>
    /// <param name="start">
    /// 시작 벡터
    /// </param>
    /// <param name="destination">
    /// 이동 목표 위치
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
    /// <param name="mover">
    /// mover
    /// </param>
    /// <param name="player">
    /// 플레이어 위치
    /// </param>
    /// <param name="playerRadius">
    /// 플레이어 반경
    /// </param>
    /// <returns>
    /// 전투 몸체 충돌 이동 결과
    /// </returns>
    public static Vector2 Move(Vector2 start, Vector2 destination, float radius, BattleMap map,
        IReadOnlyList<BattleEnemyRoster.Enemy> enemies, BattleEnemyRoster.Enemy mover = null,
        Vector2 player = default, float playerRadius = 0f)
    {
        // 경계
        float border = Mathf.Max(.4f, radius);
        // 위치
        Vector2 position = start;
        // 첫 접촉 후 남은 이동량을 접선에 투영하고 한 번 더
        // 검사한다.
        // pass
        for (int pass = 0; pass < 2; pass++)
        {
            // 이동량
            Vector2 motion = map.ClampInside(destination, border) - position;
            // 이동량 제곱 길이 미만 1E-08 확인
            if (motion.sqrMagnitude < .00000001f)
            {
                // 현재 반복 또는 분기 종료
                break;
            }

            // 타격
            float hit = 1f;
            // 일반 벡터
            Vector2 normal = Vector2.zero;
            // mover 다름 빈 참조 확인
            if (mover != null)
            {
                // 테스트 몸체
                TestBody(position, motion, player, radius + playerRadius, ref hit, ref normal);
            }
            // 인덱스 미만 몬스터목록 개수 동안 반복
            // 인덱스
            for (int index = 0; index < enemies.Count; index++)
            {
                // 몬스터
                var enemy = enemies[index];
                // 몬스터 다름 mover 그리고 반대 몬스터 여부 상자
                // 확인
                if (enemy != mover && !enemy.IsChest)
                {
                    // 테스트 몸체
                    TestBody(position, motion, enemy.BodyPosition, radius + enemy.BodyRadius,
                        // 타격 인수 전달
                        ref hit, ref normal);
                }
            }
            // 위치에 이동량 곱하기 타격 추가
            position += motion * hit;
            // 타격 이상 1 확인
            if (hit >= 1f)
            {
                // 현재 반복 또는 분기 종료
                break;
            }

            // 남은 벡터
            Vector2 remaining = motion * (1f - hit);
            // 목적지에 위치 더하기 남은 빼기 일반 곱하기 내적 벡터
            // 2 설정
            destination = position + remaining - normal * Vector2.Dot(remaining, normal);
        }
        // 위치 반환
        return position;
    }

    /// <summary>
    /// 테스트 몸체
    /// </summary>
    /// <param name="start">
    /// 시작 벡터
    /// </param>
    /// <param name="motion">
    /// 이동량
    /// </param>
    /// <param name="center">
    /// 중심 벡터
    /// </param>
    /// <param name="radius">
    /// 반경
    /// </param>
    /// <param name="firstHit">
    /// 첫 타격
    /// </param>
    /// <param name="normal">
    /// 일반 벡터
    /// </param>
    private static void TestBody(Vector2 start, Vector2 motion, Vector2 center, float radius,
        ref float firstHit, ref Vector2 normal)
    {
        // 오프셋
        Vector2 offset = start - center;
        // approach
        float approach = Vector2.Dot(offset, motion);
        // 접선 투영 뒤 남은 반올림 오차를 몸체를 향한 이동으로
        // 처리하지 않는다.
        if (approach >= -TANGENT_TOLERANCE)
        {
            // 함수 실행 종료
            return;
        }

        // 길이 Squared
        float lengthSquared = motion.sqrMagnitude;
        // 여유거리
        float clearance = radius + CONTACT_MARGIN;
        // 거리
        float distance = Mathf.Max(0f, offset.sqrMagnitude - clearance * clearance);
        // discriminant
        float discriminant = approach * approach - lengthSquared * distance;
        // discriminant 이하 0 확인
        if (discriminant <= 0f)
        {
            // 함수 실행 종료
            return;
        }

        // 타격
        float hit = distance / (-approach + Mathf.Sqrt(discriminant));
        // 타격 미만 첫 타격 확인
        if (hit < firstHit)
        {
            // 첫 타격에 타격 설정
            firstHit = hit;
            // 일반에 정규화 설정
            normal = (offset + motion * hit).normalized;
        }
    }
}
