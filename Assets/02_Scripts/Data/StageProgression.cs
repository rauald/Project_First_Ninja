using System;
using System.Collections.Generic;
using System.Linq;

public sealed class StageProgression
{
    // 첫 보상
    private const int FIRST_REWARD = 7;
    // REPEAT 보상
    private const int REPEAT_REWARD = 10;
    // 은자
    private const int SILVER = 0;
    // 금자
    private const int GOLD = 1;

    // 스테이지목록
    private readonly CsvTable _stages;
    // 데이터
    private readonly SaveLoadData _data;
    // 저장 콜백
    private readonly Func<bool> _save;
    // 스테이지 ID목록
    private readonly int[] _stageIds;

    // 스테이지 ID목록
    public IReadOnlyList<int> StageIds => _stageIds;

    /// <summary>
    /// 스테이지 성장 초기화
    /// </summary>
    /// <param name="stages">
    /// 스테이지목록
    /// </param>
    /// <param name="data">
    /// 데이터
    /// </param>
    /// <param name="save">
    /// 저장 콜백
    /// </param>
    public StageProgression(CsvTable stages, SaveLoadData data, Func<bool> save)
    {
        _stages = stages;
        _data = data;
        _save = save;
        // ID 입력
        _stageIds = stages.GetIds().OrderBy(id => id).ToArray();
        _data.ClearedStageIds ??= new List<int>();
    }

    /// <summary>
    /// 스테이지 이름 조회
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    /// <returns>
    /// 스테이지 이름
    /// </returns>
    public string GetStageName(int id) => _stages.GetString(id, 0);
    /// <summary>
    /// 전장 유형 조회
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    /// <returns>
    /// 전장 유형
    /// </returns>
    public int GetMapType(int id) => _stages.GetInt(id, 1);
    /// <summary>
    /// 완료된 존재여부
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    /// <returns>
    /// 완료된 존재여부
    /// </returns>
    public bool HasCleared(int id) => _data.ClearedStageIds.Contains(id);

    /// <summary>
    /// 입장 가능여부
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    /// <returns>
    /// 입장 가능여부
    /// </returns>
    public bool CanEnter(int id)
    {
        // 인덱스
        int index = Array.BinarySearch(_stageIds, id);
        return index >= 0 && (index == 0 || HasCleared(id) || HasCleared(_stageIds[index - 1]));
    }

    /// <summary>
    /// 비우기 기록 시도
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    /// <param name="silver">
    /// 은자 출력
    /// </param>
    /// <param name="gold">
    /// 금자 출력
    /// </param>
    /// <returns>
    /// 기록 비우기 성공 여부
    /// </returns>
    public bool TryRecordClear(int id, out long silver, out long gold)
    {
        return TryRecordResult(id, true, 0, 0, out silver, out gold);
    }

    /// <summary>
    /// 다음 스테이지 조회
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    /// <returns>
    /// 다음 스테이지
    /// </returns>
    public int GetNextStage(int id)
    {
        // 인덱스
        int index = Array.BinarySearch(_stageIds, id);
        return index >= 0 && index + 1 < _stageIds.Length ? _stageIds[index + 1] : 0;
    }

    /// <summary>
    /// 결과 기록 시도
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    /// <param name="isVictory">
    /// 승리 여부
    /// </param>
    /// <param name="collectedSilver">
    /// 수집된 은자
    /// </param>
    /// <param name="collectedGold">
    /// 수집된 금자
    /// </param>
    /// <param name="silver">
    /// 은자 출력
    /// </param>
    /// <param name="gold">
    /// 금자 출력
    /// </param>
    /// <returns>
    /// 기록 결과 성공 여부
    /// </returns>
    public bool TryRecordResult(int id, bool isVictory, long collectedSilver, long collectedGold,
        out long silver, out long gold)
    {
        // 은자에 금자 설정값 0 설정
        silver = gold = 0;
        // 반대 계산값 또는 계산값 미만 계산값 또는
        // collected 금자 미만 0 확인
        if (!CanEnter(id) || collectedSilver < 0 || collectedGold < 0)
        {
            // 거짓 반환
            return false;
        }

        // 첫 비우기 여부
        bool isFirstClear = isVictory && !HasCleared(id);
        // 보상목록
        long[] rewards = new long[2];
        // 계산값 그리고 계산값 또는 계산값 그리고 계산값 확인
        if ((isVictory && !TryAddReward(id, REPEAT_REWARD, rewards))
            // 여부 첫 비우기 그리고 반대 계산값도 대안으로 검사
            || (isFirstClear && !TryAddReward(id, FIRST_REWARD, rewards)))
        {
            // 거짓 반환
            return false;
        }

        // collected 은자 초과 계산값 빼기 계산값 또는
        // collected 금자 초과 계산값 빼기 계산값 확인
        if (collectedSilver > long.MaxValue - rewards[SILVER] || collectedGold > long.MaxValue - rewards[GOLD])
        {
            // 거짓 반환
            return false;
        }

        // 보상목록 항목에 collected 은자 추가
        rewards[SILVER] += collectedSilver;
        // 보상목록 항목에 collected 금자 추가
        rewards[GOLD] += collectedGold;
        // 반대 계산값 그리고 계산값 같음 계산값 그리고
        // collected 금자 같음 0 확인
        if (!isVictory && collectedSilver == 0 && collectedGold == 0)
        {
            // 참 반환
            return true;
        }

        // 재료목록
        List<CharacterMaterialData> materials = _data.CharacterMaterials;
        // balances 배열
        CharacterMaterialData[] balances = new CharacterMaterialData[rewards.Length];
        // 재화 미만 보상목록 길이 동안 반복
        // 재화
        for (int currency = 0; currency < rewards.Length; currency++)
        {
            // balances 항목에 재료목록 찾기 설정
            // 아이템 입력
            balances[currency] = materials.Find(item => item.ItemType == 0 && item.DetailType == currency);
            // 계산값 항목 존재 시 식의 값 초과 최대 값 빼기
            // 계산값 항목 확인
            if (balances[currency]?.Amount > long.MaxValue - rewards[currency])
            {
                // 거짓 반환
                return false;
            }
        }

        // 원본 개수
        int originalCount = materials.Count;
        // 재화 미만 보상목록 길이 동안 반복
        // 재화
        for (int currency = 0; currency < rewards.Length; currency++)
        {
            // balances 항목 다름 빈 참조 확인
            if (balances[currency] != null)
            {
                // balances 항목 수량에 보상목록 항목 추가
                balances[currency].Amount += rewards[currency];
            }
            // 앞선 조건과 다른 경우
            else if (rewards[currency] > 0)
            {
                // 재료목록 캐릭터 머티리얼 데이터 생성 추가
                materials.Add(new CharacterMaterialData
                {
                    // 아이템 유형 계산
                    ItemType = 0,
                    // Detail 유형 계산
                    DetailType = currency,
                    // 수량 계산
                    Amount = rewards[currency]
                // 이어진 식을 마무리
                });
            }
        }

        // 여부 첫 비우기 확인
        if (isFirstClear)
        {
            // Cleared 스테이지 ID목록 ID 추가
            _data.ClearedStageIds.Add(id);
        }

        // 반대 저장 확인
        if (!_save())
        {
            // 여부 첫 비우기 확인
            if (isFirstClear)
            {
                // Cleared 스테이지 ID목록 ID 제거
                _data.ClearedStageIds.Remove(id);
            }

            // 재화 미만 보상목록 길이 동안 반복
            // 재화
            for (int currency = 0; currency < rewards.Length; currency++)
            {
                // balances 항목 다름 빈 참조 확인
                if (balances[currency] != null)
                {
                    // balances 항목 수량에서 보상목록 항목 차감
                    balances[currency].Amount -= rewards[currency];
                }
            }

            // 범위 제거
            materials.RemoveRange(originalCount, materials.Count - originalCount);
            // 거짓 반환
            return false;
        }

        // 은자에 보상목록 항목 설정
        silver = rewards[SILVER];
        // 금자에 보상목록 항목 설정
        gold = rewards[GOLD];
        // 참 반환
        return true;
    }

    /// <summary>
    /// 보상 추가 시도
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    /// <param name="field">
    /// 열
    /// </param>
    /// <param name="rewards">
    /// 보상목록
    /// </param>
    /// <returns>
    /// 추가 보상 성공 여부
    /// </returns>
    private bool TryAddReward(int id, int field, long[] rewards)
    {
        // 아이템 유형
        int itemType = _stages.GetInt(id, field);
        // 재화
        int currency = _stages.GetInt(id, field + 1);
        // 수량
        int amount = _stages.GetInt(id, field + 2);
        // 계산값 또는 계산값 또는 계산값 초과 계산값 또는 수량
        // 미만 0 확인
        if (itemType != 0 || currency < SILVER || currency > GOLD || amount < 0)
        {
            // 거짓 반환
            return false;
        }

        // 보상목록 항목에 수량 추가
        rewards[currency] += amount;
        // 참 반환
        return true;
    }
}
