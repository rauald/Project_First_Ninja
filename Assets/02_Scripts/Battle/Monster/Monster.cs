using UnityEngine;

public abstract class Monster : MonoBehaviour
{
    // 데이터 ID
    public abstract int DataId { get; }
    // 등급
    public int Grade { get; private set; }
    // 공격 Power
    public int AttackPower { get; private set; }
    // 방어력
    public int Defense { get; private set; }
    // 최대 체력
    public int MaxHealth { get; private set; }
    // 체력
    public float Health { get; internal set; }
    // 감속 시간
    internal float SlowTime { get; set; }
    // 화상 시간
    internal float BurnTime { get; set; }
    // 화상 피해
    internal float BurnDamage { get; set; }

    // 이동 속도
    public int MoveSpeed { get; private set; }
    // 치명타 확률
    public int CriticalChance { get; private set; }
    // 치명타 피해
    public int CriticalDamage { get; private set; }
    // 공격 간격
    public int AttackInterval { get; private set; }
    // 공격 배율목록
    private readonly int[] _attackMultipliers = new int[3];

    /// <summary>
    /// 스탯목록 불러오기
    /// </summary>
    /// <param name="data">
    /// 데이터
    /// </param>
    /// <param name="stage">
    /// 스테이지
    /// </param>
    internal void LoadStats(CsvTable data, int stage)
    {
        int stagesCleared = stage - 1;
        // 등급에 데이터 정수 열 조회 설정
        Grade = data.GetInt(DataId, 1);
        // 스테이지 기조에 따라 공격력은 0.5에서 올림한다.
        AttackPower = (int)System.Math.Round(data.GetInt(DataId, 2) * (1 + stagesCleared * 1.5),
            System.MidpointRounding.AwayFromZero);
        Defense = data.GetInt(DataId, 3) * stage;
        MaxHealth = data.GetInt(DataId, 4) * (1 + stagesCleared * 2);
        // 체력에 최대 체력 설정
        Health = MaxHealth;
        // 감속 시간에 화상 시간 설정값 화상 피해 설정값 0
        // 설정
        SlowTime = BurnTime = BurnDamage = 0f;
        // 이동 속도에 데이터 정수 열 조회 설정
        MoveSpeed = data.GetInt(DataId, 5);
        // 치명타 확률에 데이터 정수 열 조회 설정
        CriticalChance = data.GetInt(DataId, 6);
        // 치명타 피해에 데이터 정수 열 조회 설정
        CriticalDamage = data.GetInt(DataId, 7);
        // 공격 간격에 데이터 정수 열 조회 설정
        AttackInterval = data.GetInt(DataId, 8);
        // 반복인덱스 미만 공격 배율목록 길이 동안 반복
        // 반복인덱스
        for (int i = 0; i < _attackMultipliers.Length; i++)
        {
            // 공격 배율목록 항목에 데이터 정수 열 조회 설정
            _attackMultipliers[i] = data.GetInt(DataId, i + 9);
        }
    }

    /// <summary>
    /// 공격 배율 조회
    /// </summary>
    /// <param name="pattern">
    /// 패턴
    /// </param>
    /// <returns>
    /// 공격 배율
    /// </returns>
    internal int GetAttackMultiplier(int pattern) => _attackMultipliers[pattern];
}
