using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

public sealed class PopUpManager : MonoBehaviour
{
    // pop Ups 배열
    [SerializeField] private GameObject[] _popUps = new GameObject[(int)PopUpType.Max];
    // alert 오버레이
    [SerializeField] private GameObject _alertOverlay;
    // alert 메시지
    [SerializeField] private TextMeshProUGUI _alertMessage;
    // alert 확인
    [SerializeField] private Button _alertConfirm;
    // alert Cancel
    [SerializeField] private Button _alertCancel;
    // alert Dismiss
    [SerializeField] private Button _alertDismiss;
    // alert 재료목록
    [SerializeField] private GrowthMaterialRow[] _alertMaterials;
    // alert 출발값 글꼴
    [SerializeField] private Font _alertSourceFont;

    // 현재
    private GameObject _current;
    // 시점 확인 콜백
    private Action _onConfirm;
    // supplemental 글꼴
    private TMP_FontAsset _supplementalFont;
    // 이전 선택
    private GameObject _previousSelection;

    // 오브젝트 로드 시 초기화
    private void Awake()
    {
        // 리스너 추가
        _alertConfirm.onClick.AddListener(ConfirmAlert);
        // 리스너 추가
        _alertCancel.onClick.AddListener(CloseAlert);
        // 리스너 추가
        _alertDismiss.onClick.AddListener(CloseAlert);
        // alert 확인 navigation에
        // Navigation 생성 설정
        _alertConfirm.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = _alertCancel };
        // alert Cancel navigation에
        // Navigation 생성 설정
        _alertCancel.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = _alertConfirm };
        // alert Dismiss navigation에
        // Navigation 생성 설정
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
    /// 선택지 표시
    /// </summary>
    /// <param name="message">
    /// 메시지
    /// </param>
    /// <param name="onConfirm">
    /// 시점 확인 콜백
    /// </param>
    /// <param name="materials">
    /// 재료목록
    /// </param>
    public void ShowChoice(string message, Action onConfirm,
        params (Sprite Icon, long Owned, long Required, bool IsCurrency)[] materials)
    {
        // 시점 확인에 시점 확인 설정
        _onConfirm = onConfirm;
        // Alert 표시
        DisplayAlert(message, true);
        // 인덱스 미만 재료목록 길이 동안 반복
        // 인덱스
        for (int index = 0; index < materials.Length; index++)
        {
            // 머티리얼
            var material = materials[index];
            // 슬롯
            int slot = materials.Length == 2 ? index + 1 : index;
            // alert 재료목록 항목 표시
            _alertMaterials[slot].Show(material.Icon, material.Owned, material.Required, material.IsCurrency);
        }
    }

    /// <summary>
    /// 알림 표시
    /// </summary>
    /// <param name="message">
    /// 메시지
    /// </param>
    public void ShowNotice(string message)
    {
        _onConfirm = null;
        DisplayAlert(message, false);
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
    private void DisplayAlert(string message, bool hasChoice)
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
        if (!_alertOverlay.activeSelf && events != null)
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
        _alertOverlay.SetActive(true);
        // events 존재 시 선택 게임 객체 설정
        events?.SetSelectedGameObject(hasChoice ? _alertCancel.gameObject : _alertDismiss.gameObject);
    }

    // 확인 Alert
    private void ConfirmAlert()
    {
        // 동작 콜백
        Action action = _onConfirm;
        CloseAlert();
        action?.Invoke();
    }

    // Alert 닫기
    private void CloseAlert()
    {
        // 시점 확인에 빈 참조 설정
        _onConfirm = null;
        // 반대 alert 오버레이 액티브 Self 확인
        if (!_alertOverlay.activeSelf)
        {
            // 함수 실행 종료
            return;
        }

        // alert 오버레이 비활성화
        _alertOverlay.SetActive(false);
        // 이벤트 시스템 현재 존재 시 선택 게임 객체 설정
        EventSystem.current?.SetSelectedGameObject(_previousSelection != null && _previousSelection.activeInHierarchy
            // 조건이 참일 때 사용할 값
            ? _previousSelection : null);
        // 이전 선택에 빈 참조 설정
        _previousSelection = null;
    }

    /// <summary>
    /// 꺼내기 위 매니저 열기
    /// </summary>
    /// <param name="type">
    /// 유형
    /// </param>
    public void Open(PopUpType type)
    {
        // 인덱스
        int index = (int)type;
        // 인덱스 미만 0 또는 인덱스 이상 pop Ups 길이
        // 확인
        if (index < 0 || index >= _popUps.Length)
        {
            // 함수 실행 종료
            return;
        }

        // 팝업
        GameObject popUp = _popUps[index];
        // 팝업 같음 빈 참조 또는 팝업 같음 현재 확인
        if (popUp == null || popUp == _current)
        {
            // 함수 실행 종료
            return;
        }

        // 닫기
        Close();
        // 현재에 팝업 설정
        _current = popUp;
        // 현재 활성화
        _current.SetActive(true);
    }

    // Pop 위 매니저 닫기
    public void Close()
    {
        CloseAlert();
        if (_current != null)
        {
            _current.SetActive(false);
        }

        _current = null;
    }
}
