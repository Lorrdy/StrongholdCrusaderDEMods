using SHCDESE.API;
using SHCDESE.EventAPI;
using SHCDESE.EventAPI.MapLoader;
using SHCDESE.Lua;
using SHCDESE.API.Logging;
using System;
using SHCDESE.API.Components.Timer;
using SHCDESE.Interop;
using SHCDESE.Extensions;
using SHCDESE.Interop.Enums;

namespace LorrdyAutoRecruit
{
    internal static class AutoRecruit
    {
        // Create once per class (usually as a static field)
        private static readonly Lazy<ModLogHelper> _log = new Lazy<ModLogHelper>(() => ModLoggerFactory.CreateHelper("LorrdyAutoRecruit"));
        private static ModLogHelper Log => _log.Value;

        private const string CALLBACK_NAME = "LorrdyAutoRecruit_Timer";

        internal static void OnStartMap(MapStartEventArgs args)
        {
            if (args.Phase == EventHookPhase.Pre)
            {
                return;
            }

            if (!Plugin.LobbySettingsViewModel.ModEnabled)
                return;

            Log.Information("Map started, starting timer");

            // Get the engine instance.
            TimerEngine timerEngine = GameTimeManagerAPI.Instance.GetTimerEngine();

            // Schedule the savable timer.
            string timerHandle = timerEngine.AddRepeatedAction(500, OnTimerCallback, CALLBACK_NAME);
        }

        internal static void OnTimerCallback() 
        {
            if (!Plugin.LobbySettingsViewModel.ModEnabled)
                return;

            GamePlayerManagerAPI playerManager = GamePlayerManagerAPI.Instance;
            int[] playersID = playerManager.GetAlivePlayerIds();

            for (int i = 0; i < playersID.Length; i++)
            {
                if (playerManager.IsAIPlayer(playersID[i]))
                    continue;

                RecruitUnit(playersID[i], eChimps.CHIMP_TYPE_ARCHER);
            }
        }
        
        private static void RecruitUnit(int player, eChimps unit)
        {
            if (!HasGoods(player, unit))
                return;

            GameUnitManagerAPI unitManager = GameUnitManagerAPI.Instance;
            
            int x = 0;
            int y = 0;
            int peasant = -1;

            int[] units = unitManager.GetAllAliveUnits();
            for (int i = 0; i < units.Length; i++)
            {
                int unitId = units[i];
                if (unitManager.GetOwner(unitId) == player)
                {
                    if (unitManager.GetType(unitId) == eChimps.CHIMP_TYPE_PEASANT)
                    {
                        x = unitManager.GetCurrentWorldTilePosition(unitId).X;
                        y = unitManager.GetCurrentWorldTilePosition(unitId).Y;
                        peasant = unitId;
                        break;
                    }
                }
            }

            if (peasant != -1)
            {
                unitManager.CreateUnitWorld(player, player, x, y, 0, unit);
                unitManager.DeleteUnitSafe(peasant);
                RemoveGoods(player, unit);
            }
        }

        private static bool HasGoods(int player, eChimps unit)
        {
            GamePlayerManagerAPI playerManager = GamePlayerManagerAPI.Instance;
            GameUnitManagerAPI unitManager  = GameUnitManagerAPI.Instance;

            int goldCost = unitManager.GetUnitGoldCost(unit);
            if (playerManager.GetPlayerGold(player) < goldCost)
            {
                return false;
            }

            UnitGoodCosts costs = unitManager.GetUnitGoodCosts(unit);
            if (!HasGood(playerManager, player, costs.cost1)) { return false; }
            if (!HasGood(playerManager, player, costs.cost2)) { return false; }
            if (!HasGood(playerManager, player, costs.cost3)) { return false; }
            if (!HasGood(playerManager, player, costs.cost4)) { return false; }
            return true;
        }

        private static bool HasGood(GamePlayerManagerAPI playerManager, int player, eGoods32 good)
        {
            if (good == eGoods32.STORED_NULL)
                return true;

            return playerManager.HasGoodsAmount(player, good.To16(), 1);
        }

        private static void RemoveGoods(int player, eChimps unit)
        {
            GamePlayerManagerAPI playerManager = GamePlayerManagerAPI.Instance;
            GameUnitManagerAPI unitManager = GameUnitManagerAPI.Instance;

            int goldCost = unitManager.GetUnitGoldCost(unit);
            playerManager.AddPlayerGold(player, -goldCost);

            UnitGoodCosts costs = unitManager.GetUnitGoodCosts(unit);
            RemoveGood(playerManager, player, costs.cost1);
            RemoveGood(playerManager, player, costs.cost2);
            RemoveGood(playerManager, player, costs.cost3);
            RemoveGood(playerManager, player, costs.cost4);
        }

        private static void RemoveGood(GamePlayerManagerAPI playerManager, int player, eGoods32 good)
        {
            if (good == eGoods32.STORED_NULL)
                return;

            playerManager.RemoveGood(player, good.To16(), 1);
        }
    }
}
