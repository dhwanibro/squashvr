using UnityEngine;

// ──────────────────────────────────────────────────────────────────────────
//  VRPlayerProxy  —  Place this on your XR Origin (XR Rig) GameObject.
//
//  It gives GameManager something to call SetServing() on for Player 1,
//  WITHOUT trying to move the rig with WASD (the headset does that).
//
//  GameManager.player1  →  drag XR Origin here in the Inspector,
//                          then change the field type (see GameManager fix).
// ──────────────────────────────────────────────────────────────────────────
public class VRPlayerProxy : MonoBehaviour
{
    [HideInInspector] public bool IsServing = false;

    // GameManager calls this — just store the flag.
    // VRRacketHit already reads GameManager.Instance.ServingPlayer directly,
    // so this flag is only kept for symmetry / future use.
    public void SetServing(bool serving)
    {
        IsServing = serving;
        Debug.Log($"[VRPlayerProxy] IsServing = {serving}");
    }
}
