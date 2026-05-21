using System.Collections;
using UnityEngine;

public sealed class FallingStarController : MonoBehaviour
{
    private enum StarState
    {
        Falling,
        Held,
        Hidden
    }

    [Header("Input")]
    [SerializeField] private RealSenseZoneUdpReceiver realSenseReceiver;
    [SerializeField] private string centerZoneName = "CENTER";

    [Header("Star")]
    [SerializeField] private Transform starVisual;
    [SerializeField] private Transform starStartPoint;
    [SerializeField] private Transform starCatchPoint;
    [SerializeField] private Transform starDisappearPoint;

    [Header("Motion")]
    [SerializeField] private float fallSpeedUnitsPerSecond = 0.25f;
    [SerializeField] private float respawnDelaySeconds = 5.0f;

    [Header("Disappear Effect")]
    [SerializeField] private GameObject disappearEffectPrefab;
    [SerializeField] private float disappearEffectLifetimeSeconds = 2.0f;

    [Header("Debug")]
    [SerializeField] private bool logDebug = true;
    [SerializeField] private bool drawGizmos = true;

    private StarState state = StarState.Hidden;

    private float progress;
    private float catchProgress;
    private bool hasPassedCatchPoint;
    private Coroutine respawnRoutine;

    private void Start()
    {
        ValidateReferences();
        ResetStar();
    }

    private void Update()
    {
        if (state == StarState.Hidden)
        {
            return;
        }

        if (starVisual == null || starStartPoint == null || starCatchPoint == null || starDisappearPoint == null)
        {
            return;
        }

        switch (state)
        {
            case StarState.Falling:
                UpdateFalling();
                break;

            case StarState.Held:
                UpdateHeld();
                break;
        }
    }

    private void ValidateReferences()
    {
        if (realSenseReceiver == null)
        {
            Debug.LogWarning("[FallingStarController] realSenseReceiver is not assigned. Star will not react to hands.");
        }

        if (starVisual == null)
        {
            Debug.LogError("[FallingStarController] starVisual is not assigned.");
        }

        if (starStartPoint == null)
        {
            Debug.LogError("[FallingStarController] starStartPoint is not assigned.");
        }

        if (starCatchPoint == null)
        {
            Debug.LogError("[FallingStarController] starCatchPoint is not assigned.");
        }

        if (starDisappearPoint == null)
        {
            Debug.LogError("[FallingStarController] starDisappearPoint is not assigned.");
        }
    }

    private void UpdateFalling()
    {
        Vector3 start = starStartPoint.position;
        Vector3 end = starDisappearPoint.position;

        float totalDistance = Vector3.Distance(start, end);

        if (totalDistance <= 0.0001f)
        {
            return;
        }

        float previousProgress = progress;
        progress += (fallSpeedUnitsPerSecond / totalDistance) * Time.deltaTime;
        progress = Mathf.Clamp01(progress);

        bool reachedCatchPointThisFrame =
            !hasPassedCatchPoint
            && previousProgress < catchProgress
            && progress >= catchProgress;

        if (reachedCatchPointThisFrame)
        {
            if (IsCenterHandDetected())
            {
                progress = catchProgress;
                SetStarPositionByProgress(progress);
                state = StarState.Held;

                if (logDebug)
                {
                    Debug.Log("[FallingStarController] Star held at catch point.");
                }

                return;
            }

            hasPassedCatchPoint = true;
        }

        SetStarPositionByProgress(progress);

        if (progress >= 1.0f)
        {
            DisappearStar();
        }
    }

    private void UpdateHeld()
    {
        progress = catchProgress;
        SetStarPositionByProgress(progress);

        if (IsCenterHandDetected())
        {
            return;
        }

        hasPassedCatchPoint = true;
        state = StarState.Falling;

        if (logDebug)
        {
            Debug.Log("[FallingStarController] Hand removed. Star continues falling.");
        }
    }

    private bool IsCenterHandDetected()
    {
        if (realSenseReceiver == null)
        {
            return false;
        }

        return realSenseReceiver.HasObject && realSenseReceiver.Zone == centerZoneName;
    }

    private void ResetStar()
    {
        if (respawnRoutine != null)
        {
            StopCoroutine(respawnRoutine);
            respawnRoutine = null;
        }

        CalculateCatchProgress();

        progress = 0.0f;
        hasPassedCatchPoint = false;
        state = StarState.Falling;

        if (starVisual != null)
        {
            starVisual.gameObject.SetActive(true);
            starVisual.position = starStartPoint.position;
            RestartParticles(starVisual);
        }

        if (logDebug)
        {
            Debug.Log("[FallingStarController] New star spawned.");
        }
    }

    private void CalculateCatchProgress()
    {
        if (starStartPoint == null || starCatchPoint == null || starDisappearPoint == null)
        {
            catchProgress = 0.5f;
            return;
        }

        Vector3 start = starStartPoint.position;
        Vector3 end = starDisappearPoint.position;
        Vector3 catchPoint = starCatchPoint.position;

        Vector3 fallVector = end - start;

        if (fallVector.sqrMagnitude <= 0.0001f)
        {
            catchProgress = 0.5f;
            return;
        }

        catchProgress = Vector3.Dot(catchPoint - start, fallVector) / fallVector.sqrMagnitude;
        catchProgress = Mathf.Clamp01(catchProgress);
    }

    private void SetStarPositionByProgress(float value)
    {
        if (starVisual == null)
        {
            return;
        }

        Vector3 start = starStartPoint.position;
        Vector3 end = starDisappearPoint.position;

        starVisual.position = Vector3.Lerp(start, end, value);
    }

    private void DisappearStar()
    {
        state = StarState.Hidden;

        Vector3 disappearPosition = starVisual != null
            ? starVisual.position
            : starDisappearPoint.position;

        if (disappearEffectPrefab != null)
        {
            GameObject effect = Instantiate(
                disappearEffectPrefab,
                disappearPosition,
                Quaternion.identity
            );

            Destroy(effect, disappearEffectLifetimeSeconds);
        }

        if (starVisual != null)
        {
            StopParticles(starVisual);
            starVisual.gameObject.SetActive(false);
        }

        if (logDebug)
        {
            Debug.Log("[FallingStarController] Star disappeared.");
        }

        respawnRoutine = StartCoroutine(RespawnAfterDelay());
    }

    private IEnumerator RespawnAfterDelay()
    {
        yield return new WaitForSeconds(respawnDelaySeconds);
        ResetStar();
    }

    private void RestartParticles(Transform root)
    {
        ParticleSystem[] particleSystems = root.GetComponentsInChildren<ParticleSystem>(true);

        foreach (ParticleSystem particleSystem in particleSystems)
        {
            particleSystem.Clear(true);
            particleSystem.Play(true);
        }
    }

    private void StopParticles(Transform root)
    {
        ParticleSystem[] particleSystems = root.GetComponentsInChildren<ParticleSystem>(true);

        foreach (ParticleSystem particleSystem in particleSystems)
        {
            particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    private void OnDrawGizmos()
    {
        if (!drawGizmos)
        {
            return;
        }

        if (starStartPoint == null || starCatchPoint == null || starDisappearPoint == null)
        {
            return;
        }

        Gizmos.DrawLine(starStartPoint.position, starDisappearPoint.position);

        Gizmos.DrawWireSphere(starStartPoint.position, 0.05f);
        Gizmos.DrawWireSphere(starCatchPoint.position, 0.06f);
        Gizmos.DrawWireSphere(starDisappearPoint.position, 0.05f);
    }
}