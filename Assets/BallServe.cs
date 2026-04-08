
using UnityEngine;

public class BallServe : MonoBehaviour
{
    [SerializeField]
    public float serveForce;
    private Vector3 startPosition;
    private Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        startPosition = transform.position;
        Serve();
    }

    void Update()
    {
        // Press R to re-serve the ball
        if (Input.GetKeyDown(KeyCode.R))
        {
            transform.position = startPosition;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            Serve();
        }
    }

    void Serve()
    {
        rb.AddForce(new Vector3(0, 3f, -serveForce), ForceMode.Impulse);
    }
}
