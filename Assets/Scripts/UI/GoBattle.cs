using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuUI : MonoBehaviour
{
    public void GoBattle()
    {
        SceneManager.LoadScene("Battle");
    }
}
