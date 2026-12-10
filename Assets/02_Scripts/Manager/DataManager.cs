using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class DataManager : Singleton<DataManager>
{
    // tables 배열
    [SerializeField] private TextAsset[] _tables;

    // 데이터 조회표
    private Dictionary<string, CsvTable> _data = new();

    // 표 개수
    public int TableCount => _data.Count;

    /// <summary>
    /// 표 조회
    /// </summary>
    /// <param name="tableName">
    /// 표 이름
    /// </param>
    /// <returns>
    /// 표
    /// </returns>
    public CsvTable GetTable(string tableName)
    {
        return _data[tableName];
    }

    // Tables 불러오기
    public void LoadTables()
    {
        // 데이터 조회표
        Dictionary<string, CsvTable> data = new(StringComparer.Ordinal);
        // 에셋 순회 항목
        foreach (TextAsset asset in _tables)
        {
            // 에셋 같음 빈 참조 확인
            if (asset == null)
            {
                // 오류를 예외로 전달
                throw new InvalidOperationException("연결되지 않은 CSV가 있습니다.");
            }

            // 예외가 날 수 있는 처리 시작
            try
            {
                // 데이터 에셋 이름 추가
                data.Add(asset.name, CsvTable.Parse(asset.text));
            }
            // 발생한 예외 처리
            // 예외 예외
            catch (FormatException exception)
            {
                // 오류를 예외로 전달
                throw new FormatException($"{asset.name}: {exception.Message}", exception);
            }
        }

        // 스테이지목록
        CsvTable stages = data["StageData"];
        // 몬스터목록
        CsvTable monsters = data["MonsterData"];
        foreach (string name in DungeonProgression.TableNames)
        {
            CsvTable dungeon = data[name];
            for (int stage = 1; stage <= DungeonProgression.STAGE_COUNT; stage++)
            {
                if (!dungeon.Contains(stage) || !monsters.Contains(dungeon.GetInt(stage, 0))
                    || dungeon.GetInt(stage, 1) <= 0)
                {
                    throw new FormatException($"{name} {stage}단계의 몬스터 또는 제한시간을 확인하세요.");
                }
            }
        }
        // 스테이지 ID 순회 항목
        foreach (int stageId in stages.GetIds())
        {
            // 열 이하 6 동안 반복
            // 열
            for (int field = 2; field <= 6; field++)
            {
                // 몬스터 ID
                int monsterId = stages.GetInt(stageId, field);
                // 반대 몬스터목록 몬스터 ID 포함여부 확인
                if (!monsters.Contains(monsterId))
                {
                    // 오류를 예외로 전달
                    throw new FormatException($"스테이지 {stageId}의 몬스터 ID {monsterId}가 없습니다.");
                }
            }
        }

        // 레벨 위 스킬목록 검증
        ValidateLevelUpSkills(data["BattleActiveSkillData"], data["BattleActiveSkillLevelUpData"]);
        // 레벨 위 스킬목록 검증
        ValidateLevelUpSkills(data["BattlePassiveSkillData"], data["BattlePassiveSkillLevelUpData"]);
        // 데이터에 데이터 설정
        _data = data;
    }

    /// <summary>
    /// 레벨 위 스킬목록 검증
    /// </summary>
    /// <param name="skills">
    /// 스킬목록
    /// </param>
    /// <param name="levelUps">
    /// 레벨 상승
    /// </param>
    private static void ValidateLevelUpSkills(CsvTable skills, CsvTable levelUps)
    {
        // 스킬 Types
        HashSet<int> skillTypes = new();
        // ID 순회 항목
        foreach (int id in skills.GetIds())
        {
            // 스킬 Types 스킬목록 정수 열 조회 추가
            skillTypes.Add(skills.GetInt(id, 0));
        }

        // ID 순회 항목
        foreach (int id in levelUps.GetIds())
        {
            // 스킬 유형
            int skillType = levelUps.GetInt(id, 0);
            // 반대 스킬 Types 스킬 유형 포함여부 확인
            if (!skillTypes.Contains(skillType))
            {
                // 오류를 예외로 전달
                throw new FormatException($"레벨업 행 {id}의 기본 스킬 유형 {skillType}이 없습니다.");
            }
        }
    }
}
