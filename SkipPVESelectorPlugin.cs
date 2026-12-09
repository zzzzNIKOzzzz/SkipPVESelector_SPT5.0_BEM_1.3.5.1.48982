using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using EFT;
using EFT.UI;
using UnityEngine;
using System;
using System.Linq;
using Il2CppInterop.Runtime;
using TMPro;

namespace SkipPVESelector
{
    [BepInPlugin("zzzNIKOzzz.SkipPVESelector", "SkipPVESelector", "1.7.0")]
    public class SkipPVESelectorPlugin : BasePlugin
    {
        internal static ManualLogSource Logger;

        public override void Load()
        {
            Logger = Log;
            
            var harmony = new Harmony("zzzNIKOzzz.SkipPVESelector");
            harmony.PatchAll();

            AddComponent<SkipPveBehaviour>();

            Log.LogInfo("zzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzz");
            Log.LogInfo("____SkipPVESelector v1.7.0 by zzzNIKOzzz____");
            Log.LogInfo("Принудительный выбор PVE режима активирован.");
            Log.LogInfo("zzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzz");
        }
    }

    [HarmonyPatch(typeof(EFT.UI.MenuScreen))]
    public static class MenuScreenShowPatch
    {
        [HarmonyTargetMethod]
        public static System.Reflection.MethodBase TargetMethod()
        {
            var method = AccessTools.GetDeclaredMethods(typeof(EFT.UI.MenuScreen))
                .FirstOrDefault(m => m.Name == "Show" && m.GetParameters().Any(p => p.ParameterType == typeof(GameModeDescriptor)));
            return method;
        }

        [HarmonyPrefix]
        public static void Prefix(GameModeDescriptor __2)
        {
            if (__2 != null)
            {
                try
                {
                    var field = Il2CppType.Of<GameModeDescriptor>().GetField(
                        "<GameMode>k__BackingField", 
                        Il2CppSystem.Reflection.BindingFlags.NonPublic | Il2CppSystem.Reflection.BindingFlags.Instance
                    );
                    
                    if (field != null)
                    {
                        var boxedValue = Il2CppSystem.Enum.Parse(Il2CppType.Of<EGameMode>(), "Pve");
                        field.SetValue(__2, boxedValue);
                    }
                    
                    __2.IsProfileSelected = true;
                    SkipPVESelectorPlugin.Logger.LogInfo("[SkipPVESelector] Данные GameModeDescriptor обновлены: PvE + ProfileSelected.");
                }
                catch (Exception ex)
                {
                    SkipPVESelectorPlugin.Logger.LogError($"[SkipPVESelector] Ошибка в Prefix: {ex.ToString()}");
                }
            }
        }
    }

    public class SkipPveBehaviour : MonoBehaviour
    {
        private float _nextCheckTime = 0f;

        public SkipPveBehaviour(IntPtr ptr) : base(ptr) { }

        public void Update()
        {
            if (Time.time < _nextCheckTime) return;
            _nextCheckTime = Time.time + 0.5f;

            try
            {
                var buttons = UnityEngine.Object.FindObjectsOfType<EFT.UI.DefaultUIButton>();
                
                foreach (var btn in buttons)
                {
                    if (btn == null || !btn.gameObject.activeInHierarchy) continue;

                    string btnText = "";
                    var tmpText = btn.GetComponentInChildren<TMPro.TMP_Text>();
                    if (tmpText != null) btnText = tmpText.text;
                    if (btnText.Contains("ВЫБРАТЬ") || btnText.ToLower().Contains("select"))
                    {
                        if (!btnText.Contains("НЕДОСТУПЕН") && !btnText.ToLower().Contains("unavailable"))
                        {
                            btn.OnClick.Invoke();
                            SkipPVESelectorPlugin.Logger.LogInfo($"[SkipPVESelector] УСПЕХ: Автоматически нажата кнопка '{btn.gameObject.name}' с текстом '{btnText}'");
                            
                            this.enabled = false; 
                            break;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                SkipPVESelectorPlugin.Logger.LogError($"[SkipPVESelector] Ошибка в Update: {ex.ToString()}");
            }
        }
    }
}