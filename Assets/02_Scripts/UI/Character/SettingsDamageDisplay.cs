using TMPro;
using UnityEngine;

public sealed class SettingsDamageDisplay : MonoBehaviour
{
    // 전투 피해 표시 상태 문구
    [SerializeField] private TextMeshProUGUI _damageValue;

    // 현재 피해 표시 설정을 표시한다.
    public void Refresh()
    {
        _damageValue.text = "데미지 폰트  " + (GameManager.Instance.Save.CurData.IsDamageTextEnabled ? "ON" : "OFF");
    }

    /// <summary>
    /// 피해 표시를 변경하고 저장한다.
    /// </summary>
    /// <param name="enabled">켜기 또는 끄기</param>
    /// <returns>저장 성공 여부</returns>
    public bool SetEnabled(bool enabled)
    {
        // 계정 설정 저장 서비스
        SaveLoadManager save = GameManager.Instance.Save;
        // 저장 실패 시 되돌릴 상태
        bool previous = save.CurData.IsDamageTextEnabled;
        // 새 피해 표시 상태를 적용한다.
        save.CurData.IsDamageTextEnabled = enabled;
        // 변경한 설정을 저장한다.
        bool saved = save.SaveData();
        // 저장 실패 여부를 확인한다.
        if (!saved)
        {
            // 변경 전 상태로 복원한다.
            save.CurData.IsDamageTextEnabled = previous;
        }

        // 확정된 상태를 표시한다.
        Refresh();
        // 호출부에 성공 여부를 알린다.
        return saved;
    }
}
