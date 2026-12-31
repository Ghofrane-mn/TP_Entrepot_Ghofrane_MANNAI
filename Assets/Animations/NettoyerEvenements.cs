using System.Linq;
using UnityEditor;
using UnityEngine;

// Outil d'édition : supprime les Animation Events sans nom de fonction
// dans les clips .anim du dossier Assets. À placer dans Assets/Editor.
public static class NettoyerEvenements
{
    [MenuItem("Tools/Supprimer les events vides")]
    static void Nettoyer()
    {
        int total = 0;

        foreach (string guid in AssetDatabase.FindAssets("t:AnimationClip", new[] { "Assets" }))
        {
            string chemin = AssetDatabase.GUIDToAssetPath(guid);
            if (!chemin.EndsWith(".anim")) continue;

            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(chemin);
            var events = AnimationUtility.GetAnimationEvents(clip);
            var valides = events.Where(e => !string.IsNullOrEmpty(e.functionName)).ToArray();
            if (valides.Length == events.Length) continue;

            AnimationUtility.SetAnimationEvents(clip, valides);
            EditorUtility.SetDirty(clip);
            total += events.Length - valides.Length;
            Debug.Log($"Events vides supprimés dans {chemin}");
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"Total supprimé : {total}");
    }
}
