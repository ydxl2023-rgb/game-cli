using Oathx.Battle;
using Oathx.Behavior.Editor;
using UnityEditor;

/// <summary>Supplies the project's explicit actor expression catalog to the generic behavior editor.</summary>
[InitializeOnLoad]
public static class ActorBehaviorEditorIntegration
{
    /// <summary>Register the project profile without referencing Battle from the behavior package.</summary>
    static ActorBehaviorEditorIntegration()
    {
        BehaviorEditorWindow.configuring += OnConfigure;
        EditorApplication.delayCall += OnConfigureOpenWindows;
    }

    /// <summary>Configure windows restored before the project initializer ran.</summary>
    private static void OnConfigureOpenWindows()
    {
        foreach (var window in UnityEngine.Resources.FindObjectsOfTypeAll<BehaviorEditorWindow>())
            OnConfigure(window);
    }

    /// <summary>Install signatures whose host callbacks cannot execute gameplay.</summary>
    /// <param name="window">Editor receiving the actor capability profile.</param>
    private static void OnConfigure(BehaviorEditorWindow window)
    {
        window.ConfigureExpressionBinding(ActorExpressionBinding.CreateValidationBinding());
    }
}
