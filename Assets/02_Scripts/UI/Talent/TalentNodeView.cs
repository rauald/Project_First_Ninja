using UnityEngine;
using UnityEngine.UI;

public sealed class TalentNodeView : MonoBehaviour
{
    // ID
    [SerializeField] private int _id;
    // 아이콘
    [SerializeField] private Image _icon;
    // learned Aura
    [SerializeField] private Image _learnedAura;
    // 버튼
    [SerializeField] private Button _button;
    // links 배열
    [SerializeField] private RectTransform[] _links;

    // ID
    public int Id => _id;
    // 아이콘 스프라이트
    public Sprite Icon => _icon.sprite;
    // 버튼
    public Button Button => _button;
    // 위치
    public Vector2 Position => ((RectTransform)transform).anchoredPosition;

    /// <summary>
    /// 아이콘 설정
    /// </summary>
    /// <param name="icon">
    /// 아이콘 스프라이트
    /// </param>
    internal void SetIcon(Sprite icon)
    {
        _icon.sprite = icon;
    }

    /// <summary>
    /// 습득한 설정
    /// </summary>
    /// <param name="isLearned">
    /// 습득한 여부
    /// </param>
    /// <param name="unlearnedColor">
    /// unlearned 색상
    /// </param>
    /// <param name="auraSprite">
    /// 오라 스프라이트
    /// </param>
    public void SetLearned(bool isLearned, Color unlearnedColor, Sprite auraSprite)
    {
        // 아이콘 색상에 여부 Learned에 따라 값 선택 설정
        _icon.color = isLearned ? Color.white : unlearnedColor;
        // learned Aura 같음 빈 참조 확인
        if (_learnedAura == null)
        {
            // 함수 실행 종료
            return;
        }

        // 표시 Aura 여부
        bool showAura = isLearned && auraSprite != null;
        // 표시 Aura 확인
        if (showAura)
        {
            // learned Aura 스프라이트에 aura 스프라이트
            // 설정
            _learnedAura.sprite = auraSprite;
            // 사각영역 트랜스폼 anchored 위치에 위치 설정
            _learnedAura.rectTransform.anchoredPosition = Position;
        }
        // 게임 객체 활성 상태 설정
        _learnedAura.gameObject.SetActive(showAura);
    }

    /// <summary>
    /// 배치 Link
    /// </summary>
    /// <param name="index">
    /// 인덱스
    /// </param>
    /// <param name="start">
    /// 시작 벡터
    /// </param>
    public void PlaceLink(int index, Vector2 start)
    {
        // link
        RectTransform link = _links[index];
        // 이번 프레임 경과 시간
        Vector2 delta = Position - start;
        link.anchoredPosition = (Position + start) * 0.5f;
        link.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, delta.magnitude);
        link.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
    }
}
