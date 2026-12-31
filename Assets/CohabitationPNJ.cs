using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Animations.Rigging;
using TMPro;

// TP3 : cohabitation entre PNJ et joueur XR.
// Role : annoncer son activite, demander le passage ou contourner le visiteur.
// Principes : perception bornee, navigation, proxemie et regard par IK.
[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(Manutentionnaire))]
public class CohabitationPNJ : MonoBehaviour
{
    [Header("References")]
    [SerializeField] Transform visiteur;        // Main Camera de l'XR Origin
    [SerializeField] Transform teteOperateur;   // os de la tete de CET operateur
    [SerializeField] Rig rigRegard;             // rig separe du Rig 1 de la seance 1
    [SerializeField] GameObject bulle;          // bulle de CET operateur
    [SerializeField] TMP_Text texteBulle;       // texte de cette bulle
    [SerializeField] LayerMask calquesDecor;    // decor uniquement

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

    [Header("Mesures")]
    [SerializeField] float distanceMinimale = -1f;

    NavMeshAgent agent;
    Manutentionnaire manutention;
    ReactionApproche reaction;
    float vitesseNormale;
    float finMessage;
    float finRegard;
    bool passageDemande;
    bool contournementAnnonce;
    bool bulleAMoi;   // vrai si ce script a ouvert la bulle

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        manutention = GetComponent<Manutentionnaire>();
        reaction = GetComponent<ReactionApproche>();
        vitesseNormale = agent.speed;
    }

    void Start()
    {
        if (visiteur == null && Camera.main != null) visiteur = Camera.main.transform;
        if (rigRegard != null) rigRegard.weight = 0f;

        if (teteOperateur == null || bulle == null || texteBulle == null)
            Debug.LogWarning($"{name} : une reference de CohabitationPNJ est vide");
    }

    void Update()
    {

        // La reaction de la seance 1 est prioritaire : ne pas toucher a sa bulle
        if (reaction != null && reaction.enabled && reaction.Engage)
        {
            bulleAMoi = false;
            passageDemande = false;
            agent.speed = vitesseNormale;
            if (rigRegard != null) rigRegard.weight = 0f;
            return;
        }

        if (visiteur == null || teteOperateur == null || !agent.isOnNavMesh)
            return;

        Vector3 difference = visiteur.position - transform.position;
        difference.y = 0f;
        float distance = difference.magnitude;

        bool voit = VoitLeVisiteur();
        bool regarde = EstRegarde();
        bool enDeplacement = agent.hasPath &&
            agent.remainingDistance > agent.stoppingDistance;

        if (enDeplacement && distance < 3f && Time.frameCount % 30 == 0)
            Debug.Log($"{name} : TEST dist={distance:F1} bloque={manutention.Bloque} voit={voit} chemin={agent.pathStatus}");

        // Mesure pendant les croisements
        if (enDeplacement && distance < distancePassage &&
            (distanceMinimale < 0f || distance < distanceMinimale))
        {
            distanceMinimale = distance;
            Debug.Log($"{name} : distance minimale {distanceMinimale:F2} m");
        }

        // 1. Demander le passage
        if (manutention.Bloque && distance < distancePassage &&
            (voit || passageDemande))
        {
            agent.speed = vitesseNormale;
            passageDemande = true;
            Afficher("Pouvez-vous vous décaler, s'il vous plaît ?");
            finRegard = Time.time + 0.3f;
        }
        // 2. Remercier quand le chemin est libre
        else if (passageDemande && !manutention.Bloque && !agent.pathPending)
        {
            passageDemande = false;
            Afficher("Merci !");
        }
        // 3. Contourner et ralentir
        // 3. Contourner : prevenir a moins de 2 m, ralentir a moins de 1,2 m
        else if (!manutention.Bloque && !agent.pathPending &&
                 agent.pathStatus == NavMeshPathStatus.PathComplete &&
                 enDeplacement && distance < distancePassage &&
                 (voit || contournementAnnonce))
        {
            if (!contournementAnnonce)
            {
                contournementAnnonce = true;
                Afficher("Je passe derrière vous.");
                Debug.Log($"{name} : CONTOURNEMENT");
                //Debug.Break();
            }
            agent.speed = distance < distanceRalentissement
                ? vitesseNormale * facteurRalentissement
                : vitesseNormale;
        }

        else
        {
            agent.speed = vitesseNormale;
        }

        if (distance > distancePassage + 0.5f) contournementAnnonce = false;
        // 4. Annoncer son activite tant que le visiteur regarde
        if (distance < distanceAnnonce && voit && regarde && !passageDemande &&
            (Time.time >= finMessage || texteBulle.text == manutention.Activite))
        {
            if (!bulleAMoi) finRegard = Time.time + 1.2f;   // bref coup d'oeil
            Afficher(manutention.Activite);
        }

        // Respect de la zone intime
        if (enDeplacement && distance < distanceIntime) agent.speed = 0f;

        // Regard temporaire sans rotation du corps
        if (rigRegard != null)
        {
            float cible = voit && distance >= distanceIntime &&
                          Time.time < finRegard ? 1f : 0f;
            rigRegard.weight = Mathf.MoveTowards(
                rigRegard.weight, cible, 2f * Time.deltaTime);
        }

        // Orienter et fermer uniquement les bulles ouvertes par ce script
        if (bulleAMoi && bulle != null)
        {
            Vector3 direction = bulle.transform.position - visiteur.position;
            if (direction.sqrMagnitude > 0.001f)
                bulle.transform.rotation = Quaternion.LookRotation(direction);

            if (Time.time >= finMessage)
            {
                bulle.SetActive(false);
                bulleAMoi = false;
            }
        }
    }

    // Champ de 120 degres, moins de 6 m, aucun decor entre les deux
    bool VoitLeVisiteur()
    {
        Vector3 vers = visiteur.position - teteOperateur.position;
        if (vers.magnitude > distanceVision) return false;

        Vector3 horizontale = Vector3.ProjectOnPlane(vers, Vector3.up);
        if (Vector3.Angle(transform.forward, horizontale) > demiChampVision)
            return false;

        return !Physics.Linecast(teteOperateur.position, visiteur.position,
            calquesDecor, QueryTriggerInteraction.Ignore);
    }

    bool EstRegarde()
    {
        return Vector3.Angle(visiteur.forward,
            teteOperateur.position - visiteur.position) < angleRegard;
    }

    void Afficher(string message)
    {
        if (bulle == null || texteBulle == null) return;

        texteBulle.text = message;
        bulle.SetActive(true);
        finMessage = Time.time + dureeMessage;
        bulleAMoi = true;
    }

    void OnDisable()
    {
        if (agent != null) agent.speed = vitesseNormale;
        if (bulleAMoi && bulle != null) bulle.SetActive(false);
        bulleAMoi = false;
        if (rigRegard != null) rigRegard.weight = 0f;
    }
}