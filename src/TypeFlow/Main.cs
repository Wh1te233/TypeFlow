using System;
using HarmonyLib;
using UnityModManagerNet;

namespace TypeFlow
{
    public static class Main
    {
        private static NativeChart chart;

        public static bool Load(UnityModManager.ModEntry entry)
        {
            var release = AccessTools.Field(typeof(Releases), "releaseNumber");
            if ((int?)release?.GetRawConstantValue() != 150)
            {
                entry.Logger.Log("This build targets ADOFAI 3.4.0 r150.");
                return false;
            }

            var harmony = new Harmony("TypeFlow.native-chart");
            try
            {
                chart = new NativeChart(entry.Path, entry.Logger, UnityModManager.ModSettings.Load<TypeFlowSettings>(entry));
                Patch(harmony, typeof(scrController), nameof(scrController.WaitForStartCo), nameof(BeforeWaitForStart));
                Patch(harmony, typeof(scrPlayer), nameof(scrPlayer.Simulated_PlayerControl_Update),
                    nameof(BeginInput), finalizer: nameof(EndInput));
                Patch(harmony, typeof(scrPlayer), nameof(scrPlayer.CountValidKeysPressed),
                    postfix: nameof(FilterInput));
                Patch(harmony, typeof(scrPlayer), nameof(scrPlayer.Hit),
                    nameof(BeforeHit), nameof(AfterHit));
            }
            catch (Exception error)
            {
                harmony.UnpatchAll(harmony.Id);
                entry.Logger.LogException("TypeFlow could not attach to native gameplay.", error);
                return false;
            }

            entry.OnToggle = (_, enabled) =>
            {
                chart.Enabled = enabled;
                return true;
            };
            entry.OnGUI = _ => chart.DrawLaunchButton();
            entry.OnSaveGUI = mod => chart.SaveSettings(mod);
            entry.OnUpdate = (_, __) => chart.LaunchIfRequested();
            entry.OnFixedGUI = _ => chart.DrawGameplay();
            entry.Logger.Log("TypeFlow is available on official levels through the game's level select.");
            return true;
        }

        private static void Patch(Harmony harmony, Type type, string method,
            string prefix = null, string postfix = null, string finalizer = null)
        {
            var target = AccessTools.Method(type, method) ?? throw new MissingMethodException(type.Name, method);
            harmony.Patch(target, Hook(prefix), Hook(postfix), finalizer: Hook(finalizer));
        }

        private static HarmonyMethod Hook(string name) =>
            name == null ? null : new HarmonyMethod(typeof(Main), name);

        private static void BeginInput(scrPlayer __instance) => chart.BeginInput(__instance);

        private static void BeforeWaitForStart(scrController __instance) => chart.PrepareAttempt(__instance);

        private static Exception EndInput(Exception __exception)
        {
            chart.EndInput();
            return __exception;
        }

        private static void FilterInput(scrPlayer __instance, ref int __result) =>
            __result = chart.FilterInput(__instance, __result);

        private static bool BeforeHit(scrPlayer __instance, bool __1, out bool __state) =>
            chart.AllowHit(__instance, __1, out __state);

        private static void AfterHit(scrPlayer __instance, bool __result, bool __runOriginal, bool __state)
        {
            if (__runOriginal && __state)
                chart.HitReturned(__instance, __result);
        }
    }
}
