using UnityEngine;
using UnityEngine.XR;

// Attach to RacketHitZone (child of Racket, child of Right Hand Controller)
// Requires: Sphere Collider with Is Trigger checked, radius ~0.15
public class VRRacketHit : MonoBehaviour
{
    [Header("Hit Settings")]
    [Tooltip("Minimum controller speed m/s to register a hit. Prevents accidental touches.")]
    public float minSwingSpeed   = 0.8f;
    [Tooltip("Multiplier on controller velocity magnitude to get ball speed.")]
    public float powerMultiplier = 18f;
    [Tooltip("Seconds before another hit can register.")]
    public float swingCooldown   = 0.35f;

    float cooldownTimer = 0f;
    InputDevice rightHandDevice;
    Vector3 prevPos;

    void Update()
    {
        cooldownTimer -= Time.deltaTime;

        if (!rightHandDevice.isValid)
        {
            var devices = new System.Collections.Generic.List<InputDevice>();
            InputDevices.GetDevicesWithCharacteristics(
                InputDeviceCharacteristics.Right | InputDeviceCharacteristics.Controller,
                devices);
            if (devices.Count > 0) rightHandDevice = devices[0];
        }
        // TEMP: press Space to simulate a hit — remove before final build
        if (Input.GetKeyDown(KeyCode.Space))
                {
                    GameState state = GameManager.Instance.State;
                    if (state == GameState.WaitingToServe || state == GameState.InRally)
                    {
                        Vector3 testDir = new Vector3(0f, 0.15f, -1f).normalized;
                        BallController.Instance.ReceiveHit(testDir, 20f, 1);
                        if (state == GameState.WaitingToServe)
                            GameManager.Instance.NotifyServeExecuted();
                    }
                }

    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Ball"))      return;
        if (cooldownTimer > 0f)             return;

        GameState state = GameManager.Instance.State;
        if (state == GameState.MatchOver)   return;

        if (state == GameState.WaitingToServe &&
            GameManager.Instance.ServingPlayer != 1) return;

        if (state == GameState.InRally &&
            BallController.Instance.LastHitBy == 1) return;

        // Read controller velocity from XR device
        Vector3 vel = Vector3.zero;
        if (rightHandDevice.isValid)
            rightHandDevice.TryGetFeatureValue(CommonUsages.deviceVelocity, out vel);

        // Fallback to frame-delta if device velocity unavailable (editor / simulator)
        if (vel.magnitude < 0.01f)
            vel = (transform.position - prevPos) / Mathf.Max(Time.deltaTime, 0.001f);

        if (vel.magnitude < minSwingSpeed) return;

        // Build hit direction — clamp Y, force toward front wall (-Z)
        Vector3 hitDir = vel.normalized;
        hitDir.y = Mathf.Clamp(hitDir.y, -0.1f, 0.5f);
        if (hitDir.z > 0f) hitDir.z = -hitDir.z;
        hitDir = hitDir.normalized;

        BallController.Instance.ReceiveHit(hitDir, vel.magnitude * powerMultiplier, 1);
        cooldownTimer = swingCooldown;

        if (state == GameState.WaitingToServe)
            GameManager.Instance.NotifyServeExecuted();
    }

    void LateUpdate() { prevPos = transform.position; }
}
