
using System;
using UnityEngine;

public class TutorialShopSystem : MonoBehaviour
{
    public static readonly string[] SkillNames =
    {
        "Skill Destroyer",
        "Target Breaker",
        "Double Draw",
        "Turn Block",
        "Total Booster",
        "Second Chance"
    };

    public static readonly int[] SkillCosts =
    {
        3, 3, 4, 6, 5, 3
    };

    public static readonly string[] SkillDescriptions =
    {
        "Destroy one skill owned by your opponent.",
        "Reduce the Target by 3.",
        "Draw one additional number card.",
        "Block the opponent's next turn.",
        "Add 1 to 5 points to the opponent's total.",
        "Cancel one draw that would exceed the Target."
    };

    public bool IsOpen { get; private set; }
    public bool GuidedPurchaseRequired => requiredSkill >= 0;
    public int RequiredSkill => requiredSkill;
    public int[] Offers { get; private set; } = { -1, -1, -1 };

    public event Action<int> SkillPurchased;

    private int mana;
    private int requiredSkill = -1;
    private bool purchased;

    public void Open(int currentMana, float duration = 0f)
    {
        mana = Mathf.Clamp(currentMana, 0, 20);
        purchased = false;
        IsOpen = true;
        RollOffers();
    }

    public void SetRequiredSkill(int skillId)
    {
        requiredSkill =
            skillId >= 0 && skillId < SkillNames.Length
            ? skillId : -1;

        if (IsOpen)
            RollOffers();
    }

    public void SetGuidedPurchase(bool required)
    {
        SetRequiredSkill(required ? 1 : -1);
    }

    public bool Buy(int slot)
    {
        if (!IsOpen || purchased || slot < 0 || slot >= 3)
            return false;

        int id = Offers[slot];

        if (id < 0 || id >= SkillCosts.Length)
            return false;

        if (requiredSkill >= 0 && id != requiredSkill)
            return false;

        if (mana < SkillCosts[id])
            return false;

        mana -= SkillCosts[id];
        purchased = true;

        SkillPurchased?.Invoke(id);
        ForceClose();
        return true;
    }

    public bool Refresh()
    {
        if (!IsOpen || purchased ||
            requiredSkill >= 0 || mana < 2)
            return false;

        mana -= 2;
        RollOffers();
        return true;
    }

    public void Close()
    {
        if (GuidedPurchaseRequired && !purchased)
            return;

        ForceClose();
    }

    public void ForceClose()
    {
        IsOpen = false;
    }

    public int GetRemainingMana()
    {
        return mana;
    }

    private void RollOffers()
    {
        int[] pool = { 0, 1, 2, 3, 4, 5 };

        for (int i = pool.Length - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (pool[i], pool[j]) = (pool[j], pool[i]);
        }

        for (int i = 0; i < 3; i++)
            Offers[i] = pool[i];

        if (requiredSkill >= 0)
            Offers[0] = requiredSkill;

        // Avoid duplicate offers.
        for (int i = 1; i < 3; i++)
        {
            for (int j = 0; j < i; j++)
            {
                if (Offers[i] == Offers[j])
                {
                    for (int candidate = 0; candidate < 6; candidate++)
                    {
                        bool used = false;

                        for (int k = 0; k < i; k++)
                        {
                            if (Offers[k] == candidate)
                                used = true;
                        }

                        if (!used)
                        {
                            Offers[i] = candidate;
                            break;
                        }
                    }
                }
            }
        }
    }
}
