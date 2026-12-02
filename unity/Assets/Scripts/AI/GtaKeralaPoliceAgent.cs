using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
public class GtaKeralaPoliceAgent : MonoBehaviour
{
    [SerializeField, Min(1f)] float pursuitSpeed = 12f;
    [SerializeField, Min(0.1f)] float acceleration = 7f;
    [SerializeField, Min(0.1f)] float turnRate = 2.8f;
    [SerializeField, Min(2f)] float stopDistance = 5.5f;

    Rigidbody body;
    Transform target;
    Renderer blueLight;
    Renderer redLight;
    AudioSource sirenAudio;
    static AudioClip sharedSirenClip;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.constraints |= RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        Transform blue = transform.Find("Blue Emergency Light");
        Transform red = transform.Find("Red Emergency Light");
        blueLight = blue ? blue.GetComponent<Renderer>() : null;
        redLight = red ? red.GetComponent<Renderer>() : null;
        SetupSirenAudio();
    }

    public void Initialize(Transform chaseTarget)
    {
        target = chaseTarget;
    }

    public void SetTarget(Transform chaseTarget)
    {
        target = chaseTarget;
    }


    void SetupSirenAudio()
    {
        if (!sharedSirenClip)
        {
            const int sampleRate = 22050;
            float[] samples = new float[sampleRate];
            for (int i = 0; i < samples.Length; i++)
            {
                float time = i / (float)sampleRate;
                float frequency = Mathf.Repeat(time, 0.8f) < 0.4f ? 660f : 880f;
                samples[i] = Mathf.Sin(time * Mathf.PI * 2f * frequency) * 0.22f;
            }
            sharedSirenClip = AudioClip.Create("Malavara Police Siren", samples.Length, 1, sampleRate, true);
            sharedSirenClip.SetData(samples, 0);
        }

        sirenAudio = gameObject.AddComponent<AudioSource>();
        sirenAudio.clip = sharedSirenClip;
        sirenAudio.loop = true;
        sirenAudio.playOnAwake = false;
        sirenAudio.spatialBlend = 1f;
        sirenAudio.minDistance = 8f;
        sirenAudio.maxDistance = 60f;
        sirenAudio.volume = 0.16f;
        sirenAudio.Play();
    }

    void Update()
    {
        bool blueOn = Mathf.Repeat(Time.time * 4f, 1f) < 0.5f;
        if (blueLight) blueLight.enabled = blueOn;
        if (redLight) redLight.enabled = !blueOn;
    }

    void FixedUpdate()
    {
        if (!target || !body) return;
        Vector3 toTarget = target.position - transform.position;
        toTarget.y = 0f;
        float distance = toTarget.magnitude;
        if (distance <= stopDistance)
        {
            Vector3 stoppedVelocity = Vector3.MoveTowards(body.linearVelocity, Vector3.zero, acceleration * Time.fixedDeltaTime);
            body.linearVelocity = new Vector3(stoppedVelocity.x, body.linearVelocity.y, stoppedVelocity.z);
            return;
        }

        Vector3 direction = toTarget / Mathf.Max(0.01f, distance);
        Quaternion desiredRotation = Quaternion.LookRotation(direction, Vector3.up);
        body.MoveRotation(Quaternion.Slerp(body.rotation, desiredRotation, turnRate * Time.fixedDeltaTime));

        float speedScale = Mathf.Clamp01((distance - stopDistance) / 12f);
        Vector3 desiredVelocity = direction * pursuitSpeed * Mathf.Lerp(0.35f, 1f, speedScale);
        Vector3 current = Vector3.ProjectOnPlane(body.linearVelocity, Vector3.up);
        Vector3 change = desiredVelocity - current;
        body.AddForce(Vector3.ClampMagnitude(change, acceleration * Time.fixedDeltaTime), ForceMode.VelocityChange);
    }
}