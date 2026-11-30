using UnityEngine;

[CreateAssetMenu(menuName = "UI/Equipment Icon Catalog")]
public sealed class EquipmentIconCatalog : ScriptableObject
{
    // icons 배열
    [Tooltip("장비 ID 1은 Element 0입니다.")]
    [SerializeField] private Sprite[] _icons = System.Array.Empty<Sprite>();

    /// <summary>
    /// 아이콘 조회
    /// </summary>
    /// <param name="definitionId">
    /// definition ID
    /// </param>
    /// <returns>
    /// 아이콘
    /// </returns>
    public Sprite GetIcon(int definitionId)
    {
        // 인덱스
        int index = definitionId - 1;
        return (uint)index < (uint)_icons.Length ? _icons[index] : null;
    }
}
