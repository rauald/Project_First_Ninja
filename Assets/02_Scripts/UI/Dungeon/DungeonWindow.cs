using System;
using System.Collections;
using TMPro;
using UnityEngine;

public sealed class DungeonWindow : MonoBehaviour, IWindowable
{
    public static readonly string[] Names =
    {
        "무속성 던전", "화속성 던전", "수속성 던전", "목속성 던전",
        "풍속성 던전", "토속성 던전", "장비 던전", "재화 던전"
    };

    [SerializeField] private GameObject _categories;
    [SerializeField] private GameObject _elements;
    [SerializeField] private GameObject[] _locks;
    [SerializeField] private DungeonEntryPopUp _entry;
    [SerializeField] private TextMeshProUGUI _toast;
    private Coroutine _toastRoutine;

    public void ResetUI()
    {
        _entry.Close();
        _elements.SetActive(false);
        _categories.SetActive(true);
        _toast.gameObject.SetActive(false);
    }

    public void ShowElements()
    {
        DayOfWeek day = GameManager.Instance.Dungeons.Now.DayOfWeek;
        for (int index = 0; index < _locks.Length; index++)
        {
            _locks[index].SetActive(!DungeonProgression.IsOpen(index, day));
        }

        _categories.SetActive(false);
        _elements.SetActive(true);
    }

    public void OpenDungeon(int dungeon)
    {
        if (dungeon < 6)
        {
            ShowElements();
        }

        if (!DungeonProgression.IsOpen(dungeon, GameManager.Instance.Dungeons.Now.DayOfWeek))
        {
            ShowToast("진입 가능한 요일이 아닙니다.");
            return;
        }

        _entry.Show(dungeon);
    }

    public void Back()
    {
        if (_elements.activeSelf)
        {
            ResetUI();
            return;
        }

        UIManager.Instance.Window.Open(WindowType.Lobby);
    }

    internal void ShowToast(string message)
    {
        if (_toastRoutine != null)
        {
            StopCoroutine(_toastRoutine);
        }

        _toast.text = message;
        _toast.gameObject.SetActive(true);
        _toastRoutine = StartCoroutine(HideToast());
    }

    private IEnumerator HideToast()
    {
        yield return new WaitForSecondsRealtime(2f);
        _toast.gameObject.SetActive(false);
        _toastRoutine = null;
    }
}
