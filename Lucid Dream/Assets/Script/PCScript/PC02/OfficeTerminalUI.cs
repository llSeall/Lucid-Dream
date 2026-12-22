using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

[System.Serializable]
public class OfficeSceneCode
{
    [Tooltip("รหัสที่ผู้เล่นต้องพิมพ์ เช่น 404, 1998, BEDROOM")]
    public string roomCode;

    [Tooltip("ชื่อที่แสดงบนปุ่มลัดเมื่อปลดล็อกแล้ว เช่น Parking Garage / Office Floor 2")]
    public string displayRoomName;

    [Tooltip("ชื่อ Scene ที่จะวาร์ปไป (ต้องตรงกับชื่อไฟล์ใน Build Settings)")]
    public string targetSceneName;

    [Tooltip("ติ๊กถูก: ถ้าเป็นรหัส 'ห้องนอน' เพื่อใช้ตื่นออกจากความฝัน (จบด่าน Day 3)")]
    public bool isExitDreamCode = false;
}

public class OfficeTerminalUI : MonoBehaviour
{
    [Header("?? Terminal UI References")]
    [SerializeField] private TMP_InputField codeInputField;
    [SerializeField] private TMP_Text feedbackText;
    [SerializeField] private Transform unlockedButtonsContainer;
    [SerializeField] private Button unlockedButtonPrefab;

    [Header("?? Room Code Database (4 ห้อง + รหัสห้องนอน)")]
    [SerializeField] private List<OfficeSceneCode> officeRooms = new List<OfficeSceneCode>();

    [Header("?? Sound Effects")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip successClip;
    [SerializeField] private AudioClip errorClip;

    private void OnEnable()
    {
        RefreshUnlockedButtons();

        if (feedbackText != null) feedbackText.text = "ENTER ACCESS CODE...";

        if (codeInputField != null)
        {
            codeInputField.text = "";
            codeInputField.ActivateInputField();
        }
    }

    private void Update()
    {
        if (!gameObject.activeInHierarchy) return;

        // ?? Debug: กด + (ได้ทั้ง Numpad และแถวบน) เพื่อปลดล็อกรหัสทั้งหมด
        if (Input.GetKeyDown(KeyCode.KeypadPlus) || Input.GetKeyDown(KeyCode.Plus) || Input.GetKeyDown(KeyCode.Equals))
        {
            Debug.Log("[OfficeTerminalUI] กดปุ่ม + แล้ว!");
            DebugUnlockAllRooms();
            return;
        }

        // ?? Debug: กด - (ได้ทั้ง Numpad และแถวบน) เพื่อล็อกกลับทั้งหมด
        if (Input.GetKeyDown(KeyCode.KeypadMinus) || Input.GetKeyDown(KeyCode.Minus))
        {
            Debug.Log("[OfficeTerminalUI] กดปุ่ม - แล้ว!");
            DebugLockAllRooms();
            return;
        }

        // กด Enter เพื่อยืนยันรหัส (เช็กเฉพาะตอนเปิดคอมอยู่)
        if (TerminalPCInteraction.IsInteractingWithTerminal &&
            (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
        {
            OnSubmitCode();
        }
    }

    private void DebugUnlockAllRooms()
    {
        if (SaveManager.Instance == null || SaveManager.Instance.gameData == null)
        {
            Debug.LogWarning("[OfficeTerminalUI] ไม่พบ SaveManager.Instance หรือ gameData ในฉาก!");
            return;
        }

        if (officeRooms == null || officeRooms.Count == 0)
        {
            Debug.LogWarning("[OfficeTerminalUI] ลิสต์ officeRooms ว่างอยู่ ยังไม่ได้เพิ่มห้องใน Inspector!");
            return;
        }

        foreach (var room in officeRooms)
        {
            string normalized = room.roomCode.Trim().ToUpper();
            if (!string.IsNullOrEmpty(normalized) && !SaveManager.Instance.gameData.unlockedOfficeCodes.Contains(normalized))
            {
                SaveManager.Instance.gameData.unlockedOfficeCodes.Add(normalized);
            }
        }

        SaveManager.Instance.SaveGame();
        RefreshUnlockedButtons();

        if (feedbackText != null) feedbackText.text = "<color=#4DFF88>[DEBUG] ALL SECTORS UNLOCKED</color>";
        if (audioSource != null && successClip != null) audioSource.PlayOneShot(successClip);
    }

    private void DebugLockAllRooms()
    {
        if (SaveManager.Instance == null || SaveManager.Instance.gameData == null)
        {
            Debug.LogWarning("[OfficeTerminalUI] ไม่พบ SaveManager.Instance หรือ gameData ในฉาก!");
            return;
        }

        SaveManager.Instance.gameData.unlockedOfficeCodes.Clear();
        SaveManager.Instance.SaveGame();
        RefreshUnlockedButtons();

        if (feedbackText != null) feedbackText.text = "<color=#FFD24D>[DEBUG] ALL SECTORS LOCKED</color>";
        if (audioSource != null && errorClip != null) audioSource.PlayOneShot(errorClip);
    }

    public void OnSubmitCode()
    {
        if (codeInputField == null) return;

        string typedCode = codeInputField.text.Trim().ToUpper();
        if (string.IsNullOrEmpty(typedCode)) return;

        OfficeSceneCode matchedRoom = officeRooms.Find(r => r.roomCode.Trim().ToUpper() == typedCode);

        if (matchedRoom == null)
        {
            if (feedbackText != null) feedbackText.text = "<color=#FF4D4D>ACCESS DENIED: INVALID CODE</color>";
            if (audioSource != null && errorClip != null) audioSource.PlayOneShot(errorClip);
            codeInputField.ActivateInputField();
            return;
        }

        if (audioSource != null && successClip != null) audioSource.PlayOneShot(successClip);

        SaveUnlockedCode(matchedRoom.roomCode.Trim().ToUpper());

        if (matchedRoom.isExitDreamCode)
        {
            if (feedbackText != null) feedbackText.text = "<color=#4DFF88>WAKING UP...</color>";
            WarpOrClearDream(matchedRoom);
            return;
        }

        if (feedbackText != null) feedbackText.text = $"<color=#4DFF88>CONNECTING TO: {matchedRoom.displayRoomName}...</color>";
        WarpOrClearDream(matchedRoom);
    }

    private void SaveUnlockedCode(string normalizedCode)
    {
        if (SaveManager.Instance == null || SaveManager.Instance.gameData == null) return;

        if (!SaveManager.Instance.gameData.unlockedOfficeCodes.Contains(normalizedCode))
        {
            SaveManager.Instance.gameData.unlockedOfficeCodes.Add(normalizedCode);
            SaveManager.Instance.SaveGame();
        }
    }

    public void RefreshUnlockedButtons()
    {
        if (unlockedButtonsContainer == null || unlockedButtonPrefab == null) return;

        foreach (Transform child in unlockedButtonsContainer)
        {
            Destroy(child.gameObject);
        }

        if (SaveManager.Instance == null || SaveManager.Instance.gameData == null) return;

        List<string> savedCodes = SaveManager.Instance.gameData.unlockedOfficeCodes;

        foreach (string code in savedCodes)
        {
            OfficeSceneCode room = officeRooms.Find(r => r.roomCode.Trim().ToUpper() == code.Trim().ToUpper());
            if (room == null) continue;

            Button btn = Instantiate(unlockedButtonPrefab, unlockedButtonsContainer);
            TMP_Text btnText = btn.GetComponentInChildren<TMP_Text>();
            if (btnText != null)
            {
                btnText.text = $"[{room.roomCode}] {room.displayRoomName}";
            }

            OfficeSceneCode targetRoom = room;
            btn.onClick.AddListener(() => WarpOrClearDream(targetRoom));
        }
    }

    private void WarpOrClearDream(OfficeSceneCode room)
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (ScreenFader.Instance != null)
        {
            ScreenFader.Instance.ShowLoadingScreen();
        }

        if (room.isExitDreamCode)
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnDreamCleared();
            }
            return;
        }

        if (SceneManager.GetActiveScene().name == room.targetSceneName)
        {
            if (feedbackText != null) feedbackText.text = "<color=#FFD24D>ALREADY IN THIS SECTOR</color>";
            if (ScreenFader.Instance != null) ScreenFader.Instance.FadeToClear(0.3f);
            return;
        }

        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.ClearCheckpointData();
        }

        SceneManager.LoadScene(room.targetSceneName);
    }
}