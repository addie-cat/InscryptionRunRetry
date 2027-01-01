using DiskCardGame;
using HarmonyLib;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace RunRetry
{
    internal static class RunRetryState
    {
        internal static int PreviousNodeId { get; private set; } = -1;
        internal static bool HasPreviousNode { get; private set; }

        internal static void CapturePreviousNode()
        {
            if (!SaveFile.IsAscension)
            {
                return;
            }

            var run = RunState.Run;
            var mapManager = Singleton<MapNodeManager>.Instance;

            if (run == null)
            {
                return;
            }

            PreviousNodeId = mapManager?.ActiveNode != null ? mapManager.ActiveNode.nodeId : run.currentNodeId;

            HasPreviousNode = true;

            Plugin.Log.LogInfo($"[Retry] Captured previous node: {PreviousNodeId}");
        }


        internal static bool CanRetry()
        {
            if (!SaveFile.IsAscension || !HasPreviousNode)
            {
                return false;
            }

            RunState run = RunState.Run;
            MapNodeManager manager = Singleton<MapNodeManager>.Instance;

            if (run?.map == null || manager?.nodes == null)
            {
                return false;
            }

            return manager.nodes.Find(node => node != null && node.nodeId == PreviousNodeId) != null;
        }


        internal static bool ApplyRetry()
        {
            if (!CanRetry()) 
            {
                return false;
            }

            RunState run = RunState.Run;

            // Restore the run before allowing CleanupPhase to continue.
            run.playerLives = 1;
            run.causeOfDeath = null;
            run.currentNodeId = PreviousNodeId;
            run.leshyBossBattle = false;

            ClearPostBattleSpecialNode();
            RestoreCandle();

            // Restore the map marker and available connections.
            Singleton<MapNodeManager>.Instance.FindAndSetActiveNodeInteractable();

            RestoreAmbientAudio();

            Plugin.Log.LogInfo($"[Retry] Restored run at node {PreviousNodeId} with one candle.");

            HasPreviousNode = false;
            PreviousNodeId = -1;

            return true;
        }


        private static void RestoreCandle()
        {
            CandleHolder holder = Singleton<CandleHolder>.Instance;

            if (holder == null)
            {
                Plugin.Log.LogWarning("[Retry] Could not find CandleHolder.");
                return;
            }

            // Update active flames based on the restored life count.
            holder.UpdateArmsAndFlames();

            FieldInfo field = AccessTools.Field(typeof(CandleHolder), "activeFlames");

            var flames = field?.GetValue(holder) as List<Animator>;

            if (flames == null || flames.Count == 0)
            {
                Plugin.Log.LogWarning("[Retry] Could not find an active candle flame.");
                return;
            }

            flames[0].gameObject.SetActive(true);
            flames[0].Play("candle_light", 0, 0f);
        }


        private static void ClearPostBattleSpecialNode()
        {
            TurnManager manager = Singleton<TurnManager>.Instance;

            if (manager == null)
            {
                return;
            }

            PropertyInfo property = AccessTools.Property(typeof(TurnManager), "PostBattleSpecialNode");

            MethodInfo setter = property?.GetSetMethod(true);

            if (setter != null)
            {
                setter.Invoke(manager, new object[] { null });
                return;
            }

            FieldInfo field = AccessTools.Field(typeof(TurnManager), "<PostBattleSpecialNode>k__BackingField")
                ?? AccessTools.Field(typeof(TurnManager), "PostBattleSpecialNode");

            if (field != null)
            {
                field.SetValue(manager, null);
                return;
            }

            Plugin.Log.LogWarning("[Retry] Could not locate PostBattleSpecialNode.");
        }


        private static void RestoreAmbientAudio()
        {
            var flow = Singleton<GameFlowManager>.Instance as Part1GameFlowManager;

            if (flow == null || AudioController.Instance == null)
            {
                return;
            }

            AudioController.Instance.SetLoopAndPlay(flow.GameTableLoopId);
            AudioController.Instance.SetLoopVolumeImmediate(flow.GameTableLoopVolume);

            RunState.CurrentMapRegion.FadeInAmbientAudio();
        }

    }

    [HarmonyPatch(typeof(MapNodeManager), nameof(MapNodeManager.OnNodeSelected))]
    internal static class MapNodeSelectionPatch
    {
        private static void Prefix()
        {
            RunRetryState.CapturePreviousNode();
        }
    }
}