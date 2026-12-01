using TMPro;
using Unity.Services.Analytics;
using UnityEngine;
using UnityEngine.UI;

public class scoreCounter : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI billScore;
    [SerializeField] TextMeshProUGUI billCoin;
    [SerializeField] GameObject billObject;
    [SerializeField] GameObject pauseButton;

    public int score;
    public TextMeshProUGUI scoreText;

    void Start()
    {
        billObject.SetActive(false);
        score = 0;
    }

    public void TryAddScore()
    {
        if (Fruit.dead)
        {
            return;
        }

        score++;
    }

    // Update is called once per frame
    void Update()
    {
        scoreText.text = "Score: " + score.ToString();
    }

    public void gameOver()
    {
        billObject.SetActive(true);
        pauseButton.SetActive(false); // its canvas draws over the bill
        billScore.text = score.ToString();
        billCoin.text = "+" + Fruit.instance.getCoinCaught().ToString();
        UserManager.instance.addCoinAmount(Fruit.instance.getCoinCaught());

        StageManager stages = FindAnyObjectByType<StageManager>();
        AnalyticsManager.Record(new CustomEvent("runEnded")
        {
            { "score", score },
            { "coinsCollected", Fruit.instance.getCoinCaught() },
            { "runSeconds", Time.timeSinceLevelLoad },
            { "stageReached", stages != null ? stages.currentStage : "" },
            { "usedJoystick", Fruit.instance.GetComponent<FruitInput>().joystick },
        });

        if (score > SaveManager.LoadHighScore())
        {
            SaveManager.SaveHighScore(score);
            // guests and offline players keep it pending until the next login
            if (LeaderboardManager.instance != null) LeaderboardManager.instance.PushHighScore();
        }
    }

    public void restart()
    {
        TransitionManager.instance.startTransition(2); // via the loading screen
    }

    public void menu()
    {
        TransitionManager.instance.startTransition(0);
    }
}
