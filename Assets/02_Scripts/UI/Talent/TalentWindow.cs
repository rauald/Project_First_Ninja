using UnityEngine;

public sealed class TalentWindow : MonoBehaviour, IWindowable
{
    // 특성 트리와 노드 표시
    [SerializeField] private TalentTreeView _tree;
    // 특성 상세 및 습득 팝업
    [SerializeField] private TalentDetailsPopUp _detailsPopUp;

    // 노드 선택과 특성 습득을 연결한다.
    private void Awake()
    {
        _tree.Initialize(_detailsPopUp.OpenDetails);
        _detailsPopUp.Initialize(RefreshTree);
    }

    // 특성 화면에 들어갈 때 전체를 갱신한다.
    public void ResetUI()
    {
        UIManager.Instance.PopUp.Close();
        _detailsPopUp.CloseDetails();
        _tree.ResetTree();
        RefreshCurrency();
    }

    // 습득 이후 노드와 재화를 갱신한다.
    private void RefreshTree()
    {
        _tree.RefreshLearned();
        RefreshCurrency();
    }

    // 특성 화면의 은자와 금자를 갱신한다.
    private void RefreshCurrency()
    {
        TalentService talents = GameManager.Instance.Talents;
        CurrencyTopBar.Find(transform).Refresh(talents.GetBalance(0), talents.GetBalance(1));
    }

    // 공용 설정 팝업을 연다.
    public void OpenSettingsPopUp() => UIManager.Instance.PopUp.Open(PopUpType.Settings);
}
