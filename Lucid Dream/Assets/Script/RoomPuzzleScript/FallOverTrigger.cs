using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class FallOverTrigger : MonoBehaviour
{
    public enum FallDirectionMode
    {
        TowardPlayer,       // พุ่งล้มเข้าหาตัวผู้เล่นอัตโนมัติ
        TriggerForward      // ล้มไปตามทิศทางแกน Z (ลูกศรสีน้ำเงิน) ของกล่อง Trigger
    }

    [System.Serializable]
    public class FallingProp
    {
        [Tooltip("ลากสิ่งของ (เช่น ชั้นวาง, เก้าอี้, กล่อง) มาใส่")]
        public Rigidbody targetRigidbody;

        [Tooltip("หน่วงเวลาก่อนชิ้นนี้จะล้ม (วินาที) เผื่ออยากให้ล้มไล่เลี่ยกันหลายชิ้น")]
        public float delay = 0f;

        [Tooltip("แรงผลักให้ล้ม")]
        public float pushForce = 4f;

        [Tooltip("แรงหมุนเหวี่ยงให้หน้าคว่ำ/ล้มฟาดพื้นเร็วขึ้น")]
        public float torqueForce = 3f;

        [Tooltip("จุดออกแรงผลัก (ยิ่งสูงยิ่งล้มคว่ำง่าย แนะนำ 0.5 - 1.2)")]
        public float pushHeightOffset = 0.8f;
    }

    [Header("🎯 สิ่งของที่จะให้ล้ม (ใส่ได้หลายชิ้น)")]
    [SerializeField] private List<FallingProp> fallingProps = new List<FallingProp>();

    [Header("🧭 ทิศทางการล้ม")]
    [SerializeField] private FallDirectionMode directionMode = FallDirectionMode.TowardPlayer;
    [SerializeField] private string playerTag = "Player";

    [Header("🔊 เสียงประกอบ (Optional)")]
    [SerializeField] private AudioSource audioSource;
    [Tooltip("เสียงตอนเริ่มล้ม/เสียงไม้ลั่น")]
    [SerializeField] private AudioClip startFallClip;
    [Tooltip("เสียงตกกระแทกพื้น (จะเล่นตอนของล้มลงไปโดนพื้น)")]
    [SerializeField] private AudioClip impactClip;
    [Range(0f, 1f)][SerializeField] private float impactVolume = 0.9f;

    [Header("🎥 กล้องสั่นตกใจเล็กน้อย (Optional)")]
    [SerializeField] private bool enableStartleShake = true;
    [SerializeField] private float shakeDuration = 0.25f;
    [SerializeField] private float shakeIntensity = 0.03f;

    private bool hasTriggered = false;

    private void Awake()
    {
        GetComponent<BoxCollider>().isTrigger = true;

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        // แช่แข็งสิ่งของทั้งหมดไว้ก่อน จะได้ไม่ล้มหรือไหลก่อนผู้เล่นเดินมาถึง
        foreach (var prop in fallingProps)
        {
            if (prop != null && prop.targetRigidbody != null)
            {
                prop.targetRigidbody.isKinematic = true;
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hasTriggered) return;

        if (other.CompareTag(playerTag) || other.transform.root.CompareTag(playerTag))
        {
            hasTriggered = true;

            if (audioSource != null && startFallClip != null)
            {
                audioSource.PlayOneShot(startFallClip);
            }

            Transform playerTransform = other.transform.root;

            foreach (var prop in fallingProps)
            {
                if (prop != null && prop.targetRigidbody != null)
                {
                    StartCoroutine(MakePropFallRoutine(prop, playerTransform));
                }
            }

            if (enableStartleShake)
            {
                StartCoroutine(StartleCameraShakeRoutine());
            }

            // ปิด Collider ทริกเกอร์กันทำงานซ้ำ
            GetComponent<BoxCollider>().enabled = false;
        }
    }

    private IEnumerator MakePropFallRoutine(FallingProp prop, Transform player)
    {
        if (prop.delay > 0f)
        {
            yield return new WaitForSeconds(prop.delay);
        }

        Rigidbody rb = prop.targetRigidbody;
        if (rb == null) yield break;

        // 1. ปลดล็อกฟิสิกส์ให้แรงโน้มถ่วงทำงาน
        rb.isKinematic = false;
        rb.WakeUp();

        // 2. คำนวณทิศทางการล้ม (แนวราบ)
        Vector3 fallDir;
        if (directionMode == FallDirectionMode.TowardPlayer && player != null)
        {
            fallDir = (player.position - rb.position);
            fallDir.y = 0f;
            if (fallDir.sqrMagnitude < 0.001f) fallDir = transform.forward;
            fallDir.Normalize();
        }
        else
        {
            fallDir = transform.forward;
            fallDir.y = 0f;
            fallDir.Normalize();
        }

        // 3. ออกแรงผลักที่ส่วนบนของวัตถุ เพื่อให้เสียหลักล้มฟาดลงมาเหมือนโดนผลักจากด้านบน
        Vector3 forcePosition = rb.worldCenterOfMass + Vector3.up * prop.pushHeightOffset;
        rb.AddForceAtPosition(fallDir * prop.pushForce, forcePosition, ForceMode.Impulse);

        // 4. เพิ่มแรงหมุนคว่ำ (Torque) ให้จังหวะล้มดูหนักและเร็วขึ้น
        Vector3 torqueAxis = Vector3.Cross(Vector3.up, fallDir);
        rb.AddTorque(torqueAxis * prop.torqueForce, ForceMode.Impulse);

        // 5. แปะตัวตรวจจับเสียงกระแทกพื้นให้อัตโนมัติ (เล่นเสียงดังโครมตอนฟาดพื้น)
        if (impactClip != null)
        {
            PropImpactSound impactHandler = rb.gameObject.AddComponent<PropImpactSound>();
            impactHandler.Setup(impactClip, impactVolume);
        }
    }

    private IEnumerator StartleCameraShakeRoutine()
    {
        PlayerController3D_InputAction player = PlayerController3D_InputAction.Instance;
        if (player == null) yield break;

        float timer = 0f;
        while (timer < shakeDuration)
        {
            timer += Time.deltaTime;
            float decay = 1f - (timer / shakeDuration);
            Vector3 offset = Random.insideUnitSphere * (shakeIntensity * decay);
            offset.z = 0f;
            player.SetExternalCameraEffects(0f, offset, Vector3.zero);
            yield return null;
        }

        player.ClearExternalCameraEffects();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        if (directionMode == FallDirectionMode.TriggerForward)
        {
            Gizmos.DrawRay(transform.position, transform.forward * 2f);
        }

        if (fallingProps != null)
        {
            foreach (var prop in fallingProps)
            {
                if (prop != null && prop.targetRigidbody != null)
                {
                    Gizmos.DrawLine(transform.position, prop.targetRigidbody.position);
                    Gizmos.DrawWireSphere(prop.targetRigidbody.position, 0.3f);
                }
            }
        }
    }

    /// <summary>
    /// ตัวช่วยเล่นเสียงดังโครมทันทีที่วัตถุหล่นกระแทกพื้นหรือกำแพง
    /// </summary>
    private class PropImpactSound : MonoBehaviour
    {
        private AudioClip clip;
        private float volume;
        private bool hasPlayed = false;

        public void Setup(AudioClip impactClip, float vol)
        {
            clip = impactClip;
            volume = vol;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (hasPlayed || clip == null) return;

            // เล่นเสียงเมื่อชนแรงพอสมควร (กันเสียงดังตั้งแต่ตอนเพิ่งขยับออกจากพื้น)
            if (collision.relativeVelocity.magnitude > 1.5f)
            {
                hasPlayed = true;
                AudioSource.PlayClipAtPoint(clip, transform.position, volume);
                Destroy(this);
            }
        }
    }
}