using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.PackageManager;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum CombatState { START, PLAYER_PHASE, ENEMY_PHASE, EXECUTION_PHASE, NEXT_WAVE, WON, LOST}

[System.Serializable]
public class EnemyWave
{
    public string waveName;
    public List<GameObject> enemyPrefabs;
}

public class CombatSystem : MonoBehaviour
{
    public CombatTextManager combatTextManager;
    public CombatState currentState;
    public CombatUI combatUI;

    // event announcers
    public event Action<CombatState> OnPhaseChanged;
    public event Action<CombatAction, bool> OnActionExecuted;

    [Header("Spawn Battle Stations")]
    public Transform[] playerSpawnPoints;
    public Transform[] enemySpawnPoints;

    [Header("Team Prefabs (Data Sources")]
    public List<GameObject> playerPrefabs;
    public List<EnemyWave> waves;
    //public List<GameObject> enemyPrefabs;

    [Header("RunTime Active Teams")]
    [HideInInspector] public List<Unit> playerTeam = new List<Unit>();
    [HideInInspector] public List<Unit> enemyTeam = new List<Unit>();

    // Used to know where to spawn units
    public Transform playerBattleStation;
    public Transform enemyBattleStation;

    // Tracker(s) of player actions
    private List<CombatAction> actionQueue = new List<CombatAction>();
    public int currentPlayerIndex;
    public int currentWaveIndex;

    // Start is called before the first frame update
    void Start()
    {
        currentState = CombatState.START;
        StartCoroutine(SetupBattle());
    }

    // Sets up area but units and their info are independent from combat system
    IEnumerator SetupBattle()
    {
        // Remove old data
        playerTeam.Clear();
        enemyTeam.Clear();

        // Spawn Player Units at locations
        for (int i = 0; i < playerPrefabs.Count; i++)
        {
            if (i >= playerSpawnPoints.Length) break;

            // Spawns party member while gettings their stats
            GameObject spawnedUnit = Instantiate(playerPrefabs[i], playerSpawnPoints[i].position, Quaternion.identity);
            Unit unitInfo = spawnedUnit.GetComponent<Unit>();

            if (unitInfo != null)
            {
                playerTeam.Add(unitInfo);
            }
        }

        // Spawn Enemy Units at locations
        currentWaveIndex = 0;
        SpawnEnemyWave(currentWaveIndex);
        /* for (int i = 0; i < enemyPrefabs.Count; i++)
        {
            if (i >= enemySpawnPoints.Length) break;

            GameObject spawnedUnit = Instantiate(enemyPrefabs[i], enemySpawnPoints[i].position, Quaternion.identity);

            Unit unitInfo = spawnedUnit.GetComponent<Unit>();

            if (unitInfo != null)
            {
                enemyTeam.Add(unitInfo);
            }
        }
        */

        if (combatTextManager != null)
        {
            combatTextManager.InitializeStatusUI();
        }

        yield return new WaitForSeconds(2f); // Waits a bit before player phase

        ChangeState(CombatState.PLAYER_PHASE);
    }

    // New wave function
    private void SpawnEnemyWave(int waveIndex)
    {
        foreach (Unit oldEnemy in enemyTeam)
        {
            if (oldEnemy != null)
            {
                Destroy(oldEnemy.gameObject);
            }
        }

        enemyTeam.Clear();

        if (waveIndex < 0 || waveIndex >= waves.Count) return;

        List<GameObject> wavePrefabs = waves[waveIndex].enemyPrefabs;

        for (int i = 0; i <wavePrefabs.Count; i++)
        {
            if (i >= enemySpawnPoints.Length) break;

            GameObject spawnedUnit = Instantiate(wavePrefabs[i], enemySpawnPoints[i].position, Quaternion.identity);
            Unit unitInfo = spawnedUnit.GetComponent<Unit>();

            if (unitInfo != null)
            {
                enemyTeam.Add(unitInfo);
            }
        }
    }

    public void ChangeState(CombatState newState)
    {
        currentState = newState;
        OnPhaseChanged?.Invoke(currentState); // Broadcast the new phase to all listeners

        switch (currentState)
        {
            case CombatState.PLAYER_PHASE:
                StartPlayerPhase();
                break;

            case CombatState.ENEMY_PHASE:
                StartEnemyPhase();
                break;

            case CombatState.EXECUTION_PHASE:
                StartCoroutine(ExecutionPhase());
                break;

            case CombatState.NEXT_WAVE:
                StartCoroutine(TransitionToNextWave());
                break;

            case CombatState.WON:
                WonPhase();
                break;

            case CombatState.LOST:
                LostPhase();
                break;
        }
    }

    IEnumerator TransitionToNextWave()
    {
        actionQueue.Clear();

        yield return new WaitForSeconds(1.5f);

        SpawnEnemyWave(currentWaveIndex);
        
        yield return new WaitForSeconds(1f);

        ChangeState(CombatState.PLAYER_PHASE);
    }

    void StartPlayerPhase()
    {
        actionQueue.Clear();
        currentPlayerIndex = 0;

        // Rest player flages for having acted
        foreach (Unit p in playerTeam) p.ResetTurn();
        foreach (Unit e in enemyTeam) e.ResetTurn();

        NextPlayer();
    }

    // Logic for switching to next party member and when to switch to enemy turn
    void NextPlayer()
    {
        combatUI.actionMenuPanel.SetActive(true);

        while (currentPlayerIndex < playerTeam.Count)
        {
            Unit unit = playerTeam[currentPlayerIndex];

            if (unit != null && !unit.isDead)
                break;

            currentPlayerIndex++;
        }

        if (currentPlayerIndex >= playerTeam.Count)
        {
            combatUI.actionMenuPanel.SetActive(false);
            ChangeState(CombatState.ENEMY_PHASE);
            return;
        }

        Unit activePlayer = playerTeam[currentPlayerIndex];

        Debug.Log($"Select action for {activePlayer.name}");
    }

    public void OnplayerActionChosen(string actionType, Unit target)
    {
        if (currentState != CombatState.PLAYER_PHASE) return;

        if (currentPlayerIndex >= playerTeam.Count) return;

        Unit activePlayer = playerTeam[currentPlayerIndex];

        if (activePlayer == null || activePlayer.isDead || activePlayer.hasActed) return;

        if (target == null || target.isDead) return;

        actionQueue.Add(new CombatAction
        {
            actor = activePlayer,
            target = target,
            actionType = actionType,
            speedPriority = activePlayer.speed
        });
        
        activePlayer.hasActed = true;

        currentPlayerIndex++;
        NextPlayer();
    }

    /// <summary>
    /// End of Player Phase
    /// </summary>

    void StartEnemyPhase()
    {
        List<Unit> livingPlayers = playerTeam.Where(p => !p.isDead).ToList();

        foreach (Unit enemy in enemyTeam)
        {
            if (enemy.isDead || livingPlayers.Count == 0) continue;

            Unit randomTarget = livingPlayers[UnityEngine.Random.Range(0, livingPlayers.Count)];
            enemy.hasActed = true;

            actionQueue.Add(new CombatAction
            {
                actor = enemy,
                target = randomTarget,
                actionType = "Attack",
                speedPriority = enemy.speed
            });
        }

        Debug.Log("Enemies acted");
        ChangeState(CombatState.EXECUTION_PHASE);
    }
    
    /// <summary>
    /// End of Enemy Phase
    /// </summary>
 
    IEnumerator ExecutionPhase()
    {
        // Sorted using speedPriority
        actionQueue = actionQueue.OrderByDescending(a => a.speedPriority).ToList();

        foreach (CombatAction action in actionQueue)
        {
            if (action.actor.isDead) continue;

            if (action.target == null || action.target.isDead)
            {
                List<Unit> fallbackTeam = action.target.isPlayerTeam ? playerTeam : enemyTeam;
                action.target = fallbackTeam.FirstOrDefault(u => u != null && !u.isDead);

                if (action.target == null) continue;
            }

            Debug.Log($"{action.actor.unitName} (Speed {action.speedPriority}) uses {action.actionType} on {action.target.unitName}!");

            // Perform current character action
            PerformAction(action);

            yield return new WaitForSeconds(1.5f);

            if (CheckForBattleEnd()) yield break;
        }

        // Returns to player combat after all calculations done
        ChangeState(CombatState.PLAYER_PHASE);
    }

    public void updateStatus()
    {
        
    }

    private void PerformAction(CombatAction action)
    {
        bool wasDodged = false;

        switch (action.actionType)
        {
            case "Attack":
                if (action.target.DodgeChance(action.target.speed))
                {
                    wasDodged = true;
                    Debug.Log($"{action.target.unitName} dodged {action.actor.unitName}");
                }
                else
                {
                    if (action.actor.attackPower > action.actor.magicPower)
                    {
                        action.target.Damaged(action.actor.attackPower);
                    }
                    else 
                    {
                        action.target.Damaged(action.actor.magicPower);
                    }

                }
                
                break;

            case "Heal":
                action.target.Heal(action.actor.magicPower);
                break;

            case "DefBuff":
                action.target.DefBuff(action.actor.magicPower);
                break;
        }

        // Broadcast the completed action and whether it missed
        OnActionExecuted?.Invoke(action, wasDodged);
    }

    bool CheckForBattleEnd()
    {
        if (playerTeam.All(u => u.isDead))
        {
            ChangeState(CombatState.LOST); 
            return true;
        }

        if (enemyTeam.All(u => u.isDead))
        {
            currentWaveIndex++; // 0 -> 1

            if (currentWaveIndex < waves.Count)
            {
                ChangeState(CombatState.NEXT_WAVE);
            }
            else
            {
                ChangeState(CombatState.WON);
            }
                
            return true;
        }

        return false;
    }

    private void LostPhase()
    {
        Debug.Log("Battle lost");

        // Switch back to town scene to progress player death loop
        SceneManager.LoadScene("TownV2");
    }

    private void WonPhase()
    {
        Debug.Log("All waves cleared, battle won");
    }

    private void Update()
    {
        //TestCases();
    }

    // Used for debugging and testing specific cases that take too long to setup in game
    private void TestCases()
    {
        // Check to see that Won/Lost phase is working
        if (Input.GetKeyDown(KeyCode.O))
        {
            Debug.Log("Auto kill enemies");
            enemyTeam.All(u => u.isDead = true);
            CheckForBattleEnd();
        }
        else if (Input.GetKeyDown(KeyCode.P)) 
        {
            
        }
    }
}
