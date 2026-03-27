using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class BattleUIManager : MonoBehaviour
{
    [Header("Battle Panel")]
    [SerializeField] private GameObject battlePanelRoot;
    [SerializeField] private TMP_Text battleBodyText;
    [SerializeField] private Button confirmButton;

    [Header("Battle Result Panel")]
    [SerializeField] private GameObject resultPanelRoot;
    [SerializeField] private TMP_Text resultTitleText;
    [SerializeField] private TMP_Text resultRewardText;
    [SerializeField] private Button nextButton;

    private MainFlowManager _flow;
    private BattleManager _battleManager;
    private bool _initialized;

    public void Initialize(MainFlowManager flow, BattleManager battleManager)
    {
        if (_initialized)
        {
            return;
        }

        _flow = flow;
        _battleManager = battleManager;

        BindButton(confirmButton, OnConfirmClicked);
        BindButton(nextButton, OnNextClicked);

        CloseAll();

        _initialized = true;
    }

    public void OpenBattlePanel()
    {
        SetActive(battlePanelRoot, true);
        SetActive(resultPanelRoot, false);

        if (confirmButton != null)
        {
            confirmButton.interactable = true;
        }

        if (battleBodyText != null)
        {
            battleBodyText.text = "Battle stub";
        }
    }

    public void ShowResult(BattleResolution resolution)
    {
        SetActive(battlePanelRoot, false);
        SetActive(resultPanelRoot, true);

        if (resultTitleText != null)
        {
            resultTitleText.text = resolution.WasWin ? "Victory" : "Defeat";
        }

        if (resultRewardText != null)
        {
            resultRewardText.text = resolution.WasWin
                ? $"Pending Reward : {resolution.PendingReward}"
                : "Pending Reward : 0";
        }

        if (nextButton != null)
        {
            nextButton.interactable = true;
        }
    }

    public void CloseAll()
    {
        SetActive(battlePanelRoot, false);
        SetActive(resultPanelRoot, false);

        if (confirmButton != null)
        {
            confirmButton.interactable = true;
        }

        if (nextButton != null)
        {
            nextButton.interactable = true;
        }
    }

    private void OnConfirmClicked()
    {
        if (confirmButton != null)
        {
            confirmButton.interactable = false;
        }

        if (_flow != null)
        {
            _flow.HandleBattleConfirmRequested();
        }
    }

    private void OnNextClicked()
    {
        if (nextButton != null)
        {
            nextButton.interactable = false;
        }

        if (_flow != null)
        {
            _flow.HandleBattleResultNextRequested();
        }
    }

    private static void BindButton(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button == null)
        {
            return;
        }

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(action);
    }

    private static void SetActive(GameObject target, bool value)
    {
        if (target != null)
        {
            target.SetActive(value);
        }
    }
}