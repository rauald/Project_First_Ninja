using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

public sealed class NoticePopUp : MonoBehaviour
{
    // 공용 팝업 문구
    [SerializeField] private TextMeshProUGUI _alertMessage;
    // 확인 버튼
    [SerializeField] private Button _alertConfirm;
    // 취소 버튼
    [SerializeField] private Button _alertCancel;
    // 알림 닫기 버튼
    [SerializeField] private Button _alertDismiss;
    // 확인에 쓰는 재료 표시 슬롯
    [SerializeField] private GrowthMaterialRow[] _alertMaterials;
    // 누락 글자 보완에 쓰는 글꼴
    [SerializeField] private Font _alertSourceFont;

    // 동적으로 만든 보완 글꼴
    private TMP_FontAsset _supplementalFont;
    // 팝업을 열기 전 선택된 객체
    private GameObject _previousSelection;

    // 닫기 버튼과 키보드 이동을 설정한다.
    private void Awake()
    {
        _alertDismiss.onClick.AddListener(Close);
        _alertConfirm.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = _alertCancel };
        _alertCancel.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = _alertConfirm };
        _alertDismiss.navigation = new Navigation { mode = Navigation.Mode.None };
    }

    // Pop 위 매니저 종료 시 자원 해제
    private void OnDestroy()
    {
        // supplemental 글꼴 같음 빈 참조 확인
        if (_supplementalFont == null)
        {
            // 함수 실행 종료
            return;
        }

        // 대체값 글꼴 에셋 표 supplemental 글꼴 제거
        _alertMessage.font.fallbackFontAssetTable.Remove(_supplementalFont);
        // 아틀라스 텍스처 순회 항목
        foreach (Texture2D atlas in _supplementalFont.atlasTextures)
        {
            // 제거
            Destroy(atlas);
        }
        // 제거
        Destroy(_supplementalFont.material);
        // 제거
        Destroy(_supplementalFont);
    }

    /// <summary>
    /// 경보 표시
    /// </summary>
    /// <param name="message">
    /// 메시지
    /// </param>
    /// <param name="hasChoice">
    /// 선택지 여부
    /// </param>
    internal void Display(string message, bool hasChoice)
    {
        // 메시지 문자열 포함여부 그리고 반대 캐릭터 존재여부
        // 확인
        if (message.Contains('괄') && !_alertMessage.font.HasCharacter('괄', true))
        {
            // supplemental 글꼴 연산 글꼴 에셋 생성
            _supplementalFont ??= TMP_FontAsset.CreateFontAsset(_alertSourceFont, 64, 6, GlyphRenderMode.SDFAA,
                // 128 인수 전달
                128, 128, AtlasPopulationMode.Dynamic, false);
            // 캐릭터목록 추가 시도
            _supplementalFont.TryAddCharacters("괄");
            // 반대 대체값 글꼴 에셋 표 supplemental 글꼴
            // 포함여부 확인
            if (!_alertMessage.font.fallbackFontAssetTable.Contains(_supplementalFont))
            {
                // 대체값 글꼴 에셋 표 supplemental 글꼴 추가
                _alertMessage.font.fallbackFontAssetTable.Add(_supplementalFont);
            }
        }

        // 머티리얼 순회 항목
        foreach (GrowthMaterialRow material in _alertMaterials)
        {
            // 머티리얼 숨기기
            material.Hide();
        }
        // events
        EventSystem events = EventSystem.current;
        // 반대 alert 오버레이 액티브 Self 그리고
        // events 다름 빈 참조 확인
        if (!gameObject.activeSelf && events != null)
        {
            // 이전 선택에 events 현재 선택 게임 객체 설정
            _previousSelection = events.currentSelectedGameObject;
        }
        // alert 메시지 문구에 메시지 설정
        _alertMessage.text = message;
        // 게임 객체 활성 상태 설정
        _alertConfirm.gameObject.SetActive(hasChoice);
        // 게임 객체 활성 상태 설정
        _alertCancel.gameObject.SetActive(hasChoice);
        // 게임 객체 활성 상태 설정
        _alertDismiss.gameObject.SetActive(!hasChoice);
        // alert 오버레이 활성화
        gameObject.SetActive(true);
        // events 존재 시 선택 게임 객체 설정
        events?.SetSelectedGameObject(hasChoice ? _alertCancel.gameObject : _alertDismiss.gameObject);
    }

    // Alert 닫기
    public void Close()
    {
        // 반대 alert 오버레이 액티브 Self 확인
        if (!gameObject.activeSelf)
        {
            // 함수 실행 종료
            return;
        }

        // alert 오버레이 비활성화
        gameObject.SetActive(false);
        // 이벤트 시스템 현재 존재 시 선택 게임 객체 설정
        EventSystem.current?.SetSelectedGameObject(_previousSelection != null && _previousSelection.activeInHierarchy
            // 조건이 참일 때 사용할 값
            ? _previousSelection : null);
        // 이전 선택에 빈 참조 설정
        _previousSelection = null;
    }
}
