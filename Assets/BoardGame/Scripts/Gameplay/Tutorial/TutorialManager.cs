
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Services.Authentication;

[RequireComponent(typeof(TutorialShopSystem))]
public class TutorialManager : MonoBehaviour
{
    [Header("Number Cards")]
    [SerializeField] private GameObject cardPrefab;
    [SerializeField] private Transform playerCardsPoint;
    [SerializeField] private Transform botCardsPoint;
    [SerializeField] private float cardSpacing = 1.2f;

    [Header("Skill Cards")]
    [SerializeField] private GameObject skillCardPrefab;
    [SerializeField] private Transform playerSkillsHolder;
    [SerializeField] private Transform opponentSkillsHolder;
    [SerializeField] private float skillSpacing = 0.85f;

    [Header("Skill Destroyer")]
    [SerializeField] private TutorialDestroyerCamera destroyerCamera;

    [Header("Optional Text")]
    [SerializeField] private TMP_Text instructionText;
    [SerializeField] private TMP_Text totalText;
    [SerializeField] private TMP_Text targetText;

    [Header("Settings")]
    [SerializeField] private float botDelay = 1.2f;
    [SerializeField] private string mainMenuScene = "MainMenu";

    private enum Stage
    {
        Welcome,
        Target,
        Cards,
        Draw,
        Pass,
        Mana,
        SkillBuy,
        SkillUse,
        DestroyerSelect,
        PassiveOne,
        PassiveTwo,
        PassiveThree,
        GuidedComplete,
        RoundTwo,
        RoundTwoComplete,
        Finished
    }

    private Stage stage;
    private TutorialShopSystem shop;

    private readonly List<GameObject> numberCards = new();
    private readonly List<GameObject> playerSkillCards = new();
    private readonly List<GameObject> opponentSkillCards = new();

    private readonly List<int> playerSkills = new();
    private readonly List<int> opponentSkills = new();

    private readonly int[] lessonSkills =
    {
        1, 0, 2, 3, 4, 5
    };

    private int lessonIndex;
    private int target;
    private int playerTotal;
    private int botTotal;
    private int botVisible;
    private int playerMana;
    private int botMana;
    private int playerLastCard;
    private int botLastCard;
    private int passes;
    private int turnNumber;

    private bool playerTurn;
    private bool botBusy;
    private bool roundEnded;
    private bool secondChance;
    private bool blockBot;
    private bool shopWasOpen;
    private bool destroyerStartedInRoundTwo;

    private string message = "";

    private GUIStyle titleStyle;
    private GUIStyle textStyle;

    private void Awake()
    {
        shop = GetComponent<TutorialShopSystem>();
    }

    private void Start()
    {
        if (cardPrefab == null ||
            playerCardsPoint == null ||
            botCardsPoint == null ||
            skillCardPrefab == null ||
            playerSkillsHolder == null ||
            opponentSkillsHolder == null ||
            destroyerCamera == null)
        {
            Debug.LogError(
                "[Tutorial] Missing Inspector references.");

            enabled = false;
            return;
        }

        if (instructionText != null)
            instructionText.gameObject.SetActive(false);

        if (totalText != null)
            totalText.gameObject.SetActive(false);

        if (targetText != null)
            targetText.gameObject.SetActive(false);

        shop.SkillPurchased += OnSkillPurchased;

        StartGuidedTutorial();
    }

    private void StartGuidedTutorial()
    {
        shop.ForceClose();
        shop.SetRequiredSkill(-1);

        ClearAllCards();

        playerSkills.Clear();
        opponentSkills.Clear();

        stage = Stage.Welcome;
        lessonIndex = 0;

        target = 40;
        playerTotal = 0;
        botTotal = 0;
        botVisible = 0;
        playerMana = 2;
        botMana = 2;

        playerLastCard = -1;
        botLastCard = -1;

        passes = 0;
        turnNumber = 0;

        playerTurn = true;
        botBusy = false;
        roundEnded = false;
        secondChance = false;
        blockBot = false;
        shopWasOpen = false;

        message =
            "WELCOME TO TITUDO!\n\n" +
            "ROUND 1/2: Learn the rules and skills.\n" +
            "ROUND 2/2: Play against the computer.\n\n" +
            "Press NEXT to begin.";
    }

    private void Advance()
    {
        switch (stage)
        {
            case Stage.Welcome:
                stage = Stage.Target;

                message =
                    "THE TARGET\n\n" +
                    "Get as close to the Target as possible " +
                    "without exceeding it.\n\n" +
                    "In online games, players propose a Target " +
                    "after a coin toss.\n\n" +
                    "Training Target: 40.";
                break;

            case Stage.Target:
                stage = Stage.Cards;

                DealCards(7, 9, 6, 8);

                message =
                    "SECRET AND PUBLIC CARDS\n\n" +
                    "Each player starts with one secret card " +
                    "and one public card.\n\n" +
                    "Your total includes both cards.\n" +
                    "Your opponent only sees public cards.";
                break;

            case Stage.Cards:
                stage = Stage.Draw;

                message =
                    "DRAW A CARD\n\n" +
                    "Click any NUMBER CARD on the table " +
                    "to draw a new card.\n\n" +
                    "Number cards have values from 1 to 10.";
                break;

            case Stage.Mana:
                StartSkillLesson();
                break;

            case Stage.GuidedComplete:
                StartRoundTwo();
                break;
        }
    }

    private void DealCards(
        int pSecret,
        int pPublic,
        int bSecret,
        int bPublic)
    {
        ClearNumberCards();

        playerTotal = pSecret + pPublic;
        botTotal = bSecret + bPublic;
        botVisible = bPublic;

        playerLastCard = pPublic;
        botLastCard = bPublic;

        SpawnNumberCard(pSecret, true, false);
        SpawnNumberCard(pPublic, true, true);
        SpawnNumberCard(bSecret, false, false);
        SpawnNumberCard(bPublic, false, true);
    }

    private void SpawnNumberCard(
        int value,
        bool isPlayer,
        bool faceUp)
    {
        Transform holder = isPlayer
            ? playerCardsPoint
            : botCardsPoint;

        string prefix = isPlayer
            ? "Tutorial_Player_"
            : "Tutorial_Bot_";

        int index = 0;

        foreach (GameObject existing in numberCards)
        {
            if (existing != null &&
                existing.name.StartsWith(prefix))
            {
                index++;
            }
        }

        GameObject card = Instantiate(
            cardPrefab,
            holder.position +
            holder.right * (index * cardSpacing),
            holder.rotation);

        card.name = prefix + index;

        CardClick onlineClick =
            card.GetComponent<CardClick>();

        if (onlineClick != null)
            onlineClick.enabled = false;

        TutorialCardClick tutorialClick =
            card.GetComponent<TutorialCardClick>();

        if (tutorialClick == null)
        {
            tutorialClick =
                card.AddComponent<TutorialCardClick>();
        }

        tutorialClick.Setup(this);
        tutorialClick.enabled = true;

        TMP_Text label =
            card.GetComponentInChildren<TMP_Text>();

        if (label != null)
        {
            label.text = isPlayer || faceUp
                ? value.ToString()
                : "?";
        }

        numberCards.Add(card);
    }

    public void OnCardClicked()
    {
        OnDeckClicked();
    }

    public void OnDeckClicked()
    {
        if (stage == Stage.Draw)
        {
            AddPlayerCard(6);

            stage = Stage.Pass;

            message =
                "YOU DREW A 6!\n\n" +
                "Your total: " + playerTotal + "\n\n" +
                "PASS ends your action without drawing.\n" +
                "Two consecutive passes end the round.\n\n" +
                "Click the TABLE to PASS.";
            return;
        }

        if (!CanActInRoundTwo())
            return;

        passes = 0;

        int value = Random.Range(1, 11);

        if (AddPlayerCard(value))
            return;

        EndPlayerAction();
    }

    private bool AddPlayerCard(int value)
    {
        int oldTotal = playerTotal;
        int oldLastCard = playerLastCard;
        int oldTarget = target;
        int oldMana = playerMana;

        playerTotal += value;

        SpawnNumberCard(value, true, true);

        ApplyPassive(value, playerLastCard, true);
        playerLastCard = value;

        if (playerTotal > target)
        {
            if (secondChance)
            {
                secondChance = false;

                playerTotal = oldTotal;
                playerLastCard = oldLastCard;
                target = oldTarget;
                playerMana = oldMana;

                RemoveLastNumberCard();

                message =
                    "SECOND CHANCE SAVED YOU!\n\n" +
                    "The busting draw was cancelled.";

                return false;
            }

            if (stage == Stage.RoundTwo)
            {
                EndRoundTwo(
                    false,
                    "You exceeded the Target.");
            }

            return true;
        }

        if (stage == Stage.RoundTwo &&
            botTotal > target)
        {
            EndRoundTwo(
                true,
                "Computer exceeded the Target.");

            return true;
        }

        message =
            "You drew " + value +
            ". Your total: " + playerTotal;

        return false;
    }

    public void PassTurn()
    {
        if (stage == Stage.Pass)
        {
            stage = Stage.Mana;

            message =
                "PASS COMPLETE!\n\n" +
                "Two consecutive passes end a round.\n" +
                "Drawing resets the pass counter.\n\n" +
                "MANA\n\n" +
                "You start with 2 Mana.\n" +
                "Each new turn after the first grants " +
                "2 Mana, up to 20.\n\n" +
                "Training provides extra Mana " +
                "to test every skill.";

            return;
        }

        if (!CanActInRoundTwo())
            return;

        passes++;

        if (passes >= 2)
        {
            ResolveRoundTwo();
            return;
        }

        EndPlayerAction();
    }

    private void StartSkillLesson()
    {
        if (lessonIndex >= lessonSkills.Length)
        {
            PreparePassiveLesson(1);
            return;
        }

        shop.ForceClose();
        shop.SetRequiredSkill(-1);

        ClearSkillCards();

        playerSkills.Clear();
        opponentSkills.Clear();

        int id = lessonSkills[lessonIndex];

        target = 40;
        DealCards(7, 8, 6, 9);

        secondChance = false;
        blockBot = false;

        if (id == 0)
        {
            opponentSkills.Add(3);
            RefreshSkillCards();
        }

        if (id == 5)
        {
            target = 20;
            DealCards(7, 8, 6, 9);
        }

        playerMana = Mathf.Max(
            playerMana,
            TutorialShopSystem.SkillCosts[id]);

        stage = Stage.SkillBuy;

        shop.SetRequiredSkill(id);
        shop.Open(playerMana);
        shopWasOpen = true;

        message =
            "SKILL " + (lessonIndex + 1) + "/6\n\n" +
            TutorialShopSystem.SkillNames[id] + "\n\n" +
            TutorialShopSystem.SkillDescriptions[id] +
            "\n\nBUY this skill in the shop.";
    }

    private void OnSkillPurchased(int id)
    {
        playerMana = shop.GetRemainingMana();

        playerSkills.Add(id);
        RefreshSkillCards();

        if (stage == Stage.SkillBuy &&
            id == lessonSkills[lessonIndex])
        {
            stage = Stage.SkillUse;

            message =
                "SKILL PURCHASED!\n\n" +
                "Click your " +
                TutorialShopSystem.SkillNames[id] +
                " card on the table to use it.";
        }
        else if (stage == Stage.RoundTwo)
        {
            message =
                "Purchased " +
                TutorialShopSystem.SkillNames[id] +
                ".\n\nClick the skill card to use it.";
        }
    }

    public void UseSkill(int index)
    {
        if (index < 0 || index >= playerSkills.Count)
            return;

        int id = playerSkills[index];

        if (stage == Stage.SkillUse)
        {
            if (id != lessonSkills[lessonIndex])
                return;

            if (id == 0)
            {
                BeginDestroyerSelection(false);
                return;
            }

            if (!ApplySkill(id, true))
                return;

            playerSkills.RemoveAt(index);
            RefreshSkillCards();

            if (id == 5)
            {
                AddPlayerCard(10);
            }

            CompleteSkillLesson();
            return;
        }

        if (!CanActInRoundTwo())
            return;

        if (id == 0)
        {
            BeginDestroyerSelection(true);
            return;
        }

        if (!ApplySkill(id, false))
            return;

        playerSkills.RemoveAt(index);
        RefreshSkillCards();

        if (stage != Stage.RoundTwo)
            return;

        if (botTotal > target)
        {
            EndRoundTwo(
                true,
                "Computer exceeded the Target.");
        }
        else if (playerTotal > target)
        {
            EndRoundTwo(
                false,
                "You exceeded the Target.");
        }
    }

    private void BeginDestroyerSelection(bool inRoundTwo)
    {
        if (opponentSkillCards.Count == 0)
        {
            message =
                "Computer has no skill card to destroy.";
            return;
        }

        if (!destroyerCamera.BeginSelection())
        {
            message =
                "Skill Destroyer camera is not configured.";
            return;
        }

        destroyerStartedInRoundTwo = inRoundTwo;
        stage = Stage.DestroyerSelect;

        message =
            "SKILL DESTROYER\n\n" +
            "Click an opponent's skill card " +
            "to destroy it.";
    }

    public void OnOpponentSkillClicked(
        GameObject selectedCard,
        int cardIndex)
    {
        if (stage != Stage.DestroyerSelect ||
            !destroyerCamera.CanSelectCard)
        {
            return;
        }

        if (cardIndex < 0 ||
            cardIndex >= opponentSkillCards.Count ||
            opponentSkillCards[cardIndex] != selectedCard)
        {
            return;
        }

        TMP_Text label =
            selectedCard.GetComponentInChildren<TMP_Text>();

        if (label != null &&
            cardIndex < opponentSkills.Count)
        {
            label.text =
                TutorialShopSystem.SkillNames[
                    opponentSkills[cardIndex]];
        }

        destroyerCamera.ConfirmSelection(
            selectedCard,
            () =>
            {
                if (cardIndex < opponentSkills.Count)
                    opponentSkills.RemoveAt(cardIndex);

                playerSkills.Remove(0);

                RefreshSkillCards();

                if (destroyerStartedInRoundTwo)
                {
                    stage = Stage.RoundTwo;

                    message =
                        "OPPONENT SKILL DESTROYED!\n\n" +
                        "Continue your turn.";
                }
                else
                {
                    CompleteSkillLesson();
                }
            });
    }

    private void CompleteSkillLesson()
    {
        lessonIndex++;

        if (lessonIndex >= lessonSkills.Length)
        {
            PreparePassiveLesson(1);
        }
        else
        {
            StartSkillLesson();
        }
    }

    private bool ApplySkill(int id, bool guided)
    {
        switch (id)
        {
            case 0:
                return false;

            case 1:
                target = Mathf.Max(1, target - 3);

                message =
                    "TARGET BREAKER!\n" +
                    "New Target: " + target;
                break;

            case 2:
                if (AddPlayerCard(
                    guided ? 4 : Random.Range(1, 11)))
                {
                    return true;
                }

                message = "DOUBLE DRAW ACTIVATED!";
                break;

            case 3:
                blockBot = true;

                message =
                    "TURN BLOCK!\n" +
                    "Computer's next turn is blocked.";
                break;

            case 4:
                int boost = guided
                    ? 3
                    : Random.Range(1, 6);

                botTotal += boost;
                botVisible += boost;

                message =
                    "TOTAL BOOSTER!\n" +
                    "Computer gained " + boost + " points.";
                break;

            case 5:
                if (secondChance)
                    return false;

                secondChance = true;

                message =
                    "SECOND CHANCE READY!\n" +
                    "Your next busting draw is protected.";
                break;

            default:
                return false;
        }

        return true;
    }

    private void PreparePassiveLesson(int number)
    {
        shop.ForceClose();
        shop.SetRequiredSkill(-1);

        ClearSkillCards();

        playerSkills.Clear();
        opponentSkills.Clear();

        target = 40;

        if (number == 1)
        {
            stage = Stage.PassiveOne;
            DealCards(5, 1, 6, 8);

            message =
                "PASSIVE: 1 + 1\n\n" +
                "Two consecutive 1 cards grant " +
                "3 bonus points.\n\n" +
                "Press TEST BONUS.";
        }
        else if (number == 2)
        {
            stage = Stage.PassiveTwo;
            DealCards(5, 2, 6, 8);

            message =
                "PASSIVE: 2 + 2\n\n" +
                "Two consecutive 2 cards reduce " +
                "the Target by 2.\n\n" +
                "Press TEST BONUS.";
        }
        else
        {
            stage = Stage.PassiveThree;
            DealCards(5, 3, 6, 8);

            message =
                "PASSIVE: 3 + 3\n\n" +
                "Two consecutive 3 cards grant " +
                "4 Mana.\n\n" +
                "Press TEST BONUS.";
        }
    }

    private void TestPassive()
    {
        if (stage == Stage.PassiveOne)
        {
            AddPlayerCard(1);
            PreparePassiveLesson(2);
        }
        else if (stage == Stage.PassiveTwo)
        {
            AddPlayerCard(2);
            PreparePassiveLesson(3);
        }
        else if (stage == Stage.PassiveThree)
        {
            AddPlayerCard(3);

            stage = Stage.GuidedComplete;

            message =
                "ROUND 1/2 COMPLETE!\n\n" +
                "You learned the rules, skills, " +
                "and passive bonuses.\n\n" +
                "Press NEXT to start ROUND 2/2.";
        }
    }

    private void ApplyPassive(
        int value,
        int previous,
        bool isPlayer)
    {
        if (value != previous)
            return;

        if (value == 1)
        {
            if (isPlayer)
                playerTotal += 3;
            else
            {
                botTotal += 3;
                botVisible += 3;
            }
        }
        else if (value == 2)
        {
            target = Mathf.Max(1, target - 2);
        }
        else if (value == 3)
        {
            if (isPlayer)
                playerMana =
                    Mathf.Min(20, playerMana + 4);
            else
                botMana =
                    Mathf.Min(20, botMana + 4);
        }
    }

    private void StartRoundTwo()
    {
        shop.ForceClose();
        shop.SetRequiredSkill(-1);

        ClearSkillCards();

        playerSkills.Clear();
        opponentSkills.Clear();

        stage = Stage.RoundTwo;

        roundEnded = false;
        botBusy = false;
        playerTurn = true;

        passes = 0;
        turnNumber = 0;

        secondChance = false;
        blockBot = false;

        target = Random.Range(35, 51);

        playerMana = 2;
        botMana = 2;

        DealCards(
            Random.Range(1, 11),
            Random.Range(1, 11),
            Random.Range(1, 11),
            Random.Range(1, 11));

        BeginPlayerTurn();
    }

    private void BeginPlayerTurn()
    {
        if (roundEnded)
            return;

        playerTurn = true;
        turnNumber++;

        if (turnNumber > 1)
        {
            playerMana =
                Mathf.Min(20, playerMana + 2);
        }

        shop.SetRequiredSkill(-1);
        shop.Open(playerMana);
        shopWasOpen = true;

        message =
            "YOUR TURN\n\n" +
            "Buy a skill or skip the shop.\n\n" +
            "Click a number card to draw.\n" +
            "Click your skill card to use it.\n" +
            "Click the table to PASS.";
    }

    private bool CanActInRoundTwo()
    {
        return stage == Stage.RoundTwo &&
               playerTurn &&
               !botBusy &&
               !roundEnded &&
               !shop.IsOpen;
    }

    private void EndPlayerAction()
    {
        playerTurn = false;
        StartCoroutine(BotTurn());
    }

    private IEnumerator BotTurn()
    {
        botBusy = true;

        yield return new WaitForSeconds(botDelay);

        if (roundEnded)
        {
            botBusy = false;
            yield break;
        }

        if (blockBot)
        {
            blockBot = false;
            passes = 0;

            message = "COMPUTER TURN BLOCKED!";
        }
        else
        {
            int distance = target - botTotal;

            bool shouldPass =
                distance <= 5 ||
                (distance <= 10 &&
                 Random.value < 0.6f);

            if (shouldPass)
            {
                passes++;
                message = "Computer passed.";

                if (passes >= 2)
                {
                    botBusy = false;
                    ResolveRoundTwo();
                    yield break;
                }
            }
            else
            {
                passes = 0;

                int value = Random.Range(1, 11);

                botTotal += value;
                botVisible += value;

                SpawnNumberCard(
                    value, false, true);

                ApplyPassive(
                    value, botLastCard, false);

                botLastCard = value;

                message =
                    "Computer drew " + value + ".";

                if (botTotal > target)
                {
                    botBusy = false;

                    EndRoundTwo(
                        true,
                        "Computer exceeded the Target.");

                    yield break;
                }

                if (playerTotal > target)
                {
                    botBusy = false;

                    EndRoundTwo(
                        false,
                        "Target changed and you exceeded it.");

                    yield break;
                }
            }
        }

        botBusy = false;
        BeginPlayerTurn();
    }

    private void ResolveRoundTwo()
    {
        int playerDistance = target - playerTotal;
        int botDistance = target - botTotal;

        if (playerDistance < botDistance)
        {
            EndRoundTwo(
                true,
                "You are closer to the Target.");
        }
        else if (botDistance < playerDistance)
        {
            EndRoundTwo(
                false,
                "Computer is closer to the Target.");
        }
        else
        {
            EndRoundTwo(
                null,
                "Both players are equally close.");
        }
    }

    private void EndRoundTwo(
        bool? playerWon,
        string reason)
    {
        roundEnded = true;
        playerTurn = false;

        shop.ForceClose();

        stage = Stage.RoundTwoComplete;

        string result = !playerWon.HasValue
            ? "DRAW! +5 EACH"
            : playerWon.Value
                ? "YOU WIN! +10"
                : "COMPUTER WINS! +10";

        message =
            result + "\n\n" +
            reason + "\n\n" +
            "Your total: " + playerTotal + "\n" +
            "Computer total: " + botTotal + "\n" +
            "Target: " + target + "\n\n" +
            "Tutorial completed!";
    }

    private void FinishTutorial()
    {
        if (!AuthenticationService.Instance.IsSignedIn)
        {
            message =
                "Cannot save tutorial completion.\n" +
                "Please sign in first.";
            return;
        }

        string playerId =
            AuthenticationService.Instance.PlayerId;

        PlayerLoginManager.MarkTutorialCompleted(
            playerId);

        Debug.Log(
            "[Tutorial] Completion saved.");

        SceneManager.LoadScene(mainMenuScene);
    }

    private void RefreshSkillCards()
    {
        ClearSkillCardObjects();

        SpawnSkillCollection(
            playerSkills,
            playerSkillsHolder,
            playerSkillCards,
            false);

        SpawnSkillCollection(
            opponentSkills,
            opponentSkillsHolder,
            opponentSkillCards,
            true);
    }

    private void SpawnSkillCollection(
        List<int> skills,
        Transform holder,
        List<GameObject> visuals,
        bool isOpponent)
    {
        for (int i = 0; i < skills.Count; i++)
        {
            GameObject card = Instantiate(
                skillCardPrefab, holder);

            card.transform.localPosition =
                Vector3.right * (i * skillSpacing);

            card.transform.localRotation =
                Quaternion.identity;

            card.transform.localScale =
                skillCardPrefab.transform.localScale;

            card.name = isOpponent
                ? "Tutorial_BotSkill_" + i
                : "Tutorial_PlayerSkill_" + i;

            TMP_Text label =
                card.GetComponentInChildren<TMP_Text>();

            if (label != null)
            {
                label.text = isOpponent
                    ? "?"
                    : TutorialShopSystem.SkillNames[
                        skills[i]];
            }

            SkillCardClick onlineClick =
                card.GetComponent<SkillCardClick>();

            if (onlineClick != null)
                onlineClick.enabled = false;

            TutorialSkillCardClick tutorialClick =
                card.GetComponent<TutorialSkillCardClick>();

            if (tutorialClick == null)
            {
                tutorialClick =
                    card.AddComponent<TutorialSkillCardClick>();
            }

            tutorialClick.Setup(
                this, i, isOpponent);

            visuals.Add(card);
        }
    }

    private void ClearSkillCardObjects()
    {
        foreach (GameObject card in playerSkillCards)
        {
            if (card != null)
                Destroy(card);
        }

        foreach (GameObject card in opponentSkillCards)
        {
            if (card != null)
                Destroy(card);
        }

        playerSkillCards.Clear();
        opponentSkillCards.Clear();
    }

    private void ClearSkillCards()
    {
        ClearSkillCardObjects();
    }

    private void RemoveLastNumberCard()
    {
        if (numberCards.Count == 0)
            return;

        int index = numberCards.Count - 1;

        if (numberCards[index] != null)
            Destroy(numberCards[index]);

        numberCards.RemoveAt(index);
    }

    private void ClearNumberCards()
    {
        foreach (GameObject card in numberCards)
        {
            if (card != null)
                Destroy(card);
        }

        numberCards.Clear();
    }

    private void ClearAllCards()
    {
        ClearNumberCards();
        ClearSkillCards();
    }

    private void Update()
    {
        if (shopWasOpen && !shop.IsOpen)
        {
            shopWasOpen = false;
            playerMana = shop.GetRemainingMana();

            if (stage == Stage.RoundTwo &&
                !roundEnded)
            {
                message =
                    "YOUR TURN\n\n" +
                    "Click a number card to draw.\n" +
                    "Click a skill card to use it.\n" +
                    "Click the table to PASS.";
            }
        }
    }

    private void OnDestroy()
    {
        if (shop != null)
        {
            shop.SkillPurchased -= OnSkillPurchased;
        }

        ClearAllCards();
    }

    private void SetupStyles()
    {
        if (titleStyle != null)
            return;

        titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 21,
            fontStyle = FontStyle.Bold,
            normal = { textColor = Color.white }
        };

        textStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 16,
            wordWrap = true,
            normal = { textColor = Color.white }
        };
    }

    private void OnGUI()
    {
        SetupStyles();

        float width =
            Mathf.Min(420f, Screen.width - 20f);

        GUILayout.BeginArea(
            new Rect(
                10f, 10f,
                width, Screen.height - 20f),
            GUI.skin.box);

        GUILayout.Label(
            stage == Stage.RoundTwo ||
            stage == Stage.RoundTwoComplete ||
            stage == Stage.Finished
                ? "TITUDO | ROUND 2/2"
                : "TITUDO | ROUND 1/2",
            titleStyle);

        GUILayout.Label(
            "TARGET: " + target,
            titleStyle);

        GUILayout.Label(
            "YOUR TOTAL: " + playerTotal +
            " | BOT VISIBLE: " + botVisible,
            textStyle);

        GUILayout.Label(
            "YOUR MANA: " + playerMana +
            " | BOT MANA: " + botMana,
            textStyle);

        GUILayout.Space(12);

        GUILayout.Label(message, textStyle);

        GUILayout.Space(15);

        switch (stage)
        {
            case Stage.Welcome:
            case Stage.Target:
            case Stage.Cards:
            case Stage.Mana:
            case Stage.GuidedComplete:

                if (GUILayout.Button(
                    "NEXT",
                    GUILayout.Height(45)))
                {
                    Advance();
                }
                break;

            case Stage.Draw:
                GUILayout.Label(
                    "CLICK A NUMBER CARD TO DRAW",
                    textStyle);
                break;

            case Stage.Pass:
                GUILayout.Label(
                    "CLICK THE TABLE TO PASS",
                    textStyle);
                break;

            case Stage.SkillBuy:
                GUILayout.Label(
                    "BUY THE REQUIRED SKILL",
                    textStyle);
                break;

            case Stage.SkillUse:
                GUILayout.Label(
                    "CLICK YOUR SKILL CARD TO USE IT",
                    textStyle);
                break;

            case Stage.DestroyerSelect:
                GUILayout.Label(
                    "CLICK AN OPPONENT SKILL CARD",
                    textStyle);
                break;

            case Stage.PassiveOne:
            case Stage.PassiveTwo:
            case Stage.PassiveThree:

                if (GUILayout.Button(
                    "TEST BONUS",
                    GUILayout.Height(45)))
                {
                    TestPassive();
                }
                break;

            case Stage.RoundTwo:

                if (shop.IsOpen)
                {
                    GUILayout.Label(
                        "CHOOSE A SKILL IN THE SHOP",
                        textStyle);
                }
                else
                {
                    GUILayout.Label(
                        "CLICK A NUMBER CARD TO DRAW",
                        textStyle);

                    GUILayout.Label(
                        "CLICK YOUR SKILL CARD TO USE IT",
                        textStyle);

                    GUILayout.Label(
                        "CLICK THE TABLE TO PASS",
                        textStyle);
                }
                break;

            case Stage.RoundTwoComplete:
            case Stage.Finished:

                if (GUILayout.Button(
                    "FINISH TUTORIAL",
                    GUILayout.Height(45)))
                {
                    stage = Stage.Finished;
                    FinishTutorial();
                }
                break;
        }

        GUILayout.EndArea();
    }
}
