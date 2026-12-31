using UnityEngine;

// TP1 (bonus) : la bouche suit l'amplitude de la voix, les paupieres clignent.
// Principe : animation faciale par blend shapes ou par os.
// A placer sur la racine de l'operateur.
public class VisageParlant : MonoBehaviour
{
    [SerializeField] ReactionApproche reaction;
    [SerializeField] AudioSource voix;            // facultatif

    [Header("Option 1 : blend shapes")]
    [SerializeField] SkinnedMeshRenderer visage;
    [SerializeField] string formeBouche = "";     // nom exact de la forme
    [SerializeField] string formeYeux = "";       // yeux fermes

    [Header("Option 2 : os")]
    [SerializeField] Transform machoire;
    [SerializeField] Vector3 rotationMachoire = new Vector3(12f, 0f, 0f);
    [SerializeField] Transform[] paupieres;
    [SerializeField] Vector3 rotationPaupiere = new Vector3(30f, 0f, 0f);

    [Header("Reglages")]
    [SerializeField] float gain = 20f;

    const float dureeClignement = 0.15f;          // s
    readonly float[] echantillons = new float[256];
    int indexBouche = -1, indexYeux = -1;
    float ouverture;                              // de 0 a 1
    float debutClignement;
    Quaternion reposMachoire;
    Quaternion[] reposPaupieres;

    void Start()
    {
        if (reaction == null) reaction = GetComponent<ReactionApproche>();

        if (visage != null)
        {
            indexBouche = visage.sharedMesh.GetBlendShapeIndex(formeBouche);
            indexYeux = visage.sharedMesh.GetBlendShapeIndex(formeYeux);
        }

        if (machoire != null) reposMachoire = machoire.localRotation;
        reposPaupieres = new Quaternion[paupieres != null ? paupieres.Length : 0];
        for (int i = 0; i < reposPaupieres.Length; i++)
            reposPaupieres[i] = paupieres[i].localRotation;

        debutClignement = Time.time + Random.Range(2f, 6f);
    }

    // LateUpdate : apres l'Animator, qui sinon ecraserait les os
    void LateUpdate()
    {
        AnimerBouche();
        Cligner();
    }

    void AnimerBouche()
    {
        float cible = 0f;
        bool parle = reaction != null && reaction.enabled && reaction.Engage;

        if (parle && voix != null && voix.clip != null)
        {
            if (voix.isPlaying)
            {
                voix.GetOutputData(echantillons, 0);
                float somme = 0f;
                foreach (float s in echantillons) somme += s * s;
                cible = Mathf.Clamp01(Mathf.Sqrt(somme / echantillons.Length) * gain);
            }
        }
        else if (parle)
        {
            cible = Mathf.PingPong(Time.time * 6f, 1f);   // sans voix : rythme fixe
        }

        ouverture = Mathf.Lerp(ouverture, cible, 15f * Time.deltaTime);

        if (indexBouche >= 0) visage.SetBlendShapeWeight(indexBouche, ouverture * 100f);
        if (machoire != null)
            machoire.localRotation = reposMachoire *
                Quaternion.Euler(rotationMachoire * ouverture);
    }

    void Cligner()
    {
        float t = (Time.time - debutClignement) / dureeClignement;
        float ferme = t > 0f && t < 1f ? Mathf.Sin(t * Mathf.PI) : 0f;
        if (t >= 1f) debutClignement = Time.time + Random.Range(2f, 6f);

        if (indexYeux >= 0) visage.SetBlendShapeWeight(indexYeux, ferme * 100f);
        for (int i = 0; i < reposPaupieres.Length; i++)
            paupieres[i].localRotation = reposPaupieres[i] *
                Quaternion.Euler(rotationPaupiere * ferme);
    }
}
