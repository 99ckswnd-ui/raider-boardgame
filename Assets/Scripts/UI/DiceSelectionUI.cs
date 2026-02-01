using UnityEngine;
using UnityEngine.UI;

public class DiceSelectionUI : MonoBehaviour
{
    [Header("Root")]
    public GameObject panelRoot;

    [Header("Hero Dice Buttons (3 each)")]
    public Button[] hero0DiceButtons = new Button[3];
    public Button[] hero1DiceButtons = new Button[3];
    public Button[] hero2DiceButtons = new Button[3];

    [Header("Confirm")]
    public Button confirmButton;

    [Header("Reroll (1 time)")]
    public Button rerollButton;
    public TMPro.TMP_Text rerollCountText; // TMP 없으면 UnityEngine.UI.Text로 바꿔도 됨

    private StepExecutor _executor;

    // 선택 상태(확정용): 각 hero는 0..2 중 2개
    private readonly bool[,] _selected = new bool[3, 3];

    // 하이라이트 상태(리롤 대상)
    private readonly bool[,] _highlighted = new bool[3, 3];

    // 주사위 값 표시용
    private readonly int[,] _diceValues = new int[3, 3];

    // 리롤 자원(표시/버튼 활성용)
    private int _rerollLeft;

    public void Bind(StepExecutor executor)
    {
        _executor = executor;
    }

    private void Awake()
    {
        if (panelRoot != null) panelRoot.SetActive(false);

        WireHeroButtons(0, hero0DiceButtons);
        WireHeroButtons(1, hero1DiceButtons);
        WireHeroButtons(2, hero2DiceButtons);

        if (confirmButton != null)
        {
            confirmButton.onClick.AddListener(OnClickConfirm);
            confirmButton.interactable = false;
        }

        if (rerollButton != null)
        {
            rerollButton.onClick.AddListener(OnClickReroll);
            rerollButton.interactable = false; // 자원 들어오기 전 비활성
        }

        SetRerollResource(0);
    }

    private void WireHeroButtons(int heroIndex, Button[] buttons)
    {
        for (int i = 0; i < buttons.Length; i++)
        {
            int dieIndex = i;
            if (buttons[i] != null)
                buttons[i].onClick.AddListener(() => OnClickDie(heroIndex, dieIndex));
        }
    }

    public void Show()
    {
        ResetSelections();
        ResetHighlights();
        for (int h = 0; h < 3; h++)
            for (int d = 0; d < 3; d++)
                SetHighlightVisual(h, d, false);

        RefreshConfirmInteractable();

        if (panelRoot != null) panelRoot.SetActive(true);
    }

    public void Hide()
    {
        if (panelRoot != null) panelRoot.SetActive(false);
    }

    // TurnSequenceRunner에서 호출: 주사위 값 표시
    public void SetDiceValues(int heroIndex, int v0, int v1, int v2)
    {
        _diceValues[heroIndex, 0] = v0;
        _diceValues[heroIndex, 1] = v1;
        _diceValues[heroIndex, 2] = v2;

        ApplyButtonLabel(heroIndex, 0, v0);
        ApplyButtonLabel(heroIndex, 1, v1);
        ApplyButtonLabel(heroIndex, 2, v2);
    }

    // TurnSequenceRunner에서 호출: 리롤 자원 표시/버튼 활성화
    public void SetRerollResource(int left)
    {
        _rerollLeft = left;

        if (rerollCountText != null)
            rerollCountText.text = left.ToString();

        if (rerollButton != null)
            rerollButton.interactable = left > 0;
    }

    private void ApplyButtonLabel(int heroIndex, int dieIndex, int value)
    {
        var btn = GetButton(heroIndex, dieIndex);
        if (btn == null) return;

        var tmp = btn.GetComponentInChildren<TMPro.TMP_Text>();
        if (tmp != null) tmp.text = value.ToString();
        else
        {
            var text = btn.GetComponentInChildren<UnityEngine.UI.Text>();
            if (text != null) text.text = value.ToString();
        }

        // (선택) 하이라이트 표시를 여기에 같이 갱신하고 싶으면 Outline 등을 토글
        // 지금은 로직만 추가하고, 시각효과는 생략
    }

    private Button GetButton(int heroIndex, int dieIndex)
    {
        return heroIndex switch
        {
            0 => hero0DiceButtons[dieIndex],
            1 => hero1DiceButtons[dieIndex],
            2 => hero2DiceButtons[dieIndex],
            _ => null
        };
    }

    private void OnClickDie(int heroIndex, int dieIndex)
    {
        // 1) 하이라이트 토글 (리롤 대상)
        _highlighted[heroIndex, dieIndex] = !_highlighted[heroIndex, dieIndex];
        SetHighlightVisual(heroIndex, dieIndex, _highlighted[heroIndex, dieIndex]);


        // 2) 선택 토글 (확정용: hero당 최대 2개)
        bool nextSelect = !_selected[heroIndex, dieIndex];

        if (nextSelect)
        {
            if (CountSelected(heroIndex) >= 2)
            {
                // 선택은 제한에 걸리면 무시 (하이라이트는 토글됐지만, 원하면 여기서 되돌려도 됨)
                return;
            }

            _selected[heroIndex, dieIndex] = true;
        }
        else
        {
            _selected[heroIndex, dieIndex] = false;
        }

        RefreshConfirmInteractable();

        // 시각효과(Outline 등)는 여기서 버튼 컴포넌트로 처리하면 됨
    }

    private void SetHighlightVisual(int heroIndex, int dieIndex, bool on)
    {
        var btn = GetButton(heroIndex, dieIndex);
        if (btn == null) return;

        // Outline은 보통 버튼 루트(Image)에 붙어있음
        var outline = btn.GetComponent<Outline>();
        if (outline != null)
            outline.enabled = on;
    }


    private void OnClickReroll()
    {
        if (_executor == null) return;
        if (_rerollLeft <= 0) return;

        // 하이라이트된 주사위들을 타겟으로 만든다
        var targets = BuildHighlightedTargets();
        if (targets == null || targets.Length == 0)
            return; // 아무것도 하이라이트 안 됨

        _executor.RequestRerollHighlightedDice(targets);
        // 리롤Left 감소/버튼 비활성은 StepExecutor 이벤트( OnDiceTurnRerollResourceChanged )로 갱신될 것
    }

    private StepExecutor.DiceRef[] BuildHighlightedTargets()
    {
        // 최대 9개
        StepExecutor.DiceRef[] temp = new StepExecutor.DiceRef[9];
        int count = 0;

        for (int h = 0; h < 3; h++)
        {
            for (int d = 0; d < 3; d++)
            {
                if (_highlighted[h, d])
                {
                    temp[count++] = new StepExecutor.DiceRef(h, d);
                }
            }
        }

        if (count == 0) return System.Array.Empty<StepExecutor.DiceRef>();

        StepExecutor.DiceRef[] result = new StepExecutor.DiceRef[count];
        for (int i = 0; i < count; i++) result[i] = temp[i];
        return result;
    }

    private int CountSelected(int heroIndex)
    {
        int c = 0;
        for (int i = 0; i < 3; i++)
            if (_selected[heroIndex, i]) c++;
        return c;
    }

    private void ResetSelections()
    {
        for (int h = 0; h < 3; h++)
            for (int d = 0; d < 3; d++)
                _selected[h, d] = false;
    }

    private void ResetHighlights()
    {
        for (int h = 0; h < 3; h++)
            for (int d = 0; d < 3; d++)
                _highlighted[h, d] = false;
    }

    private void RefreshConfirmInteractable()
    {
        bool ok = true;
        for (int h = 0; h < 3; h++)
        {
            if (CountSelected(h) != 2)
            {
                ok = false;
                break;
            }
        }

        if (confirmButton != null)
            confirmButton.interactable = ok;
    }

    private void OnClickConfirm()
    {
        if (_executor == null) return;

        // 영웅별 2개 선택 index 추출 후 제출
        for (int h = 0; h < 3; h++)
        {
            int first = -1, second = -1;
            for (int d = 0; d < 3; d++)
            {
                if (_selected[h, d])
                {
                    if (first == -1) first = d;
                    else second = d;
                }
            }

            _executor.SubmitDiceSelection(h, first, second);
        }

        // 확정 요청 (StepExecutor가 Confirm을 감지해야 Step이 종료됨)
        _executor.RequestConfirmDiceSelection();

        Hide();
    }
}
