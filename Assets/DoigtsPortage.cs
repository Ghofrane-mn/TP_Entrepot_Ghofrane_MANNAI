using UnityEngine;

public class DoigtsPortage : MonoBehaviour
{
    public bool forcerPrise;        // pour tester
    public float largeur = 0.35f;   // largeur du carton en mètres
    Animator anim;
    int couche;

    void Start()
    {
        anim = GetComponent<Animator>();
        couche = anim.GetLayerIndex("Doigts");
    }

    void Update()

    {
        anim.SetFloat("LargeurCarton", largeur);
        bool tient = forcerPrise || anim.GetBool("Porte");
        float poids = Mathf.MoveTowards(anim.GetLayerWeight(couche), tient ? 1f : 0f, 4f * Time.deltaTime);
        anim.SetLayerWeight(couche, poids);
    }
}