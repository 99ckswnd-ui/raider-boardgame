using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AutoDualBoardBuilder : MonoBehaviour
{
    [Header("Board Size")]
    public int width = 4;    // columns (x)
    public int height = 5;   // rows (y)

    [Header("Prefab")]
    public GameObject cellPrefab; // Cell.prefab (Image + Button + TMP_Text 추천)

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
            Debug.LogError("[AutoDualBoardBuilder] cellPrefab이 비어있습니다. Cell.prefab을 연결하세요.");
            return;
        }

        if (!TryFindRoots(out allyRoot, out enemyRoot))
        {
            Debug.LogError($"[AutoDualBoardBuilder] 보드 루트를 찾지 못했습니다.\n" +
                           $"- Canvas 아래에 {boardsRootName}/{allyRootName}, {boardsRootName}/{enemyRootName} 구조인지 확인하세요.");
            return;
        }

        BuildBoard(allyRoot, "Ally", width, height);
        BuildBoard(enemyRoot, "Enemy", width, height);
    }

    private bool TryFindRoots(out RectTransform ally, out RectTransform enemy)
    {
        ally = null;
        enemy = null;

        // 1) BoardsRoot 찾기(씬 전체에서 이름으로 탐색)
        GameObject boardsRootGO = GameObject.Find(boardsRootName);
        if (boardsRootGO == null) return false;

        // 2) 자식에서 Ally/Enemy 찾기
        var allyT = boardsRootGO.transform.Find(allyRootName);
        var enemyT = boardsRootGO.transform.Find(enemyRootName);

        if (allyT == null || enemyT == null) return false;

        ally = allyT.GetComponent<RectTransform>();
        enemy = enemyT.GetComponent<RectTransform>();

        return ally != null && enemy != null;
    }

    private void BuildBoard(RectTransform root, string prefix, int w, int h)
    {
        // 기존 자식 삭제
        for (int i = root.childCount - 1; i >= 0; i--)
        {
            Destroy(root.GetChild(i).gameObject);
        }

        // 위에서 아래로 보이도록 y를 역순 생성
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

                // 버튼 클릭 로그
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
