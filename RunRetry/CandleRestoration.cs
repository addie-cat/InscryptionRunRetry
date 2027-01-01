using System.Collections.Generic;
using DiskCardGame;
using HarmonyLib;
using UnityEngine;

namespace RunRetry
{
    internal static class CandleRestoration
    {
        private static readonly AccessTools.FieldRef<CandleHolder, List<Animator>> ActiveFlames = 
            AccessTools.FieldRefAccess<CandleHolder, List<Animator>>("activeFlames");

        internal static void RestoreOneCandle()
        {
            var run = RunState.Run;
            var holder = Singleton<CandleHolder>.Instance;

            run.playerLives = 1;
            run.causeOfDeath = null;

            if (holder == null)
            {
                Plugin.Log.LogWarning("[Retry] Could not find CandleHolder.");
                return;
            }

            holder.UpdateArmsAndFlames();

            var flames = ActiveFlames(holder);

            if (flames == null || flames.Count == 0)
            {
                Plugin.Log.LogWarning("[Retry] Could not find an active candle flame.");
                return;
            }

            flames[0].gameObject.SetActive(true);
            flames[0].Play("candle_light", 0, 0f);
        }
    }
}