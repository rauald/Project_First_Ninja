using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class DungeonEntryPopUp : MonoBehaviour
{
    [SerializeField] private DungeonWindow _window;
    [SerializeField] private TextMeshProUGUI _title;
    [SerializeField] private TextMeshProUGUI _stageLabel;
    [SerializeField] private TextMeshProUGUI _attemptsLabel;
    [SerializeField] private Button _previous;
    [SerializeField] private Button _next;
    [SerializeField] private Image _picture;
    [SerializeField] private Sprite[] _pictures;
    private int _dungeon;
    private int _stage;

    private DungeonProgression Progress => GameManager.Instance.Dungeons;

    internal void Show(int dungeon)
    {
        _dungeon = dungeon;
        _stage = Progress.GetUnlockedStage(dungeon);
        _title.text = DungeonWindow.Names[dungeon];
        _picture.sprite = _pictures[dungeon < 6 ? 0 : dungeon - 5];
        Refresh();
        gameObject.SetActive(true);
    }

    public void PreviousStage()
    {
        _stage = Mathf.Max(1, _stage - 1);
        Refresh();
    }

    public void NextStage()
    {
        _stage = Mathf.Min(Progress.GetUnlockedStage(_dungeon), _stage + 1);
        Refresh();
    }

    public void Enter()
    {
        if (GameManager.Instance.TryEnterDungeon(_dungeon, _stage))
        {
            Close();
            return;
        }

        if (!DungeonProgression.IsOpen(_dungeon, Progress.Now.DayOfWeek))
        {
            _window.ShowToast("진입 가능한 요일이 아닙니다.");
        }
        else if (Progress.GetRemainingEntries(_dungeon, Progress.Now) == 0)
        {
            _window.ShowToast("입장 횟수를 모두 소진하였습니다.");
        }
        else
        {
            _window.ShowToast("입장할 수 없습니다.");
        }
    }

    public void Close() => gameObject.SetActive(false);

    private void Refresh()
    {
        int remaining = Progress.GetRemainingEntries(_dungeon, Progress.Now);
        _stageLabel.text = $"{_stage} / {DungeonProgression.STAGE_COUNT}";
        _attemptsLabel.text = $"오늘 남은 입장 {remaining} / {DungeonProgression.DAILY_LIMIT}";
        _previous.interactable = _stage > 1;
        _next.interactable = _stage < Progress.GetUnlockedStage(_dungeon);
    }
}
