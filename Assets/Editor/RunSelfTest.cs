using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class RunSelfTest
{
    const string Flag = "IN309_RunSelfTest";

    static RunSelfTest()
    {
        EditorApplication.playModeStateChanged += s =>
        {
            if (s == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Flag, false))
            {
                SessionState.SetBool(Flag, false);
                new GameObject("Week11SelfTest").AddComponent<Week11SelfTest>();
            }
        };
    }

    [MenuItem("IN309/Run Week 11 Self-Test")]
    static void Run()
    {
        SessionState.SetBool(Flag, true);
        EditorApplication.isPlaying = true;
    }
}
