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

namespace NoteFading
{
    [BepInPlugin(PLUGIN_GUID, PLUGIN_NAME, PLUGIN_VERSION)]
    [BepInProcess("UNBEATABLE.exe")]
    public class NoteFading : BaseUnityPlugin
    {
        public const string PLUGIN_GUID = "net.zachava.notefading";
        public const string PLUGIN_NAME = "Note Fading";
        public const string PLUGIN_VERSION = "1.0.0";
        internal static new ManualLogSource Logger;
        public static ConfigEntry<float> StartFade;
        public static ConfigEntry<float> FadeDuration;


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
            FadeDuration = Config.Bind(
                "General",
                "FadeDuration",
                0.25f,
                "The time in seconds it takes for a note to fully disappear after starting to fade."
            );
            Logger.LogInfo($"Plugin {PLUGIN_GUID} is loaded!");
            var harmony = new Harmony(PLUGIN_GUID);
			harmony.PatchAll(typeof(BaseKillableNotePatches));

        }
    }

    // This is just a marker to know if we've already applied the fade effect to this note
    public sealed class NoteFadedMarker : MonoBehaviour { }

    [HarmonyPatch(typeof(BaseKillableNote))]
    [HarmonyPatch("RhythmUpdate_Dead")]
    class BaseKillableNotePatches
    {
        static void Prefix(ref BaseKillableNote __instance)
		{
            // Brawl notes don't need to fade, since they disappear instantly by default.
            if (__instance is BrawlNote) return;

            // Check if we added the fade effect already
            if (__instance.GetComponent<NoteFadedMarker>() != null) return;

            // deathTimer counts down from 1 to 0, so calculate when to start fading
            float fadeStartTime = 1 - NoteFading.StartFade.Value;

            // Wait until we reach the fade start time
            if (__instance.deathTimer > fadeStartTime) return;

            float fadeDuration = NoteFading.FadeDuration.Value;

            // copy ref param to a local variable so we can use it inside lambdas
            var instance = __instance;

            // Add the marker so we don't apply the fade effect multiple times
            instance.gameObject.AddComponent<NoteFadedMarker>();

            // for each SpriteRenderer in the note, fade it out over fadeDuration seconds
            foreach (SpriteRenderer sr in instance.GetComponentsInChildren<SpriteRenderer>())
            {
                sr.DOFade(0f, fadeDuration).OnComplete(() =>
                {
                    // destroy the note object after fading out, unless it's the final note
                    // destroying the final note can cause issues with level completion
                    if (instance.gameObject != null && !instance.final)
                    {
                        UnityEngine.Object.Destroy(instance.gameObject);
                    }
                });
            }

            // for each TrailRenderer in the note, fade it out over fadeDuration seconds
            foreach (TrailRenderer tr in instance.GetComponentsInChildren<TrailRenderer>())
            {
                var keys = tr.colorGradient.alphaKeys;
                for (int i = 0; i < keys.Length; i++)
                {
                    int idx = i;
                    DOTween.To(
                        () => keys[idx].alpha,
                        x =>
                        {
                            keys[idx].alpha = x;
                            var newGrad = tr.colorGradient;
                            newGrad.alphaKeys = keys;
                            tr.colorGradient = newGrad;
                        },
                        0f,
                        fadeDuration
                    );
                }
            }

            return;
		}
    }
}
