using UnityEngine;

// Recopie le clignement du corps sur le mesh des cils.
public class CilsSuivent : MonoBehaviour
{
    public SkinnedMeshRenderer corps;   // Ch17_Body
    public SkinnedMeshRenderer cils;    // Ch17_Eyelashes
    public string forme = "YeuxFermes";

    int iCorps = -1, iCils = -1;

    void Start()
    {
        if (corps != null) iCorps = corps.sharedMesh.GetBlendShapeIndex(forme);
        if (cils != null) iCils = cils.sharedMesh.GetBlendShapeIndex(forme);
        if (iCorps < 0 || iCils < 0)
            Debug.LogWarning($"{name} : forme {forme} introuvable sur le corps ou les cils");
    }

    void LateUpdate()
    {
        if (iCorps < 0 || iCils < 0) return;
        cils.SetBlendShapeWeight(iCils, corps.GetBlendShapeWeight(iCorps));
    }
}
