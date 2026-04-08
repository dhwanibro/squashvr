using UnityEngine;

public class timeScale : MonoBehaviour
{
    [Range(0f, 2f)]
    [SerializeField]
    private float sliderTimeScale = 1f; // This is the slider you move in the Inspector

    // We need a hidden variable to remember the original 0.02 physics value
    private float originalFixedDeltaTime;

    void Start()
    {
        // Save the default 0.02 value so we can use it for math later
        originalFixedDeltaTime = Time.fixedDeltaTime;
    }

    void Update()
    {
        // 1. Actually change the game's clock to match your slider
        Time.timeScale = sliderTimeScale;

        // 2. Adjust the physics step so collisions don't break when time slows down
        Time.fixedDeltaTime = originalFixedDeltaTime * Time.timeScale;
    }
}