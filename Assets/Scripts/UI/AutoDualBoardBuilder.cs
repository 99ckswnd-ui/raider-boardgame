using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AutoDualBoardBuilder : MonoBehaviour
{
    [Header("Board Size")]
    public int width = 4;    
    public int height = 5;   

    [Header("Prefab")]
    public GameObject cellPrefab; 

    [Header("Auto Find (by name)")]
    public string boardsRootName = "BoardsRoot";
    public string allyRootName = "AllyBoardRoot";
    public string enemyRootName = "EnemyBoardRoot";

    [Header("Debug")]
    public bool showCoords = true;
    public bool rebuildOnStart = true;

    private RectTransform allyRoot;
    private RectTransform enemyRoot;

    private void Start()
    {
        if (!rebuildOnStart) return;
        Build();
    }

    [ContextMenu("Build")]
    public void Build()
    {
        if (cellPrefab == null)
        {
            Debug.LogError("[AutoDualBoardBuilder] cellPrefab. Cell.prefa.");
            return;
        }

        if (!TryFindRoots(out allyRoot, out enemyRoot))
        {
            Debug.LogError($"[AutoDualBoardBuilder].\n" +
                           $"- Canvas  {boardsRootName}/{allyRootName}, {boardsRootName}/{enemyRootName} .");
            return;
        }

        BuildBoard(allyRoot, "Ally", width, height);
        BuildBoard(enemyRoot, "Enemy", width, height);
    }

    private bool TryFindRoots(out RectTransform ally, out RectTransform enemy)
    {
        ally = null;
        enemy = null;

        GameObject boardsRootGO = GameObject.Find(boardsRootName);
        if (boardsRootGO == null) return false;

        var allyT = boardsRootGO.transform.Find(allyRootName);
        var enemyT = boardsRootGO.transform.Find(enemyRootName);

        if (allyT == null || enemyT == null) return false;

        ally = allyT.GetComponent<RectTransform>();
        enemy = enemyT.GetComponent<RectTransform>();

        return ally != null && enemy != null;
    }

    private void BuildBoard(RectTransform root, string prefix, int w, int h)
    {
        for (int i = root.childCount - 1; i >= 0; i--)
        {
            Destroy(root.GetChild(i).gameObject);
        }

        for (int y = h - 1; y >= 0; y--)
        {
            for (int x = 0; x < w; x++)
            {
                var go = Instantiate(cellPrefab, root);
                go.name = $"{prefix}_Cell_{x}_{y}";

                if (showCoords)
                {
                    var tmp = go.GetComponentInChildren<TMP_Text>();
                    if (tmp != null)
                        tmp.text = $"{prefix}\n({x},{y})";
                }

                var btn = go.GetComponent<Button>();
                if (btn == null) btn = go.AddComponent<Button>();

                int cx = x, cy = y;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() =>
                {
                    Debug.Log($"[{prefix}Board] Click ({cx},{cy})");
                });
            }
        }
    }
}
