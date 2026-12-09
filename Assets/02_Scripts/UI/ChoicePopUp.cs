using System;
using UnityEngine;
using UnityEngine.UI;

public sealed class ChoicePopUp : MonoBehaviour
{
    // 공용 팝업 표시 컴포넌트
    [SerializeField] private NoticePopUp _notice;
    // 확인 버튼
    [SerializeField] private Button _confirm;
    // 취소 버튼
    [SerializeField] private Button _cancel;
    // 재료 표시 슬롯
    [SerializeField] private GrowthMaterialRow[] _materials;
    // 대기 중인 확인 동작
    private Action _onConfirm;

    // 확인과 취소 버튼을 연결한다.
    private void Awake()
    {
        _confirm.onClick.AddListener(Confirm);
        _cancel.onClick.AddListener(_notice.Close);
    }

    // 숨겨진 팝업의 확인 동작을 지운다.
    private void OnDisable() => Clear();

    // 이전 확인 동작을 지운다.
    public void Clear() => _onConfirm = null;

    /// <summary>
    /// 확인 팝업과 필요 재료를 표시한다.
    /// </summary>
    /// <param name="message">확인 안내 문구</param>
    /// <param name="onConfirm">확인 시 실행할 동작</param>
    /// <param name="materials">아이콘과 보유·필요 수량</param>
    public void Show(string message, Action onConfirm,
        (Sprite Icon, long Owned, long Required, bool IsCurrency)[] materials)
    {
        // 확인할 때 실행할 동작을 저장한다.
        _onConfirm = onConfirm;
        // 화면을 열고 버튼을 표시한다.
        _notice.Display(message, true);
        // 요청된 재료 슬롯을 순회한다.
        for (int index = 0; index < materials.Length; index++)
        {
            // 현재 재료 표시 정보
            var material = materials[index];
            // 두 재료는 가운데에 배치한다.
            int slot = materials.Length == 2 ? index + 1 : index;
            // 해당 슬롯에 수량을 표시한다.
            _materials[slot].Show(material.Icon, material.Owned, material.Required, material.IsCurrency);
        }
    }

    // 팝업을 닫고 확인 동작을 실행한다.
    private void Confirm()
    {
        Action action = _onConfirm;
        _notice.Close();
        action?.Invoke();
    }
}
