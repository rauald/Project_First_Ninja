using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class SettingsAudioControls : MonoBehaviour
{
    // 배경음 음량 슬라이더
    [SerializeField] private Slider _bgm;
    // 효과음 음량 슬라이더
    [SerializeField] private Slider _sfx;
    // 배경음 음량 표시
    [SerializeField] private TextMeshProUGUI _bgmValue;
    // 효과음 음량 표시
    [SerializeField] private TextMeshProUGUI _sfxValue;

    /// <summary>
    /// 저장한 음량과 표시를 복원한다.
    /// </summary>
    /// <param name="data">계정에 저장된 설정</param>
    public void ResetValues(SaveLoadData data)
    {
        _bgm.SetValueWithoutNotify(data.BgmVolume);
        _sfx.SetValueWithoutNotify(data.SfxVolume);
        RefreshLabels();
    }

    /// <summary>
    /// 현재 음량을 적용하고 저장한다.
    /// </summary>
    /// <returns>저장 성공 여부</returns>
    public bool SaveVolumes()
    {
        bool saved = SoundManager.Instance.SetVolumes(_bgm.value, _sfx.value);
        RefreshLabels();
        return saved;
    }

    // 슬라이더 값에 맞게 음량을 표시한다.
    private void RefreshLabels()
    {
        _bgmValue.text = $"BGM  {Mathf.RoundToInt(_bgm.value * 100)}";
        _sfxValue.text = $"SFX  {Mathf.RoundToInt(_sfx.value * 100)}";
    }
}
