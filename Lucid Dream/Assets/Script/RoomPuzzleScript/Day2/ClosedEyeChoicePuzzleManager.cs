using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.Localization;

public class ClosedEyeChoicePuzzleManager : MonoBehaviour
{
    [Header("🐞 Debug Settings")]
    [SerializeField] private bool enableDebugLogs = true;

    [Header("👁️ Eye System Reference")]
    [Tooltip("ลาก EyeToggleWorldManager มาใส่ (ถ้าเว้นว่างระบบจะค้นหาให้อัตโนมัติ)")]
    [SerializeField] private EyeToggleWorldManager eyeManager;

    [Header("🧩 Puzzle Items (สิ่งของทั้งหมดในพัซเซิล)")]
    [Tooltip("ลากสิ่งของทั้งหมดมาใส่ (หรือวางเป็นลูกของ Object นี้ ระบบจะดึงให้อัตโนมัติ)")]
    [SerializeField] private List<ClosedEyeChoiceItem> choiceItems = new List<ClosedEyeChoiceItem>();

    [Tooltip("ซ่อนสิ่งของทั้งหมดทันทีเมื่อผู้เล่นเลือกชิ้นที่ถูกต้องแล้ว")]
    [SerializeField] private bool hideItemsWhenSolved = true;

    [Header("💡 Lights To Turn Off (ไฟที่จะกระพริบแล้วดับเมื่อเลือกถูก)")]
    [SerializeField] private List<Light> targetLights = new List<Light>();
    [SerializeField] private List<GameObject> targetLightObjects = new List<GameObject>();

    [Header("⚡ Light Flicker Before Blackout (ตั้งค่าไฟกระพริบก่อนดับ) ✨")]
    [Tooltip("เปิดใช้งานให้ไฟกระพริบก่อนที่จะดับสนิท")]
    [SerializeField] private bool flickerBeforeTurnOff = true;
    [Tooltip("ระยะเวลาที่ไฟกระพริบรวมทั้งหมดก่อนดับสนิท (วินาที)")]
    [SerializeField] private float flickerDuration = 1.5f;
    [Tooltip("จังหวะกระพริบเร็วสุด (วินาที)")]
    [SerializeField] private float minFlickerInterval = 0.04f;
    [Tooltip("จังหวะกระพริบช้าสุด (วินาที)")]
    [SerializeField] private float maxFlickerInterval = 0.16f;
    [Tooltip("ให้แสงฉาก (Ambient + Directional Light) กระพริบตามจังหวะไฟด้วย")]
    [SerializeField] private bool syncEnvironmentWithFlicker = true;

    [Header("🌑 Environment & Directional Light Blackout ✨")]
    [Tooltip("เปลี่ยน Ambient Color ในหน้าต่าง Lighting และสีของ Directional Light ให้เป็นสีดำสนิทเมื่อไฟดับ")]
    [SerializeField] private bool turnLightingBlackOnSolved = true;
    [Tooltip("ลาก Directional Light หลักของฉากมาใส่ (ถ้าเว้นว่างระบบจะค้นหาให้อัตโนมัติ)")]
    [SerializeField] private Light directionalLight;
    [Tooltip("เวลาในการค่อยๆ หรี่แสงเป็นสีดำหลังกระพริบจบ (0 = ตัดเป็นสีดำสนิททันที)")]
    [SerializeField] private float lightingDarkenDuration = 0f;

    [Header("🚪 Scene Transition (ย้ายซีนเมื่อไฟดับสนิทแล้ว)")]
    [SerializeField] private string nextSceneName = "";
    [SerializeField] private bool useDreamClearedFlow = false;
    [Tooltip("เวลาหน่วงหลังจากไฟดับสนิทแล้ว ก่อนเริ่มเฟดจอดำเปลี่ยนซีน")]
    [SerializeField] private float delayBeforeSceneLoad = 0.8f;
    [SerializeField] private CanvasGroup fadeOutCanvasGroup;
    [SerializeField] private float fadeDuration = 0.5f;

    [Header("💬 Character Dialogue / Warning Box (กล่องข้อความบทพูด)")]
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TextMeshProUGUI dialogueText;
    [SerializeField] private float messageDisplayDuration = 3.0f;

    [Header("🌐 Localization (รองรับหลายภาษา)")]
    [SerializeField] private LocalizedString wrongChoiceLocalizedString;
    [SerializeField] private string fallbackWrongMessage = "ยังไม่ใช่ชิ้นนี้... ลองดูใหม่อีกที";
    [SerializeField] private LocalizedString correctChoiceLocalizedString;

    [Header("🔊 Audio Settings (Optional)")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip wrongChoiceClip;
    [SerializeField] private AudioClip correctChoiceClip;
    [Tooltip("ไฟล์เสียงไฟกระพริบ/ไฟช็อต (เล่นวนระหว่างไฟกำลังกระพริบ)")]
    [SerializeField] private AudioClip lightFlickerClip;
    [Range(0f, 1f)]
    [SerializeField] private float lightFlickerVolume = 0.9f;
    [Tooltip("ไฟล์เสียงตอนไฟตัดดับสนิท")]
    [SerializeField] private AudioClip lightTurnOffClip;

    [Header("🎉 Puzzle Events")]
    public UnityEvent OnPuzzleSolved;
    public UnityEvent OnWrongChoice;

    public bool IsPuzzleSolved { get; private set; } = false;
    public bool IsEyesClosed
    {
        get
        {
            if (eyeManager == null)
            {
                eyeManager = FindAnyObjectByType<EyeToggleWorldManager>();
            }
            return eyeManager != null && eyeManager.IsEyesClosed;
        }
    }

    private bool lastEyeState = false;
    private Coroutine hideMessageCoroutine;
    private AudioSource flickerAudioSource;

    private void Start()
    {
        if (eyeManager == null)
        {
            eyeManager = FindAnyObjectByType<EyeToggleWorldManager>();
        }

        if (eyeManager == null)
        {
            Debug.LogError($"<color=red>[PuzzleDebug] ❌ ไม่พบ EyeToggleWorldManager ในซีน! พัซเซิล {gameObject.name} จะเช็กสถานะหลับตาไม่ได้</color>");
        }

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        // ค้นหา Directional Light อัตโนมัติหากยังไม่ได้ลากใส่ใน Inspector
        if (directionalLight == null)
        {
            if (RenderSettings.sun != null)
            {
                directionalLight = RenderSettings.sun;
            }
            else
            {
                Light[] allLights = FindObjectsByType<Light>(FindObjectsSortMode.None);
                foreach (Light l in allLights)
                {
                    if (l.type == LightType.Directional)
                    {
                        directionalLight = l;
                        break;
                    }
                }
            }
        }

        if (choiceItems == null || choiceItems.Count == 0)
        {
            choiceItems = new List<ClosedEyeChoiceItem>(GetComponentsInChildren<ClosedEyeChoiceItem>(true));
        }

        if (choiceItems.Count == 0)
        {
            Debug.LogError($"<color=red>[PuzzleDebug] ❌ ไม่พบ ClosedEyeChoiceItem ใน {gameObject.name}! กรุณานำไอเท็มมาวางเป็นลูก หรือลากใส่ช่อง Choice Items</color>");
        }
        else if (enableDebugLogs)
        {
            Debug.Log($"<color=cyan>[PuzzleDebug] ✅ พบไอเท็มในพัซเซิลทั้งหมด {choiceItems.Count} ชิ้น</color>");
        }

        foreach (var item in choiceItems)
        {
            if (item != null)
            {
                item.Initialize(this);
            }
        }

        if (dialoguePanel != null)
        {
            dialoguePanel.SetActive(false);
        }

        lastEyeState = IsEyesClosed;
        UpdateItemsVisibility(lastEyeState);
    }

    private void Update()
    {
        if (IsPuzzleSolved) return;

        bool currentEyeState = IsEyesClosed;
        if (currentEyeState != lastEyeState)
        {
            lastEyeState = currentEyeState;
            if (enableDebugLogs)
            {
                Debug.Log($"<color=cyan>[PuzzleDebug] 👁️ สถานะหลับตาเปลี่ยนเป็น: {currentEyeState} (กำลัง {(currentEyeState ? "เปิด" : "ซ่อน")} ไอเท็มพัซเซิล)</color>");
            }
            UpdateItemsVisibility(currentEyeState);
        }
    }

    private void UpdateItemsVisibility(bool canSeeItems)
    {
        foreach (var item in choiceItems)
        {
            if (item != null)
            {
                item.SetHighlight(false);
                item.gameObject.SetActive(canSeeItems);
            }
        }
    }

    public void OnItemSelected(ClosedEyeChoiceItem selectedItem)
    {
        if (enableDebugLogs)
        {
            Debug.Log($"<color=yellow>[PuzzleDebug] 👉 ผู้เล่นกดเลือกไอเท็ม: {selectedItem?.name} | ถูกหรือไม่: {selectedItem?.isCorrectItem}</color>");
        }

        if (IsPuzzleSolved || selectedItem == null) return;

        if (!IsEyesClosed)
        {
            Debug.LogWarning("[PuzzleDebug] ⚠️ กดเลือกไม่สำเร็จ เพราะสถานะ IsEyesClosed เป็น false");
            return;
        }

        if (selectedItem.isCorrectItem)
        {
            HandleCorrectSelection(selectedItem);
        }
        else
        {
            HandleWrongSelection(selectedItem);
        }
    }

    private void HandleCorrectSelection(ClosedEyeChoiceItem correctItem)
    {
        IsPuzzleSolved = true;

        if (enableDebugLogs)
        {
            Debug.Log($"<color=green>[PuzzleDebug] 🎉 เลือกถูกต้อง ({correctItem.name})! กำลังเริ่มไฟกระพริบและเตรียมย้ายซีน...</color>");
        }

        if (audioSource != null && correctChoiceClip != null)
        {
            audioSource.PlayOneShot(correctChoiceClip);
        }

        if (correctChoiceLocalizedString != null && !correctChoiceLocalizedString.IsEmpty)
        {
            ShowDialogue(correctChoiceLocalizedString.GetLocalizedString());
        }

        foreach (var item in choiceItems)
        {
            if (item == null) continue;

            item.SetHighlight(false);

            if (eyeManager != null)
            {
                eyeManager.UnregisterObject(item.gameObject);
            }

            if (hideItemsWhenSolved)
            {
                item.gameObject.SetActive(false);
            }
        }

        OnPuzzleSolved?.Invoke();
        StartCoroutine(FlickerTurnOffAndTransitionRoutine());
    }

    private IEnumerator FlickerTurnOffAndTransitionRoutine()
    {
        // 1. เล่นจังหวะไฟกระพริบพร้อมเสียงไฟกระพริบ (ถ้าเปิดใช้งาน)
        if (flickerBeforeTurnOff && flickerDuration > 0f)
        {
            yield return StartCoroutine(FlickerLightsRoutine(flickerDuration));
        }

        // 2. ตัดไฟดับสนิท + เล่นเสียงไฟดับ + ปรับ Ambient & Directional Light เป็นสีดำ
        SetTargetLightsState(false);

        if (audioSource != null && lightTurnOffClip != null)
        {
            audioSource.PlayOneShot(lightTurnOffClip);
        }

        if (turnLightingBlackOnSolved)
        {
            if (lightingDarkenDuration <= 0f)
            {
                ApplyBlackoutLightingImmediate();
            }
            else
            {
                yield return StartCoroutine(FadeLightingToBlackRoutine(lightingDarkenDuration));
            }
        }

        // 3. หน่วงเวลาหลังไฟดับสนิท แล้วเฟดจอดำย้ายซีน
        if (delayBeforeSceneLoad > 0f)
        {
            yield return new WaitForSecondsRealtime(delayBeforeSceneLoad);
        }

        if (fadeOutCanvasGroup != null)
        {
            fadeOutCanvasGroup.gameObject.SetActive(true);
            float timer = 0f;
            while (timer < fadeDuration)
            {
                timer += Time.unscaledDeltaTime;
                fadeOutCanvasGroup.alpha = Mathf.Clamp01(timer / fadeDuration);
                yield return null;
            }
            fadeOutCanvasGroup.alpha = 1f;
        }

        if (useDreamClearedFlow && GameManager.Instance != null)
        {
            if (enableDebugLogs) Debug.Log("<color=green>[PuzzleDebug] เรียก GameManager.Instance.OnDreamCleared()</color>");
            GameManager.Instance.OnDreamCleared();
        }
        else if (!string.IsNullOrEmpty(nextSceneName))
        {
            if (enableDebugLogs) Debug.Log($"<color=green>[PuzzleDebug] กำลังโหลดฉาก: {nextSceneName}</color>");
            SceneManager.LoadScene(nextSceneName);
        }
        else
        {
            Debug.LogWarning("[PuzzleDebug] ⚠️ เลือกถูกและปิดไฟแล้ว แต่ยังไม่ได้ระบุชื่อฉากในช่อง Next Scene Name!");
        }
    }

    private IEnumerator FlickerLightsRoutine(float duration)
    {
        // เก็บค่าสีแสงเริ่มต้นของฉากไว้สลับเปิด-ปิดตอนกระพริบ
        AmbientMode originalAmbientMode = RenderSettings.ambientMode;
        Color originalAmbientLight = RenderSettings.ambientLight;
        Color originalSkyColor = RenderSettings.ambientSkyColor;
        Color originalEquatorColor = RenderSettings.ambientEquatorColor;
        Color originalGroundColor = RenderSettings.ambientGroundColor;
        Color originalDirColor = (directionalLight != null) ? directionalLight.color : Color.white;

        // เล่นเสียงไฟกระพริบแบบวนลูปชั่วคราวระหว่างกระพริบ
        StartFlickerAudio();

        float elapsed = 0f;
        bool isLightOn = false;

        while (elapsed < duration)
        {
            isLightOn = !isLightOn;
            SetTargetLightsState(isLightOn);

            if (syncEnvironmentWithFlicker && turnLightingBlackOnSolved)
            {
                if (isLightOn)
                {
                    RenderSettings.ambientMode = originalAmbientMode;
                    RenderSettings.ambientLight = originalAmbientLight;
                    RenderSettings.ambientSkyColor = originalSkyColor;
                    RenderSettings.ambientEquatorColor = originalEquatorColor;
                    RenderSettings.ambientGroundColor = originalGroundColor;
                    if (directionalLight != null) directionalLight.color = originalDirColor;
                }
                else
                {
                    RenderSettings.ambientMode = AmbientMode.Flat;
                    RenderSettings.ambientLight = Color.black;
                    RenderSettings.ambientSkyColor = Color.black;
                    RenderSettings.ambientEquatorColor = Color.black;
                    RenderSettings.ambientGroundColor = Color.black;
                    if (directionalLight != null) directionalLight.color = Color.black;
                }
            }

            float waitTime = Random.Range(
                Mathf.Max(0.02f, minFlickerInterval),
                Mathf.Max(minFlickerInterval, maxFlickerInterval)
            );

            // ช่วงท้ายๆ ก่อนดับ ให้จังหวะดับค้างนานขึ้นนิดหน่อยเพื่อความสมจริง
            if (!isLightOn && elapsed > duration * 0.6f)
            {
                waitTime *= 1.4f;
            }

            yield return new WaitForSecondsRealtime(waitTime);
            elapsed += waitTime;
        }

        // หยุดเสียงไฟกระพริบทันทีเมื่อจบรอบกระพริบ
        StopFlickerAudio();
    }

    private void StartFlickerAudio()
    {
        if (lightFlickerClip == null) return;

        if (flickerAudioSource == null)
        {
            flickerAudioSource = gameObject.AddComponent<AudioSource>();
            flickerAudioSource.playOnAwake = false;
            flickerAudioSource.spatialBlend = 0f;
        }

        flickerAudioSource.clip = lightFlickerClip;
        flickerAudioSource.volume = lightFlickerVolume;
        flickerAudioSource.loop = true;
        flickerAudioSource.Play();
    }

    private void StopFlickerAudio()
    {
        if (flickerAudioSource != null && flickerAudioSource.isPlaying)
        {
            flickerAudioSource.Stop();
        }
    }

    private void SetTargetLightsState(bool isOn)
    {
        if (targetLights != null)
        {
            foreach (Light lightComp in targetLights)
            {
                if (lightComp != null)
                {
                    lightComp.enabled = isOn;
                }
            }
        }

        if (targetLightObjects != null)
        {
            foreach (GameObject lightObj in targetLightObjects)
            {
                if (lightObj != null)
                {
                    lightObj.SetActive(isOn);
                }
            }
        }
    }

    private void ApplyBlackoutLightingImmediate()
    {
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = Color.black;
        RenderSettings.ambientSkyColor = Color.black;
        RenderSettings.ambientEquatorColor = Color.black;
        RenderSettings.ambientGroundColor = Color.black;

        if (directionalLight != null)
        {
            directionalLight.color = Color.black;
        }

        if (enableDebugLogs)
        {
            Debug.Log("<color=cyan>[PuzzleDebug] 🌑 ปรับ Ambient Color และ Directional Light Color เป็นสีดำแล้ว</color>");
        }
    }

    private IEnumerator FadeLightingToBlackRoutine(float duration)
    {
        RenderSettings.ambientMode = AmbientMode.Flat;
        Color startAmbient = RenderSettings.ambientLight;
        Color startDirColor = (directionalLight != null) ? directionalLight.color : Color.black;

        float timer = 0f;
        while (timer < duration)
        {
            timer += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(timer / duration);

            RenderSettings.ambientLight = Color.Lerp(startAmbient, Color.black, t);
            if (directionalLight != null)
            {
                directionalLight.color = Color.Lerp(startDirColor, Color.black, t);
            }

            yield return null;
        }

        ApplyBlackoutLightingImmediate();
    }

    private void HandleWrongSelection(ClosedEyeChoiceItem wrongItem)
    {
        if (audioSource != null && wrongChoiceClip != null)
        {
            audioSource.PlayOneShot(wrongChoiceClip);
        }

        string messageToShow = fallbackWrongMessage;

        if (wrongItem.customWrongMessage != null && !wrongItem.customWrongMessage.IsEmpty)
        {
            messageToShow = wrongItem.customWrongMessage.GetLocalizedString();
        }
        else if (wrongChoiceLocalizedString != null && !wrongChoiceLocalizedString.IsEmpty)
        {
            messageToShow = wrongChoiceLocalizedString.GetLocalizedString();
        }

        if (enableDebugLogs)
        {
            Debug.Log($"<color=orange>[PuzzleDebug] ❌ เลือกผิดชิ้น ({wrongItem.name})! ข้อความเตือน: \"{messageToShow}\"</color>");
        }

        ShowDialogue(messageToShow);
        OnWrongChoice?.Invoke();
    }

    private void ShowDialogue(string message)
    {
        if (dialoguePanel == null || dialogueText == null)
        {
            Debug.LogError($"<color=red>[PuzzleDebug] ❌ แสดงกล่องข้อความไม่ได้ เพราะช่อง Dialogue Panel ({dialoguePanel != null}) หรือ Dialogue Text ({dialogueText != null}) ใน Inspector ยังว่างอยู่!</color>");
            return;
        }

        dialogueText.text = message;
        dialoguePanel.SetActive(true);

        if (hideMessageCoroutine != null)
        {
            StopCoroutine(hideMessageCoroutine);
        }
        hideMessageCoroutine = StartCoroutine(HideDialogueAfterDelay());
    }

    private IEnumerator HideDialogueAfterDelay()
    {
        yield return new WaitForSeconds(messageDisplayDuration);

        if (dialoguePanel != null)
        {
            dialoguePanel.SetActive(false);
        }
        hideMessageCoroutine = null;
    }
}