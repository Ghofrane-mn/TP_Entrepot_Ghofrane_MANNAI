
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// TP2 : arrivée du camion au quai (touche T),
// puis distribution des tâches de manutention.
// Une tâche associe un carton à son emplacement.

public class Reception : MonoBehaviour
{
    public sealed class Tache
    {
        public Transform Carton;
        public Transform Emplacement;
    }

    [Header("Camion")]
    [SerializeField] Transform camion;
    [SerializeField] Transform pointQuai;
    [SerializeField] float vitesseCamion = 3f;

    [Header("Cartons et emplacements")]
    [SerializeField] List<Transform> cartons;
    [SerializeField] List<Transform> emplacements;
    [SerializeField] Animator porte;            // TP2 (modification) : porte du quai
    [SerializeField] float dureeOuverture = 2f; // s : durée du clip d'ouverture

    public static Reception Instance { get; private set; }

    public bool CamionAQuai { get; private set; }

    readonly Queue<Transform> cartonsLibres = new();
    readonly Queue<Transform> emplacementsLibres = new();

    bool enRoute;

    void Awake()
    {
        Instance = this;

        // Masquer les cartons au démarrage
        foreach (Transform c in cartons)
        {
            c.gameObject.SetActive(false);
        }
    }

    void Update()
    {
        // Déclencher l'arrivée du camion avec T
        if (!enRoute &&
            Keyboard.current != null &&
            Keyboard.current.tKey.wasPressedThisFrame)
        {
            StartCoroutine(FaireArriver());
        }
    }

    IEnumerator FaireArriver()
    {
        enRoute = true;
        if (porte != null)
        {
            porte.SetTrigger("Ouvrir");
            yield return new WaitForSeconds(dureeOuverture);
        }

        // Déplacer le camion vers le quai
        while ((camion.position - pointQuai.position)
               .sqrMagnitude > 1e-4f)
        {
            camion.position = Vector3.MoveTowards(
                camion.position,
                pointQuai.position,
                vitesseCamion * Time.deltaTime
            );

            yield return null;
        }

        // Position finale exacte
        camion.position = pointQuai.position;

        // Faire apparaître les cartons sur la palette
        foreach (Transform c in cartons)
        {
            c.gameObject.SetActive(true);
            cartonsLibres.Enqueue(c);
        }

        // Enregistrer les emplacements disponibles
        foreach (Transform e in emplacements)
        {
            emplacementsLibres.Enqueue(e);
        }

        CamionAQuai = true;

        Debug.Log(
            $"[Réception] Camion à quai : " +
            $"{cartonsLibres.Count} cartons à ranger"
        );
    }

    // Appelé par un opérateur disponible
    public Tache DemanderTache()
    {
        if (!CamionAQuai ||
            cartonsLibres.Count == 0 ||
            emplacementsLibres.Count == 0)
        {
            return null;
        }

        return new Tache
        {
            Carton = cartonsLibres.Dequeue(),
            Emplacement = emplacementsLibres.Dequeue()
        };
    }
}
