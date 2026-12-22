using System.Collections;
using UnityEngine;

public class TerminalPCInteraction : MonoBehaviour
{
    public static bool IsInteractingWithTerminal { get; private set; } = false;

    [Header("?? Camera Zoom Settings")]
    [SerializeField] private Transform screenCameraTarget;
    [SerializeField] private float transitionSpeed = 5f;
    [SerializeField] private GameObject terminalCanvasUI;

    [Header("?? Player UI / Crosshair Settings")]
    [SerializeField] private GameObject playerCrosshairUI;

    [Header("?? Interaction Settings")]
    [SerializeField] private KeyCode interactKey = KeyCode.E;
    [SerializeField] private KeyCode exitKey = KeyCode.Escape;
    [SerializeField] private float interactDistance = 3f;
    [SerializeField] private Transform playerTransform;

    private Camera mainCam;
    private Transform originalCamParent;
    private Vector3 originalCamLocalPos;
    private Quaternion originalCamLocalRot;
    private bool isTransitioning = false;

    private void Start()
    {
        mainCam = Camera.main;
        if (terminalCanvasUI != null) terminalCanvasUI.SetActive(false);
    }

    private void Update()
    {
        if (isTransitioning) return;

        if (!IsInteractingWithTerminal && IsPlayerInRange() && Input.GetKeyDown(interactKey))
        {
            StartCoroutine(TransitionToTerminal(true));
        }
        else if (IsInteractingWithTerminal && Input.GetKeyDown(exitKey))
        {
            StartCoroutine(TransitionToTerminal(false));
        }
    }

    private bool IsPlayerInRange()
    {
        if (playerTransform == null && mainCam != null)
            playerTransform = mainCam.transform;
        if (playerTransform == null) return false;

        return Vector3.Distance(transform.position, playerTransform.position) <= interactDistance;
    }

    private IEnumerator TransitionToTerminal(bool entering)
    {
        isTransitioning = true;

        if (entering)
        {
            IsInteractingWithTerminal = true;

            originalCamParent = mainCam.transform.parent;
            originalCamLocalPos = mainCam.transform.localPosition;
            originalCamLocalRot = mainCam.transform.localRotation;

            mainCam.transform.SetParent(null);

            if (playerCrosshairUI != null) playerCrosshairUI.SetActive(false);

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = false; // ซ่อนเมาส์จริง ใช้เมาส์ของหน้าจอ 3D แทน
        }
        else
        {
            if (terminalCanvasUI != null) terminalCanvasUI.SetActive(false);
        }

        Vector3 startPos = mainCam.transform.position;
        Quaternion startRot = mainCam.transform.rotation;

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime * transitionSpeed;

            Vector3 targetPos = entering
                ? screenCameraTarget.position
                : (originalCamParent != null ? originalCamParent.TransformPoint(originalCamLocalPos) : startPos);

            Quaternion targetRot = entering
                ? screenCameraTarget.rotation
                : (originalCamParent != null ? originalCamParent.rotation * originalCamLocalRot : startRot);

            mainCam.transform.position = Vector3.Lerp(startPos, targetPos, t);
            mainCam.transform.rotation = Quaternion.Slerp(startRot, targetRot, t);
            yield return null;
        }

        if (entering)
        {
            mainCam.transform.position = screenCameraTarget.position;
            mainCam.transform.rotation = screenCameraTarget.rotation;
            if (terminalCanvasUI != null) terminalCanvasUI.SetActive(true);
        }
        else
        {
            mainCam.transform.SetParent(originalCamParent);
            mainCam.transform.localPosition = originalCamLocalPos;
            mainCam.transform.localRotation = originalCamLocalRot;

            if (playerCrosshairUI != null) playerCrosshairUI.SetActive(true);

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            IsInteractingWithTerminal = false;
        }

        isTransitioning = false;
    }

    private void OnDestroy()
    {
        // ป้องกันสถานะค้างเป็น true เวลากดวาร์ปเปลี่ยนซีนขณะยังเปิดคอมอยู่
        if (IsInteractingWithTerminal)
        {
            IsInteractingWithTerminal = false;
        }
    }
}