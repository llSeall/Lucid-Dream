using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.IO;
using UnityEngine.SceneManagement;
using UnityEngine.Localization.Settings;

[System.Serializable]
public class GameData
{
    public int currentDay = 0;
    public GameState currentState = GameState.Nighttime;
    public float currentStress = 0f;
    public string mapSeed = "";
    public string selectedLanguage = "th";
    public bool hasReadTodayNote = false;
    public List<string> collectedItems = new List<string>();

    // ✨ เพิ่มบรรทัดนี้เพื่อเก็บรหัสห้องออฟฟิศ Day 3 ที่ผู้เล่นปลดล็อกแล้ว
    public List<string> unlockedOfficeCodes = new List<string>();
    // ✨ จำตำแหน่งจุดเซฟล่าสุด (ทำงานเฉพาะตอนเหยียบ AutoSaveTrigger)
    public bool hasCheckpoint = false;
    public string checkpointSceneName = "";
    public Vector3 checkpointPosition = Vector3.zero;
    public float checkpointRotationY = 0f;
}

public class SaveManager : MonoBehaviour
{
    public static SaveManager Instance { get; private set; }

    [Header("💾 Multi-Slot Config")]
    [Range(1, 3)] public int currentSlot = 1;
    public string saveFileNamePrefix = "Nightmare_Slot_";

    [Header("Current RAM Data")]
    public GameData gameData = new GameData();

    public string GetSaveFilePath(int slot) => Path.Combine(Application.persistentDataPath, $"{saveFileNamePrefix}{slot}.json");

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
        }
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Start()
    {
        string savedLanguage = PlayerPrefs.GetString("SelectedLanguageCode", "");
        if (!string.IsNullOrEmpty(savedLanguage))
        {
            SetLanguageByCode(savedLanguage);
        }
    }

    private void Update()
    {
        // 🧪 ปุ่ม Debug F10: บังคับเซฟสล็อตปัจจุบันให้กลายเป็น Day 2 (จบ Demo) เพื่อทดสอบ
        if (Input.GetKeyDown(KeyCode.F10))
        {
            Debug.Log($"<color=yellow><b>[DEBUG F10] บังคับเปลี่ยนสล็อต {currentSlot} เป็นจบ Demo (Day 2)!</b></color>");
            SetSlotAsDemoCleared(currentSlot);
        }
    }

    /// <summary>
    /// ✨ ฟังก์ชัน Debug F10 สำหรับตั้งค่าเซฟให้จบ Demo สดๆ ร้อนๆ
    /// </summary>
    public void SetSlotAsDemoCleared(int slot)
    {
        currentSlot = slot;

        gameData.currentDay = 2;
        gameData.currentState = GameState.Nighttime;
        ClearCheckpointData();

        if (TimeManager.Instance != null)
        {
            TimeManager.Instance.currentDay = 2;
            TimeManager.Instance.currentState = GameState.Nighttime;
        }

        string json = JsonUtility.ToJson(gameData, true);
        File.WriteAllText(GetSaveFilePath(currentSlot), json);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.LoadSceneForState(GameState.Nighttime);
        }
    }
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "MainMenuScene")
        {
            if (ScreenFader.Instance != null) ScreenFader.Instance.FadeToClear(0.4f);
            return;
        }

        // ✨ โหลดข้อมูลล่าสุดจากไฟล์เซฟของสล็อตปัจจุบันเสมอ (ป้องกันข้อมูลใน RAM หายตอนรีโหลดซีน)
        string path = GetSaveFilePath(currentSlot);
        if (File.Exists(path))
        {
            string json = File.ReadAllText(path);
            gameData = JsonUtility.FromJson<GameData>(json);
        }

        NotifyAllManagersToSync();

        Debug.Log($"<color=yellow><b>[SaveManager DEBUG] โหลดซีน: {scene.name} | hasCheckpoint: {gameData.hasCheckpoint} | savedScene: '{gameData.checkpointSceneName}' | pos: {gameData.checkpointPosition}</b></color>");

        if (gameData.hasCheckpoint && gameData.checkpointSceneName == scene.name)
        {
            StartCoroutine(TeleportToCheckpointRoutine());
        }
        else
        {
            if (PlayerWakeUpEffect.Instance != null)
            {
                PlayerWakeUpEffect.Instance.PlayWakeUpAnimation();
            }

            if (ScreenFader.Instance != null)
            {
                ScreenFader.Instance.HideLoadingScreen(0.45f, 0.5f);
            }
        }
    }

    private IEnumerator TeleportToCheckpointRoutine()
    {
        // รอ 2 เฟรมฟิสิกส์ให้ทุกสคริปต์ในฉาก (รวมถึง Player และ LevelGenerator) ทำงานเสร็จสมบูรณ์
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();

        PlayerController3D_InputAction playerCtrl = PlayerController3D_InputAction.Instance != null
            ? PlayerController3D_InputAction.Instance
            : FindAnyObjectByType<PlayerController3D_InputAction>();

        if (playerCtrl != null)
        {
            playerCtrl.TeleportToCheckpoint(gameData.checkpointPosition, gameData.checkpointRotationY);
            Debug.Log($"<color=green><b>[SaveManager] 📍 วาร์ปสำเร็จ! ตัวละครอยู่ที่: {playerCtrl.transform.position} (เป้าหมาย: {gameData.checkpointPosition})</b></color>");
        }
        else
        {
            Debug.LogError("🚨 [SaveManager] หา PlayerController3D_InputAction ไม่เจอในฉาก!");
        }

        if (ScreenFader.Instance != null)
        {
            ScreenFader.Instance.HideLoadingScreen(0.45f, 0.5f);
        }
    }

    /// <summary>
    /// ✨ บันทึกพิกัดตอนเหยียบเซฟ แล้วเซฟเกมตามปกติ
    /// </summary>
    public void SaveAtPosition(Vector3 pos, float rotY)
    {
        gameData.hasCheckpoint = true;
        gameData.checkpointSceneName = SceneManager.GetActiveScene().name;
        gameData.checkpointPosition = pos;
        gameData.checkpointRotationY = rotY;

        SaveGame();
    }

    /// <summary>
    /// ล้างข้อมูลจุดเช็กพอยต์ (ควรเรียกเมื่อจบความฝันตื่นขึ้นเช้าวันใหม่)
    /// </summary>
    public void ClearCheckpointData()
    {
        gameData.hasCheckpoint = false;
        gameData.checkpointSceneName = "";
        gameData.checkpointPosition = Vector3.zero;
        gameData.checkpointRotationY = 0f;
    }

    /// <summary>
    /// ✨ ฟังก์ชันเตรียมข้อมูลสำหรับเริ่มเกมใหม่ (ล้างข้อมูลทั้งในเซฟและ RAM Manager ต่างๆ)
    /// </summary>
    public void PrepareNewGame(int slot)
    {
        currentSlot = slot;

        ClearSave(slot);

        if (TimeManager.Instance != null)
        {
            TimeManager.Instance.currentDay = 0;
            TimeManager.Instance.currentState = GameState.Nighttime;
        }

        if (ComputerUIManager.Instance != null)
        {
            ComputerUIManager.Instance.hasReadTodayNote = false;
        }

        if (StressManager.Instance != null)
        {
            gameData.currentStress = 0f;
        }

        gameData = new GameData();
        gameData.currentDay = 0;
        gameData.currentState = GameState.Nighttime;

        string json = JsonUtility.ToJson(gameData, true);
        File.WriteAllText(GetSaveFilePath(currentSlot), json);

        Debug.Log($"<color=green><b>[SaveManager] เตรียมข้อมูล New Game สล็อต {slot} เรียบร้อย! เริ่มต้นที่ Day 0</b></color>");
    }

    public void SaveGame()
    {
        try
        {
            if (TimeManager.Instance != null)
            {
                gameData.currentDay = TimeManager.Instance.currentDay;
                gameData.currentState = TimeManager.Instance.currentState;
            }

            if (StressManager.Instance != null)
            {
                gameData.currentStress = StressManager.Instance.CurrentStress;
            }

            if (InventoryManager.Instance != null) InventoryManager.Instance.PackageDataForSave(ref gameData);
            if (LevelGenerator.Instance != null) gameData.mapSeed = LevelGenerator.Instance.GetMapSeed();
            if (ComputerUIManager.Instance != null)
            {
                gameData.hasReadTodayNote = ComputerUIManager.Instance.hasReadTodayNote;
            }
            if (LocalizationSettings.SelectedLocale != null)
            {
                string langCode = LocalizationSettings.SelectedLocale.Identifier.Code;
                gameData.selectedLanguage = langCode;
                PlayerPrefs.SetString("SelectedLanguageCode", langCode);
                PlayerPrefs.Save();
            }

            string json = JsonUtility.ToJson(gameData, true);
            File.WriteAllText(GetSaveFilePath(currentSlot), json);

            Debug.Log($"<color=green><b>[Slot {currentSlot}] บันทึกสำเร็จ! ภาษา: {gameData.selectedLanguage} | วันที่/คืนที่ {gameData.currentDay}</b></color>");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"บันทึกเซฟล้มเหลว: {e.Message}");
        }
    }

    public void LoadGame(int slot)
    {
        currentSlot = slot;
        string path = GetSaveFilePath(slot);

        if (ScreenFader.Instance != null)
        {
            ScreenFader.Instance.ShowLoadingScreen();
        }

        if (!File.Exists(path))
        {
            PrepareNewGame(slot);
            if (GameManager.Instance != null)
                GameManager.Instance.LoadSceneForState(GameState.Nighttime);
            return;
        }

        try
        {
            string json = File.ReadAllText(path);
            gameData = JsonUtility.FromJson<GameData>(json);

            if (!string.IsNullOrEmpty(gameData.selectedLanguage))
            {
                SetLanguageByCode(gameData.selectedLanguage);
            }

            // ✨ กรณี 1: มีจุดเช็กพอยต์ที่เหยียบเซฟไว้ -> โหลดซีนนั้นโดยตรงและวาร์ปไปเกิดตรงจุดที่เหยียบ
            if (gameData.hasCheckpoint && !string.IsNullOrEmpty(gameData.checkpointSceneName))
            {
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.currentState = gameData.currentState;
                    GameManager.Instance.wasCaughtByGhost = false;
                }
                SceneManager.LoadScene(gameData.checkpointSceneName);
                return;
            }

            // กรณี 2: ซีนปกติที่ไม่ได้มีจุดเช็กพอยต์ -> โหลดซีนตามระบบเดิม 100%
            GameState targetState = gameData.currentState;
            if (targetState == GameState.Nighttime && gameData.currentDay > 0)
            {
                targetState = GameState.Daytime;
                gameData.currentState = GameState.Daytime;
            }

            if (GameManager.Instance != null)
                GameManager.Instance.LoadSceneForState(targetState);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"โหลดเซฟล้มเหลว: {e.Message}");
            if (ScreenFader.Instance != null) ScreenFader.Instance.FadeToClear(0.3f);
            ResetData();
        }
    }

    public void ClearSave(int slot)
    {
        string path = GetSaveFilePath(slot);
        if (File.Exists(path))
        {
            File.Delete(path);
            Debug.Log($"<color=red><b>ลบข้อมูลเซฟใน สล็อต {slot} เรียบร้อยแล้ว</b></color>");
        }
        ResetData();
    }

    public void ResetData()
    {
        gameData = new GameData();
    }

    private void NotifyAllManagersToSync()
    {
        if (TimeManager.Instance != null) TimeManager.Instance.SyncWithSaveManager();
        if (StressManager.Instance != null) StressManager.Instance.SyncWithSaveManager();
        if (InventoryManager.Instance != null) InventoryManager.Instance.SyncFromSaveManager();
        if (LevelGenerator.Instance != null) LevelGenerator.Instance.GenerateMapFromSave(gameData.mapSeed);
        if (ComputerUIManager.Instance != null)
        {
            ComputerUIManager.Instance.SyncWithSaveManager();
        }
    }

    public void SetLanguageByCode(string langCode)
    {
        var locales = LocalizationSettings.AvailableLocales.Locales;
        foreach (var locale in locales)
        {
            if (locale.Identifier.Code == langCode)
            {
                LocalizationSettings.SelectedLocale = locale;
                PlayerPrefs.SetString("SelectedLanguageCode", langCode);
                PlayerPrefs.Save();
                break;
            }
        }
    }
}