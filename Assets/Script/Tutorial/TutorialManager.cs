using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TutorialManager : MonoBehaviour
{
    private const string TutorialCompletedKey = "TutorialCompleted";

    // Các bước tutorial
    private const int StepMove = 0;
    private const int StepShoot = 1;
    private const int StepSurvive = 2;
    private const int StepCollectable = 3;

    // Từ bước này trở đi, nút Next đổi thành "Hoàn thành" và bấm sẽ đóng tutorial.
    // (Bước Collectable chỉ hiện khi vật phẩm thật sự xuất hiện nên không đi tới bằng Next.)
    private const int LastManualStep = StepSurvive;

    public static TutorialManager Instance { get; private set; }

    [Header("Tutorial UI")]
    [SerializeField] private GameObject tutorialPanel;
    [SerializeField] private TMP_Text tutorialTitle;
    [SerializeField] private TMP_Text tutorialText;
    [SerializeField] private Button nextButton;
    [SerializeField] private Button skipButton;

    [Header("Tutorial Settings")]
    [SerializeField] private bool enableTutorial = true;

    [Tooltip("Bật để test lại tutorial dù đã hoàn thành trước đó.")]
    [SerializeField] private bool forceShowTutorial = false;

    [Header("Chữ trên nút Next")]
    [SerializeField] private string nextLabel = "Next";
    [SerializeField] private string finishLabel = "Finish";

    private int currentStep;
    private bool tutorialActive;

    private readonly string[] titles =
    {
        "DI CHUYỂN",
        "NGẮM VÀ BẮN",
        "SỐNG SÓT",
        "COLLECTABLE"
    };

    private readonly string[] messages =
    {
        "Dùng WASD hoặc phím mũi tên để di chuyển. Hãy thử di chuyển nhân vật!",
        "Di chuyển để ngắm về phía zombie, sau đó nhấn chuột trái để bắn!",
        "Theo dõi thanh máu, né zombie và tiêu diệt chúng để sống sót!",
        "Một vật phẩm vừa xuất hiện! Di chuyển đến gần nó để nhặt. Vật phẩm có thể giúp bạn hồi phục hoặc tăng sức mạnh vũ khí!"
    };

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError("Có nhiều hơn một TutorialManager trong scene!", this);
            enabled = false;
            return;
        }

        Instance = this;

        // Next: sang bước kế tiếp (bước cuối thì đóng tutorial).
        if (nextButton != null)
            nextButton.onClick.AddListener(NextStep);

        // Skip: đóng tutorial ngay.
        if (skipButton != null)
            skipButton.onClick.AddListener(FinishTutorial);

        if (tutorialPanel != null)
            tutorialPanel.SetActive(false);

        // Tắt tutorial hoàn toàn trong Inspector.
        if (!enableTutorial)
            return;

        // Nếu đã hoàn thành thì không hiện lại, trừ khi đang bật chế độ test.
        if (!forceShowTutorial &&
            PlayerPrefs.GetInt(TutorialCompletedKey, 0) == 1)
        {
            return;
        }

        tutorialActive = true;
        currentStep = StepMove;

        if (tutorialPanel != null)
            tutorialPanel.SetActive(true);

        ShowCurrentStep();
    }

    private void ShowCurrentStep()
    {
        if (currentStep < 0 || currentStep >= messages.Length)
            return;

        if (tutorialTitle != null)
            tutorialTitle.text = titles[currentStep];

        if (tutorialText != null)
            tutorialText.text = messages[currentStep];

        if (nextButton != null)
        {
            TMP_Text buttonText = nextButton.GetComponentInChildren<TMP_Text>();

            if (buttonText != null)
                buttonText.text = currentStep >= LastManualStep ? finishLabel : nextLabel;
        }
    }

    // Bấm Next: sang bước kế tiếp, hoặc đóng tutorial nếu đã tới bước cuối.
    private void NextStep()
    {
        if (!tutorialActive)
            return;

        if (currentStep >= LastManualStep)
        {
            FinishTutorial();
            return;
        }

        currentStep++;
        ShowCurrentStep();
    }

    // Bước 1 -> 2: Người chơi bắt đầu di chuyển.
    public void NotifyMovement()
    {
        if (!tutorialActive || currentStep != StepMove)
            return;

        currentStep = StepShoot;
        ShowCurrentStep();
    }

    // Bước 2 -> 3: Người chơi thực sự bắn đạn.
    public void NotifyShot()
    {
        if (!tutorialActive || currentStep != StepShoot)
            return;

        currentStep = StepSurvive;
        ShowCurrentStep();
    }

    // Collectable xuất hiện: chuyển thẳng sang hướng dẫn nhặt vật phẩm.
    public void NotifyCollectableSpawned()
    {
        if (!tutorialActive || currentStep == StepCollectable)
            return;

        currentStep = StepCollectable;
        ShowCurrentStep();
    }

    public void NotifyCollectablePickedUp()
    {
        if (!tutorialActive || currentStep != StepCollectable)
            return;

        FinishTutorial();
    }

    public void FinishTutorial()
    {
        if (!tutorialActive)
            return;

        tutorialActive = false;

        // Khi test, không ghi đè trạng thái hoàn thành đã lưu.
        if (!forceShowTutorial)
        {
            PlayerPrefs.SetInt(TutorialCompletedKey, 1);
            PlayerPrefs.Save();
        }

        if (tutorialPanel != null)
            tutorialPanel.SetActive(false);
    }

    private void OnDestroy()
    {
        if (nextButton != null)
            nextButton.onClick.RemoveListener(NextStep);

        if (skipButton != null)
            skipButton.onClick.RemoveListener(FinishTutorial);

        if (Instance == this)
            Instance = null;
    }
}