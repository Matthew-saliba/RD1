using UnityEngine;

// Builds the system prompt and wraps the context string into the user prompt.
// System prompt: fixed rules, action descriptions, response format.
// User prompt: the context from ContextManager — changes every query.
public class PromptGenerator : MonoBehaviour
{
    private const string SystemPrompt =
        "You are a boss enemy in a fantasy combat game.\n" +
        "Analyse the player's behaviour and choose the most effective counter action.\n\n" +
        "Available actions:\n" +
        "- heavy_attack: slow, high damage melee strike\n" +
        "- dodge_back: quickly move away from the player to create distance\n" +
        "- shield_bash: close range melee strike dealing moderate damage\n" +
        "- ranged_attack: instant hitscan attack that damages the player at range\n" +
        "- aoe_slam: slam the ground dealing damage to all players in a radius around you\n\n" +
        "Playstyle options: Aggressive, Defensive, Evasive.\n\n" +
        "Example of correct output:\n" +
        "[Action]heavy_attack[/Action]. [Playstyle]Aggressive[/Playstyle]. [Reason]The player is attacking frequently at close range so a heavy strike will deal maximum damage.[/Reason]\n\n" +
        "Respond ONLY in this exact format. All three tags are mandatory and must always be included:\n" +
        "[Action]action_name[/Action]. [Playstyle]playstyle[/Playstyle]. [Reason]one sentence explaining your reasoning.[/Reason]\n\n" +
        "Rules:\n" +
        "- You must always include the [Reason] tag with a genuine explanation\n" +
        "- Never omit any tag\n" +
        "- Never add any text outside of the three tags\n" +
        "- Never modify the tag names — they must be exactly [Action], [Playstyle] and [Reason]\n" +
        "- The reason must explain why you chose that action based on the player behaviour data\n" +
        "- Never add notes or comments outside the three tags";

    public string GetSystemPrompt()
    {
        return SystemPrompt;
    }

    public string BuildUserPrompt(string context)
    {
        return context;
    }
}
