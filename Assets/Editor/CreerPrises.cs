using UnityEditor;
using UnityEngine;

public static class CreerPrises
{
    [MenuItem("Outils/Créer les prises")]
    static void Creer()
    {
        // 1 = doigt tendu, -1 = plié
        Clip("Prise_Ouverte", 0.5f, 0.2f);
        Clip("Prise_Fermee", 0.1f, -0.3f);
        AssetDatabase.SaveAssets();
    }

    static void Clip(string nom, float doigts, float pouce)
    {

        string chemin = "Assets/" + nom + ".anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(chemin);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, chemin);
        }

        foreach (string main in new[] { "LeftHand", "RightHand" })
            foreach (string d in new[] { "Thumb", "Index", "Middle", "Ring", "Little" })
            {
                float v = d == "Thumb" ? pouce : doigts;
                for (int i = 1; i <= 3; i++)
                    Courbe(clip, $"{main}.{d}.{i} Stretched", v);
                Courbe(clip, $"{main}.{d}.Spread", 0f);
            }

        EditorUtility.SetDirty(clip);
    }

    static void Courbe(AnimationClip clip, string nom, float v)
    {
        AnimationUtility.SetEditorCurve(clip,
            EditorCurveBinding.FloatCurve("", typeof(Animator), nom),
            AnimationCurve.Constant(0f, 0.1f, v));
    }
}