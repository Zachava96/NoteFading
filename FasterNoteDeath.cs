using BepInEx;
using BepInEx.Logging;
using BepInEx.Configuration;
using HarmonyLib;
using Rhythm;
using DG.Tweening;
using DG.Tweening.Core;
using DG.Tweening.Plugins.Options;
using UnityEngine;
using System;

namespace FasterNoteDeath
{
    [BepInPlugin(PLUGIN_GUID, PLUGIN_NAME, PLUGIN_VERSION)]
    [BepInProcess("UNBEATABLE.exe")]
    public class FasterNoteDeath : BaseUnityPlugin
    {
        public const string PLUGIN_GUID = "net.zachava.fasternotedeath";
        public const string PLUGIN_NAME = "Faster Note Death";
        public const string PLUGIN_VERSION = "1.0.0";
        internal static new ManualLogSource Logger;
        public static ConfigEntry<float> StartFade;
        public static ConfigEntry<float> FadeTimer;


        private void Awake()
        {
            Logger = base.Logger;
            StartFade = Config.Bind(
                "General", 
                "StartFade", 
                0f, 
                "The time in seconds after hitting a note it starts to disappear.\n" +
                "Set to 0 to instantly start fading."
            );
            FadeTimer = Config.Bind(
                "General",
                "FadeTimer",
                0.5f,
                "The time in seconds it takes for a note to fully disappear after starting to fade."
            );
            Logger.LogInfo($"Plugin {PLUGIN_GUID} is loaded!");
            var harmony = new Harmony(PLUGIN_GUID);
			harmony.PatchAll(typeof(BaseKillableNotePatches));

        }
    }

    [HarmonyPatch(typeof(BaseKillableNote))]
    [HarmonyPatch("RhythmUpdate_Dead")]
    class BaseKillableNotePatches
    {
        static void Prefix(ref BaseKillableNote __instance)
		{
            // Brawl notes don't need to fade, since they disappear instantly by default.
            if (__instance is BrawlNote)
            {
                return;
            }

            float fadeStartTime = 1 - FasterNoteDeath.StartFade.Value;
            // FasterNoteDeath.Logger.LogInfo($"deathTimer: {__instance.deathTimer}, fadeStartTime: {fadeStartTime}, rotation.z: {__instance.rotation.z}, target rotation z: {(fadeStartTime + 0.01f) * 5f}");
            // Adding 0.05 to fadeStartTime for the rotation check is needed. Might break if framerate is very high?
            // Need to run this only once (or at least as few times as possible)
			if (__instance.deathTimer <= fadeStartTime && Math.Abs(__instance.rotation.z) <= (fadeStartTime + 0.05f) * 5f)
			{
				//for each SpriteRenderer in the note, fade it out over FadeTimer seconds
                SpriteRenderer[] spriteRenderers = __instance.GetComponentsInChildren<SpriteRenderer>();

                foreach (SpriteRenderer sr in spriteRenderers)
                {
                    sr.DOFade(0f, FasterNoteDeath.FadeTimer.Value);
                }
                
			}
            return;
		}
    }
}
