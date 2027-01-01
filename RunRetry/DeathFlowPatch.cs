using DiskCardGame;
using HarmonyLib;
using RunRetry;
using System.Collections;

[HarmonyPatch(typeof(Part1GameFlowManager), nameof(Part1GameFlowManager.PlayerLostBattleSequence))]
internal static class PlayerLostBattleSequencePatch
{
    private static void Postfix(ref IEnumerator __result)
    {
        if (__result == null)
        {
            return;
        }

        __result = Wrap(__result);
    }

    private static IEnumerator Wrap(IEnumerator original)
    {
        while (original.MoveNext())
        {
            object current = original.Current;

            if (current is IEnumerator nested)
            {
                RunState run = RunState.Run;

                if (SaveFile.IsAscension && run?.playerLives <= 0)
                {
                    Plugin.Log.LogInfo(
                        "[Retry] Death flow yielded nested coroutine: " +
                        $"{nested.GetType().FullName}; " +
                        $"playerLives={run.playerLives}, " +
                        $"currentNodeId='{run.currentNodeId}'.");
                }
            }

            // Pass the original yield through unchanged. Unity will
            // continue to execute nested coroutines as it normally would.
            yield return current;
        }
    }
}