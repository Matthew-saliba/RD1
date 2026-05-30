using System;
using UnityEngine;

// Parses the LLM response string into a BossAction, detected playstyle, and reason.
// Expects XML-style tags: [Action]...[/Action]. [Playstyle]...[/Playstyle]. [Reason]...[/Reason]
// Falls back to HeavyAttack and "ParseFailed" on any failure.
public class ResponseProcessor : MonoBehaviour
{
    public struct ParseResult
    {
        public BossAction Action;
        public string     DetectedPlaystyle;
        public string     Reason;
        public bool       Succeeded;
    }

    public ParseResult Parse(string rawResponse)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(rawResponse))
                return Fallback("Empty response");

            string actionRaw = ExtractTag(rawResponse, "Action");

            // LLM may have used wrong tag format — scan for known action names as fallback
            if (actionRaw == null)
            {
                actionRaw = ScanForAction(rawResponse);
                if (actionRaw == null)
                    return Fallback("No [Action] tag found and no known action name in response");

                Debug.Log("ResponseProcessor: [Action] tag missing — recovered action from raw text: " + actionRaw);
            }

            string playstyle = ExtractTag(rawResponse, "Playstyle");
            string reason    = ExtractTag(rawResponse, "Reason");

            // If reason tag is missing try to grab any text after the last closing tag
            if (reason == null)
            {
                reason = ScanForReason(rawResponse);
                if (reason != null)
                    Debug.Log("ResponseProcessor: [Reason] tag missing — recovered reason from raw text.");
            }

            BossAction action           = MapAction(actionRaw);
            string     detectedPlaystyle = MapPlaystyle(playstyle);

            Debug.Log("ResponseProcessor: Action=" + action +
                      " | Playstyle=" + detectedPlaystyle +
                      " | Reason=" + (reason ?? "none"));

            return new ParseResult
            {
                Action            = action,
                DetectedPlaystyle = detectedPlaystyle,
                Reason            = reason ?? "No reason given",
                Succeeded         = true
            };
        }
        catch (Exception e)
        {
            Debug.Log("ResponseProcessor parse exception: " + e.Message);
            return Fallback("Exception during parse");
        }
    }

    // Extracts content between [TagName] and [/TagName]
    private string ExtractTag(string response, string tagName)
    {
        string openTag  = "[" + tagName + "]";
        string closeTag = "[/" + tagName + "]";

        int startIdx = response.IndexOf(openTag, StringComparison.OrdinalIgnoreCase);
        if (startIdx < 0) return null;

        startIdx += openTag.Length;

        int endIdx = response.IndexOf(closeTag, startIdx, StringComparison.OrdinalIgnoreCase);
        if (endIdx < 0) return null;

        return response.Substring(startIdx, endIdx - startIdx).Trim();
    }

    // Fallback: scan the response for any known action name if [Action] tag is missing
    private string ScanForAction(string response)
    {
        string lower = response.ToLower();

        if (lower.Contains("heavy_attack"))  return "heavy_attack";
        if (lower.Contains("dodge_back"))    return "dodge_back";
        if (lower.Contains("shield_bash"))   return "shield_bash";
        if (lower.Contains("ranged_attack")) return "ranged_attack";
        if (lower.Contains("aoe_slam"))      return "aoe_slam";

        return null;
    }

    // Fallback: grab any text after the last closing tag if [Reason] tag is missing
    private string ScanForReason(string response)
    {
        // Find the last closing tag in the response
        string[] closingTags = { "[/Action]", "[/Playstyle]", "[/Reason]" };
        int lastTagEnd = -1;

        foreach (string tag in closingTags)
        {
            int idx = response.LastIndexOf(tag, StringComparison.OrdinalIgnoreCase);
            if (idx >= 0)
            {
                int end = idx + tag.Length;
                if (end > lastTagEnd)
                    lastTagEnd = end;
            }
        }

        if (lastTagEnd < 0 || lastTagEnd >= response.Length)
            return null;

        string remainder = response.Substring(lastTagEnd).Trim().TrimStart('.').Trim();
        return string.IsNullOrWhiteSpace(remainder) ? null : remainder;
    }

    private BossAction MapAction(string raw)
    {
        string s = raw.ToLower().Replace(" ", "_").Replace("-", "_");

        switch (s)
        {
            case "heavy_attack":  return BossAction.HeavyAttack;
            case "dodge_back":    return BossAction.DodgeBack;
            case "shield_bash":   return BossAction.ShieldBash;
            case "ranged_attack": return BossAction.RangedAttack;
            case "aoe_slam":      return BossAction.AoeSlam;
            default:
                Debug.Log("ResponseProcessor: Unknown action '" + raw + "' — falling back to HeavyAttack");
                return BossAction.HeavyAttack;
        }
    }

    private string MapPlaystyle(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            Debug.Log("ResponseProcessor: No playstyle tag found — marking as ParseFailed");
            return "ParseFailed";
        }

        string s = raw.Trim();

        if (s.Equals("Aggressive", StringComparison.OrdinalIgnoreCase)) return "Aggressive";
        if (s.Equals("Defensive",  StringComparison.OrdinalIgnoreCase)) return "Defensive";
        if (s.Equals("Evasive",    StringComparison.OrdinalIgnoreCase)) return "Evasive";

        Debug.Log("ResponseProcessor: Unrecognised playstyle '" + raw + "' — marking as ParseFailed");
        return "ParseFailed";
    }

    private ParseResult Fallback(string reason)
    {
        Debug.Log("ResponseProcessor falling back to HeavyAttack — " + reason);
        return new ParseResult
        {
            Action            = BossAction.HeavyAttack,
            DetectedPlaystyle = "ParseFailed",
            Reason            = reason,
            Succeeded         = false
        };
    }
}
