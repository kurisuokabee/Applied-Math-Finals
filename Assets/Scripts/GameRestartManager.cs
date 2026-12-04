
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameRestartManager : MonoBehaviour
{
    [SerializeField] private float restartDelay = 1.5f;

    public static GameRestartManager Instance { get; private set; }

    public bool IsRestarting { get; private set; }

    private void Awake()
    {
        Instance = this;
    }

    public void RestartGame()
    {
        if (IsRestarting)
            return;

        IsRestarting = true;
        StartCoroutine(RestartRoutine());
    }

    private IEnumerator RestartRoutine()
    {
        yield return new WaitForSeconds(restartDelay);

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().buildIndex
        );
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
