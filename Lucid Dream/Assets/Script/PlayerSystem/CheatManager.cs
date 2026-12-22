using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class CheatManager : MonoBehaviour
{
    [Header("General Settings 🛠️")]
    [Tooltip("เปิด/ปิดการใช้งานระบบสูตรโกงทั้งหมด")]
    [SerializeField] private bool enableCheatSystem = true;

    [Header("Player Reference")]
    [Tooltip("ใส่ PlayerController3D หากลากใส่เองไม่ได้ ระบบจะหาให้อัตโนมัติในฉาก")]
    [SerializeField] private PlayerController3D_InputAction playerController;

    [Header("1. Infinite Stamina Cheat ⚡")]
    [SerializeField] private bool isInfiniteStamina = false;
    [Tooltip("ปุ่มสำหรับกด สลับเปิด/ปิด สูตรสเตมิน่าไม่จำกัด (เช่น F1)")]
    [SerializeField] private KeyCode toggleStaminaKey = KeyCode.F1;

    [Serializable]
    public struct SceneWarpGroup
    {
        [Tooltip("ชื่อกลุ่ม/สถานที่ เช่น โรงเรียน, ออฟฟิศ (เอาไว้ดูง่ายๆ ใน Inspector)")]
        public string groupName;

        [Tooltip("ปุ่มที่ใช้กดเพื่อวาร์ปและสลับซีนในกลุ่มนี้ (เช่น F2, F3, F4)")]
        public KeyCode warpKey;

        [Tooltip("รายชื่อซีนย่อยทั้งหมดในกลุ่มนี้ กดปุ่มเดิมซ้ำจะวนไปยังซีนถัดไป")]
        public string[] sceneNames;
    }

    [Header("2. Scene Warp Cheat (Subset Cycling) 🌀")]
    [Tooltip("กด + เพิ่มกลุ่มสถานที่ และใส่รายชื่อซีนย่อยใน sceneNames เพื่อกดปุ่มเดิมวนสลับซีนได้")]
    [SerializeField]
    private SceneWarpGroup[] sceneWarps = new SceneWarpGroup[]
    {
        new SceneWarpGroup
        {
            groupName = "School",
            warpKey = KeyCode.F2,
            sceneNames = new string[] { "School_01", "School_02" }
        },
        new SceneWarpGroup
        {
            groupName = "Office",
            warpKey = KeyCode.F3,
            sceneNames = new string[] { "Office_01", "Office_02", "Office_03" }
        }
    };

    void Awake()
    {
        if (playerController == null)
        {
            playerController = FindFirstObjectByType<PlayerController3D_InputAction>();
        }
    }

    void Update()
    {
        if (!enableCheatSystem) return;

        // ---------------------------------------------
        // 1. ระบบโกงสเตมิน่า (Toggle กดเปิด/ปิด)
        // ---------------------------------------------
        if (Input.GetKeyDown(toggleStaminaKey))
        {
            isInfiniteStamina = !isInfiniteStamina;
            Debug.Log($"<color=cyan><b>[Cheat] Infinite Stamina: {(isInfiniteStamina ? "ON 🟢" : "OFF 🔴")}</b></color>");
        }

        if (isInfiniteStamina)
        {
            if (playerController == null)
            {
                playerController = FindFirstObjectByType<PlayerController3D_InputAction>();
            }

            if (playerController != null)
            {
                playerController.RefillStaminaToMax();
            }
        }

        // ---------------------------------------------
        // 2. ระบบโกงย้ายฉากแบบสับเซท (กดซ้ำวนซีนถัดไป)
        // ---------------------------------------------
        if (sceneWarps != null && sceneWarps.Length > 0)
        {
            foreach (var group in sceneWarps)
            {
                if (group.warpKey != KeyCode.None && Input.GetKeyDown(group.warpKey))
                {
                    WarpToNextSceneInGroup(group);
                    break;
                }
            }
        }
    }

    private void WarpToNextSceneInGroup(SceneWarpGroup group)
    {
        if (group.sceneNames == null || group.sceneNames.Length == 0) return;

        string activeSceneName = SceneManager.GetActiveScene().name;
        int currentIndex = Array.IndexOf(group.sceneNames, activeSceneName);

        // ถ้าอยู่ซีนในกลุ่มนี้อยู่แล้ว ให้ขยับไปซีนถัดไป (วนกลับไป 0 เมื่อถึงตัวสุดท้าย)
        // ถ้าไม่ได้อยู่ในกลุ่มนี้ ให้ไปซีนแรก (Index 0)
        int nextIndex = (currentIndex >= 0) ? (currentIndex + 1) % group.sceneNames.Length : 0;
        string targetScene = group.sceneNames[nextIndex];

        if (!string.IsNullOrEmpty(targetScene))
        {
            Debug.Log($"<color=green><b>[Cheat] Warping [{group.groupName}] ({nextIndex + 1}/{group.sceneNames.Length}) -> {targetScene}</b></color>");
            SceneManager.LoadScene(targetScene);
        }
    }
}