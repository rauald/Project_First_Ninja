using UnityEngine;

public sealed class LobbyCharacterDisplay : MonoBehaviour
{
    // 로비 캐릭터의 애니메이터
    [SerializeField] private Animator _characterAnimator;
    // 캐릭터 표시 자료를 가진 화면
    [SerializeField] private CharacterWindow _characterWindow;

    /// <summary>
    /// 장착 캐릭터의 외형을 적용한다.
    /// </summary>
    /// <param name="characters">캐릭터 장착 정보</param>
    public void Refresh(CharacterProgression characters)
    {
        CharacterDetailView.ApplyPresentation(_characterAnimator,
            _characterWindow.GetPresentation(characters.EquippedCharacterId));
    }
}
