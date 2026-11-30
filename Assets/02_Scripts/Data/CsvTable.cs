using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

public sealed class CsvTable
{
    // 행목록 조회표
    private readonly Dictionary<int, string[]> _rows = new();

    // 개수
    public int Count => _rows.Count;

    /// <summary>
    /// CSV 표 포함여부
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    /// <returns>
    /// CSV 표 포함여부
    /// </returns>
    public bool Contains(int id)
    {
        return _rows.ContainsKey(id);
    }

    /// <summary>
    /// CSV 표 해석
    /// </summary>
    /// <param name="csv">
    /// CSV
    /// </param>
    /// <returns>
    /// CSV 표 해석 결과
    /// </returns>
    public static CsvTable Parse(string csv)
    {
        // reader
        using StringReader reader = new(csv.TrimStart('\uFEFF'));
        // 머리글
        string header = reader.ReadLine();
        // 머리글 같음 빈 참조 또는 반대 Starts With
        // 확인
        if (header == null || !header.StartsWith("인덱스,구분,", StringComparison.Ordinal))
        {
            // 오류를 예외로 전달
            throw new FormatException("CSV 열 머리글을 확인하세요.");
        }

        // 열 개수
        int columnCount = header.Split(',').Length;
        // 표
        CsvTable table = new();
        // 줄 번호
        int lineNumber = 1;
        // 줄 읽기 패턴 일치 여부 동안 반복
        // 줄 추출 값
        while (reader.ReadLine() is string line)
        {
            // 줄 번호 증가
            lineNumber++;
            // 없음 Or White Space 여부 확인
            if (string.IsNullOrWhiteSpace(line))
            {
                // 다음 반복 항목으로 이동
                continue;
            }

            // 현재 원본은 따옴표, 필드 내부 쉼표 또는 줄바꿈을
            // 사용하지 않는다.
            // 열목록
            string[] columns = line.Split(',');
            // 계산값 다름 계산값 또는 줄 문자열 포함여부 또는 반대
            // Parse 시도 확인
            if (columns.Length != columnCount || line.Contains('"')
                // 반대 Parse 시도도 대안으로 검사
                // ID 추출 값
                || !int.TryParse(columns[0], NumberStyles.None, CultureInfo.InvariantCulture, out int id))
            {
                // 오류를 예외로 전달
                throw new FormatException($"{lineNumber}행의 열 수 또는 ID를 확인하세요.");
            }

            // ID 같음 0 확인
            if (id == 0)
            {
                // 다음 반복 항목으로 이동
                continue;
            }

            // 첫 번째 열은 키이며, 두 번째 열은 기획용 구분이다.
            if (!table._rows.TryAdd(id, columns[2..]))
            {
                // 오류를 예외로 전달
                throw new FormatException($"{lineNumber}행에 중복 ID {id}가 있습니다.");
            }
        }

        // 표 반환
        return table;
    }

    /// <summary>
    /// Int 조회
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    /// <param name="field">
    /// 열
    /// </param>
    /// <returns>
    /// Int
    /// </returns>
    public int GetInt(int id, int field)
    {
        return int.Parse(_rows[id][field], CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// 문자열 조회
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    /// <param name="field">
    /// 열
    /// </param>
    /// <returns>
    /// 문자열
    /// </returns>
    public string GetString(int id, int field)
    {
        return _rows[id][field];
    }

    /// <summary>
    /// ID목록 조회
    /// </summary>
    /// <returns>
    /// ID목록
    /// </returns>
    public IEnumerable<int> GetIds()
    {
        return _rows.Keys;
    }
}
