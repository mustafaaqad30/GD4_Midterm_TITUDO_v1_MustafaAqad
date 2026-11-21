
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TutorialShopUI : MonoBehaviour
{
    [Header("Tutorial")]
    [SerializeField] private TutorialShopSystem shop;

    [Header("Original Shop UI")]
    [SerializeField] private GameObject shopPanel;
    [SerializeField] private TMP_Text countdownText;
    [SerializeField] private Button skipButton;

    [Header("Three Skill Cards")]
    [SerializeField] private TMP_Text[] skillNames = new TMP_Text[3];
    [SerializeField] private TMP_Text[] skillDescriptions = new TMP_Text[3];
    [SerializeField] private TMP_Text[] skillPrices = new TMP_Text[3];
    [SerializeField] private Button[] buyButtons = new Button[3];

    [Header("Refresh")]
    [SerializeField] private Button refreshButton;

    private void Awake()
    {
        if (shop == null)
            shop = GetComponent<TutorialShopSystem>();

        if (shopPanel != null)
            shopPanel.SetActive(false);

        for (int i = 0; i < buyButtons.Length; i++)
        {
            int slot = i;

            if (buyButtons[i] != null)
                buyButtons[i].onClick.AddListener(
                    () => Buy(slot));
        }

        if (refreshButton != null)
            refreshButton.onClick.AddListener(Refresh);

        if (skipButton != null)
            skipButton.onClick.AddListener(Skip);
    }

    private void Update()
    {
        if (shop == null || shopPanel == null)
            return;

        bool open = shop.IsOpen;

        if (shopPanel.activeSelf != open)
            shopPanel.SetActive(open);

        if (!open)
            return;

        if (countdownText != null)
        {
            countdownText.text = shop.GuidedPurchaseRequired
                ? "BUY: " +
                  TutorialShopSystem.SkillNames[shop.RequiredSkill]
                : "CHOOSE A SKILL";
        }

        if (skipButton != null)
            skipButton.gameObject.SetActive(
                !shop.GuidedPurchaseRequired);

        if (refreshButton != null)
        {
            refreshButton.interactable =
                !shop.GuidedPurchaseRequired &&
                shop.GetRemainingMana() >= 2;
        }

        for (int i = 0; i < 3; i++)
        {
            int id = shop.Offers[i];

            bool valid =
                id >= 0 &&
                id < TutorialShopSystem.SkillNames.Length;

            if (i < skillNames.Length && skillNames[i] != null)
                skillNames[i].text = valid
                    ? TutorialShopSystem.SkillNames[id] : "";

            if (i < skillDescriptions.Length &&
                skillDescriptions[i] != null)
                skillDescriptions[i].text = valid
                    ? TutorialShopSystem.SkillDescriptions[id] : "";

            if (i < skillPrices.Length && skillPrices[i] != null)
                skillPrices[i].text = valid
                    ? TutorialShopSystem.SkillCosts[id] + " Mana"
                    : "";

            if (i < buyButtons.Length && buyButtons[i] != null)
            {
                bool allowed = valid &&
                    shop.GetRemainingMana() >=
                    TutorialShopSystem.SkillCosts[id];

                if (shop.GuidedPurchaseRequired)
                    allowed &= id == shop.RequiredSkill;

                buyButtons[i].interactable = allowed;
            }
        }
    }

    private void Buy(int slot)
    {
        if (shop != null)
            shop.Buy(slot);
    }

    private void Refresh()
    {
        if (shop != null)
            shop.Refresh();
    }

    private void Skip()
    {
        if (shop != null)
            shop.Close();
    }

    private void OnDestroy()
    {
        if (shopPanel != null)
            shopPanel.SetActive(false);
    }
}
