using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class AddFingerLayers
{
    public static string Configure()
    {
        var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>("Assets/Animations/Mains.mask");
        var open = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/Prise_Ouverte.anim");
        var closed = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/Prise_Fermee.anim");
        if (mask == null || open == null || closed == null)
            return "Le masque ou les clips de prise sont introuvables.";

        var output = new StringBuilder();
        var controllerPaths = new[]
        {
            "Assets/Operators/Animations/AC_Operateur_Reflexion.controller",
            "Assets/Operators/Animations/AC_Operateur_Verification.controller"
        };

        foreach (var path in controllerPaths)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller == null)
                return $"Contrôleur introuvable : {path}";

            if (!HasParameter(controller, "LargeurCarton"))
            {
                controller.AddParameter(new AnimatorControllerParameter
                {
                    name = "LargeurCarton",
                    type = AnimatorControllerParameterType.Float,
                    defaultFloat = 0.35f
                });
            }

            var layers = controller.layers;
            var layerIndex = System.Array.FindIndex(layers, layer => layer.name == "Doigts");
            if (layerIndex < 0)
            {
                controller.AddLayer("Doigts");
                layers = controller.layers;
                layerIndex = layers.Length - 1;
            }

            var fingerLayer = layers[layerIndex];
            fingerLayer.avatarMask = mask;
            fingerLayer.defaultWeight = 0f;
            fingerLayer.blendingMode = AnimatorLayerBlendingMode.Override;
            fingerLayer.iKPass = false;
            layers[layerIndex] = fingerLayer;
            controller.layers = layers;

            var stateMachine = fingerLayer.stateMachine;
            if (stateMachine == null)
                return $"La couche Doigts n'a pas de State Machine : {controller.name}";

            if (stateMachine.states.Length == 0)
            {
                var tree = new BlendTree
                {
                    name = "Prise selon largeur",
                    blendType = BlendTreeType.Simple1D,
                    blendParameter = "LargeurCarton",
                    useAutomaticThresholds = false,
                    minThreshold = 0.25f,
                    maxThreshold = 0.45f
                };
                AssetDatabase.AddObjectToAsset(tree, controller);
                tree.AddChild(closed, 0.25f);
                tree.AddChild(open, 0.45f);

                var state = stateMachine.AddState("Prise carton");
                state.motion = tree;
                state.writeDefaultValues = true;
                stateMachine.defaultState = state;
            }

            EditorUtility.SetDirty(controller);
            output.AppendLine($"{controller.name}: couche Doigts et paramètre LargeurCarton prêts.");
        }

        AssetDatabase.SaveAssets();
        return output.ToString();
    }

    static bool HasParameter(AnimatorController controller, string name)
    {
        foreach (var parameter in controller.parameters)
        {
            if (parameter.name == name && parameter.type == AnimatorControllerParameterType.Float)
                return true;
        }
        return false;
    }
}
