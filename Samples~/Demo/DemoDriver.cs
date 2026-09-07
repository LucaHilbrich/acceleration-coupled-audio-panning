using System.Collections;
using UnityEngine;

/// <summary>
/// Sample-only driver for the Demo. The real experiment used an in-headset
/// <c>VRSessionController</c> and an editor <c>SessionController</c> to start a run; neither ships
/// with this package, so this tiny component stands in for them: it auto-spawns after the scene
/// loads, waits one frame (so each mover's own <c>Start()</c>/<c>ResetMovement()</c> has run), then
/// calls <see cref="SpeedControlledSplineMoverTangential.StartMovement"/>.
///
/// <para><see cref="WwiseController"/> already posts the soundscape itself on <c>Start</c> and ducks
/// it every frame the mover is moving, so this only needs to kick off the movement.</para>
///
/// It does nothing in a scene that has no <see cref="SpeedControlledSplineMoverTangential"/>, so it
/// is inert in your own scenes. Delete this script if you prefer to drive the mover yourself.
/// </summary>
public class DemoDriver : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        // Only spring to life for the demo scene (i.e. when a tangential mover is present).
        if (FindAnyObjectByType<SpeedControlledSplineMoverTangential>() == null)
            return;

        var go = new GameObject(nameof(DemoDriver));
        go.AddComponent<DemoDriver>();
    }

    private IEnumerator Start()
    {
        // Wait one frame so the movers have run ResetMovement() in their own Start().
        yield return null;

        foreach (var mover in FindObjectsByType<SpeedControlledSplineMoverTangential>(
                     FindObjectsSortMode.None))
        {
            mover.StartMovement();
        }
    }
}
