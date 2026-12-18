
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Animations.Rigging;
using TMPro;

// TP3 : cohabitation entre PNJ et joueur XR.
// Principes : perception bornee, navigation,
// proxemie et regard par IK.

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(Manutentionnaire))]
public class CohabitationPNJ : MonoBehaviour
{
    [Header("References")]
    [SerializeField] Transform visiteur;
    [SerializeField] Transform teteOperateur;
    [SerializeField] Manutentionnaire manutention;
    [SerializeField] Rig rigRegard;
    [SerializeField] GameObject bulle;
    [SerializeField] TMP_Text texteBulle;
    [SerializeField] LayerMask calquesDecor;
    [SerializeField] ReactionApproche reaction;

    [Header("Distances")]
    [SerializeField] float distanceAnnonce = 4f;
    [SerializeField] float distanceVision = 6f;
    [SerializeField] float distancePassage = 2f;
    [SerializeField] float distanceRalentissement = 1.2f;
    [SerializeField] float distanceIntime = 0.45f;

    [Header("Regard")]
    [SerializeField] float demiChampVision = 60f;
    [SerializeField] float angleRegard = 15f;

    [Header("Comportement")]
    [SerializeField] float facteurRalentissement = 0.4f;
    [SerializeField] float dureeMessage = 2.5f;
    [SerializeField] float delaiAnnonce = 5f;

    [Header("Mesures")]
    [SerializeField] float distanceMinimale = -1f;

    private NavMeshAgent agent;
    private float vitesseNormale;
    private float finMessage;
    private float finRegard;
    private float prochaineAnnonce;

    private bool passageDemande;
    private bool contournementAnnonce;

    void Start()
    {
        Afficher("Test de la bulle");
        agent = GetComponent<NavMeshAgent>();

        if (manutention == null)
            manutention = GetComponent<Manutentionnaire>();

        if (visiteur == null && Camera.main != null)
            visiteur = Camera.main.transform;

        vitesseNormale = agent.speed;

        if (bulle != null)
            bulle.SetActive(false);

        if (rigRegard != null)
            rigRegard.weight = 0f;
    }

    void Update()
    {
        if (reaction != null && reaction.enabled)
            return;

        if (visiteur == null ||
            teteOperateur == null ||
            manutention == null ||
            !agent.isOnNavMesh)
            return;

        Vector3 difference =
            visiteur.position - transform.position;

        difference.y = 0f;

        float distance = difference.magnitude;

        bool voit = VoitLeVisiteur();
        bool regarde = EstRegarde();

        bool enDeplacement =
            agent.hasPath &&
            agent.remainingDistance >
            agent.stoppingDistance;

        // Mesure pendant les croisements.
        if (enDeplacement && distance < distancePassage)
        {
            if (distanceMinimale < 0f ||
                distance < distanceMinimale)
            {
                distanceMinimale = distance;
            }
        }

        // 1. Demander le passage.
        if (manutention.Bloque &&
            distance < distancePassage &&
            voit)
        {
            agent.speed = vitesseNormale;

            if (!passageDemande)
            {
                passageDemande = true;

                Afficher(
                    "Pouvez-vous vous decaler, s'il vous plait ?"
                );
            }

            finRegard = Time.time + 0.3f;
        }

        // 2. Remercier quand le chemin est libere.
        else if (passageDemande &&
                 !manutention.Bloque &&
                 !agent.pathPending)
        {
            passageDemande = false;

            Afficher("Merci !");
        }

        // 3. Contourner et ralentir.
        else if (!manutention.Bloque &&
                 !agent.pathPending &&
                 agent.pathStatus ==
                 NavMeshPathStatus.PathComplete &&
                 enDeplacement &&
                 distance < distanceRalentissement &&
                 voit)
        {
            agent.speed =
                vitesseNormale * facteurRalentissement;

            if (!contournementAnnonce)
            {
                contournementAnnonce = true;

                Afficher("Je passe derriere vous.");
            }
        }
        else
        {
            agent.speed = vitesseNormale;
        }

        if (distance > distancePassage)
            contournementAnnonce = false;

        // 4. Annoncer son activite sans interrompre
        // le cycle de manutention.
        if (distance < distanceAnnonce &&
            voit && regarde &&
            !passageDemande &&
            Time.time >= prochaineAnnonce &&
            Time.time >= finMessage)
        {
            Afficher(manutention.Activite);

            prochaineAnnonce =
                Time.time + delaiAnnonce;

            finRegard = Time.time + 1.2f;
        }

        // Respect de la zone intime.
        if (enDeplacement &&
            distance < distanceIntime)
        {
            agent.speed = 0f;
        }

        // Regard temporaire sans rotation du corps.
        if (rigRegard != null)
        {
            float cible =
                voit &&
                distance >= distanceIntime &&
                Time.time < finRegard
                ? 1f : 0f;

            rigRegard.weight = Mathf.MoveTowards(
                rigRegard.weight,
                cible,
                2f * Time.deltaTime
            );
        }

        // Orienter la bulle vers le joueur.
        if (bulle != null && bulle.activeSelf)
        {
            Vector3 direction =
                bulle.transform.position -
                visiteur.position;

            if (direction.sqrMagnitude > 0.001f)
            {
                bulle.transform.rotation =
                    Quaternion.LookRotation(direction);
            }

            if (Time.time >= finMessage)
                bulle.SetActive(false);
        }
    }

    bool VoitLeVisiteur()
    {
        Vector3 vers =
            visiteur.position -
            teteOperateur.position;

        if (vers.magnitude > distanceVision)
            return false;

        Vector3 directionHorizontale =
            Vector3.ProjectOnPlane(
                vers, Vector3.up
            );

        if (Vector3.Angle(
            transform.forward,
            directionHorizontale
        ) > demiChampVision)
            return false;

        return !Physics.Linecast(
            teteOperateur.position,
            visiteur.position,
            calquesDecor,
            QueryTriggerInteraction.Ignore
        );
    }

    bool EstRegarde()
    {
        return Vector3.Angle(
            visiteur.forward,
            teteOperateur.position -
            visiteur.position
        ) < angleRegard;
    }

    void Afficher(string message)
    {
        if (bulle == null || texteBulle == null)
            return;

        texteBulle.text = message;
        bulle.SetActive(true);

        finMessage = Time.time + dureeMessage;
    }

    void OnDisable()
    {
        if (agent != null)
            agent.speed = vitesseNormale;

        if (bulle != null)
            bulle.SetActive(false);

        if (rigRegard != null)
            rigRegard.weight = 0f;
    }
}
