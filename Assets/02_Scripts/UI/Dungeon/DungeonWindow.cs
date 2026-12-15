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
    [SerializeField] private TextMeshProUGUI[] _categoryAttempts;
    [SerializeField] private TextMeshProUGUI _elementAttempts;
    private TextMeshProUGUI _silver;
    private TextMeshProUGUI _gold;
    private Coroutine _toastRoutine;

    public void ResetUI()
    {
        _entry.Close();
        _elements.SetActive(false);
        _categories.SetActive(true);
        _toast.gameObject.SetActive(false);
        RefreshBalances();
        RefreshAttempts();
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
        RefreshAttempts();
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

    private void RefreshBalances()
    {
        if (transform.Find("TopBar") == null)
        {
            return;
        }

        LobbyWindow.BindCurrencyLabels(transform, ref _silver, ref _gold);
        CharacterProgression characters = GameManager.Instance.Characters;
        _silver.text = CurrencyFormatter.Format(characters.GetAmount(0, 0));
        _gold.text = CurrencyFormatter.Format(characters.GetAmount(0, 1));
    }

    private void RefreshAttempts()
    {
        if (_categoryAttempts == null || _categoryAttempts.Length != 3 || _elementAttempts == null)
        {
            return;
        }

        DungeonProgression progress = GameManager.Instance.Dungeons;
        DateTime date = progress.Now;
        int remaining = 0;
        int total = 0;
        for (int dungeon = 0; dungeon < _locks.Length; dungeon++)
        {
            if (DungeonProgression.IsOpen(dungeon, date.DayOfWeek))
            {
                remaining += progress.GetRemainingEntries(dungeon, date);
                total += DungeonProgression.DAILY_LIMIT;
            }
        }

        _categoryAttempts[0].text = _elementAttempts.text = $"{remaining} / {total}";
        _categoryAttempts[1].text = $"{progress.GetRemainingEntries(6, date)} / {DungeonProgression.DAILY_LIMIT}";
        _categoryAttempts[2].text = $"{progress.GetRemainingEntries(7, date)} / {DungeonProgression.DAILY_LIMIT}";
    }

    private IEnumerator HideToast()
    {
        yield return new WaitForSecondsRealtime(2f);
        _toast.gameObject.SetActive(false);
        _toastRoutine = null;
    }
}
