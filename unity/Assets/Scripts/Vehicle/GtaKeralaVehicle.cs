using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class GtaKeralaVehicle : MonoBehaviour
{
    [Header("Arcade driving")]
    [SerializeField] float acceleration = 17f;
    [SerializeField] float boostAcceleration = 23f;
    [SerializeField] float maxSpeed = 24f;
    [SerializeField] float steeringStrength = 82f;
    [SerializeField] float lateralGrip = 5.5f;
    [SerializeField] float brakeStrength = 2.5f;
    [Header("Vehicle condition")]
    [SerializeField, Range(0f, 100f)] float fuel = 100f;
    [SerializeField, Range(0f, 100f)] float condition = 100f;
    [Header("Seat and exit")]
    [SerializeField] Transform seatTransform;
    [SerializeField] Transform exitTransform;
    [Header("Auto visuals")]
    [SerializeField] bool createSimpleVisualIfMissing = true;

    Rigidbody body;
    GtaKeralaTrafficAgent trafficAgent;
    AudioSource engineAudio;
    static AudioClip sharedEngineClip;
    Vector2 driveInput;
    bool boostHeld;
    GtaKeralaPlayerController driver;

    public Transform SeatTransform => seatTransform ? seatTransform : transform;
    public Vector3 ExitPosition => exitTransform ? exitTransform.position : transform.position - transform.right * 2f + Vector3.up * 0.5f;
    public float FuelPercent => fuel;
    public float ConditionPercent => condition;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        trafficAgent = GetComponent<GtaKeralaTrafficAgent>();
        SetupEngineAudio();
        body.mass = Mathf.Max(body.mass, 900f);
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.constraints |= RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

        if (createSimpleVisualIfMissing && !GetComponentInChildren<MeshRenderer>())
            CreateSimpleVisual();
        if (!GetComponent<Collider>())
        {
            BoxCollider box = gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.72f, 0f);
            box.size = new Vector3(1.9f, 1.15f, 4.1f);
        }

        if (!seatTransform)
        {
            GameObject seat = new GameObject("Driver Seat");
            seat.transform.SetParent(transform, false);
            seat.transform.localPosition = new Vector3(0f, 0.85f, 0.1f);
            seatTransform = seat.transform;
        }
        if (!exitTransform)
        {
            GameObject exit = new GameObject("Exit Point");
            exit.transform.SetParent(transform, false);
            exit.transform.localPosition = new Vector3(-2f, 0.5f, 0f);
            exitTransform = exit.transform;
        }
    }


    void Update()
    {
        if (!engineAudio) return;
        if (driver)
        {
            if (!engineAudio.isPlaying) engineAudio.Play();
            float speed = body ? body.linearVelocity.magnitude : 0f;
            engineAudio.pitch = Mathf.Lerp(0.78f, 1.75f, Mathf.Clamp01(speed / 26f));
        }
        else if (engineAudio.isPlaying) engineAudio.Stop();
    }

    void SetupEngineAudio()
    {
        if (!sharedEngineClip)
        {
            const int sampleRate = 22050;
            float[] samples = new float[sampleRate];
            for (int i = 0; i < samples.Length; i++)
            {
                float time = i / (float)sampleRate;
                samples[i] = (Mathf.Sin(time * Mathf.PI * 2f * 72f) * 0.55f +
                    Mathf.Sin(time * Mathf.PI * 2f * 144f) * 0.28f +
                    Mathf.Sin(time * Mathf.PI * 2f * 216f) * 0.17f) * 0.35f;
            }
            sharedEngineClip = AudioClip.Create("GTA KERALA Engine Loop", samples.Length, 1, sampleRate, true);
            sharedEngineClip.SetData(samples, 0);
        }

        engineAudio = gameObject.AddComponent<AudioSource>();
        engineAudio.clip = sharedEngineClip;
        engineAudio.loop = true;
        engineAudio.playOnAwake = false;
        engineAudio.spatialBlend = 1f;
        engineAudio.minDistance = 4f;
        engineAudio.maxDistance = 28f;
        engineAudio.volume = 0.18f;
    }

    void CreateSimpleVisual()
    {
        CreatePart("Body", new Vector3(0f, 0.68f, 0f), new Vector3(1.9f, 0.65f, 4.1f), PrimitiveType.Cube);
        CreatePart("Cabin", new Vector3(0f, 1.28f, -0.35f), new Vector3(1.55f, 0.75f, 1.9f), PrimitiveType.Cube);
        for (int side = -1; side <= 1; side += 2)
        {
            for (int axle = -1; axle <= 1; axle += 2)
            {
                GameObject wheel = CreatePart("Wheel", new Vector3(side * 0.98f, 0.36f, axle * 1.28f),
                    new Vector3(0.55f, 0.55f, 0.28f), PrimitiveType.Cylinder);
                wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
        }
    }

    GameObject CreatePart(string partName, Vector3 localPosition, Vector3 localScale, PrimitiveType type)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = partName;
        part.transform.SetParent(transform, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = localScale;
        Collider childCollider = part.GetComponent<Collider>();
        if (childCollider) Destroy(childCollider);
        return part;
    }

    void FixedUpdate()
    {
        if (!driver) return;
        float forwardSpeed = Vector3.Dot(body.linearVelocity, transform.forward);
        float accelerationNow = boostHeld ? boostAcceleration : acceleration;
        float conditionSpeedLimit = maxSpeed * Mathf.Lerp(0.35f, 1f, condition / 100f);
        if (fuel > 0f && condition > 0f &&
            (Mathf.Abs(forwardSpeed) < conditionSpeedLimit || Mathf.Sign(driveInput.y) != Mathf.Sign(forwardSpeed)))
            body.AddForce(transform.forward * (driveInput.y * accelerationNow), ForceMode.Acceleration);

        if (Mathf.Abs(driveInput.y) > 0.05f && fuel > 0f)
        {
            float consumption = Mathf.Abs(driveInput.y) *
                (0.012f + Mathf.Abs(forwardSpeed) * 0.0012f) * Time.fixedDeltaTime;
            fuel = Mathf.Max(0f, fuel - consumption);
        }

        float steeringScale = Mathf.Clamp01(Mathf.Abs(forwardSpeed) / 3f);
        float directionSign = forwardSpeed >= 0f ? 1f : -1f;
        float yaw = driveInput.x * steeringStrength * steeringScale * directionSign * Time.fixedDeltaTime;
        body.MoveRotation(body.rotation * Quaternion.Euler(0f, yaw, 0f));

        Vector3 lateralVelocity = Vector3.Project(body.linearVelocity, transform.right);
        body.AddForce(-lateralVelocity * lateralGrip, ForceMode.Acceleration);

        if (Mathf.Abs(driveInput.y) < 0.05f || fuel <= 0f || condition <= 0f)
            body.AddForce(-transform.forward * forwardSpeed * brakeStrength, ForceMode.Acceleration);

        body.AddForce(Vector3.down * Mathf.Abs(forwardSpeed) * 0.35f, ForceMode.Acceleration);
    }

    public void SetDriveInput(Vector2 input) => driveInput = Vector2.ClampMagnitude(input, 1f);
    public void SetBoostHeld(bool held) => boostHeld = held;
    public void SetDriver(GtaKeralaPlayerController player)
    {
        driver = player;
        if (trafficAgent) trafficAgent.enabled = player == null;
    }

    public void ClearDriver()
    {
        driver = null;
        driveInput = Vector2.zero;
        boostHeld = false;
        if (trafficAgent) trafficAgent.enabled = true;
        if (engineAudio && engineAudio.isPlaying) engineAudio.Stop();
    }

    public void Refuel()
    {
        fuel = 100f;
    }

    public void Repair()
    {
        condition = 100f;
    }

    public void RestoreSavedState(float savedFuel, float savedCondition)
    {
        fuel = Mathf.Clamp(savedFuel, 0f, 100f);
        condition = Mathf.Clamp(savedCondition, 0f, 100f);
    }

    void OnCollisionEnter(Collision collision)
    {
        float impactSpeed = collision.relativeVelocity.magnitude;
        if (impactSpeed > 12f)
            condition = Mathf.Clamp(condition - (impactSpeed - 12f) * 1.1f, 0f, 100f);

        if (driver && collision.collider.GetComponentInParent<GtaKeralaTrafficAgent>())
        {
            GtaKeralaWantedSystem wanted = FindFirstObjectByType<GtaKeralaWantedSystem>();
            if (wanted) wanted.ReportIncident("Vehicle collision");
        }
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, 3.2f);
        if (exitTransform) Gizmos.DrawSphere(exitTransform.position, 0.2f);
    }
#endif
}
