using UnityEngine;

// Attach to a visible cube/sphere in front of the player at game start.
// Player touches it with the controller to begin the match.
// After pressing, the object hides itself.
public class VRGameStarter : MonoBehaviour
{
    [Tooltip("Object disappears after game starts.")]
    public GameObject startPromptObject;  // assign this GameObject itself or a label

    bool started = false;

    void OnTriggerEnter(Collider other)
    {
        if (started) return;

        // Accept contact from the racket hit zone or either hand controller
        if (!other.CompareTag("RacketHitZone") &&
            !other.CompareTag("LeftHand") &&
            !other.CompareTag("RightHand")) return;

        started = true;
        GameManager.Instance.BeginMatch();

        if (startPromptObject != null)
            startPromptObject.SetActive(false);
    }
}
