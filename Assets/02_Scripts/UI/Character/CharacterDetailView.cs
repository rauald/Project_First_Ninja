using TMPro;
using System;
using UnityEngine;
using UnityEngine.UI;

public sealed class CharacterDetailView : MonoBehaviour
{
    // 애니메이터
    [SerializeField] private Animator _animator;
    // 이름
    [SerializeField] private TextMeshProUGUI _name;
    // 속성
    [SerializeField] private Image _element;
    // 속성 스프라이트목록
    [Tooltip("무·화·수·목·토·풍 순서로 연결합니다.")]
    [SerializeField] private Sprite[] _elementSprites;
    // 순위
    [Header("등급·레벨·성급 이미지")]
    [SerializeField] private Image _rank;
    // 순위 스프라이트목록
    [Tooltip("현재 등급 N, R, U, E 순서로 연결합니다.")]
    [SerializeField] private Sprite[] _rankSprites;
    // 레벨
    [SerializeField] private CharacterLevelView _level;
    // 성급 Images 배열
    [Tooltip("왼쪽부터 성급을 채우는 별 5칸입니다.")]
    [SerializeField] private Image[] _starImages;
    // 빈값 성급 스프라이트
    [SerializeField] private Sprite _emptyStar;
    // filled 성급 스프라이트
    [SerializeField] private Sprite _filledStar;
    // 스탯목록
    [SerializeField] private TextMeshProUGUI[] _stats;
    // 스킬목록
    [SerializeField] private Button[] _skills;
    // 스킬 Icons 배열
    [SerializeField] private Image[] _skillIcons;
    // locks 배열
    [SerializeField] private GameObject[] _locks;

    // 공격 Timer
    private float _attackTimer;

    /// <summary>
    /// 캐릭터 갱신
    /// </summary>
    /// <param name="presentation">
    /// 표시
    /// </param>
    /// <param name="onSkill">
    /// 시점 스킬 콜백
    /// </param>
    public void RefreshCharacter(CharacterPresentation presentation, Action<int> onSkill)
    {
        // 캐릭터목록
        CharacterProgression characters = GameManager.Instance.Characters;
        // 상태
        CharacterProgressData state = characters.GetCharacter(presentation.CharacterId);
        // 표
        CsvTable table = characters.Characters;
        // ID
        int id = presentation.CharacterId;
        // 이름 문구에 표 문자열 열 조회 설정
        _name.text = table.GetString(id, 0);
        // 순위
        int rank = state.IsAvailable ? state.Rank : 0;
        // 레벨
        int level = state.IsAvailable ? state.Level : 1;
        // 성급
        int stars = state.IsAvailable ? state.Stars : 0;
        // 속성
        int element = table.GetInt(id, 7);
        // 속성 활성화에 속성 타입 변환 미만 속성 스프라이트목록
        // 길이 타입 변환 설정
        _element.enabled = (uint)element < (uint)_elementSprites.Length;
        // 속성 스프라이트에 속성 활성화에 따라 값 선택 설정
        _element.sprite = _element.enabled ? _elementSprites[element] : null;
        // 순위 스프라이트에 계산값 타입 변환 미만 계산값 타입
        // 변환에 따라 값 선택 설정
        _rank.sprite = (uint)rank < (uint)_rankSprites.Length ? _rankSprites[rank] : null;
        // 레벨 설정
        _level.SetLevel(level);
        // 반복인덱스 미만 성급 Images 길이 동안 반복
        // 반복인덱스
        for (int i = 0; i < _starImages.Length; i++)
        {
            // 성급 Images 항목 스프라이트에 반복인덱스 미만
            // 성급에 따라 값 선택 설정
            _starImages[i].sprite = i < stars ? _filledStar : _emptyStar;
        }
        // 스탯목록
        int[] stats = characters.GetStats(id);
        // 이름목록
        string[] names = { "공격력", "방어력", "체력" };
        // 반복인덱스 미만 스탯목록 길이 동안 반복
        // 반복인덱스
        for (int i = 0; i < _stats.Length; i++)
        {
            // 스탯목록 항목 문구에 식의 값 설정
            _stats[i].text = $"{names[i]}   {stats[i]:N0}";
        }

        // 반복인덱스 미만 스킬목록 길이 동안 반복
        // 반복인덱스
        for (int i = 0; i < _skills.Length; i++)
        {
            // 슬롯
            int slot = i;
            // 스킬 Icons 항목 스프라이트에 표시 스킬 Icons
            // 항목 설정
            _skillIcons[i].sprite = presentation.SkillIcons[i];
            // locks 항목 활성 상태 설정
            _locks[i].SetActive(!IsSkillUnlocked(id, i));
            // 전체 Listeners 제거
            _skills[i].onClick.RemoveAllListeners();
            // 리스너 추가
            _skills[i].onClick.AddListener(() => onSkill(slot));
        }

        // 표시 적용
        ApplyPresentation(_animator, presentation);
        // 공격 Timer에 0 설정
        _attackTimer = 0f;
    }

    // 캐릭터 Detail 표시객체 매 프레임 갱신
    private void Update()
    {
        _attackTimer += Time.unscaledDeltaTime;
        if (_attackTimer >= 5f)
        {
            _attackTimer %= 5f;
            _animator.SetTrigger("Attack");
        }
    }

    /// <summary>
    /// 표시 적용
    /// </summary>
    /// <param name="animator">
    /// 애니메이터
    /// </param>
    /// <param name="presentation">
    /// 표시
    /// </param>
    public static void ApplyPresentation(Animator animator, CharacterPresentation presentation)
    {
        // 스프라이트에 표시 초상화 설정
        animator.GetComponent<Image>().sprite = presentation.Portrait;
        // 애니메이터 runtime 애니메이터 컨트롤러에 표시
        // 컨트롤러 설정
        animator.runtimeAnimatorController = presentation.Controller;
        // 애니메이터 갱신 모드에 애니메이터 갱신 모드
        // Unscaled 시간 설정
        animator.updateMode = AnimatorUpdateMode.UnscaledTime;
        // 다시연결 애니메이터
        animator.Rebind();
        // 애니메이터 속도에 1.5 설정
        animator.speed = 1.5f;
        // 애니메이터 갱신
        animator.Update(0f);
    }

    /// <summary>
    /// 스킬 해금 여부
    /// </summary>
    /// <param name="id">
    /// ID
    /// </param>
    /// <param name="slot">
    /// 슬롯
    /// </param>
    /// <returns>
    /// 스킬 해금 여부
    /// </returns>
    public static bool IsSkillUnlocked(int id, int slot)
    {
        // 캐릭터목록
        CharacterProgression characters = GameManager.Instance.Characters;
        // 슬롯 같음 3 그리고 캐릭터목록 여부 테스트 모드
        // 활성화 확인
        if (slot == 3 && characters.IsTestModeEnabled)
        {
            // 참 반환
            return true;
        }

        // 상태
        CharacterProgressData state = characters.GetCharacter(id);
        // 각성기는 각성기 개방 패시브(세 번째 패시브)의 성급
        // 조건을 함께 사용한다.
        // 조건 열
        int conditionField = 17 + Mathf.Min(slot, 2) * 2;
        // 상태 여부 사용가능 그리고 상태 성급 이상 캐릭터목록
        // 정수 열 조회 반환
        return state.IsAvailable && state.Stars >= characters.Characters.GetInt(id, conditionField);
    }

    /// <summary>
    /// 순위 이름 조회
    /// </summary>
    /// <param name="rank">
    /// 순위
    /// </param>
    /// <returns>
    /// 순위 이름
    /// </returns>
    public static string GetRankName(int rank)
    {
        return rank switch { 0 => "N", 1 => "R", 2 => "U", 3 => "E", _ => "?" };
    }

}
