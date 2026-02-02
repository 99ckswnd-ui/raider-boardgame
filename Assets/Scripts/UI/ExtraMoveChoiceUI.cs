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
        _executor.SetExtraMoveChoice(true); 
    }

    private void OnClickNo()
    {
        if (_executor == null) return;
        _executor.SetExtraMoveChoice(false);
    }
}
