using System;
using System.Collections.Generic;
using UnityEngine;

internal sealed class BattleWaveProgression
{
    // 최종 파동
    public const int FINAL_WAVE = 5;
    // SPAWN 창
    public const float SPAWN_WINDOW = 10f;
    // 첫 파동 경험치 행
    private const int FIRST_WAVE_EXPERIENCE_ROW = 8;
    // NAMED 경험치 행
    private const int NAMED_EXPERIENCE_ROW = 12;

    // 대기중
    private readonly Queue<(int Field, int Row, int Wave)> _pending = new();
    // 생존 몬스터목록 여부
    private readonly Func<int, bool> _hasLivingMonsters;
    // 시도 Spawn 콜백
    private readonly Func<int, int, int, bool> _trySpawn;
    // 비우기 몬스터목록 콜백
    private readonly Action _clearMonsters;
    // 표시 Warning 콜백
    private readonly Action<bool> _showWarning;
    // regular Scheduled
    private int _regularScheduled;
    // named 파동
    private int _namedWave;

    // 파동
    public int Wave { get; private set; }
    // 남은
    public float Remaining { get; private set; }
    // 최종 보스 Spawned 여부
    public bool HasFinalBossSpawned => Wave == FINAL_WAVE && _namedWave == 0;

    /// <summary>
    /// 전투 파동 성장 초기화
    /// </summary>
    /// <param name="hasLivingMonsters">
    /// 생존 몬스터 목록 여부
    /// </param>
    /// <param name="trySpawn">
    /// 시도 소환 콜백
    /// </param>
    /// <param name="clearMonsters">
    /// 비우기 몬스터 목록 콜백
    /// </param>
    /// <param name="showWarning">
    /// 표시 경고 콜백
    /// </param>
    public BattleWaveProgression(Func<int, bool> hasLivingMonsters, Func<int, int, int, bool> trySpawn,
        Action clearMonsters, Action<bool> showWarning)
    {
        _hasLivingMonsters = hasLivingMonsters;
        _trySpawn = trySpawn;
        _clearMonsters = clearMonsters;
        _showWarning = showWarning;
    }

    // 전투 파동 성장 초기화
    public void Reset()
    {
        _pending.Clear();
        Wave = _regularScheduled = _namedWave = 0;
        Remaining = .5f;
    }

    /// <summary>
    /// 전투 파동 성장 진행
    /// </summary>
    /// <param name="delta">
    /// 이번 프레임 경과 시간
    /// </param>
    /// <param name="interval">
    /// 간격
    /// </param>
    public void Advance(float delta, float interval)
    {
        // 파동 미만 최종 파동 확인
        if (Wave < FINAL_WAVE)
        {
            // 남은에서 프레임경과시간 차감
            Remaining -= delta;
            // 남은 이하 0 또는 Cleared 여부 확인
            if (Remaining <= 0f || IsCleared())
            {
                // 남은에 간격 설정
                Remaining = interval;
                // regular Scheduled에 0 설정
                _regularScheduled = 0;
                // 파동 증가
                Wave++;
                // 파동 같음 최종 파동 확인
                if (Wave == FINAL_WAVE)
                {
                    // 대기중 비우기
                    _pending.Clear();
                    // 몬스터목록 비우기
                    _clearMonsters();
                }
                // 파동 패턴 일치 여부 확인
                if (Wave is 3 or FINAL_WAVE)
                {
                    // named 파동에 파동 설정
                    _namedWave = Wave;
                }
            }
        }

        // named 파동 다름 0 그리고 Spawn 시도 확인
        if (_namedWave != 0 && _trySpawn(_namedWave == FINAL_WAVE ? 6 : 5, NAMED_EXPERIENCE_ROW, _namedWave))
        {
            // Warning 표시
            _showWarning(_namedWave == FINAL_WAVE);
            // named 파동에 0 설정
            _namedWave = 0;
        }
        // 파동 같음 0 또는 파동 같음 최종 파동 확인
        if (Wave == 0 || Wave == FINAL_WAVE)
        {
            // 함수 실행 종료
            return;
        }

        // 개수
        int count = GetRegularCount(Wave);
        // 진행도
        float progress = Mathf.Clamp01((interval - Remaining) / SPAWN_WINDOW);
        // due
        int due = progress >= 1f ? count : Mathf.FloorToInt(progress * count);
        // regular Scheduled 미만 due 동안 반복
        while (_regularScheduled < due)
        {
            // 열
            int field = Wave == 4 ? 2 + _regularScheduled % 3 : 1 + Wave;
            // 대기중 추가
            _pending.Enqueue((field, FIRST_WAVE_EXPERIENCE_ROW + Wave - 1, Wave));
            // regular Scheduled 증가
            _regularScheduled++;
        }

        // Peek 시도 그리고 Spawn 시도 동안 반복
        // 대기중 추출 값
        while (_pending.TryPeek(out var pending) && _trySpawn(pending.Field, pending.Row, pending.Wave))
        {
            // 대기중 꺼내기
            _pending.Dequeue();
        }
    }

    /// <summary>
    /// 완료된 여부
    /// </summary>
    /// <returns>
    /// 완료된 여부
    /// </returns>
    private bool IsCleared()
    {
        return Wave > 0 && _regularScheduled >= GetRegularCount(Wave)
            && _pending.Count == 0 && _namedWave == 0 && !_hasLivingMonsters(Wave);
    }

    /// <summary>
    /// Regular 개수 조회
    /// </summary>
    /// <param name="wave">
    /// 파동
    /// </param>
    /// <returns>
    /// Regular 개수
    /// </returns>
    private static int GetRegularCount(int wave) => 100 + (wave - 1) * 20;
}
