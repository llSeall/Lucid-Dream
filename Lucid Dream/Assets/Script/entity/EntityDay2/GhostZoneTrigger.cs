using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class GhostZoneTrigger : MonoBehaviour
{
    [Header("🎯 Target Ghost AIs (ใส่ผีได้หลายตัว)")]
    [Tooltip("ลากผี ZoneGhostAI ทั้งหมดที่ควบคุมพื้นที่นี้มาใส่ (ถ้าเว้นว่างระบบจะค้นหาผีที่เป็นลูกของโซนนี้ให้อัตโนมัติ)")]
    [SerializeField] private List<ZoneGhostAI> targetGhosts = new List<ZoneGhostAI>();

    [Header("🏷️ Player Tag")]
    [SerializeField] private string playerTag = "Player";

    private void Start()
    {
        // บังคับให้ Collider ของโซนเป็น Trigger
        GetComponent<Collider>().isTrigger = true;

        // หากยังไม่ได้ลากผีใส่ใน Inspector ให้ดึง ZoneGhostAI ที่เป็นลูกทั้งหมดมาใส่อัตโนมัติ
        if (targetGhosts == null || targetGhosts.Count == 0)
        {
            targetGhosts = new List<ZoneGhostAI>(GetComponentsInChildren<ZoneGhostAI>(true));
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(playerTag) || other.transform.root.CompareTag(playerTag))
        {
            SetAllGhostsInZone(true);
            Debug.Log($"👻 [GhostZoneTrigger] ผู้เล่นเข้าโซน: {gameObject.name} (เปิดใช้งานผี {targetGhosts.Count} ตัว)");
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag(playerTag) || other.transform.root.CompareTag(playerTag))
        {
            SetAllGhostsInZone(false);
            Debug.Log($"👻 [GhostZoneTrigger] ผู้เล่นออกจากโซน: {gameObject.name} (หยุดผี {targetGhosts.Count} ตัว)");
        }
    }

    private void SetAllGhostsInZone(bool inZone)
    {
        if (targetGhosts == null) return;

        foreach (ZoneGhostAI ghost in targetGhosts)
        {
            if (ghost != null)
            {
                ghost.SetPlayerInZone(inZone);
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        // วาดเส้นสีม่วงเชื่อมจากโซนไปยังผีทุกตัวที่ผูกไว้ เพื่อเช็กในหน้า Scene ได้ง่าย
        if (targetGhosts == null) return;

        Gizmos.color = Color.magenta;
        foreach (ZoneGhostAI ghost in targetGhosts)
        {
            if (ghost != null)
            {
                Gizmos.DrawLine(transform.position, ghost.transform.position);
                Gizmos.DrawWireSphere(ghost.transform.position, 0.4f);
            }
        }
    }
}   