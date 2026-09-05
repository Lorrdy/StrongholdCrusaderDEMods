using BepInEx;
using BepInEx.Logging;
using LorrdyAutoRecruit.UI;
using R3;
using SHCDESE.API;
using SHCDESE.API.LowLevel;
using SHCDESE.EventAPI;
using System;

namespace LorrdyAutoRecruit
{
    [BepInDependency("000shcdese", BepInDependency.DependencyFlags.HardDependency)]
    [BepInPlugin("LorrdyAutoRecruit", "Lorrdy Auto Recruit", "1.0.0")]
    public class Plugin : BaseUnityPlugin
    {
        public static LobbySettingsViewModel LobbySettingsViewModel { get; private set; }

        private void Awake()
        {
            Logger.LogInfo("Plugin is initializing...");

            LobbySettingsViewModel = new LobbySettingsViewModel();

            GameXAMLManagerAPI.Instance.RegisterLobbyModSettings(
                plugin: this,
                modName: "L. Auto Recruit",
                viewModel: LobbySettingsViewModel,
                xamlSourceFile:"XAMLResources/LorrdyAutoRecruitSettings.xaml"
            );
            
            // Wait for the C++ library to be ready
            CrusaderLibrary.Instance.LibraryLoaded += OnLibraryLoaded;
        }

        private void OnLibraryLoaded(CrusaderLibraryLoadContext context)
        {
            Logger.LogInfo("Game Library Loaded! APIs are now safe to use.");

            // Register events and initialize logic here
            InitializeGameLogic();
        }

        private void InitializeGameLogic()
        {
            try
            {
                MapLoaderR3EventHooks.OnStartMap.Observable.Subscribe(AutoRecruit.OnStartMap);
            }
            catch (Exception ex)
            {
                Logger.LogError($"Error initializing game logic: {ex.Message}");
            }
        }
    }
}
