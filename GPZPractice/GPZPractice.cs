using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using Modding;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace GPZPractice
{
    internal class GPZPractice : Mod, IMenuMod, IGlobalSettings<GlobalSettings>
    {
        internal static GPZPractice Instance { get; private set; }

        public GlobalSettings GlobalSettings { get; private set; } = new();

        public bool ToggleButtonInsideMenu => false;
        
        public GPZPractice() : base("GPZPractice") { }

        public override string GetVersion() => Assembly.GetExecutingAssembly().GetName().Version.ToString();

        private System.Random rng;

        public override void Initialize()
        {
            Log("Initializing");

            Instance = this;
            ModHooks.OnEnableEnemyHook += OnEnableEnemy;
            rng = new System.Random(DateTime.Now.Millisecond);

            Log("Initialized");
        }

        private bool OnEnableEnemy(GameObject enemy, bool isAlreadyDead)
        {
            var name = enemy.name.ToLower();
            if (name.Contains("zote balloon") && rng.NextDouble() >= GlobalSettings.VolatileBalloonChance)
            {
                Log($"Removing Volatile Zoteling");
                return true;
            }

            if (!name.Contains("zoteling")) return isAlreadyDead;

            if (GlobalSettings.HopperChance == 0f && GlobalSettings.WingedChance == 0f) return true;
            
            foreach (var fsm in enemy.GetComponents<PlayMakerFSM>())
            {
                if (fsm.FsmName != "Control") continue;
                RigState(fsm, enemy.name);
            }

            return isAlreadyDead;
        }

        private void RigState(PlayMakerFSM fsm, string enemyName)
        {
            FsmState choiceState = fsm.FsmStates.FirstOrDefault(s => s.Name == "Choice");
            if (choiceState == null) return;

            float buzzerWeight = Mathf.Clamp01(GlobalSettings.WingedChance);
            float hopperWeight = Mathf.Clamp01(GlobalSettings.HopperChance);

            for (int i = 0; i < choiceState.Actions.Length; i++)
            {
                if (choiceState.Actions[i] is SendRandomEvent randomEvent)
                {
                    for (int j = 0; j < randomEvent.events.Length; j++)
                    {
                        string evtName = randomEvent.events[j].Name;
                        if (evtName.Equals("BUZZER")) randomEvent.weights[j] = buzzerWeight;
                        else if (evtName.Equals("HOPPER")) randomEvent.weights[j] = hopperWeight;
                    }

                    Log($"FSM ({enemyName}): Adjusted Spawn weights (BUZZER={buzzerWeight}, HOPPER={hopperWeight})");
                    break;
                }
            }
        }


        public void OnLoadGlobal(GlobalSettings GlobalSettings)
        {
            this.GlobalSettings = GlobalSettings;
        }

        public GlobalSettings OnSaveGlobal()
        {
            return GlobalSettings;
        }

        public List<IMenuMod.MenuEntry> GetMenuData(IMenuMod.MenuEntry? toggleButtonEntry)
        {
            return new List<IMenuMod.MenuEntry>()
            {
                new IMenuMod.MenuEntry(
                    "Winged Zoteling Spawn Chance",
                    new string[] { "0%", "10%", "20%", "30%", "40%", "50%", "60%", "70%", "80%", "90%", "100%" },
                    "Sets the probability for Winged Zoteling to spawn",
                    opt => GlobalSettings.WingedChance = opt * 0.1f,
                    () => Mathf.RoundToInt(GlobalSettings.WingedChance * 10)
                ),
                new IMenuMod.MenuEntry(
                    "Hopping Zoteling Spawn Chance",
                    new string[] { "0%", "10%", "20%", "30%", "40%", "50%", "60%", "70%", "80%", "90%", "100%" },
                    "Sets the probability for Hopping Zoteling to spawn",
                    opt => GlobalSettings.HopperChance = opt * 0.1f,
                    () => Mathf.RoundToInt(GlobalSettings.HopperChance * 10)
                ),
                new IMenuMod.MenuEntry(
                    "Volatile Zoteling Spawn Chance",
                    new string[] { "0%", "10%", "20%", "30%", "40%", "50%", "60%", "70%", "80%", "90%", "100%" },
                    "Sets the probability for Volatile Zoteling to spawn",
                    opt => GlobalSettings.VolatileBalloonChance = opt * 0.1f,
                    () => Mathf.RoundToInt(GlobalSettings.VolatileBalloonChance * 10)
                )
            };
        }
    }
}