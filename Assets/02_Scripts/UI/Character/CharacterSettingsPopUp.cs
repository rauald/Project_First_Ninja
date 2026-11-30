using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class CharacterSettingsPopUp : MonoBehaviour
{
    // 배경음
    [SerializeField] private Slider _bgm;
    // 효과음
    [SerializeField] private Slider _sfx;
    // 배경음 값
    [SerializeField] private TextMeshProUGUI _bgmValue;
    // 효과음 값
    [SerializeField] private TextMeshProUGUI _sfxValue;
    // 피해 값
    [SerializeField] private TextMeshProUGUI _damageValue;
    // status
    [SerializeField] private TextMeshProUGUI _status;

    // 캐릭터 설정 Pop 위 활성화 처리
    private void OnEnable()
    {
        // 데이터
        SaveLoadData data = GameManager.Instance.Save.CurData;
        _bgm.SetValueWithoutNotify(data.BgmVolume);
        _sfx.SetValueWithoutNotify(data.SfxVolume);
        _status.text = string.Empty;
        RefreshLabels();
    }

    // Labels 갱신
    private void RefreshLabels()
    {
        _bgmValue.text = $"BGM  {Mathf.RoundToInt(_bgm.value * 100)}";
        _sfxValue.text = $"SFX  {Mathf.RoundToInt(_sfx.value * 100)}";
        _damageValue.text = "데미지 폰트  " + (GameManager.Instance.Save.CurData.IsDamageTextEnabled ? "ON" : "OFF");
    }

    /// <summary>
    /// 음량 설정
    /// </summary>
    /// <param name="value">
    /// 값
    /// </param>
    public void SetVolume(float value)
    {
        // 저장된 여부
        bool saved = SoundManager.Instance.SetVolumes(_bgm.value, _sfx.value);
        _status.text = saved ? string.Empty : "설정을 저장하지 못했습니다.";
        RefreshLabels();
    }

    /// <summary>
    /// 피해 문구 설정
    /// </summary>
    /// <param name="enabled">
    /// 활성화
    /// </param>
    public void SetDamageText(int enabled)
    {
        // 저장
        SaveLoadManager save = GameManager.Instance.Save;
        // 이전 여부
        bool previous = save.CurData.IsDamageTextEnabled;
        // Cur 데이터 여부 피해 문구 활성화에 활성화 다름 0
        // 설정
        save.CurData.IsDamageTextEnabled = enabled != 0;
        // 반대 데이터 저장 확인
        if (!save.SaveData())
        {
            // Cur 데이터 여부 피해 문구 활성화에 이전 설정
            save.CurData.IsDamageTextEnabled = previous;
            // status 문구에 문자열 설정
            _status.text = "설정을 저장하지 못했습니다.";
        }
        // Labels 갱신
        RefreshLabels();
    }

    // 캐릭터 설정 Pop 위 닫기
    public void Close()
    {
        UIManager.Instance.PopUp.Close();
    }
}
