using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

// TP3 : outil de test. Cree deux murets qui laissent un passage etroit.
// A placer dans Assets/Editor.
public static class CreerCouloirTest
{
    const float largeurPassage = 1.4f;  // m
    const float longueurMuret = 4f;     // m, a ajuster pour fermer les cotes
    const float hauteur = 1.2f;         // m, assez bas pour voir par-dessus
    const float profondeur = 1.5f;      // m, longueur du couloir

    [MenuItem("Tools/Creer un couloir de test")]
    static void Creer()
    {
        Transform repere = Selection.activeTransform;
        if (repere == null)
        {
            Debug.LogWarning("Selectionnez d'abord l'objet vide qui marque le centre du couloir.");
            return;
        }

        var couloir = new GameObject("CouloirTest");
        couloir.transform.SetPositionAndRotation(
            repere.position, Quaternion.Euler(0f, repere.eulerAngles.y, 0f));
        Undo.RegisterCreatedObjectUndo(couloir, "Couloir de test");

        float decalage = (largeurPassage + longueurMuret) / 2f;
        CreerMuret(couloir.transform, "MuretGauche", -decalage);
        CreerMuret(couloir.transform, "MuretDroit", decalage);
        Selection.activeGameObject = couloir;
    }

    static void CreerMuret(Transform parent, string nom, float x)
    {
        GameObject muret = GameObject.CreatePrimitive(PrimitiveType.Cube);
        muret.name = nom;
        muret.transform.SetParent(parent, false);
        muret.transform.localPosition = new Vector3(x, hauteur / 2f, 0f);
        muret.transform.localScale = new Vector3(longueurMuret, hauteur, profondeur);

        // L'obstacle creuse le NavMesh : pas besoin de recuire
        var obstacle = muret.AddComponent<NavMeshObstacle>();
        obstacle.shape = NavMeshObstacleShape.Box;
        obstacle.size = Vector3.one;
        obstacle.carving = true;
    }
}
