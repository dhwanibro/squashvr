using UnityEngine;

public class RacketHit : MonoBehaviour
{
    public float hitForce = 5f;

    private Vector3 lastPosition;

    void Update()
    {
        lastPosition = transform.position;
    }

    void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.name == "Ball")
        {
            Rigidbody ballRb = collision.gameObject.GetComponent<Rigidbody>();
            Vector3 direction = collision.gameObject.transform.position - transform.position;
            Vector3 velocity = (transform.position - lastPosition) / Time.deltaTime;
            ballRb.linearVelocity = direction.normalized * hitForce + velocity;
        }
    }
}