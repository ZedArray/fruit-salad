using UnityEngine;
using UnityEngine.UI;

public class Loading : MonoBehaviour
{
    [SerializeField] SpriteRenderer fruit;
    [SerializeField] Button button;
    [SerializeField] Slider progress;
    [Tooltip("Seconds the bar takes to fill before the game scene loads.")]
    [SerializeField] float loadTime = 2.5f;

    void Start()
    {
        progress.value = 0f;
        button.gameObject.SetActive(false);
    }

    void Update()
    {
        fruit.transform.Rotate(0, 0, 50 * Time.deltaTime);
        progress.value = Mathf.MoveTowards(progress.value, 1f, Time.deltaTime / loadTime);
        if (progress.value >= 1f) TransitionManager.instance.startTransition(3);
    }

    public void loadButton() { } // still wired to the hidden button's onClick
}
