using UnityEngine;
using System.Collections.Generic; 
using System.IO;

[ExecuteAlways]
public class WwiseController : MonoBehaviour
{
    [SerializeField] private Condition condition = Condition.Base;
    [SerializeField] private SpeedControlledSplineMoverTangential mover;

    // Soundscape_L_Gain / Soundscape_R_Gain are 0-100 (100 = at rest, full). Acceleration
    // ducks them: forward acceleration reduces both, sideways acceleration reduces one channel.
    //   Inertia -> ducks the SAME-side channel as the sideways acceleration (forward acceleration
    //              still ducks both channels unless duckOnForwardAcceleration is off).
    // Map these RTPCs to volume and other effects in Wwise.
    [Header("Soundscape acceleration ducking")]
    [Tooltip("When off, forward (speeding-up) acceleration does not duck the soundscape; only sideways ducking remains.")]
    [SerializeField] private bool duckOnForwardAcceleration = true;
    [Tooltip("Forward (speeding-up) acceleration in m/s^2 that ducks BOTH channels fully to 0.")]
    [SerializeField] private float maxForwardAcceleration = 8f;
    [Tooltip("Sideways acceleration in m/s^2 that ducks a channel fully to 0.")]
    [SerializeField] private float maxLateralAcceleration = 10f;
    [Tooltip("Response rate of the gain (1/s). Higher = snappier, lower = smoother.")]
    [SerializeField] private float gainSmoothing = 8f;

    private const string SoundscapeLeftGainRtpc = "Soundscape_L_Gain";
    private const string SoundscapeRightGainRtpc = "Soundscape_R_Gain";
    private Vector3 prevMoverPosition;
    private Vector3 prevMoverForward;
    private float prevMoverSpeed;
    private float smoothedLeftGain = 100f;
    private float smoothedRightGain = 100f;

        private List<string> _log;

    // Each soundscape source: the GameObject it plays from, and the event to post on it.
    // Every condition plays this whole set; the conditions differ only in ducking.
    // The GameObjects must exist in the scene (with an AkGameObj) and the events must
    // exist in a loaded SoundBank.
    private static readonly (string gameObjectName, string eventName)[] SoundscapeSources =
    {
        ("Wwise_Birds", "Play_Birds"),
        ("Wwise_Birds2", "Play_Birds2"),
        ("Wwise_Birds3", "Play_Birds3"),
        ("Wwise_Birds4", "Play_Birds4"),
        ("Wwise_Insects", "Play_Insects"),
        ("Wwise_Cicadas", "Play_Cicadas"),
        ("Wwise_CicadasHigh", "Play_CicadasHigh"),
        ("Wwise_CicadasLow", "Play_CicadasLow"),
        // ("Wwise_River", "Play_River"),
        // ("Wwise_Waterfall", "Play_Waterfall"),
        ("Wwise_Wind", "Play_Wind")
    };

    // Called by SessionController when the condition dropdown changes. All conditions play
    // the same soundscape and differ only in ducking (read live in UpdateSoundscapeDucking),
    // so this just records the choice - no need to re-post and restart the audio.
    public void SetCondition(Condition newCondition)
    {
        condition = newCondition;
    }

    // Restart the soundscape from the beginning: stop every source first (so nothing lingers),
    // then post them all. Called on entering play mode and on each fresh Start in SessionController.
    public void TriggerConditionEvent()
    {
        _log = new List<string> { "time_s;condition;speed;accel_forward;accel_lat_left;accel_lat_right;accel_total;gain_left;gain_right" };
        
        StopAllKnownSources();

        foreach (var src in SoundscapeSources)
        {
            var go = GameObject.Find(src.gameObjectName);
            if (go != null)
                AkSoundEngine.PostEvent(src.eventName, go);
            else
                Debug.LogWarning($"WwiseController: soundscape GameObject '{src.gameObjectName}' not found.");
        }
    }

    // Stop every soundscape event on its source GameObject.
    private void StopAllKnownSources()
    {
        foreach (var src in SoundscapeSources)
        {
            var go = GameObject.Find(src.gameObjectName);
            if (go != null)
                AkSoundEngine.ExecuteActionOnEvent(src.eventName,
                    AkActionOnEventType.AkActionOnEventType_Stop, go);
        }
    }

    void OnEnable()
    {
        if (mover != null)
        {
            prevMoverPosition = mover.transform.position;
            prevMoverForward = mover.transform.forward;
        }
        prevMoverSpeed = 0f;
        smoothedLeftGain = 100f;
        smoothedRightGain = 100f;
    }

    void Start()
    {
        // Post the soundscape once when entering play mode.
        // (Guard needed: [ExecuteAlways] runs Start in edit mode too.)
        if (Application.isPlaying)
            TriggerConditionEvent();
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt == 0f) return;

        if (Application.isPlaying && mover != null)
            UpdateSoundscapeDucking(dt);
    }

    // Ducks the soundscape from the Mover's acceleration. Both channels rest at 100.
    // Forward (speeding-up) acceleration ducks both channels. Sideways acceleration ducks
    // one channel: the SAME-side channel as the sideways acceleration under the Inertia condition.
    // Drives Soundscape_L_Gain / Soundscape_R_Gain (0-100, lower = more ducking).
    private void UpdateSoundscapeDucking(float dt)
    {
        Transform m = mover.transform;
        Vector3 pos = m.position;
        Vector3 fwd = m.forward;

        float speed = mover.IsMoving ? (pos - prevMoverPosition).magnitude / dt : 0f;

        float forwardAccel = mover.IsMoving ? (speed - prevMoverSpeed) / dt : 0f;
        float yawRateRad = mover.IsMoving
            ? Vector3.SignedAngle(prevMoverForward, fwd, Vector3.up) * Mathf.Deg2Rad / dt
            : 0f;
        float lateralAccel = speed * yawRateRad;
        float totalAccel = Mathf.Sqrt(forwardAccel * forwardAccel + lateralAccel * lateralAccel);

        float forwardDuck = 0f; // 0..1, applied to both channels
        float leftDuck = 0f;    // 0..1, extra on the left channel
        float rightDuck = 0f;   // 0..1, extra on the right channel

        

        if (mover.IsMoving && condition != Condition.Base)
        {
            // Forward (longitudinal) acceleration: only speeding up ducks the sound.
            if (duckOnForwardAcceleration)
            {
                //float forwardAccel = Mathf.Max((speed - prevMoverSpeed) / dt, 0f);
                forwardDuck = Mathf.Clamp01(forwardAccel / Mathf.Max(maxForwardAcceleration, 1e-4f));
            }

            // Sideways (lateral) acceleration. SignedAngle(.., up) is + for a LEFT turn, so
            // negate => + is a RIGHT-ward acceleration. (Verify at runtime; flip if swapped.)
            //float yawRateRad = -Vector3.SignedAngle(prevMoverForward, fwd, Vector3.up)
                               // * Mathf.Deg2Rad / dt;
            // Inertia ducks the SAME-side channel as the sideways acceleration (the former
            // "Inertia Reverse" mapping); forward ducking is unchanged.
            const float lateralSign = 1f;
            float lateralNorm = lateralSign * speed * yawRateRad / Mathf.Max(maxLateralAcceleration, 1e-4f);
            leftDuck  = Mathf.Clamp01( lateralNorm);
            rightDuck = Mathf.Clamp01(-lateralNorm);
        }

        // 0..100, 100 = at rest. Forward ducks both; lateral adds to one side.
        float targetLeft  = 100f * (1f - Mathf.Clamp01(forwardDuck + leftDuck));
        float targetRight = 100f * (1f - Mathf.Clamp01(forwardDuck + rightDuck));

        // Frame-rate-independent exponential smoothing.
        float k = 1f - Mathf.Exp(-gainSmoothing * dt);
        smoothedLeftGain  = Mathf.Lerp(smoothedLeftGain,  targetLeft,  k);
        smoothedRightGain = Mathf.Lerp(smoothedRightGain, targetRight, k);

        AkSoundEngine.SetRTPCValue(SoundscapeLeftGainRtpc, smoothedLeftGain);
        AkSoundEngine.SetRTPCValue(SoundscapeRightGainRtpc, smoothedRightGain);

        _log?.Add($"{Time.timeSinceLevelLoad:F3};{condition};{speed:F3};{forwardAccel:F3};{Mathf.Max(-lateralAccel, 0f):F3};{Mathf.Max(lateralAccel, 0f):F3};{totalAccel:F3};{smoothedLeftGain:F2};{smoothedRightGain:F2}");

        prevMoverSpeed = speed;
        prevMoverPosition = pos; // always update so movement resuming doesn't spike
        prevMoverForward = fwd;
    }

    public void SaveLog()
    {
        if (_log == null || _log.Count <= 1) return;

        string dir = Path.Combine(Application.dataPath, "../SessionLogs");
        Directory.CreateDirectory(dir);
        string path = Path.Combine(dir, $"panning_{System.DateTime.Now:yyyy-MM-dd_HH-mm-ss}.csv");

        File.WriteAllLines(path, _log);
        Debug.Log($"Saved: {path}");
        _log = null;
    }

}
