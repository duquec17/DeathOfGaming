using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;

public class CombatTextManager : MonoBehaviour
{
    [Header("System Reference")]
    public CombatSystem combatSystem;

    [Header("UI Text Elements")]
    public TMP_Text phaseText;
    public TMP_Text lastActionText;
    public TMP_Text waveText;

    [Header("UI Text Slots (Match Spawn Order)")]
    public TMP_Text[] dialogueText; // Holds combatText (0-3)
    public TMP_Text[] dialogueStats; // Holds statText (1-4)

    public void InitializeStatusUI()
    {
        // Fills in start up text bc it normally waits for phase changes
        List<Unit> team = combatSystem.playerTeam;
        waveText.text = $"Wave \n{combatSystem.currentWaveIndex + 1} / {combatSystem.waves.Count}";

        // Spawn Player Units at locations
        for (int i = 0; i < dialogueText.Length; i++)
        {
            if (i < team.Count && team[i] != null)
            {
                Unit unit = team[i];
                TMP_Text nameSlot = dialogueText[i];
                TMP_Text statSlot = (i < dialogueStats.Length) ? dialogueStats[i] : null;

                // Show and set initial name and stats
                nameSlot.gameObject.SetActive(true);
                nameSlot.text = unit.unitName;

                if(statSlot != null)
                {
                    statSlot.gameObject.SetActive(true);
                    UpdateStatText(unit, statSlot);

                    // Automatically update values when HP changes
                    unit.OnHealthChanged += (current, max) => UpdateStatText(unit, statSlot);
                }
            }
            else
            {
                // Hide extra rows for empty part member slots
                dialogueText[i].gameObject.SetActive(false);
                if (i < dialogueStats.Length)
                {
                    dialogueStats[i].gameObject.SetActive(false);
                }
            }
        }
    }

    private void UpdateStatText(Unit unit, TMP_Text statSlot)
    {
        if (unit.isDead)
        {
            statSlot.text = $"HP: 0/{unit.maxHP} MP: {unit.currentMP}/{unit.maxMP}";
        }
        else
        {
            statSlot.text = $"HP: {unit.currentHP}/{unit.maxHP} MP: {unit.currentMP}/{unit.maxMP}";
        }
    }

    void OnEnable()
    {
        if (combatSystem != null)
        {
            combatSystem.OnPhaseChanged += UpdatePhaseText;
            combatSystem.OnActionExecuted += UpdateLastActionText;
        }
    }

    private void OnDisable()
    {
        if (combatSystem != null)
        {
            combatSystem.OnPhaseChanged -= UpdatePhaseText;
            combatSystem.OnActionExecuted -= UpdateLastActionText;
        }
    }

    private void UpdatePhaseText(CombatState newState)
    {
        if (phaseText == null)
            return;

        // Matches state with message
        switch (newState)
        {
            case CombatState.START:
                phaseText.text = "Phase: Battle Start";
                break;

            case CombatState.PLAYER_PHASE:
                phaseText.text = "Phase: Player Selection";
                break;

            case CombatState.ENEMY_PHASE:
                phaseText.text = "Phase: Enemy Preparing";
                break;

            case CombatState.EXECUTION_PHASE:
                phaseText.text = "Phase: Combat Execution";
                break;

            case CombatState.NEXT_WAVE:
                waveText.text = $"Wave\n{combatSystem.currentWaveIndex + 1} / {combatSystem.waves.Count}";
                break;
        }
    }

    private void UpdateLastActionText(CombatAction action, bool wasDodged)
    {
        // Matches state with message
        switch (action.actionType)
        {
            case "Attack":
                lastActionText.text = $"{action.actor.unitName} attacked {action.target.unitName}";
                break;

            case "Heal":
                lastActionText.text = $"{action.actor.unitName} healed {action.target.unitName}";
                break;

            case "DefBuff":
                lastActionText.text = $"{action.actor.unitName} buffed {action.target.unitName}";
                break;

            default:
                lastActionText.text = $"{action.actor.unitName} used {action.actionType} on {action.target.unitName}";
                break;
        }
    }

    // Populate action text with which party member turn it is during player turn action
    private void UpdateCurrentActionText()
    {

    }
}
