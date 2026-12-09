using TMPro;
using UnityEngine;

public sealed class CharacterSettingsPopUp : MonoBehaviour
{
    // 저장 실패 안내
    [SerializeField] private TextMeshProUGUI _status;
    // 배경음과 효과음 조절
    [SerializeField] private SettingsAudioControls _audio;
    // 피해 표시 설정
    [SerializeField] private SettingsDamageDisplay _damage;

    // 저장한 설정을 표시한다.
    private void OnEnable()
    {
        _status.text = string.Empty;
        _audio.ResetValues(GameManager.Instance.Save.CurData);
        _damage.Refresh();
    }

    /// <summary>
    /// 현재 음량 설정을 저장한다.
    /// </summary>
    /// <param name="value">슬라이더 변경 알림값</param>
    public void SetVolume(float value)
    {
        bool saved = _audio.SaveVolumes();
        _status.text = saved ? string.Empty : "설정을 저장하지 못했습니다.";
        _damage.Refresh();
    }

    /// <summary>
    /// 전투 피해 표시 설정을 저장한다.
    /// </summary>
    /// <param name="enabled">0은 끄기, 1은 켜기</param>
    public void SetDamageText(int enabled)
    {
        if (!_damage.SetEnabled(enabled != 0))
        {
            _status.text = "설정을 저장하지 못했습니다.";
        }
    }

    // 공용 설정 팝업을 닫는다.
    public void Close() => UIManager.Instance.PopUp.Close();
}
