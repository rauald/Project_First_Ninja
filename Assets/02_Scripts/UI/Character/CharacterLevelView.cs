using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class CharacterLevelView : MonoBehaviour
{
    // digits 배열
    [Tooltip("레벨 숫자 이미지 슬롯입니다. 왼쪽부터 표시합니다.")]
    [SerializeField] private Image[] _digits;
    // digit 스프라이트목록
    [Tooltip("숫자 0부터 9까지 순서대로 연결합니다.")]
    [SerializeField] private Sprite[] _digitSprites;

    /// <summary>
    /// 레벨 설정
    /// </summary>
    /// <param name="level">
    /// 레벨
    /// </param>
    public void SetLevel(int level)
    {
        // digits
        string digits = Mathf.Max(0, level).ToString(System.Globalization.CultureInfo.InvariantCulture);
        // 인덱스 미만 digits 길이 동안 반복
        // 인덱스
        for (int index = 0; index < _digits.Length; index++)
        {
            // 이미지
            Image image = _digits[index];
            // Visible 여부
            bool isVisible = index < digits.Length;
            // 여부 Visible 확인
            if (isVisible)
            {
                // 이미지 스프라이트에 digit 스프라이트목록 항목 설정
                image.sprite = _digitSprites[digits[index] - '0'];
            }
            // 게임 객체 활성 상태 설정
            _digits[index].gameObject.SetActive(isVisible);
            //image.enabled = isVisible;
        }
    }
}
