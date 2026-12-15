using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.ResourceManagement.AsyncOperations;
using TMPro;

public class NewspaperObject : MonoBehaviour
{
    public static bool IsReadingNewspaper { get; private set; } = false;
    public static bool JustClosedThisFrame { get; private set; } = false;
    private static NewspaperObject activeNewspaper;

    [Header("🔍 Highlight & Interaction Settings")]
    [Tooltip("UI คำใบ้ตอนหันมอง (เช่น [E] ดูหนังสือพิมพ์ | [R] อ่านข้อความ)")]
    public GameObject promptUI;
    [Tooltip("Component Outline สำหรับไฮไลท์ขอบหนังสือพิมพ์")]
    public Outline outlineComponent;
    public KeyCode interactKey = KeyCode.E;
    public KeyCode textReadKey = KeyCode.R;
    public KeyCode exitKey = KeyCode.Escape;
    public float interactDistance = 2.5f;

    [Header("🖼️ Newspaper Image UI References (โหมดดูภาพ)")]
    [Tooltip("Panel หลักของหน้าต่างแสดงภาพหนังสือพิมพ์")]
    [SerializeField] private GameObject newspaperPanel;
    [Tooltip("UI Image ที่ใช้แสดงภาพหนังสือพิมพ์กลางจอ")]
    [SerializeField] private Image newspaperDisplayImage;
    [Tooltip("ข้อความบอกปุ่มกดด้านล่างตอนดูภาพ (แปลตามภาษาอัตโนมัติเหมือน Reader Hint Text)")]
    [SerializeField] private TextMeshProUGUI imageModeHintText;
    [Tooltip("เป้าเล็งตรงกลางจอของผู้เล่น (จะถูกซ่อนขณะอ่าน)")]
    [SerializeField] private GameObject playerCrosshairUI;

    [Header("📖 Text-Only Reader UI References (โหมดกด R อ่านเฉพาะตัวอักษร)")]
    [Tooltip("Panel พื้นหลังสีดำสำหรับโหมดอ่านข้อความ")]
    [SerializeField] private GameObject textReaderPanel;
    [Tooltip("ข้อความสีขาวสำหรับแสดงเนื้อหา")]
    [SerializeField] private TextMeshProUGUI readerBodyText;
    [Tooltip("ข้อความบอกปุ่มกดด้านล่าง (Optional เช่น [R] ดูภาพต้นฉบับ | [E / ESC] ปิด)")]
    [SerializeField] private TextMeshProUGUI readerHintText;

    [Header("🌐 Localization Content (ภาพและข้อความตามภาษาที่ตั้งค่าไว้)")]
    [Tooltip("ใช้ Asset Table จาก Unity Localization (ถ้าใส่ช่องนี้ ระบบจะดึงภาพจากตารางแปลอัตโนมัติ)")]
    [SerializeField] private LocalizedSprite localizedNewspaperSprite;
    [Tooltip("ภาพหนังสือพิมพ์ภาษาไทย")]
    [SerializeField] private Sprite thaiNewspaperSprite;
    [Tooltip("ภาพหนังสือพิมพ์ภาษาอังกฤษ")]
    [SerializeField] private Sprite englishNewspaperSprite;

    [Space(6)]
    [Tooltip("ใช้ String Table จาก Unity Localization (Optional)")]
    [SerializeField] private LocalizedString localizedTextContent;

    [TextArea(5, 15)]
    [Tooltip("ข้อความภาษาไทย (แสดงอัตโนมัติเมื่อเกมตั้งเป็นภาษาไทย)")]
    [SerializeField] private string thaiContentText;

    [TextArea(5, 15)]
    [Tooltip("ข้อความภาษาอังกฤษ (แสดงอัตโนมัติเมื่อเกมตั้งเป็นภาษาอังกฤษ)")]
    [SerializeField] private string englishContentText;

    [Header("🔎 Zoom & Drag Pan Settings")]
    [SerializeField] private float defaultZoomPercent = 180f;
    [SerializeField] private float minZoomPercent = 120f;
    [SerializeField] private float maxZoomPercent = 300f;
    [SerializeField] private float scrollZoomStep = 15f;
    [SerializeField] private float dragPanSpeed = 1.0f;
    [SerializeField] private float zoomSmoothSpeed = 14f;

    [Header("Events (Optional)")]
    public UnityEvent OnOpenNewspaper;
    public UnityEvent OnCloseNewspaper;

    private RectTransform imageRectTransform;
    private Canvas parentCanvas;

    private bool isZoomed = false;
    private float currentZoomPercent;
    private Vector2 targetAnchoredPos = Vector2.zero;

    private bool isTextOnlyMode = false;
    private bool isHighlighted = false;

    private Vector2 mouseDownPos;
    private Vector2 lastMousePos;
    private bool isDragging = false;
    private const float DragThresholdPixels = 8f;

    private AsyncOperationHandle<Sprite> currentLoadHandle;

    private void Start()
    {
        if (outlineComponent == null)
        {
            outlineComponent = GetComponent<Outline>();
        }

        if (newspaperDisplayImage != null)
        {
            imageRectTransform = newspaperDisplayImage.GetComponent<RectTransform>();
            parentCanvas = newspaperDisplayImage.canvas;
        }

        if (newspaperPanel != null)
        {
            newspaperPanel.SetActive(false);
        }

        if (textReaderPanel != null)
        {
            textReaderPanel.SetActive(false);
        }

        currentZoomPercent = defaultZoomPercent;
        SetHighlight(false);
    }

    private void OnEnable()
    {
        LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
    }

    private void OnDisable()
    {
        LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;

        if (activeNewspaper == this)
        {
            ForceCloseImmediate();
        }
    }

    private void OnLocaleChanged(Locale newLocale)
    {
        if (activeNewspaper == this && IsReadingNewspaper)
        {
            ApplyLocalizedSprite();
            RefreshImageModeHintText();
            RefreshLocalizedReaderText();
        }
    }

    public void SetHighlight(bool active)
    {
        if (IsReadingNewspaper) active = false;
        isHighlighted = active;

        if (promptUI != null)
        {
            promptUI.SetActive(active);
        }

        if (outlineComponent != null)
        {
            outlineComponent.enabled = active;
        }
    }

    /// <summary>
    /// เปิดอ่านแบบดูภาพหนังสือพิมพ์ (ปุ่ม E)
    /// </summary>
    public void OpenNewspaper()
    {
        if (IsReadingNewspaper) return;

        IsReadingNewspaper = true;
        activeNewspaper = this;
        isTextOnlyMode = false;
        SetHighlight(false);

        isZoomed = false;
        isDragging = false;
        targetAnchoredPos = Vector2.zero;
        currentZoomPercent = Mathf.Clamp(defaultZoomPercent, minZoomPercent, maxZoomPercent);

        if (imageRectTransform != null)
        {
            imageRectTransform.localScale = Vector3.one;
            imageRectTransform.anchoredPosition = Vector2.zero;
        }

        ApplyLocalizedSprite();
        RefreshImageModeHintText();

        if (newspaperPanel != null) newspaperPanel.SetActive(true);
        if (textReaderPanel != null) textReaderPanel.SetActive(false);
        if (playerCrosshairUI != null) playerCrosshairUI.SetActive(false);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        OnOpenNewspaper?.Invoke();
    }

    /// <summary>
    /// เปิดโหมดอ่านเฉพาะตัวอักษรสีขาวบนพื้นหลังมืด (ปุ่ม R)
    /// </summary>
    public void OpenTextReaderMode()
    {
        if (!IsReadingNewspaper)
        {
            IsReadingNewspaper = true;
            activeNewspaper = this;
            SetHighlight(false);

            if (playerCrosshairUI != null) playerCrosshairUI.SetActive(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            OnOpenNewspaper?.Invoke();
        }
        else if (activeNewspaper != this)
        {
            return;
        }

        isTextOnlyMode = true;
        isZoomed = false;
        isDragging = false;

        RefreshLocalizedReaderText();

        if (newspaperPanel != null) newspaperPanel.SetActive(false);
        if (textReaderPanel != null) textReaderPanel.SetActive(true);
    }

    /// <summary>
    /// สลับระหว่างโหมดดูภาพ <-> โหมดอ่านตัวอักษร (กด R ขณะเปิดอ่านอยู่)
    /// </summary>
    public void ToggleTextReaderMode()
    {
        if (activeNewspaper != this || !IsReadingNewspaper) return;

        if (isTextOnlyMode)
        {
            isTextOnlyMode = false;
            ApplyLocalizedSprite();
            RefreshImageModeHintText();
            if (textReaderPanel != null) textReaderPanel.SetActive(false);
            if (newspaperPanel != null) newspaperPanel.SetActive(true);
        }
        else
        {
            OpenTextReaderMode();
        }
    }

    private bool IsGameLanguageThai()
    {
        if (LocalizationSettings.SelectedLocale != null)
        {
            return LocalizationSettings.SelectedLocale.Identifier.Code.ToLower().StartsWith("th");
        }
        return false;
    }

    private void RefreshImageModeHintText()
    {
        if (imageModeHintText == null) return;

        bool isThai = IsGameLanguageThai();
        imageModeHintText.text = isThai
            ? "[R] อ่านตัวอักษร   |   [E / ESC] ปิด"
            : "[R] Read Text   |   [E / ESC] Close";
    }

    private void RefreshLocalizedReaderText()
    {
        if (readerBodyText == null) return;

        readerBodyText.color = Color.white;
        bool isThai = IsGameLanguageThai();

        if (localizedTextContent != null && !localizedTextContent.IsEmpty)
        {
            readerBodyText.text = localizedTextContent.GetLocalizedString();
        }
        else if (isThai)
        {
            readerBodyText.text = !string.IsNullOrEmpty(thaiContentText) ? thaiContentText : englishContentText;
        }
        else
        {
            readerBodyText.text = !string.IsNullOrEmpty(englishContentText) ? englishContentText : thaiContentText;
        }

        if (readerHintText != null)
        {
            readerHintText.text = isThai
                ? "[R] ดูภาพต้นฉบับ   |   [E / ESC] ปิด"
                : "[R] View Image   |   [E / ESC] Close";
        }
    }

    public void CloseNewspaper()
    {
        if (activeNewspaper != this) return;

        IsReadingNewspaper = false;
        JustClosedThisFrame = true;
        activeNewspaper = null;
        isZoomed = false;
        isDragging = false;
        isTextOnlyMode = false;

        if (newspaperPanel != null) newspaperPanel.SetActive(false);
        if (textReaderPanel != null) textReaderPanel.SetActive(false);
        if (playerCrosshairUI != null) playerCrosshairUI.SetActive(true);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        OnCloseNewspaper?.Invoke();
    }

    private void ForceCloseImmediate()
    {
        IsReadingNewspaper = false;
        activeNewspaper = null;
        isZoomed = false;
        isDragging = false;
        isTextOnlyMode = false;
        if (newspaperPanel != null) newspaperPanel.SetActive(false);
        if (textReaderPanel != null) textReaderPanel.SetActive(false);
    }

    private void Update()
    {
        if (!IsReadingNewspaper)
        {
            if (isHighlighted && !JustClosedThisFrame && Input.GetKeyDown(textReadKey))
            {
                OpenTextReaderMode();
            }
            return;
        }

        if (activeNewspaper != this) return;

        if (Input.GetKeyDown(exitKey) || Input.GetKeyDown(interactKey))
        {
            CloseNewspaper();
            return;
        }

        if (Input.GetKeyDown(textReadKey))
        {
            ToggleTextReaderMode();
            return;
        }

        if (isTextOnlyMode) return;

        if (Input.GetMouseButtonDown(0))
        {
            mouseDownPos = Input.mousePosition;
            lastMousePos = Input.mousePosition;
            isDragging = false;
        }
        else if (Input.GetMouseButton(0))
        {
            if (isZoomed)
            {
                if (!isDragging && Vector2.Distance(Input.mousePosition, mouseDownPos) >= DragThresholdPixels)
                {
                    isDragging = true;
                }

                if (isDragging)
                {
                    ApplyMouseDragDelta((Vector2)Input.mousePosition - lastMousePos);
                }
            }
            lastMousePos = Input.mousePosition;
        }
        else if (Input.GetMouseButtonUp(0))
        {
            if (!isDragging)
            {
                isZoomed = !isZoomed;
                if (!isZoomed)
                {
                    targetAnchoredPos = Vector2.zero;
                }
            }
            isDragging = false;
        }

        if (isZoomed)
        {
            if (Input.GetMouseButtonDown(1))
            {
                lastMousePos = Input.mousePosition;
            }
            else if (Input.GetMouseButton(1))
            {
                ApplyMouseDragDelta((Vector2)Input.mousePosition - lastMousePos);
                lastMousePos = Input.mousePosition;
            }
        }

        float scroll = Input.mouseScrollDelta.y;
        if (isZoomed && Mathf.Abs(scroll) > 0.01f)
        {
            currentZoomPercent += scroll * scrollZoomStep;
            currentZoomPercent = Mathf.Clamp(currentZoomPercent, minZoomPercent, maxZoomPercent);
        }

        UpdateZoomAndPan();
    }

    private void ApplyMouseDragDelta(Vector2 screenDelta)
    {
        float scaleFactor = (parentCanvas != null && parentCanvas.scaleFactor > 0f) ? parentCanvas.scaleFactor : 1f;
        targetAnchoredPos += (screenDelta / scaleFactor) * dragPanSpeed;
    }

    private void LateUpdate()
    {
        if (JustClosedThisFrame)
        {
            JustClosedThisFrame = false;
        }
    }

    private void UpdateZoomAndPan()
    {
        if (imageRectTransform == null) return;

        float targetScaleValue = isZoomed ? (currentZoomPercent / 100f) : 1f;
        Vector3 targetScale = new Vector3(targetScaleValue, targetScaleValue, 1f);

        if (isZoomed)
        {
            Vector2 rectSize = imageRectTransform.rect.size;
            Vector2 scaledSize = rectSize * targetScaleValue;

            RectTransform parentRect = imageRectTransform.parent as RectTransform;
            Vector2 viewportSize = (parentRect != null) ? parentRect.rect.size : new Vector2(Screen.width, Screen.height);

            float maxPanX = Mathf.Max((scaledSize.x - viewportSize.x) * 0.5f + 40f, (scaledSize.x - rectSize.x) * 0.4f);
            float maxPanY = Mathf.Max((scaledSize.y - viewportSize.y) * 0.5f + 40f, (scaledSize.y - rectSize.y) * 0.4f);

            targetAnchoredPos.x = Mathf.Clamp(targetAnchoredPos.x, -maxPanX, maxPanX);
            targetAnchoredPos.y = Mathf.Clamp(targetAnchoredPos.y, -maxPanY, maxPanY);
        }
        else
        {
            targetAnchoredPos = Vector2.zero;
        }

        imageRectTransform.localScale = Vector3.Lerp(
            imageRectTransform.localScale,
            targetScale,
            Time.unscaledDeltaTime * zoomSmoothSpeed
        );

        imageRectTransform.anchoredPosition = Vector2.Lerp(
            imageRectTransform.anchoredPosition,
            targetAnchoredPos,
            Time.unscaledDeltaTime * zoomSmoothSpeed
        );
    }

    private void ApplyLocalizedSprite()
    {
        if (newspaperDisplayImage == null) return;

        if (localizedNewspaperSprite != null && !localizedNewspaperSprite.IsEmpty)
        {
            if (currentLoadHandle.IsValid())
            {
                UnityEngine.AddressableAssets.Addressables.Release(currentLoadHandle);
            }

            currentLoadHandle = localizedNewspaperSprite.LoadAssetAsync();
            currentLoadHandle.Completed += handle =>
            {
                if (handle.Status == AsyncOperationStatus.Succeeded && newspaperDisplayImage != null)
                {
                    newspaperDisplayImage.sprite = handle.Result;
                }
            };
            return;
        }

        if (IsGameLanguageThai() && thaiNewspaperSprite != null)
        {
            newspaperDisplayImage.sprite = thaiNewspaperSprite;
        }
        else if (englishNewspaperSprite != null)
        {
            newspaperDisplayImage.sprite = englishNewspaperSprite;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, interactDistance);
    }
}