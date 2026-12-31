
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Animations.Rigging;

// TP2 : Cycle de manutention.
// Aller au carton, le saisir, le porter et le déposer.
// Principes : NavMesh, Animation Events et IK.

[RequireComponent(typeof(NavMeshAgent))]
public class Manutentionnaire : MonoBehaviour
{
    [Header("References")]
    [SerializeField] Animator animator;
    [SerializeField] Transform pointDePortage;
    [SerializeField] Rig rigPortage;
    [SerializeField] ReactionApproche reaction;

    [Header("Activite")]
    [SerializeField]
    string activiteAuPoste =
        "Je vérifie la nouvelle implantation";

    public string Activite { get; private set; }
    public bool Bloque { get; private set; }

    private NavMeshAgent agent;
    private Vector3 poste;
    private Quaternion orientationPoste;

    private Reception.Tache tache;
    private Transform cartonEnMain;

    private bool saisieFaite;
    private bool depotFait;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();

        if (animator == null)
            animator = GetComponent<Animator>();

        poste = transform.position;
        orientationPoste = transform.rotation;

        Activite = activiteAuPoste;
    }

    void Start()
    {
        animator.SetBool("AuPoste", true);
        animator.SetBool("Porte", false);

        if (rigPortage != null)
            rigPortage.weight = 0f;

        StartCoroutine(Cycle());
    }

    void Update()
    {
        animator.SetFloat(
            "Vitesse",
            agent.velocity.magnitude,
            0.1f,
            Time.deltaTime
        );
    }

    IEnumerator Cycle()
    {
        while (true)
        {
            tache = Reception.Instance != null
                ? Reception.Instance.DemanderTache()
                : null;

            // Aucune tâche disponible
            if (tache == null)
            {
                if ((transform.position - poste)
                    .sqrMagnitude > 0.25f)
                {
                    Activite = "Je retourne à mon poste";

                    yield return Aller(poste);

                    yield return Tourner(
                        poste + orientationPoste * Vector3.forward
                    );
                }

                animator.SetBool("AuPoste", true);

                if (reaction != null)
                    reaction.enabled = true;

                Activite = activiteAuPoste;

                yield return new WaitForSeconds(1f);
                continue;
            }

            // Désactiver la réaction du TP1
            // pendant la manutention
            if (reaction != null)
                reaction.enabled = false;

            animator.SetBool("AuPoste", false);

            // 1. Aller chercher le carton
            Activite = "Je vais chercher un carton au quai";

            yield return Aller(tache.Carton.position);
            yield return Tourner(tache.Carton.position);

            // 2. Ramasser le carton
            Activite = "Je prends un carton";

            saisieFaite = false;

            animator.SetTrigger("Saisir");

            yield return new WaitUntil(() => saisieFaite);

            // 3. Transporter le carton
            Activite =
                $"Je porte un carton vers {tache.Emplacement.name}";

            animator.SetBool("Porte", true);

            yield return Aller(tache.Emplacement.position);
            yield return Tourner(tache.Emplacement.position);

            // 4. Déposer le carton
            Activite = "Je dépose le carton";

            depotFait = false;

            animator.SetTrigger("Deposer");

            yield return new WaitUntil(() => depotFait);

            animator.SetBool("Porte", false);
        }
    }

    // Navigation vers une destination
    IEnumerator Aller(Vector3 but)
    {
        var filtre = new NavMeshQueryFilter
        {
            agentTypeID = agent.agentTypeID,
            areaMask = agent.areaMask
        };

        // Chercher le point du NavMesh
        // le plus proche de la destination
        if (!NavMesh.SamplePosition(
            but,
            out NavMeshHit hit,
            1.5f,
            filtre))
        {
            Debug.LogWarning(
                $"{name} : aucun point du NavMesh près de {but}"
            );

            yield break;
        }

        agent.isStopped = false;
        agent.SetDestination(hit.position);

        while (true)
        {
            if (agent.pathPending)
            {
                yield return null;
                continue;
            }

            Bloque =
                agent.pathStatus != NavMeshPathStatus.PathComplete;

            if (Bloque)
            {
                // Attendre que le passage se libère
                agent.isStopped = true;

                yield return new WaitForSeconds(0.5f);

                agent.isStopped = false;

                // Recalculer le chemin
                agent.SetDestination(hit.position);

                continue;
            }

            if (agent.remainingDistance <= agent.stoppingDistance)
                break;

            yield return null;
        }

        Bloque = false;
        agent.isStopped = true;
    }

    // Tourner vers le carton ou son emplacement
    IEnumerator Tourner(Vector3 cible)
    {
        Vector3 dir = cible - transform.position;

        dir.y = 0f;

        if (dir.sqrMagnitude < 0.0001f)
            yield break;

        Quaternion vise = Quaternion.LookRotation(dir);

        agent.updateRotation = false;

        while (Quaternion.Angle(transform.rotation, vise) > 3f)
        {
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                vise,
                240f * Time.deltaTime
            );

            yield return null;
        }

        agent.updateRotation = true;
    }

    // Animation Event : Saisie
    public void Saisie()
    {
        if (tache == null || saisieFaite)
            return;

        cartonEnMain = tache.Carton;

        cartonEnMain.SetParent(pointDePortage, true);

        StartCoroutine(Caler(cartonEnMain));

        if (rigPortage != null)
            rigPortage.weight = 1f;

        saisieFaite = true;

        Debug.Log($"{name} : carton saisi");
    }

    // Animation Event : Depot
    public void Depot()
    {
        if (cartonEnMain == null || depotFait)
            return;
        Debug.Log($"{name} : dépôt sur {tache.Emplacement.name}, " +
          $"distance {Vector3.Distance(transform.position, tache.Emplacement.position):F1} m");
        cartonEnMain.SetParent(tache.Emplacement, true);

        StartCoroutine(Caler(cartonEnMain));

        cartonEnMain = null;

        if (rigPortage != null)
            rigPortage.weight = 0f;

        depotFait = true;

        Debug.Log($"{name} : carton déposé");
    }

    // Repositionnement progressif du carton
    IEnumerator Caler(Transform objet, float duree = 0.4f)
    {
        Vector3 p0 = objet.localPosition;
        Quaternion r0 = objet.localRotation;

        for (float t = 0f;
             t < 1f;
             t += Time.deltaTime / duree)
        {
            objet.localPosition =
                Vector3.Lerp(p0, Vector3.zero, t);

            objet.localRotation =
                Quaternion.Slerp(r0, Quaternion.identity, t);

            yield return null;
        }

        objet.localPosition = Vector3.zero;
        objet.localRotation = Quaternion.identity;
    }
}
