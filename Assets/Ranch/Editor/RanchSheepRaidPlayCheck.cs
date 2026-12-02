using System;
using System.Linq;
using System.Reflection;
using BorderCollieRanch;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

internal static class RanchSheepRaidPlayCheck
{
    [MenuItem("Tools/Sheep Raid Check/Check Audio and Field Raid")]
    static void Check()
    {
        RanchGame game = Object.FindFirstObjectByType<RanchGame>();
        Require(game != null, "Open a ranch in Play Mode");
        game.Restart();
        for (int i = 1; i <= 2; i++)
        {
            AudioClip call = Resources.Load<AudioClip>("RanchVoice/SheepCall" + i);
            Require(call != null && call.channels == 1 && call.length > .5f && call.length < 2f, "Invalid sheep clip");
        }
        RanchAudio audio = (RanchAudio)typeof(RanchGame).GetField("audioCues", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(game);
        audio.SheepCall(game.Sim.Session.Flock[0], game.Sim.Player);
        Require(game.GetComponents<AudioSource>().Any(src => src.isPlaying && src.clip != null && src.clip.name.StartsWith("SheepCall")), "No sheep call played");
        var sim = game.Sim;
        var run = sim.Session;
        typeof(HerdSimulation).GetProperty(nameof(HerdSimulation.Player)).SetValue(sim, new Vector2(13, 12));
        Require(run.OpenGate(), "Fixture could not open the gate");
        bool seenEating = false, seenChasing = false, seenRetreating = false;
        double started = EditorApplication.timeSinceStartup;
        double beganEating = double.NaN;
        EditorApplication.update += CheckLive;
        void CheckLive()
        {
            try
            {
                Require(game != null && EditorApplication.timeSinceStartup < started + 25, "Field raid timed out");
                switch (sim.RaidStage)
                {
                    case CropRaidStage.Eating:
                        if (!seenEating)
                        {
                            seenEating = true;
                            beganEating = EditorApplication.timeSinceStartup;
                            Debug.Log($"Sheep raid live check: {sim.CropRaider.Name} reached the crop field.");
                        }
                        Require(!sim.DogChasingRaider, "The dog left before the meal window ended");
                        break;
                    case CropRaidStage.Chasing:
                        seenChasing = true;
                        Require(seenEating && EditorApplication.timeSinceStartup - beganEating >= 3.36, "Meal window was too short");
                        Require(run.CropPlantsRemaining == 22 && sim.DogChasingRaider, "Two plants should be lost before the dog dispatches");
                        break;
                    case CropRaidStage.Retreating:
                        seenRetreating = true;
                        Require(seenChasing && sim.DogIsDriving, "The dog must reach the sheep before it runs away");
                        break;
                    case CropRaidStage.Done:
                        Require(seenRetreating && run.RecoveredStray && sim.CropRaider.Position.y <= 13.35f, "The sheep did not leave the field with the dog");
                        Require(Object.FindObjectsByType<Text>(FindObjectsSortMode.None).Any(t => t.text.Contains("22 / 24")), "Crop loss not visible on the minimap");
                        EditorApplication.update -= CheckLive;
                        Debug.Log("Sheep raid live check passed: both audio clips import, a sheep call played, a named sheep ate two plants, and the dog chased after the delay and escorted it off the field.");
                        break;
                }
            }
            catch
            {
                EditorApplication.update -= CheckLive;
                throw;
            }
        }
    }

    static void Require(bool valid, string reason) { if (!valid) throw new InvalidOperationException(reason); }
}
