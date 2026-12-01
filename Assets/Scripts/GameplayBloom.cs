using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Gives emissive quest guides and screens a restrained glow in gameplay cameras.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public sealed class GameplayBloom : MonoBehaviour
{
    private Volume runtimeVolume;
    private VolumeProfile runtimeProfile;

    private void Awake()
    {
        Camera camera = GetComponent<Camera>();
        UniversalAdditionalCameraData cameraData = GetComponent<UniversalAdditionalCameraData>();
        if (cameraData == null) cameraData = gameObject.AddComponent<UniversalAdditionalCameraData>();
        if (Application.isMobilePlatform)
        {
            // Keep the Quest render path free of the full-screen bloom pass.
            cameraData.renderPostProcessing = false;
            return;
        }

        cameraData.renderPostProcessing = true;
        cameraData.volumeLayerMask = ~0;
        cameraData.volumeTrigger = camera.transform;

        runtimeProfile = ScriptableObject.CreateInstance<VolumeProfile>();
        Bloom bloom = runtimeProfile.Add<Bloom>(true);
        bloom.threshold.overrideState = true;
        bloom.threshold.value = 1.05f;
        bloom.intensity.overrideState = true;
        bloom.intensity.value = 0.62f;
        bloom.scatter.overrideState = true;
        bloom.scatter.value = 0.68f;
        bloom.highQualityFiltering.overrideState = true;
        bloom.highQualityFiltering.value = !Application.isMobilePlatform;

        GameObject volumeObject = new GameObject("Global volume · quest neon bloom");
        volumeObject.transform.SetParent(transform, false);
        runtimeVolume = volumeObject.AddComponent<Volume>();
        runtimeVolume.isGlobal = true;
        runtimeVolume.priority = 5f;
        runtimeVolume.profile = runtimeProfile;
    }

    private void OnDestroy()
    {
        if (runtimeVolume != null) Destroy(runtimeVolume.gameObject);
        if (runtimeProfile != null) Destroy(runtimeProfile);
    }
}
