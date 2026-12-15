using TMPro;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed class BattleHud : MonoBehaviour
{
    // 전투
    [SerializeField] private BattleSession _battle;
    // 입력
    [SerializeField] private BattleInput _input;
    // 카메라
    [SerializeField] private Camera _camera;
    // 레벨
    [SerializeField] private TextMeshProUGUI _level;
    // 은자
    [SerializeField] private TextMeshProUGUI _silver;
    // 금자
    [SerializeField] private TextMeshProUGUI _gold;
    // 경험치
    [SerializeField] private Image _experience;
    // 체력 막대
    [SerializeField] private RectTransform _healthBar;
    // 체력
    [SerializeField] private Image _health;
    // 각성기
    [SerializeField] private Button _awakening;
    // 각성기 문구
    [SerializeField] private TextMeshProUGUI _awakeningLabel;
    // 설정 패널
    [SerializeField] private GameObject _settingsPanel;
    // 선택지목록 패널
    [SerializeField] private GameObject _choicesPanel;
    // 스킬목록 패널
    [SerializeField] private GameObject _skillsPanel;
    // 결과 패널
    [SerializeField] private GameObject _resultPanel;
    // unavailable 패널
    [SerializeField] private GameObject _unavailablePanel;
    // 배경음
    [SerializeField] private Slider _bgm;
    // 효과음
    [SerializeField] private Slider _sfx;
    // 배경음 값
    [SerializeField] private TextMeshProUGUI _bgmValue;
    // 효과음 값
    [SerializeField] private TextMeshProUGUI _sfxValue;
    // 설정 Status
    [SerializeField] private TextMeshProUGUI _settingsStatus;
    // 피해 설정
    [SerializeField] private TextMeshProUGUI _damageSetting;
    // learned 액티브 Icons 배열
    [SerializeField] private Image[] _learnedActiveIcons;
    // learned 패시브 Icons 배열
    [SerializeField] private Image[] _learnedPassiveIcons;
    // 선택지 버튼목록
    [SerializeField] private Button[] _choiceButtons;
    // 선택지 이름목록
    [SerializeField] private TextMeshProUGUI[] _choiceNames;
    // 선택지 Labels 배열
    [SerializeField] private TextMeshProUGUI[] _choiceLabels;
    // 선택지 Icons 배열
    [SerializeField] private Image[] _choiceIcons;
    // 열기 Scrolls 배열
    [SerializeField] private Image[] _openScrolls;
    // upper 두루마리 Handles 배열
    [SerializeField] private Image[] _upperScrollHandles;
    // lower 두루마리 Handles 배열
    [SerializeField] private Image[] _lowerScrollHandles;
    // 두루마리 Masks 배열
    [SerializeField] private RectTransform[] _scrollMasks;
    // 열기 두루마리 스프라이트목록
    [Tooltip("레벨업 선택지 · 속성별로 펼친 두루마리 본체입니다. 마지막 항목은 패시브 선택지입니다.")]
    [SerializeField] private Sprite[] _openScrollSprites;
    // 두루마리 Handle 스프라이트목록
    [Tooltip("레벨업 선택지 · 속성별 두루마리 손잡이입니다. 본체와 같은 순서입니다.")]
    [SerializeField] private Sprite[] _scrollHandleSprites;
    // 갱신 선택지목록
    [SerializeField] private Button _refreshChoices;
    // 갱신 선택지목록 문구
    [SerializeField] private TextMeshProUGUI _refreshChoicesLabel;
    // 액티브 Icons 배열
    [Tooltip("전투 선택지 및 습득 슬롯의 액티브 스킬 아이콘입니다. 스킬 ID 1은 Element 0입니다.")]
    [SerializeField] private Sprite[] _activeIcons;
    // 패시브 Icons 배열
    [Tooltip("전투 선택지 및 습득 슬롯의 패시브 스킬 아이콘입니다. 스킬 ID 1은 Element 0입니다.")]
    [SerializeField] private Sprite[] _passiveIcons;
    // named Warning 스프라이트
    [Tooltip("네임드 몬스터 등장 시 화면 중앙에 점멸하는 경고 이미지입니다.")]
    [SerializeField] private Sprite _namedWarningSprite;
    // 보스 Warning 스프라이트
    [Tooltip("보스 등장 시 화면 중앙에 점멸하는 경고 이미지입니다.")]
    [SerializeField] private Sprite _bossWarningSprite;
    // 액티브 슬롯목록
    [SerializeField] private TextMeshProUGUI[] _activeSlots;
    // 패시브 슬롯목록
    [SerializeField] private TextMeshProUGUI[] _passiveSlots;
    // 결과 제목
    [SerializeField] private TextMeshProUGUI _resultTitle;
    // 결과 Details
    [SerializeField] private TextMeshProUGUI _resultDetails;
    // 로비
    [SerializeField] private Button _lobby;
    // 재시도
    [SerializeField] private Button _retry;
    // 다음
    [SerializeField] private Button _next;
    // 재시도 저장
    [SerializeField] private Button _retrySave;
    // 피해 레이어
    [SerializeField] private RectTransform _damageLayer;
    // 피해 템플릿
    [SerializeField] private TextMeshProUGUI _damageTemplate;

    // 파동 문구
    [SerializeField] private TextMeshProUGUI _waveLabel;
    // 파동 Timer
    [SerializeField] private TextMeshProUGUI _waveTimer;
    // warning 이미지
    [SerializeField] private Image _warningImage;
    // warning 경계
    [SerializeField] private RawImage _warningBorder;

    // 웨이브나 표시 초가 달라질 때만 HUD 문구를
    // 갱신한다.
    // shown 파동
    private int _shownWave = -1;
    // shown 파동 Seconds
    private int _shownWaveSeconds = -1;
    // 초기 피해 문구 개수
    private const int INITIAL_DAMAGE_LABEL_COUNT = 48;
    // 사용가능 피해 Labels
    private readonly Stack<TextMeshProUGUI> _availableDamageLabels = new(INITIAL_DAMAGE_LABEL_COUNT);
    // created 피해 Labels
    private int _createdDamageLabels;
    // 피해 Labels 목록
    private readonly List<DamageLabel> _damageLabels = new();
    // 모달
    private GameObject _modal;
    // unfold 선택지목록
    private Coroutine _unfoldChoices;
    // spawn Warning
    private Coroutine _spawnWarning;
    // warning 경계 텍스처
    private Texture2D _warningBorderTexture;

    private struct DamageLabel
    {
        // 표시객체
        public TextMeshProUGUI View;
        // 위치
        public Vector3 Position;
        // 남은
        public float Remaining;
    }

    // 모달 여부
    public bool HasModal => _modal != null;

    /// <summary>
    /// 파동 상태 설정
    /// </summary>
    /// <param name="wave">
    /// 파동
    /// </param>
    /// <param name="finalWave">
    /// 최종 파동
    /// </param>
    /// <param name="delay">
    /// 대기
    /// </param>
    internal void SetWaveStatus(int wave, int finalWave, float delay)
    {
        // seconds
        int seconds = Mathf.CeilToInt(Mathf.Max(0f, delay));
        // 파동 같음 shown 파동 그리고 seconds 같음
        // shown 파동 Seconds 확인
        if (wave == _shownWave && seconds == _shownWaveSeconds)
            // 함수 실행 종료
            return;

        // shown 파동에 파동 설정
        _shownWave = wave;
        // shown 파동 Seconds에 seconds 설정
        _shownWaveSeconds = seconds;
        // 파동 문구 문구에 파동 같음 0에 따라 값 선택 설정
        _waveLabel.text = wave == 0 ? "전투 준비" : $"웨이브 {wave} / {finalWave}";
        // 파동 Timer 문구에 파동 같음 최종 파동에 따라 값
        // 선택 설정
        _waveTimer.text = wave == finalWave ? "최종 웨이브" : $"다음 웨이브까지 {seconds}초";
    }

    internal void SetDungeonTime(float remaining)
    {
        int seconds = Mathf.CeilToInt(remaining);
        _waveLabel.text = "웨이브 1 / 1";
        _waveTimer.text = $"남은 시간 {seconds / 60:00}:{seconds % 60:00}";
    }

    /// <summary>
    /// 소환 경고 표시
    /// </summary>
    /// <param name="boss">
    /// 보스 여부
    /// </param>
    public void ShowSpawnWarning(bool boss)
    {
        // 스프라이트
        Sprite sprite = boss ? _bossWarningSprite : _namedWarningSprite;
        // 스프라이트 같음 빈 참조 확인
        if (sprite == null)
        {
            // 함수 실행 종료
            return;
        }
        // warning 경계 텍스처 같음 빈 참조 확인
        if (_warningBorder.texture == null)
        {
            // warning 경계 텍스처에 Warning 경계 텍스처
            // 생성 설정
            _warningBorder.texture = CreateWarningBorderTexture();
        }
        // spawn Warning 다름 빈 참조 확인
        if (_spawnWarning != null)
        {
            // Coroutine 중지
            StopCoroutine(_spawnWarning);
        }

        // warning 이미지 스프라이트에 스프라이트 설정
        _warningImage.sprite = sprite;
        // spawn Warning에 Coroutine 시작 설정
        _spawnWarning = StartCoroutine(FlashSpawnWarning());
    }

    /// <summary>
    /// 경고 경계 텍스처 생성
    /// </summary>
    /// <returns>
    /// 경고 경계 텍스처
    /// </returns>
    private Texture2D CreateWarningBorderTexture()
    {
        // 크기
        const int size = 96;
        // warning 경계 텍스처에 텍스처 2 D 생성 설정
        _warningBorderTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        // warning 경계 텍스처 wrap 모드에 텍스처
        // Wrap 모드 범위제한 설정
        _warningBorderTexture.wrapMode = TextureWrapMode.Clamp;
        // pixels
        var pixels = new Color32[size * size];
        // 세로 미만 크기 동안 반복
        // 세로 좌표
        for (int y = 0; y < size; y++)
        {
            // 가로 미만 크기 동안 반복
            // 가로 좌표
            for (int x = 0; x < size; x++)
            {
                // edge
                float edge = Mathf.Min(Mathf.Min(x, size - 1 - x), Mathf.Min(y, size - 1 - y));
                // 불투명도
                float alpha = 1f - Mathf.SmoothStep(0f, 1f, edge / 9f);
                // pixels 항목에 색상 32 생성 설정
                pixels[y * size + x] = new Color32(255, 20, 34, (byte)Mathf.RoundToInt(255f * alpha));
            }
        }
        // Pixels 32 설정
        _warningBorderTexture.SetPixels32(pixels);
        // warning 경계 텍스처 적용
        _warningBorderTexture.Apply(false, true);
        // warning 경계 텍스처 반환
        return _warningBorderTexture;
    }

    /// <summary>
    /// 섬광 소환 경고
    /// </summary>
    /// <returns>
    /// 처리 단계를 진행할 코루틴
    /// </returns>
    private IEnumerator FlashSpawnWarning()
    {
        // 지속시간
        const float duration = 2f;
        // flashes
        const int flashes = 5;
        // As 마지막 Sibling 설정
        _warningBorder.transform.SetAsLastSibling();
        // 게임 객체 활성화
        _warningBorder.gameObject.SetActive(true);
        // 경과시간
        float elapsed = 0f;
        // 경과시간 미만 지속시간 동안 반복
        while (elapsed < duration)
        {
            // 맥동
            float pulse = .5f + .5f * Mathf.Cos(elapsed / duration * flashes * Mathf.PI * 2f);
            // warning 경계 색상에 색상 생성 설정
            _warningBorder.color = new Color(1f, 1f, 1f, pulse * .83f);
            // warning 이미지 색상에 색상 생성 설정
            _warningImage.color = new Color(1f, 1f, 1f, Mathf.Lerp(.2f, 1f, pulse));
            // 빈 참조까지 대기
            yield return null;
            // 경과시간에 unscaled 프레임경과시간 시간 추가
            elapsed += Time.unscaledDeltaTime;
        }
        // 게임 객체 비활성화
        _warningBorder.gameObject.SetActive(false);
        // spawn Warning에 빈 참조 설정
        _spawnWarning = null;
    }

    // 전투 전투화면 종료 시 자원 해제
    private void OnDestroy()
    {
        if (_warningBorderTexture != null)
        {
            Destroy(_warningBorderTexture);
        }
    }

    /// <summary>
    /// 전투 전투화면 갱신
    /// </summary>
    /// <param name="level">
    /// 레벨
    /// </param>
    /// <param name="experience">
    /// 경험치
    /// </param>
    /// <param name="health">
    /// 체력
    /// </param>
    /// <param name="silver">
    /// 은자
    /// </param>
    /// <param name="gold">
    /// 금자
    /// </param>
    /// <param name="hasAwakening">
    /// 각성기 여부
    /// </param>
    /// <param name="hasUsedAwakening">
    /// 사용한 각성기 여부
    /// </param>
    public void Refresh(int level, float experience, float health, long silver, long gold, bool hasAwakening,
        bool hasUsedAwakening)
    {
        // 레벨 문구에 식의 값 설정
        _level.text = $"Lv.{level}";
        // 진행도 설정
        SetProgress(_experience.rectTransform, experience);
        // 진행도 설정
        SetProgress(_health.rectTransform, health);
        // 은자 문구에 재화 표시형식 표시형식변환 설정
        _silver.text = CurrencyFormatter.Format(silver);
        // 금자 문구에 재화 표시형식 표시형식변환 설정
        _gold.text = CurrencyFormatter.Format(gold);
        // 게임 객체 활성 상태 설정
        _awakening.gameObject.SetActive(hasAwakening);
        // 각성기 interactable에 반대 보유 사용한
        // 각성기 설정
        _awakening.interactable = !hasUsedAwakening;
        // 각성기 문구 문구에 보유 사용한 각성기에 따라 값 선택
        // 설정
        _awakeningLabel.text = hasUsedAwakening ? "각성기\n사용 완료" : "각성기";
    }

    /// <summary>
    /// 진행도 설정
    /// </summary>
    /// <param name="fill">
    /// 채움
    /// </param>
    /// <param name="amount">
    /// 수량
    /// </param>
    private static void SetProgress(RectTransform fill, float amount)
    {
        fill.anchorMax = new Vector2(Mathf.Clamp01(amount), 1f);
    }

    /// <summary>
    /// 체력 막대 이동
    /// </summary>
    /// <param name="screen">
    /// 화면 벡터
    /// </param>
    public void MoveHealthBar(Vector3 screen)
    {
        // 부모
        RectTransform parent = (RectTransform)_healthBar.parent;
        // 지점 추출 값
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, null, out Vector2 point))
        {
            _healthBar.anchoredPosition = point;
        }
    }

    // 설정 열기
    public void OpenSettings()
    {
        // 보유 모달 또는 전투 스킬목록 같음 빈 참조 확인
        if (HasModal || _battle.Skills == null)
        {
            // 함수 실행 종료
            return;
        }
        // 데이터
        SaveLoadData data = _battle.Settings;
        // 값 Without Notify 설정
        _bgm.SetValueWithoutNotify(data.BgmVolume);
        // 값 Without Notify 설정
        _sfx.SetValueWithoutNotify(data.SfxVolume);
        // 설정 Status 문구에 빈값 설정
        _settingsStatus.text = string.Empty;
        // 음량 Labels 갱신
        UpdateVolumeLabels();
        // 피해 설정 갱신
        UpdateDamageSetting();
        // 모달 표시
        ShowModal(_settingsPanel);
    }

    // 전투 설정 팝업에서만 중도 로비 복귀를 요청한다.
    // 끝 로비 시작 설정 반환
    public void ReturnToLobbyFromSettings()
    {
        if (_modal == _settingsPanel && !_battle.ReturnToLobbyDuringBattle())
            _settingsStatus.text = "획득한 재화를 저장하지 못했습니다. 다시 시도해 주세요.";
    }

    /// <summary>
    /// Volumes 설정
    /// </summary>
    /// <param name="value">
    /// 값
    /// </param>
    public void SetVolumes(float value)
    {
        _settingsStatus.text = SoundManager.Instance.SetVolumes(_bgm.value, _sfx.value)
            ? string.Empty : "설정을 저장하지 못했습니다.";
        UpdateVolumeLabels();
    }

    // 음량 Labels 갱신
    private void UpdateVolumeLabels()
    {
        _bgmValue.text = $"BGM  {Mathf.RoundToInt(_bgm.value * 100f)}";
        _sfxValue.text = $"SFX  {Mathf.RoundToInt(_sfx.value * 100f)}";
    }

    /// <summary>
    /// 피해 문구 설정
    /// </summary>
    /// <param name="enabled">
    /// 활성화
    /// </param>
    public void SetDamageText(int enabled)
    {
        // 데이터
        SaveLoadData data = _battle.Settings;
        // 이전 여부
        bool previous = data.IsDamageTextEnabled;
        // 데이터 여부 피해 문구 활성화에 활성화 다름 0 설정
        data.IsDamageTextEnabled = enabled != 0;
        // 반대 데이터 저장 확인
        if (!GameManager.Instance.Save.SaveData())
        {
            // 데이터 여부 피해 문구 활성화에 이전 설정
            data.IsDamageTextEnabled = previous;
            // 설정 Status 문구에 문자열 설정
            _settingsStatus.text = "설정을 저장하지 못했습니다.";
        }
        // 앞선 조건과 다른 경우
        else
        {
            // 설정 Status 문구에 빈값 설정
            _settingsStatus.text = string.Empty;
        }
        // 피해 설정 갱신
        UpdateDamageSetting();
    }

    // 피해 설정 갱신
    private void UpdateDamageSetting()
    {
        _damageSetting.text = _battle.Settings.IsDamageTextEnabled ? "데미지 표시  ON" : "데미지 표시  OFF";
    }

    /// <summary>
    /// 선택지목록 표시
    /// </summary>
    /// <param name="choices">
    /// 선택지목록
    /// </param>
    /// <param name="hasRefreshTalent">
    /// 갱신 특성 여부
    /// </param>
    /// <param name="hasRefreshed">
    /// Refreshed 여부
    /// </param>
    public void ShowChoices(IReadOnlyList<BattleSkills.Choice> choices, bool hasRefreshTalent, bool hasRefreshed)
    {
        // unfold 선택지목록 다름 빈 참조 확인
        if (_unfoldChoices != null)
        {
            // Coroutine 중지
            StopCoroutine(_unfoldChoices);
        }
        // 스킬목록
        BattleSkills skills = _battle.Skills;
        // Fill Learned Icons
        FillLearnedIcons(_learnedActiveIcons, skills.ActiveOrder, true);
        // Fill Learned Icons
        FillLearnedIcons(_learnedPassiveIcons, skills.PassiveOrder, false);
        // 갱신 선택지목록 interactable에 거짓 설정
        _refreshChoices.interactable = false;
        // 특성 미습득과 사용 완료 상태를 구분해서 표시한다.
        // 갱신 여부
        bool canRefresh = hasRefreshTalent && !hasRefreshed;
        // 갱신 선택지목록 문구 문구에 반대 보유 갱신 특성에
        // 따라 값 선택 설정
        _refreshChoicesLabel.text = !hasRefreshTalent ? "특성 미습득"
            // 조건이 거짓일 때 사용할 값
            : canRefresh ? "새로고침  1/1" : "새로고침  0/1";
        // 반복인덱스 미만 선택지 버튼목록 길이 동안 반복
        // 반복인덱스
        for (int i = 0; i < _choiceButtons.Length; i++)
        {
            // 사용가능 여부
            bool isAvailable = i < choices.Count;
            // 게임 객체 활성 상태 설정
            _choiceButtons[i].gameObject.SetActive(isAvailable);
            // 여부 사용가능 확인
            if (isAvailable)
            {
                // 선택지
                BattleSkills.Choice choice = choices[i];
                // 속성
                int element = choice.IsActive ? BattleSkills.GetElement(choice) : _openScrollSprites.Length - 1;
                // 선택지 버튼목록 항목 interactable에 거짓
                // 설정
                _choiceButtons[i].interactable = false;
                // 선택지 Icons 항목 스프라이트에 스킬 아이콘 조회
                // 설정
                _choiceIcons[i].sprite = GetSkillIcon(choice.Id, choice.IsActive);
                // 선택지 이름목록 항목 문구에 이름 조회 설정
                _choiceNames[i].text = skills.GetName(choice.Id, choice.IsActive);
                // 선택지 Labels 항목 문구에 Describe
                // 스킬목록 설정
                _choiceLabels[i].text = skills.Describe(choice);
                // 열기 Scrolls 항목 스프라이트에 열기 두루마리
                // 스프라이트목록 항목 설정
                _openScrolls[i].sprite = _openScrollSprites[element];
                // handle 스프라이트
                Sprite handle = _scrollHandleSprites[element];
                // upper 두루마리 Handles 항목 스프라이트에
                // handle 설정
                _upperScrollHandles[i].sprite = handle;
                // lower 두루마리 Handles 항목 스프라이트에
                // handle 설정
                _lowerScrollHandles[i].sprite = handle;
            }
        }
        // 모달 표시
        ShowModal(_choicesPanel);
        // unfold 선택지목록에 Coroutine 시작 설정
        _unfoldChoices = StartCoroutine(UnfoldChoices(choices.Count, canRefresh));
    }

    /// <summary>
    /// 채움 습득한 아이콘목록
    /// </summary>
    /// <param name="slots">
    /// 슬롯목록
    /// </param>
    /// <param name="skills">
    /// 스킬목록
    /// </param>
    /// <param name="isActive">
    /// 액티브 여부
    /// </param>
    private void FillLearnedIcons(Image[] slots, IReadOnlyList<int> skills, bool isActive)
    {
        // 반복인덱스
        for (int i = 0; i < slots.Length; i++)
        {
            // 슬롯
            Image slot = slots[isActive ? i : slots.Length - 1 - i];
            slot.enabled = i < skills.Count;
            slot.sprite = slot.enabled ? GetSkillIcon(skills[i], isActive) : null;
        }
    }

    /// <summary>
    /// Unfold 선택지목록
    /// </summary>
    /// <param name="count">
    /// 개수
    /// </param>
    /// <param name="canRefresh">
    /// 갱신 여부
    /// </param>
    /// <returns>
    /// 처리 단계를 진행할 코루틴
    /// </returns>
    private IEnumerator UnfoldChoices(int count, bool canRefresh)
    {
        // 애니메이션 지속시간
        const float animationDuration = .45f;
        // 경과시간
        float elapsed = 0f;
        // 경과시간 미만 애니메이션 지속시간 동안 반복
        while (elapsed < animationDuration)
        {
            // 두루마리 진행도 설정
            SetScrollProgress(count, Mathf.SmoothStep(0f, 1f, elapsed / animationDuration));
            // 빈 참조까지 대기
            yield return null;
            // 경과시간에 unscaled 프레임경과시간 시간 추가
            elapsed += Time.unscaledDeltaTime;
        }
        // 두루마리 진행도 설정
        SetScrollProgress(count, 1f);
        // 반복인덱스 미만 개수 동안 반복
        // 반복인덱스
        for (int i = 0; i < count; i++)
        {
            // 선택지 버튼목록 항목 interactable에 참 설정
            _choiceButtons[i].interactable = true;
        }
        // 갱신 선택지목록 interactable에 가능 갱신
        // 설정
        _refreshChoices.interactable = canRefresh;
        // unfold 선택지목록에 빈 참조 설정
        _unfoldChoices = null;
    }

    /// <summary>
    /// 두루마리 진행도 설정
    /// </summary>
    /// <param name="count">
    /// 개수
    /// </param>
    /// <param name="progress">
    /// 진행도
    /// </param>
    private void SetScrollProgress(int count, float progress)
    {
        // 반복인덱스
        for (int i = 0; i < count; i++)
        {
            // 높이
            float height = ((RectTransform)_choiceButtons[i].transform).rect.height;
            _openScrolls[i].rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            _scrollMasks[i].SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height * progress);
            _lowerScrollHandles[i].rectTransform.anchoredPosition = Vector2.down * height * progress;
        }
    }

    // 현재 스킬목록 표시
    public void ShowCurrentSkills()
    {
        if (HasModal || _battle.Skills == null)
        {
            return;
        }
        PopulateSkills(_activeSlots, _battle.Skills.Active, true);
        PopulateSkills(_passiveSlots, _battle.Skills.Passive, false);
        ShowModal(_skillsPanel);
    }

    /// <summary>
    /// Populate 스킬목록
    /// </summary>
    /// <param name="slots">
    /// 슬롯목록
    /// </param>
    /// <param name="skills">
    /// 스킬목록
    /// </param>
    /// <param name="isActive">
    /// 액티브 여부
    /// </param>
    private void PopulateSkills(TextMeshProUGUI[] slots, IReadOnlyDictionary<int, int> skills, bool isActive)
    {
        // 인덱스
        int index = 0;
        // 스킬 순회 항목
        foreach (var skill in skills)
        {
            // 문구
            TextMeshProUGUI label = slots[index++];
            // 게임 객체 활성화
            label.transform.parent.gameObject.SetActive(true);
            // 스프라이트에 스킬 아이콘 조회 설정
            label.transform.parent.GetComponent<Image>().sprite = GetSkillIcon(skill.Key, isActive);
            // 문구 문구에 식의 값 설정
            label.text = $"{_battle.Skills.GetName(skill.Key, isActive)}\nLv.{skill.Value}";
        }
        // 인덱스 미만 슬롯목록 길이 동안 반복
        for (; index < slots.Length; index++)
        {
            // 게임 객체 비활성화
            slots[index].transform.parent.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// 스킬 아이콘 조회
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    /// <param name="isActive">
    /// 액티브 여부
    /// </param>
    /// <returns>
    /// 스킬 아이콘
    /// </returns>
    public Sprite GetSkillIcon(int id, bool isActive)
    {
        return (isActive ? _activeIcons : _passiveIcons)[id - 1];
    }

    /// <summary>
    /// 결과 표시
    /// </summary>
    /// <param name="isVictory">
    /// 승리 여부
    /// </param>
    /// <param name="kills">
    /// 처치수
    /// </param>
    /// <param name="silver">
    /// 은자
    /// </param>
    /// <param name="gold">
    /// 금자
    /// </param>
    /// <param name="isSaved">
    /// 저장된 여부
    /// </param>
    /// <param name="canAdvance">
    /// 진행 여부
    /// </param>
    public void ShowResult(bool isVictory, int kills, long silver, long gold, bool isSaved, bool canAdvance,
        string materialReward = null)
    {
        // 결과 제목 문구에 여부 승리에 따라 값 선택 설정
        _resultTitle.text = isVictory ? "승리" : "실패";
        // 결과 Details 문구에 식의 값 더하기 계산값에
        // 따라 값 선택 설정
        _resultDetails.text = $"처치한 몬스터  {kills:N0}\n획득 은자  {silver:N0}\n획득 금자  {gold:N0}"
            + (materialReward == null ? string.Empty : $"\n{materialReward}")
            // 여부 저장된 처리
            + (isSaved ? string.Empty : "\n보상을 저장하지 못했습니다.");
        // 로비 interactable에 여부 저장된 설정
        _lobby.interactable = isSaved;
        // 재시도 interactable에 여부 저장된 설정
        _retry.interactable = isSaved;
        // 게임 객체 활성 상태 설정
        _next.gameObject.SetActive(isSaved && canAdvance);
        // 게임 객체 활성 상태 설정
        _retrySave.gameObject.SetActive(!isSaved);
        // 모달 표시
        ShowModal(_resultPanel);
    }

    // Unavailable 표시
    public void ShowUnavailable()
    {
        ShowModal(_unavailablePanel);
    }

    /// <summary>
    /// 모달 표시
    /// </summary>
    /// <param name="panel">
    /// 패널
    /// </param>
    private void ShowModal(GameObject panel)
    {
        if (_modal != panel)
        {
            CloseModal();
            _modal = panel;
            _modal.SetActive(true);
        }
        _input.ResetStick();
    }

    // 모달 닫기
    public void CloseModal()
    {
        // unfold 선택지목록 다름 빈 참조 확인
        if (_unfoldChoices != null)
        {
            // Coroutine 중지
            StopCoroutine(_unfoldChoices);
            // unfold 선택지목록에 빈 참조 설정
            _unfoldChoices = null;
        }
        // 모달 다름 빈 참조 확인
        if (_modal != null)
        {
            // 모달 비활성화
            _modal.SetActive(false);
            // 모달에 빈 참조 설정
            _modal = null;
        }
    }

    // 피해 Labels 준비
    internal void PrepareDamageLabels()
    {
        // 인덱스
        for (int index = 0; index < INITIAL_DAMAGE_LABEL_COUNT; index++)
        {
            AddDamageLabelToPool();
        }
    }

    // 재도전 때 사용 중인 라벨을 회수한다.
    // 피해 Labels 초기화
    internal void ResetDamageLabels()
    {
        // 피해 순회 항목
        foreach (DamageLabel damage in _damageLabels)
        {
            ReturnDamageLabel(damage.View);
        }
        _damageLabels.Clear();
    }

    /// <summary>
    /// 피해 표시
    /// </summary>
    /// <param name="position">
    /// 위치
    /// </param>
    /// <param name="damage">
    /// 피해
    /// </param>
    /// <param name="isPlayer">
    /// 플레이어 여부
    /// </param>
    public void ShowDamage(Vector3 position, float damage, bool isPlayer)
    {
        // 반대 설정 여부 피해 문구 활성화 확인
        if (!_battle.Settings.IsDamageTextEnabled)
        {
            // 함수 실행 종료
            return;
        }
        // 사용가능 피해 Labels 개수 같음 0 확인
        if (_availableDamageLabels.Count == 0)
        {
            // 피해 문구 끝 풀 추가
            AddDamageLabelToPool();
        }

        // 문구
        TextMeshProUGUI label = _availableDamageLabels.Pop();
        // 불투명도 설정
        label.canvasRenderer.SetAlpha(1f);
        // 문구 문구에 문자열 변환 설정
        label.text = Mathf.Max(1, Mathf.RoundToInt(damage)).ToString();
        // 문구 색상에 여부 플레이어에 따라 값 선택 설정
        label.color = isPlayer ? new Color(1f, .38f, .3f) : new Color(1f, .9f, .6f);
        // 위치 피해 문구
        PositionDamageLabel(label, position + Vector3.up * .25f);
        // 게임 객체 활성화
        label.gameObject.SetActive(true);
        // 피해 Labels 피해 문구 생성 추가
        _damageLabels.Add(new DamageLabel { View = label, Position = position, Remaining = .7f });
    }

    // 전투 전투화면 프레임 후반 갱신
    private void LateUpdate()
    {
        // 반복인덱스 이상 0 동안 반복
        // 반복인덱스
        for (int i = _damageLabels.Count - 1; i >= 0; i--)
        {
            // 피해
            DamageLabel damage = _damageLabels[i];
            // 피해 남은에서 unscaled 프레임경과시간 시간 차감
            damage.Remaining -= Time.unscaledDeltaTime;
            // 피해 남은 이하 0 확인
            if (damage.Remaining <= 0f)
            {
                // 피해 문구 반환
                ReturnDamageLabel(damage.View);
                // 피해 Labels 지정 위치 항목 제거
                _damageLabels.RemoveAt(i);
                // 다음 반복 항목으로 이동
                continue;
            }
            // 월드 벡터
            Vector3 world = damage.Position + Vector3.up * (.95f - damage.Remaining);
            // 위치 피해 문구
            PositionDamageLabel(damage.View, world);
            // 불투명도 설정
            damage.View.canvasRenderer.SetAlpha(damage.Remaining / .7f);
            // 피해 Labels 항목에 피해 설정
            _damageLabels[i] = damage;
        }
    }

    /// <summary>
    /// 위치 피해 문구
    /// </summary>
    /// <param name="label">
    /// 문구
    /// </param>
    /// <param name="world">
    /// 월드 벡터
    /// </param>
    private void PositionDamageLabel(TextMeshProUGUI label, Vector3 world)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(_damageLayer, _camera.WorldToScreenPoint(world),
            // 지점 추출 값
            null, out Vector2 point);
        label.rectTransform.anchoredPosition = point;
    }

    /// <summary>
    /// 피해 문구 반환
    /// </summary>
    /// <param name="label">
    /// 문구
    /// </param>
    private void ReturnDamageLabel(TextMeshProUGUI label)
    {
        label.gameObject.SetActive(false);
        _availableDamageLabels.Push(label);
    }

    // 피해 문구 끝 풀 추가
    private void AddDamageLabelToPool()
    {
        // 문구
        TextMeshProUGUI label = Instantiate(_damageTemplate, _damageLayer);
        label.name = $"Damage_Label_{++_createdDamageLabels:00}";
        label.gameObject.SetActive(false);
        _availableDamageLabels.Push(label);
    }
}
