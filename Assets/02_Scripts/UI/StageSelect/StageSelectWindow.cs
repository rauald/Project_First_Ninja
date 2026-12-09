using UnityEngine;

public sealed class StageSelectWindow : MonoBehaviour, IWindowable
{
    // 스테이지 카드와 스크롤 표시
    [SerializeField] private StageListView _list;
    // 항목 Pop 위
    [SerializeField] private StageEntryPopUp _entryPopUp;


    // 화면 초기화
    public void ResetUI()
    {
        // 팝업 닫기
        UIManager.Instance.PopUp.Close();
        // 게임
        GameManager game = GameManager.Instance;
        CurrencyTopBar.Find(transform).Refresh(game.Characters.GetAmount(0, 0), game.Characters.GetAmount(0, 1));
        _list.Refresh(game, OpenEntryPopUp);
    }



    /// <summary>
    /// 항목 꺼내기 위 열기
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    private void OpenEntryPopUp(int id)
    {
        // 스테이지목록
        StageProgression stages = GameManager.Instance.Stages;
        if (stages.CanEnter(id))
        {
            _entryPopUp.Show(id, stages.GetStageName(id));
        }
    }

    // 설정 Pop 위 열기
    public void OpenSettingsPopUp() => UIManager.Instance.PopUp.Open(PopUpType.Settings);
}
