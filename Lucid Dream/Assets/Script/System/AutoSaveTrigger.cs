using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class AutoSaveTrigger : MonoBehaviour
{
    [Header("📍 Spawn Point (Optional)")]
    [Tooltip("ลากจุดเกิดย่อยมาใส่ (ถ้าปล่อยว่างจะใช้ตำแหน่งตรงจุดที่เหยียบเลย)")]
    [SerializeField] private Transform customSpawnPoint;

    [Header("⚙️ Trigger Settings")]
    [SerializeField] private string playerTag = "Player";
    [Tooltip("เซฟแค่ครั้งเดียวต่อการเดินผ่าน (แนะนำให้เปิดไว้ เพื่อไม่ให้เหยียบย้ำๆ แล้วเซฟรัว)")]
    [SerializeField] private bool saveOnce = true;

    [Header("🔊 Sound Effect (Optional)")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip saveSoundClip;

    private bool hasSaved = false;

    private void Awake()
    {
        GetComponent<BoxCollider>().isTrigger = true;
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hasSaved && saveOnce) return;

        if (other.CompareTag(playerTag) || other.transform.root.CompareTag(playerTag))
        {
            hasSaved = true;

            PlayerController3D_InputAction playerCtrl = other.GetComponentInParent<PlayerController3D_InputAction>();
            Transform targetPlayer = (playerCtrl != null) ? playerCtrl.transform : other.transform;

            Vector3 savePos = (customSpawnPoint != null) ? customSpawnPoint.position : targetPlayer.position;
            float saveRotY = (customSpawnPoint != null) ? customSpawnPoint.eulerAngles.y : targetPlayer.eulerAngles.y;

            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.SaveAtPosition(savePos, saveRotY);
            }

            if (SaveNotificationUI.Instance != null)
            {
                SaveNotificationUI.Instance.ShowSavingNotification();
            }

            if (audioSource != null && saveSoundClip != null)
            {
                audioSource.PlayOneShot(saveSoundClip);
            }

            if (saveOnce)
            {
                GetComponent<BoxCollider>().enabled = false;
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 pos = (customSpawnPoint != null) ? customSpawnPoint.position : transform.position;
        Vector3 forward = (customSpawnPoint != null) ? customSpawnPoint.forward : transform.forward;

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(pos, 0.35f);
        Gizmos.DrawRay(pos, forward * 1.5f);
    }
}