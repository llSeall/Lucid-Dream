using System.Collections;
using UnityEngine;
using TMPro;
using UnityEngine.Localization.Settings;

public class SaveNotificationUI : MonoBehaviour
{
    public static SaveNotificationUI Instance { get; private set; }

    [Header("📺 UI References (มุมขวาล่าง)")]
    [SerializeField] private CanvasGroup notificationCanvasGroup;
    [SerializeField] private TextMeshProUGUI statusText;
    [Tooltip("ไอคอนวงกลมหมุนตอนกำลังเซฟ (ถ้าไม่มีปล่อยว่างได้)")]
    [SerializeField] private RectTransform spinningIcon;

    [Header("⏱️ Timing Settings")]
    [SerializeField] private float savingPhaseDuration = 0.8f;
    [SerializeField] private float savedDisplayDuration = 1.8f;
    [SerializeField] private float fadeDuration = 0.35f;

    [Header("🌐 Text Messages (ไทย / อังกฤษ)")]
    [SerializeField] private string savingTextTH = "กำลังบันทึกเกม...";
    [SerializeField] private string savedTextTH = "บันทึกเกมเสร็จแล้ว";
    [SerializeField] private string savingTextEN = "Saving game...";
    [SerializeField] private string savedTextEN = "Game saved";

    private Coroutine displayRoutine;
    private bool isSpinning = false;

    private void Awake()
    {
        if (Instance == null) Instance = this;

        if (notificationCanvasGroup != null)
        {
            notificationCanvasGroup.alpha = 0f;
            // ปิดเฉพาะลูกที่เป็น Panel (ถ้าแยก Object) แต่ไม่ปิดตัวที่มีสคริปต์นี้แปะอยู่
            if (notificationCanvasGroup.gameObject != this.gameObject)
            {
                notificationCanvasGroup.gameObject.SetActive(false);
            }
        }
    }

    private void Update()
    {
        if (isSpinning && spinningIcon != null)
        {
            spinningIcon.Rotate(0f, 0f, -240f * Time.unscaledDeltaTime);
        }
    }

    public void ShowSavingNotification()
    {
        // บังคับเปิด GameObject ของสคริปต์นี้ก่อนเสมอ ป้องกัน Error Coroutine couldn't be started
        if (!gameObject.activeInHierarchy)
        {
            gameObject.SetActive(true);
        }

        if (displayRoutine != null)
        {
            StopCoroutine(displayRoutine);
        }
        displayRoutine = StartCoroutine(SaveIndicatorRoutine());
    }

    private IEnumerator SaveIndicatorRoutine()
    {
        if (notificationCanvasGroup == null || statusText == null) yield break;

        bool isThai = IsGameLanguageThai();

        // 1. แสดง "กำลังบันทึกเกม..."
        notificationCanvasGroup.gameObject.SetActive(true);
        statusText.text = isThai ? savingTextTH : savingTextEN;
        isSpinning = true;
        if (spinningIcon != null) spinningIcon.gameObject.SetActive(true);

        float t = 0f;
        while (t < fadeDuration)
        {
            t += Time.unscaledDeltaTime;
            notificationCanvasGroup.alpha = Mathf.Clamp01(t / fadeDuration);
            yield return null;
        }
        notificationCanvasGroup.alpha = 1f;

        yield return new WaitForSecondsRealtime(savingPhaseDuration);

        // 2. เปลี่ยนเป็น "บันทึกเกมเสร็จแล้ว"
        statusText.text = isThai ? savedTextTH : savedTextEN;
        isSpinning = false;
        if (spinningIcon != null) spinningIcon.gameObject.SetActive(false);

        yield return new WaitForSecondsRealtime(savedDisplayDuration);

        // 3. ค่อยๆ จางหายไป
        t = 0f;
        while (t < fadeDuration)
        {
            t += Time.unscaledDeltaTime;
            notificationCanvasGroup.alpha = 1f - Mathf.Clamp01(t / fadeDuration);
            yield return null;
        }
        notificationCanvasGroup.alpha = 0f;

        if (notificationCanvasGroup.gameObject != this.gameObject)
        {
            notificationCanvasGroup.gameObject.SetActive(false);
        }
        displayRoutine = null;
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