using System.Collections.Generic;
using UnityEngine;

public class GtaKeralaTrafficSignal : MonoBehaviour
{
    static readonly List<GtaKeralaTrafficSignal> activeSignals = new List<GtaKeralaTrafficSignal>();
    public static int ActiveSignalCount => activeSignals.Count;
    public static GtaKeralaTrafficSignal GetActiveSignal(int index) =>
        index >= 0 && index < activeSignals.Count ? activeSignals[index] : null;

    [Header("Signal timing")]
    [SerializeField, Min(4f)] float greenDuration = 9f;
    [SerializeField, Min(1f)] float amberDuration = 2f;
    [SerializeField, Min(0.5f)] float allRedDuration = 1f;

    Renderer[] horizontalRed;
    Renderer[] horizontalAmber;
    Renderer[] horizontalGreen;
    Renderer[] verticalRed;
    Renderer[] verticalAmber;
    Renderer[] verticalGreen;
    Vector3 horizontalAxis = Vector3.right;
    float cycleOffset;
    float cycleLength;
    int displayedPhase = -1;

    public void Configure(Vector3 axis,
        Renderer[] hRed, Renderer[] hAmber, Renderer[] hGreen,
        Renderer[] vRed, Renderer[] vAmber, Renderer[] vGreen, float offset)
    {
        horizontalAxis = axis.sqrMagnitude > 0.001f ? axis.normalized : Vector3.right;
        horizontalRed = hRed;
        horizontalAmber = hAmber;
        horizontalGreen = hGreen;
        verticalRed = vRed;
        verticalAmber = vAmber;
        verticalGreen = vGreen;
        cycleOffset = offset;
        cycleLength = (greenDuration + amberDuration + allRedDuration) * 2f;
        UpdateLights(true);
    }

    void OnEnable()
    {
        if (!activeSignals.Contains(this)) activeSignals.Add(this);
    }

    void OnDisable()
    {
        activeSignals.Remove(this);
    }

    void Update()
    {
        UpdateLights(false);
    }

    public bool IsGreenFor(Vector3 travelDirection)
    {
        Vector3 flat = Vector3.ProjectOnPlane(travelDirection, Vector3.up).normalized;
        float alignment = Mathf.Abs(Vector3.Dot(flat, horizontalAxis));
        bool horizontalTravel = alignment >= 0.72f;
        int phase = GetPhase();
        return horizontalTravel ? phase == 0 : phase == 3;
    }

    int GetPhase()
    {
        float t = Mathf.Repeat(Time.time + cycleOffset, cycleLength);
        float phaseLength = greenDuration + amberDuration + allRedDuration;
        if (t < greenDuration) return 0; // horizontal green
        if (t < greenDuration + amberDuration) return 1; // horizontal amber
        if (t < phaseLength) return 2; // all red
        t -= phaseLength;
        if (t < greenDuration) return 3; // vertical green
        if (t < greenDuration + amberDuration) return 4; // vertical amber
        return 5; // all red
    }

    void UpdateLights(bool force)
    {
        int phase = GetPhase();
        if (!force && phase == displayedPhase) return;
        displayedPhase = phase;

        bool horizontalGo = phase == 0;
        bool horizontalAmberOn = phase == 1;
        bool verticalGo = phase == 3;
        bool verticalAmberOn = phase == 4;

        SetGroup(horizontalRed, !horizontalGo && !horizontalAmberOn);
        SetGroup(horizontalAmber, horizontalAmberOn);
        SetGroup(horizontalGreen, horizontalGo);
        SetGroup(verticalRed, !verticalGo && !verticalAmberOn);
        SetGroup(verticalAmber, verticalAmberOn);
        SetGroup(verticalGreen, verticalGo);
    }

    static void SetGroup(Renderer[] renderers, bool enabled)
    {
        if (renderers == null) return;
        for (int i = 0; i < renderers.Length; i++)
        {
            if (!renderers[i]) continue;
            renderers[i].enabled = enabled;
        }
    }
}
