using System.Collections;
using UnityEngine;
using TMPro;
using UnityEngine.Localization.Settings;

public class ScreenFader : MonoBehaviour
{
    public static ScreenFader Instance { get; private set; }

    [SerializeField] private CanvasGroup fadeCanvasGroup;

    [Header("⏳ Loading Text Settings (แสดงเฉพาะตอนโหลดเซฟ/รีโหลดฉาก)")]
    [Tooltip("ลาก TextMeshProUGUI ที่อยู่ใน Canvas ของ ScreenFader มาใส่")]
    [SerializeField] private TextMeshProUGUI loadingText;
    [SerializeField] private string loadingTextTH = "กำลังโหลด...";
    [SerializeField] private string loadingTextEN = "Loading...";

    [Header("Main Menu / Initial Scene Settings")]
    [Tooltip("ติ๊กถูกเพื่อให้จอดำค่อยๆ เลือนสว่างออกเองเมื่อเริ่มเกมที่หน้า Main Menu")]
    [SerializeField] private bool autoFadeInOnStart = true;
    [SerializeField] private float startFadeDuration = 1.2f;

    private Coroutine fadeCoroutine;
    private Coroutine dotsCoroutine;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        if (fadeCanvasGroup != null)
        {
            fadeCanvasGroup.alpha = 1f; // บังคับดำสนิทไว้ก่อนในเฟรมแรก
        }

        HideLoadingTextOnly();
    }

    private void Start()
    {
        // ถ้าเปิดเกมมาหน้า Main Menu ให้ค่อยๆ เลือนจอดำออกเองอัตโนมัติ
        if (autoFadeInOnStart)
        {
            FadeToClear(startFadeDuration);
        }
    }

    public void SetBlackInstant()
    {
        StopActiveRoutines();
        HideLoadingTextOnly();

        if (fadeCanvasGroup != null)
        {
            fadeCanvasGroup.alpha = 1f;
            fadeCanvasGroup.blocksRaycasts = true;
        }
    }

    /// <summary>
    /// ✨ เปิดจอดำสนิทพร้อมข้อความ "กำลังโหลด..." (ใช้ตอนกด LoadGame หรือรีโหลดฉาก)
    /// </summary>
    public void ShowLoadingScreen()
    {
        StopActiveRoutines();

        if (fadeCanvasGroup != null)
        {
            fadeCanvasGroup.alpha = 1f;
            fadeCanvasGroup.blocksRaycasts = true;
        }

        if (loadingText != null)
        {
            loadingText.gameObject.SetActive(true);
            dotsCoroutine = StartCoroutine(AnimateLoadingDotsRoutine());
        }
    }

    /// <summary>
    /// ✨ หน่วงรอให้ตัวละครยืนบนพื้นนิ่งก่อน แล้วค่อยเฟดจอดำ + ข้อความกำลังโหลดออก
    /// </summary>
    public void HideLoadingScreen(float delayBeforeFade = 0.45f, float fadeDuration = 0.5f)
    {
        StopActiveRoutines();
        fadeCoroutine = StartCoroutine(DelayedFadeOutLoadingRoutine(delayBeforeFade, fadeDuration));
    }

    public Coroutine FadeToClear(float duration)
    {
        StopActiveRoutines();
        HideLoadingTextOnly();
        fadeCoroutine = StartCoroutine(FadeRoutine(1f, 0f, duration));
        return fadeCoroutine;
    }

    public Coroutine FadeToBlack(float duration)
    {
        StopActiveRoutines();
        HideLoadingTextOnly();
        fadeCoroutine = StartCoroutine(FadeRoutine(0f, 1f, duration));
        return fadeCoroutine;
    }

    private void StopActiveRoutines()
    {
        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
            fadeCoroutine = null;
        }
        if (dotsCoroutine != null)
        {
            StopCoroutine(dotsCoroutine);
            dotsCoroutine = null;
        }
    }

    private void HideLoadingTextOnly()
    {
        if (loadingText != null)
        {
            loadingText.gameObject.SetActive(false);
        }
    }

    private IEnumerator AnimateLoadingDotsRoutine()
    {
        string baseText = IsGameLanguageThai()
            ? loadingTextTH.TrimEnd('.')
            : loadingTextEN.TrimEnd('.');

        int dotCount = 0;
        while (true)
        {
            dotCount = (dotCount % 3) + 1;
            if (loadingText != null)
            {
                loadingText.text = baseText + new string('.', dotCount);
            }
            yield return new WaitForSecondsRealtime(0.35f);
        }
    }

    private IEnumerator DelayedFadeOutLoadingRoutine(float delay, float duration)
    {
        if (delay > 0f)
        {
            yield return new WaitForSecondsRealtime(delay);
        }

        HideLoadingTextOnly();

        float startAlpha = (fadeCanvasGroup != null) ? fadeCanvasGroup.alpha : 1f;
        yield return FadeRoutine(startAlpha, 0f, duration);
    }

    private IEnumerator FadeRoutine(float startAlpha, float targetAlpha, float duration)
    {
        if (fadeCanvasGroup == null) yield break;

        fadeCanvasGroup.blocksRaycasts = true;
        float timer = 0f;
        fadeCanvasGroup.alpha = startAlpha;

        while (timer < duration)
        {
            timer += Time.unscaledDeltaTime;
            fadeCanvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, timer / duration);
            yield return null;
        }

        fadeCanvasGroup.alpha = targetAlpha;
        fadeCanvasGroup.blocksRaycasts = (targetAlpha > 0.01f);
        fadeCoroutine = null;
    }

    private bool IsGameLanguageThai()
    {
        if (LocalizationSettings.SelectedLocale != null)
        {
            return LocalizationSettings.SelectedLocale.Identifier.Code.ToLower().StartsWith("th");
        }
        return false;
    }
}