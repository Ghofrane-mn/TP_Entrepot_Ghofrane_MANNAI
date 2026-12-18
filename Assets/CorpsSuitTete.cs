using System.Collections;
using UnityEngine;
using UnityEngine.Animations.Rigging;
using UnityEngine.InputSystem;

// TD5 : le corps de l'avatar suit la tête de l'utilisateur.
// Touche C : calibration, debout, droit, regard à l'horizontale.
// À placer sur la racine de l'avatar, l'objet qui porte l'Animator et le Rig
// Builder.

[RequireComponent(typeof(Animator))]
public class CorpsSuitTete : MonoBehaviour
{
    [SerializeField] Transform cameraXR;          // Main Camera de l'XR Origin
    [SerializeField] Transform teteCible;         // Tete_Cible, enfant de la Main Camera
    [SerializeField] Transform sol;               // racine de l'XR Origin, posée au sol
    [SerializeField] Rig rigIK;                   // Rig 1
    [SerializeField] float seuilRotation = 25f;   // écart de cap toléré avant de tourner le corps (°)
    [SerializeField] float vitesseRotation = 5f;
    [SerializeField] Key toucheCalibration = Key.C;   // à changer si le simulateur l'utilise

    Transform osTete;
    Vector3 echelleInitiale;
    float hauteurTeteAvatar;   // hauteur de l'os de la tête au-dessus des pieds, à l'échelle initiale
    Vector3 teteDansCorps;     // os de la tête dans le repère de la racine, projeté au sol
    bool tourne;

    void Awake()
    {
        osTete = GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Head);
        echelleInitiale = transform.localScale;
        hauteurTeteAvatar = osTete.position.y - transform.position.y;
        teteDansCorps = transform.InverseTransformPoint(osTete.position);
        teteDansCorps.y = 0f;
    }

    void Update()
    {
        if (Keyboard.current != null &&
            Keyboard.current[toucheCalibration].wasPressedThisFrame)
            StartCoroutine(Calibrer());

        // cap du regard, projeté sur le sol
        Vector3 cap = Vector3.ProjectOnPlane(cameraXR.forward, Vector3.up);
        if (cap.sqrMagnitude > 1e-4f)
        {
            cap.Normalize();
            float ecart = Vector3.Angle(transform.forward, cap);

            if (ecart > seuilRotation)
                tourne = true;    // la tête s'écarte trop : le corps suit

            if (tourne)
            {
                transform.rotation = Quaternion.Slerp(
                    transform.rotation,
                    Quaternion.LookRotation(cap, Vector3.up),
                    vitesseRotation * Time.deltaTime
                );

                if (ecart < 2f)
                    tourne = false;
            }
        }

        Placer();
    }

    // la racine se place pour que la tête de l'avatar tombe sous la cible, pieds au sol
    void Placer()
    {
        Vector3 p = teteCible.position - transform.TransformVector(teteDansCorps);
        transform.position = new Vector3(p.x, sol.position.y, p.z);
    }

    IEnumerator Calibrer()
    {
        // 1. taille : la tête de l'avatar à la hauteur de celle de l'utilisateur
        float hauteur = teteCible.position.y - sol.position.y;

        transform.localScale = echelleInitiale * (hauteur / hauteurTeteAvatar);

        // 2. le corps face au regard
        Vector3 cap = Vector3.ProjectOnPlane(cameraXR.forward, Vector3.up).normalized;

        transform.rotation = Quaternion.LookRotation(cap, Vector3.up);

        Placer();

        // 3. deux images sans IK : la tête reprend la pose droite de l'Idle,
        //    puis sa rotation est recopiée dans la cible
        float poids = rigIK.weight;
        rigIK.weight = 0f;

        yield return null;
        yield return null;

        teteCible.rotation = osTete.rotation;

        rigIK.weight = poids;

        Debug.Log($"Calibration : tête à {hauteur:F2} m du sol, échelle × {hauteur / hauteurTeteAvatar:F2}");
    }
}