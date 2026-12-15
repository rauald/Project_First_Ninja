using System;

internal sealed class BattleLevelUp
{
    // 레벨
    public int Level { get; private set; } = 1;
    // 경험치
    public float Experience { get; private set; }
    // levels
    private CsvTable _levels;

    // 대상 경험치
    public int TargetExperience => _levels.Contains(Level) ? _levels.GetInt(Level, 0) : 0;

    /// <summary>
    /// 전투 레벨 위 초기화
    /// </summary>
    /// <param name="levels">
    /// levels
    /// </param>
    public void Reset(CsvTable levels)
    {
        _levels = levels;
        Level = 1;
        Experience = 0f;
    }

    /// <summary>
    /// 경험치 추가
    /// </summary>
    /// <param name="amount">
    /// 수량
    /// </param>
    public void AddExperience(float amount) => Experience += amount;

    internal void AdvanceDungeonLevel() => Level++;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    // For Testing 진행
    public void AdvanceForTesting()
    {
        Experience = 0f;
        Level++;
    }
#endif

    /// <summary>
    /// 전투 레벨 위 처리
    /// </summary>
    /// <param name="drawChoices">
    /// 뽑기 선택지목록 콜백
    /// </param>
    /// <param name="resetInput">
    /// 초기화 입력 콜백
    /// </param>
    /// <returns>
    /// 전투 레벨 위 처리 여부
    /// </returns>
    public bool Process(Func<bool> drawChoices, Action resetInput)
    {
        // 대상
        int target = TargetExperience;
        // 대상 초과 0 그리고 경험치 이상 대상 동안 반복
        while (target > 0 && Experience >= target)
        {
            // 경험치에서 대상 차감
            Experience -= target;
            // 레벨 증가
            Level++;
            // 소리 매니저 인스턴스 존재 시 레벨 위 재생
            SoundManager.Instance?.PlayLevelUp();
            // 대상에 대상 경험치 설정
            target = TargetExperience;
            // 대상 이하 0 확인
            if (target <= 0)
            {
                // 경험치에 0 설정
                Experience = 0f;
            }
            // 선택지목록 추첨 확인
            if (drawChoices())
            {
                // 입력 초기화
                resetInput();
                // 참 반환
                return true;
            }
        }
        // 거짓 반환
        return false;
    }
}
