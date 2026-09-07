using UnityEngine;
using UnityEngine.Splines;

public class SpeedControlledSplineMoverTangential : MonoBehaviour
{
    [SerializeField] private SplineContainer splineContainer;
    [SerializeField] private bool loop = false;

    [Header("Speed ramp over session")]
    [Tooltip("Speed at the start of the session.")]
    [SerializeField] private float minSpeed = 2f;
    [Tooltip("Speed reached at the end of the ramp.")]
    [SerializeField] private float maxSpeed = 8f;
    [Tooltip("Seconds over which speed ramps linearly from Min to Max (e.g. 300 = 5 min). Counts only while moving.")]
    [SerializeField] private float sessionDuration = 300f;

    [Header("Speed shaping along spline")]
    [Tooltip("Multiplies the ramped speed based on normalized position along the spline.")]
    [SerializeField] private AnimationCurve speedCurve = AnimationCurve.Linear(0, 1, 1, 1);

    private float currentDistance = 0f;
    private float splineLength = 1f;
    private float sessionElapsed = 0f;
    private bool isMoving = false;
    private float speedCurvePeak = 1f;

    private void OnEnable()
    {
        CacheSplineLength();
        CacheSpeedCurvePeak();
    }

    private void Start() => ResetMovement();

    private void Update()
    {
        if (!isMoving || splineContainer == null) return;
        MoveTo(AdvanceWithSpeed());
    }

    private void CacheSplineLength()
    {
        if (splineContainer == null) return;

        splineLength = SplineUtility.CalculateLength(
            splineContainer.Spline,
            splineContainer.transform.localToWorldMatrix);

        if (splineLength <= 0f) splineLength = 1f; // guard degenerate splines
    }

    // Cache the curve's peak multiplier once so MaxSpeed stays a cheap multiply.
    // Reads the authored control points; assumes no tangent overshoot above the keys.
    private void CacheSpeedCurvePeak()
    {
        float peak = 0f;
        foreach (var key in speedCurve.keys)
            peak = Mathf.Max(peak, key.value);
        speedCurvePeak = Mathf.Max(peak, 1e-4f);
    }

    private float AdvanceWithSpeed()
    {
        sessionElapsed += Time.deltaTime;

        float sessionProgress = sessionDuration > 0f
            ? Mathf.Clamp01(sessionElapsed / sessionDuration)
            : 1f;
        float rampedSpeed = Mathf.Lerp(minSpeed, maxSpeed, sessionProgress);

        float normalizedDist = Mathf.Clamp01(currentDistance / splineLength);
        float speed = speedCurve.Evaluate(normalizedDist) * rampedSpeed;

        currentDistance += speed * Time.deltaTime;
        currentDistance = loop
            ? Mathf.Repeat(currentDistance, splineLength)
            : Mathf.Min(currentDistance, splineLength);

        return currentDistance / splineLength;
    }

    private void MoveTo(float t)
    {
        transform.position = splineContainer.EvaluatePosition(t);

        Vector3 tangent = (Vector3)splineContainer.EvaluateTangent(t);
        if (tangent.sqrMagnitude > 1e-8f)
            transform.rotation = Quaternion.LookRotation(tangent);
    }

    public void StartMovement() => isMoving = true;
    public void StopMovement() => isMoving = false;

    public void ResetMovement()
    {
        isMoving = false;
        currentDistance = 0f;
        sessionElapsed = 0f;

        // Snap back to the start of the spline immediately.
        if (splineContainer != null)
            MoveTo(0f);
    }

    public bool IsMoving => isMoving;

    // Highest world-space speed this mover can produce: end-of-ramp speed x the curve's peak.
    public float MaxSpeed => maxSpeed * speedCurvePeak;

    // Seconds the speed ramp takes from Min to Max. The in-VR session menu reads this so its
    // run countdown matches the ramp exactly (single source of truth for "one full run").
    public float SessionDuration => sessionDuration;
}
