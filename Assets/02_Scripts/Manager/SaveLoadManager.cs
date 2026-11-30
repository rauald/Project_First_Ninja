using System;
using System.IO;
using UnityEngine;

public sealed class SaveLoadManager
{
    // 파일 경로
    private string FilePath => Path.Combine(Application.persistentDataPath, "gameData.json");
    // 저장 여부
    private bool _canSave = true;

    // Cur 데이터
    public SaveLoadData CurData { get; private set; } = new();

    // 데이터 불러오기
    public void LoadData()
    {
        // 반대 Exists 파일 확인
        if (!File.Exists(FilePath))
        {
            // Cur 데이터에 New 저장 생성 설정
            CurData = CreateNewSave();
            // 가능 저장에 참 설정
            _canSave = true;
            // 함수 실행 종료
            return;
        }

        // 예외가 날 수 있는 처리 시작
        try
        {
            // 데이터
            SaveLoadData data = new();
            // 시작 JSON Overwrite
            JsonUtility.FromJsonOverwrite(File.ReadAllText(FilePath), data);
            // Cur 데이터에 데이터 설정
            CurData = data;
            // 가능 저장에 참 설정
            _canSave = true;
        }
        // 발생한 예외 처리
        // 예외 예외
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            // Cur 데이터에 저장 로드 데이터 생성 설정
            CurData = new SaveLoadData();
            // 가능 저장에 거짓 설정
            _canSave = false;
            // Log Warning
            Debug.LogWarning($"저장 파일을 읽지 못했습니다. {exception.Message}");
        }
    }

    /// <summary>
    /// 데이터 저장
    /// </summary>
    /// <returns>
    /// 데이터 저장 여부
    /// </returns>
    public bool SaveData()
    {
        if (!_canSave)
        {
            return false;
        }

        return WriteData(CurData);
    }

    /// <summary>
    /// 새 저장 생성
    /// </summary>
    /// <returns>
    /// 새 저장
    /// </returns>
    private static SaveLoadData CreateNewSave()
    {
        return new SaveLoadData
        {
            CharacterMaterials = new()
            {
                new CharacterMaterialData { ItemType = 0, DetailType = 0, Amount = 5000 },
                new CharacterMaterialData { ItemType = 0, DetailType = 1, Amount = 0 }
            }
        };
    }

#if UNITY_EDITOR
    /// <summary>
    /// 대상 테스트용 초기화 시도
    /// </summary>
    /// <returns>
    /// 초기화 대상 테스트용 성공 여부
    /// </returns>
    internal bool TryResetForTesting()
    {
        // fresh
        SaveLoadData fresh = CreateNewSave();
        // 반대 데이터 기록 확인
        if (!WriteData(fresh))
        {
            // 거짓 반환
            return false;
        }

        // Cur 데이터에 fresh 설정
        CurData = fresh;
        // 가능 저장에 참 설정
        _canSave = true;
        // 참 반환
        return true;
    }
#endif

    /// <summary>
    /// 데이터 기록
    /// </summary>
    /// <param name="data">
    /// 데이터
    /// </param>
    /// <returns>
    /// 데이터 기록 여부
    /// </returns>
    private bool WriteData(SaveLoadData data)
    {
        // 임시 경로
        string tempPath = FilePath + ".tmp";
        // 예외가 날 수 있는 처리 시작
        try
        {
            // Directory 생성
            Directory.CreateDirectory(Application.persistentDataPath);
            // 전체 문구 기록
            File.WriteAllText(tempPath, JsonUtility.ToJson(data, true));
            // Exists 파일 확인
            if (File.Exists(FilePath))
            {
                // 파일 치환
                File.Replace(tempPath, FilePath, null);
            }
            // 앞선 조건과 다른 경우
            else
            {
                // 파일 이동
                File.Move(tempPath, FilePath);
            }

            // 참 반환
            return true;
        }
        // 발생한 예외 처리
        // 예외 예외
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Log Warning
            Debug.LogWarning($"저장 파일을 쓰지 못했습니다. {exception.Message}");
            // 거짓 반환
            return false;
        }
    }
}
