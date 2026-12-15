using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(CanvasGroup))]
public class ScreenFader : MonoBehaviour
{
    [SerializeField] private float fadeTime = 0.6f;

    private CanvasGroup canvasGroup;

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        canvasGroup.alpha = 1f;              // start fully black
        canvasGroup.blocksRaycasts = false;  // never block clicks or buttons
    }

    private void Start()
    {
        StartCoroutine(Fade(1f, 0f));        // reveal the scene
    }

    // Call this from anything that should change the scene (doors, menus, the ending).
    public void LoadScene(string sceneName)
    {
        StopAllCoroutines();                 // cancel a fade-in that is still running
        StartCoroutine(FadeOutThenLoad(sceneName));
    }

    private IEnumerator FadeOutThenLoad(string sceneName)
    {
        yield return StartCoroutine(Fade(canvasGroup.alpha, 1f));
        SceneManager.LoadScene(sceneName);
    }

    private IEnumerator Fade(float from, float to)
    {
        for (float t = 0f; t < fadeTime; t += Time.unscaledDeltaTime)
        {
            canvasGroup.alpha = Mathf.Lerp(from, to, t / fadeTime);
            yield return null;
        }
        canvasGroup.alpha = to;
    }
}
