using System;
using System.Reflection;
using Courier;
using UnityEditor.SceneManagement;
using UnityEngine;

// Shared setup for the isolated, edit-mode checks. Each case starts with a fresh scene.
internal static class TrialCheck
{
    internal const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

    internal static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    internal static HaulTrial OpenTrial()
    {
        EditorSceneManager.OpenScene(MakeTrial.ScenePath);
        return UnityEngine.Object.FindAnyObjectByType<HaulTrial>();
    }

    internal static void Simulate(Action check)
    {
        var previous = Physics.simulationMode;
        Physics.simulationMode = SimulationMode.Script;
        try { check(); }
        finally { Physics.simulationMode = previous; }
    }
}
