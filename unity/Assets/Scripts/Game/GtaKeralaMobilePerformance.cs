using UnityEngine;

[DisallowMultipleComponent]
public class GtaKeralaMobilePerformance : MonoBehaviour
{
    [SerializeField, Range(30, 120)] int targetFrameRate = 60;
    [SerializeField] bool disableRealtimeShadows = true;
    [SerializeField, Range(0.5f, 2f)] float lodBias = 1f;

    void Awake()
    {
        Application.targetFrameRate = targetFrameRate;
        QualitySettings.vSyncCount = 0;
        QualitySettings.antiAliasing = 0;
        QualitySettings.lodBias = lodBias;
        QualitySettings.maximumLODLevel = 0;
        QualitySettings.streamingMipmapsActive = true;
        bool savedShadows = PlayerPrefs.GetInt("GTAK_Shadows", 0) == 1;
        QualitySettings.shadows = savedShadows ? ShadowQuality.HardOnly : ShadowQuality.Disable;
        Application.backgroundLoadingPriority = ThreadPriority.BelowNormal;
    }
}
