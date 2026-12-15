using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Unit : MonoBehaviour
{

    public string unitName;
    public int unitLevel;
    public bool isPlayerTeam;

    [Header("stats")]
    public int attackPower;
    public int magicPower;
    public int speed;
    public int def;

    // Combat values
    public float accuracy;

    public int maxHP;
    public int currentHP;
    public int maxMP;
    public int currentMP;
    public int maxDEF;
    public int currentDEF;

    public bool hasActed;
    public bool isDead;

    // Broadcaster to update health
    public event Action<int, int> OnHealthChanged;

    void Start()
    {
        currentHP = maxHP;
        currentMP = maxMP;
        currentDEF = maxDEF;
        OnHealthChanged?.Invoke(currentHP, maxHP);
    }

    public void Damaged(int dmage)
    {
        // dmage variable makes uses of attacker's power
        currentHP = Mathf.Max(0, currentHP - dmage); // Stops negative HP from appearing
        OnHealthChanged?.Invoke(currentHP, maxHP);

        if (currentHP <= 0)
        {
            isDead = true;
            if (isDead == true)
            {
                StopAllCoroutines();
                gameObject.SetActive(false);
            }
        }
    }

    public void Heal(int health)
    {
        if (currentHP > 0)
        {
            currentHP = Mathf.Min(maxHP, currentHP + health); // Prevenets excess HP from being added to unit
            OnHealthChanged?.Invoke(currentHP, maxHP);
        }
    }

    public void DefBuff(int defBoost)
    {
        currentDEF += defBoost;
    }

    public void ResetTurn()
    {
        hasActed = false;
    }

    public bool DodgeChance(int dodgeChance)
    {
        // subtract dodge chance value (speed) of target from attack chance which is 100 then add back
        accuracy = 1f - (dodgeChance / 100f);

        // Stops unit from being 100% untouchable
        accuracy = Mathf.Clamp(accuracy, 0.1f, 0.95f);

        if (accuracy < UnityEngine.Random.Range(0.1f, 1f)) 
        {
            return true; // dodge 
        }

        return false; // Continue with hit
    }
}
