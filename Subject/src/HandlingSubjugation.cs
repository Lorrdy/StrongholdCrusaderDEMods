using System;
using Noesis;
using SHCDESE.API;
using SHCDESE.API.Logging;
using SHCDESE.EventAPI;
using SHCDESE.EventAPI.Units;
using SHCDESE.Extensions;
using SHCDESE.Interop;
using SHCDESE.Lua;

namespace LorrdySubject
{
    internal static class HandlingSubjugation
    {
        // Create once per class (usually as a static field)
        private static readonly Lazy<ModLogHelper> _log = new Lazy<ModLogHelper>(() => ModLoggerFactory.CreateHelper("LorrdySubject"));
        private static ModLogHelper Log => _log.Value;

        /// <summary>
        /// Handles the logic after a lord is attacked
        /// </summary>
        /// <param name="attackedUnit"></param>
        /// <param name="attackingUnit"></param>
        internal static void HandleLordTakeDamage(int attackedUnit, int attackingUnit)
        {
            GameUnitManagerAPI unitManager = GameUnitManagerAPI.Instance;
            int attackedUnitPlayerId = unitManager.GetOwner(attackedUnit);
            int attackingUnitPlayerId = unitManager.GetOwner(attackingUnit);

            //If lord is from a human player and humans can't be subjugated, return and let him die
            if (!GamePlayerManagerAPI.Instance.IsAIPlayer(attackedUnitPlayerId) && !Plugin.LobbySettingsViewModel.HumansCanBeSubjugated)
                return;

            //If this player is the last left that isn't in the team, return and let him die too
            if (IsLastPlayer(attackedUnitPlayerId))
                return;

            int maxHealth = unitManager.GetMaxHealth(attackedUnit);
            int currentHealth = unitManager.GetCurrentHealth(attackedUnit);
            int minHealth = maxHealth / 4; // 25% of default health
            
            if (currentHealth < minHealth)
            {
                unitManager.SetCurrentHealth(attackedUnit, maxHealth);
                HandleTeamSwitch(attackedUnitPlayerId, attackingUnitPlayerId);
                HandleGiveGold(attackedUnitPlayerId, attackingUnitPlayerId);
                HandleGiveGoods(attackedUnitPlayerId);
            }
        }

        /// <summary>
        /// Checks if player is the last one left that isn't in the same team like everyone else
        /// </summary>
        /// <param name="playerId"></param>
        /// <returns></returns>
        private static bool IsLastPlayer(int playerId)
        {
            GamePlayerManagerAPI playerManager = GamePlayerManagerAPI.Instance;

            int[] players = playerManager.GetAlivePlayerIds();
            int team = -1;

            for (int i = 0; i < players.Length; i++)
            {
                //No need to check the attacked player
                if (players[i] == playerId)
                    continue;
                //First player sets the team
                if (team == -1)
                    team = playerManager.GetPlayerTeam(players[i]);
                //Found a different team, attacked player isn't the last
                else if (team != playerManager.GetPlayerTeam(players[i]))
                    return false;
            }
            //No other team found, attacked player is the last
            return true;
        }

        /// <summary>
        /// Gives both players money, depending on the settings
        /// </summary>
        /// <param name="attackedPlayerId"></param>
        /// <param name="attackingPlayerId"></param>
        private static void HandleGiveGold(int attackedPlayerId, int attackingPlayerId)
        {
            GamePlayerManagerAPI playerManager = GamePlayerManagerAPI.Instance;
            playerManager.AddPlayerGold(attackedPlayerId, Plugin.LobbySettingsViewModel.GoldForGettingSubjugated);
            playerManager.AddPlayerGold(attackingPlayerId, Plugin.LobbySettingsViewModel.GoldForSubjugating);
        }

        /// <summary>
        /// Gives the player some starting goods, depending on the settings
        /// </summary>
        /// <param name="attackedPlayerId"></param>
        private static void HandleGiveGoods(int attackedPlayerId)
        {
            GamePlayerManagerAPI playerManager = GamePlayerManagerAPI.Instance;
            playerManager.AddIncomingGood(attackedPlayerId, eGoods.STORED_WOOD_PLANKS, Plugin.LobbySettingsViewModel.WoodForGettingSubjugated);
            playerManager.AddIncomingGood(attackedPlayerId, eGoods.STORED_STONE_BLOCKS, Plugin.LobbySettingsViewModel.StoneForGettingSubjugated);
            playerManager.AddIncomingGood(attackedPlayerId, eGoods.STORED_FOOD_BREAD, Plugin.LobbySettingsViewModel.FoodForGettingSubjugated);
        }

        /// <summary>
        /// Change the player team and send a message
        /// </summary>
        /// <param name="attackedPlayerId"></param>
        /// <param name="attackingPlayerId"></param>
        private static void HandleTeamSwitch(int attackedPlayerId, int attackingPlayerId)
        {
            GamePlayerManagerAPI playerManager = GamePlayerManagerAPI.Instance;
            int team = playerManager.GetPlayerTeam(attackingPlayerId);
            playerManager.SetPlayerTeam(attackedPlayerId, team);

            HandleSubjugationMessage(attackedPlayerId, attackingPlayerId);
        }

        /// <summary>
        /// Sends the message
        /// </summary>
        /// <param name="attackedPlayerId"></param>
        /// <param name="attackingPlayerId"></param>
        private static void HandleSubjugationMessage(int attackedPlayerId, int attackingPlayerId)
        {
            string attackedName = GetPlayerNameById(attackedPlayerId);
            string attackingName = GetPlayerNameById(attackingPlayerId);

            LuaNetworkAPI.SendIngameChatLocal(message: $"was subjugated by {attackingName}. They now share a team.",
                fromName: attackedName,
                fromPlayerId: attackedPlayerId,
                duration: 40);

            LuaNetworkAPI.SendIngameChatLocal(message: $"gets {Plugin.LobbySettingsViewModel.GoldForSubjugating} gold for winning!",
                fromName: attackingName,
                fromPlayerId: attackingPlayerId,
                duration: 40);

            LuaNetworkAPI.SendIngameChatLocal(message: $"gets some goods to start again!",
                fromName: attackedName,
                fromPlayerId: attackedPlayerId,
                duration: 40);
        }

        /// <summary>
        /// Tries to get the name of the player, isn't working 100%
        /// </summary>
        /// <param name="playerId"></param>
        /// <returns></returns>
        private static string GetPlayerNameById(int playerId)
        {
            string name = GameNetworkAPI.GetPlayerById(playerId)?.playerName;
            name ??= GameAIManagerAPI.Instance.GetCustomAILordNameByPlayerId(playerId);
            name = !string.IsNullOrEmpty(name) ? name : $"Player {playerId}";

            return name;
        }
    }
}
