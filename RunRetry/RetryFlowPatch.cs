using DiskCardGame;
using HarmonyLib;
using System;
using System.Collections;
using UnityEngine;
using static DialogueEvent;
using static DiskCardGame.TextDisplayer;

namespace RunRetry
{
    [HarmonyPatch(typeof(Part1GameFlowManager), nameof(Part1GameFlowManager.PlayerLostBattleSequence))]
    internal static class PlayerLostBattleSequencePatch
    {
        private static void Postfix(ref IEnumerator __result)
        {
            if (!SaveFile.IsAscension || __result == null)
            {
                return;
            }

            __result = Wrap(__result);
        }

        private static IEnumerator Wrap(IEnumerator original)
        {
            bool afterDefeatSequence = false;

            while (original.MoveNext())
            {
                object current = original.Current;

                if (current is IEnumerator nested)
                {
                    // This is the opponent's cinematic after the player's
                    // final candle has been extinguished.
                    if (!afterDefeatSequence && RunState.Run != null && RunState.Run.playerLives <= 0 &&
                        nested.GetType().Name.Contains("DefeatedPlayerSequence"))
                    {
                        yield return nested;
                        afterDefeatSequence = true;
                        continue;
                    }

                    // The next nested coroutine is KillPlayerSequence,
                    // or DeathcardChallenges' wrapper around it.
                    if (afterDefeatSequence)
                    {
                        Plugin.Log.LogInfo($"[Retry] Defeat sequence detected: {nested.GetType().FullName}");

                        if (!RunRetryState.CanRetry())
                        {
                            Plugin.Log.LogWarning("[Retry] No valid previous map node. Allowing normal run termination.");

                            yield return nested;
                            afterDefeatSequence = false;
                            continue;
                        }

                        bool retry = false;

                        // Give the candle extinguish scene a little breathing room.
                        yield return new WaitForSeconds(1.5f);
                        yield return PromptForChoice(value => retry = value);

                        if (retry)
                        {
                            yield return RetryDialogue.SayRetryQuote();

                            if (RunRetryState.ApplyRetry())
                            {
                                Plugin.Log.LogInfo("[Retry] Retry selected. Skipping ending sequence.");
                            }
                            else
                            {
                                Plugin.Log.LogWarning("[Retry] Could not restore run. Falling back to normal run end.");
                                yield return nested;
                            }
                        }
                        else
                        {
                            // Continue the original death sequence, including optional
                            // DeathcardChallenges integration.
                            yield return nested;
                        }

                        afterDefeatSequence = false;
                        continue;
                    }
                }

                yield return current;
            }
        }

        private static IEnumerator PromptForChoice(Action<bool> onChoice)
        {
            TextDisplayer text = Singleton<TextDisplayer>.Instance;

            string quote = RetryDialogue.ChoosePromptQuote();

            text?.ShowMessage(quote, Emotion.Quiet, LetterAnimation.Jitter, Speaker.Leshy, null);

            // Pause after initial quote.
            yield return new WaitForSeconds(2f);

            RetryDialogue.AppendPromptOptions(text);

            bool? retry = null;

            yield return new WaitUntil(() =>
            {
                if (Input.GetKeyDown(KeyCode.R) ||
                    Input.GetKeyDown(KeyCode.JoystickButton0))
                {
                    retry = true;
                    return true;
                }

                if (Input.GetKeyDown(KeyCode.E) ||
                    Input.GetKeyDown(KeyCode.JoystickButton1))
                {
                    retry = false;
                    return true;
                }

                return false;
            });

            text?.Clear();
            onChoice(retry.Value);
        }


    }
}