using System;
using System.Collections.Generic;
using System.Linq;
using Talent = TalentService.Talent;

internal sealed class TalentCatalog
{
    // 특성목록 조회표
    private readonly Dictionary<int, Talent> _talents;

    /// <summary>
    /// 특성 목록 초기화
    /// </summary>
    /// <param name="table">
    /// 표
    /// </param>
    public TalentCatalog(CsvTable table)
    {
        // ID 입력
        // ID 입력
        _talents = table.GetIds().ToDictionary(id => id, id => new Talent(table, id));
        // 특성 순회 항목
        foreach (Talent talent in _talents.Values)
        {
            // prerequisite 순회 항목
            foreach (int prerequisite in talent.Prerequisites)
            {
                if (!_talents.ContainsKey(prerequisite))
                {
                    throw new FormatException($"특성 {talent.Id}의 선행 특성 {prerequisite}이 없습니다.");
                }
            }
        }
    }

    /// <summary>
    /// 특성 조회
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    /// <returns>
    /// 특성
    /// </returns>
    public Talent GetTalent(int id) => _talents[id];

    /// <summary>
    /// 특성 조회 시도
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    /// <param name="talent">
    /// 특성 출력
    /// </param>
    /// <returns>
    /// 조회 특성 성공 여부
    /// </returns>
    public bool TryGetTalent(int id, out Talent talent) => _talents.TryGetValue(id, out talent);
}
