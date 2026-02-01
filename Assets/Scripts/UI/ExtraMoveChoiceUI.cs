using UnityEngine;
using UnityEngine.UI;

public class ExtraMoveChoiceUI : MonoBehaviour
{
    [Header("Root")]
    public GameObject panelRoot;

    [Header("Buttons")]
    public Button yesButton;
    public Button noButton;

    private StepExecutor _executor;

    // 3번에서 TurnSequenceRunner가 executor 주입할 예정
    public void Bind(StepExecutor executor)
    {
        _executor = executor;
    }

    private void Awake()
    {
        if (panelRoot != null)
            panelRoot.SetActive(false);

        if (yesButton != null)
            yesButton.onClick.AddListener(OnClickYes);

        if (noButton != null)
            noButton.onClick.AddListener(OnClickNo);
    }

    public void Show()
    {
        if (panelRoot != null)
            panelRoot.SetActive(true);
    }

    public void Hide()
    {
        if (panelRoot != null)
            panelRoot.SetActive(false);
    }

    private void OnClickYes()
    {
        if (_executor == null) return;
        _executor.SetExtraMoveChoice(true); // StepExecutor 수정분 사용 :contentReference[oaicite:0]{index=0}
    }

    private void OnClickNo()
    {
        if (_executor == null) return;
        _executor.SetExtraMoveChoice(false); // StepExecutor 수정분 사용 :contentReference[oaicite:1]{index=1}
    }
}
