# Conception — [NomA] et [NomB]

## 1. Nouvelle organisation

**Nom proposé :** [À COMPLÉTER]. La scène contient quatre zones nommées réception, stockage, préparation et expédition. Le plan ci-dessous reprend ces fonctions ; leur emplacement et leurs dimensions sont à valider sur une capture de la scène vue de dessus.

```text
┌────────────────────┬───────────────────┐
│ Réception          │ Stockage          │
│ [position à valider]│ [position à valider]│
├────────────────────┼───────────────────┤
│ Préparation        │ Expédition        │
│ [position à valider]│ [position à valider]│
└────────────────────┴───────────────────┘
       Allées : [À COMPLÉTER]
```

Je retiens une largeur d’allée de **[À COMPLÉTER] m**, mesurée **[À COMPLÉTER : entre quels bords / avec quel outil]**. Je la justifie par **[À COMPLÉTER : passage des opérateurs, visiteurs et/ou cartons, avec principe de CM/TD effectivement vu]**. La scène comporte des marquages d’allée et une surface de navigation ; leur présence ne suffit pas à établir une largeur mesurée.

La simulation peut servir à observer le déplacement vers les cartons et emplacements, le cycle de manutention, ainsi que les interactions visibles entre visiteurs et opérateurs. Elle ne constitue pas à elle seule une validation de sécurité ou de performance réelle : **[limite observée à compléter]**.

![TP1_01 — Vue de dessus de la scène Unity, avec les quatre zones et leurs circulations visibles.](Captures/TP1_01_plan-dessus.png)

**Légende :** `TP1_01_plan-dessus.png` — Vue de dessus de la scène Unity ; les zones fonctionnelles sont visibles. La largeur des allées reste à mesurer.

## 2. Séance 1 — Réaction à l’approche

J’ai choisi **[À COMPLÉTER : comportement effectivement testé]**. J’ai écarté **[alternative]**, car **[raison observée ou principe de cours]**. Le script configure une entrée à 2 m, une sortie à 2,6 m et un délai de réaction de 0,4 s ; il commande l’orientation, le regard et une bulle. Ce sont des valeurs lues dans le code, pas des mesures de mon essai. Le principe de CM/TD mobilisé est **[À COMPLÉTER : notion réellement vue, par exemple distance, attention ou perception]**.

**Essai réalisé :** [À COMPLÉTER : observation, nombre d’essais]. **Limite constatée :** [À COMPLÉTER].

![TP1_02 — Vue de dessus des opérateurs et de leur zone de travail.](Captures/TP1_02_seance1-operateur.png)

**Légende :** `TP1_02_seance1-operateur.png` — Vue de la mise en place. Cette image fixe ne montre pas la réaction animée à l’approche.

## 3. Séance 2 — Réception et manutention

J’ai choisi **[À COMPLÉTER : nombre d’opérateurs / organisation testée]**. J’ai écarté **[alternative]**, car **[raison constatée]**. Dans le code, la touche T lance l’arrivée du camion ; les cartons et emplacements sont distribués dans des files, puis chaque opérateur suit un cycle de déplacement, prise, transport et dépôt. Les animations déclenchent la prise et le dépôt. Ces éléments décrivent le code, pas le résultat de mes essais.

**Mesures de mes essais :** à 2 opérateurs, [temps] sur [nombre] essais ; à 3 opérateurs, [temps] sur [nombre] essais. Le principe de TD/CM utilisé pour comparer ces cas est **[À COMPLÉTER : référence précise vue en cours]**. **Limite constatée :** [À COMPLÉTER].

![TP2_01 — Vue de dessus du quai, du camion, des cartons et d’un opérateur.](Captures/TP2_01_reception.png)

**Légende :** `TP2_01_reception.png` — Mise en place de la réception ; l’image ne prouve pas le temps de traitement ni la fin du cycle.

![TP2_02 — Vue de dessus de l’opérateur et des cartons dans la zone de manutention.](Captures/TP2_02_manutention.png)

**Légende :** `TP2_02_manutention.png` — Vue de la zone de manutention ; cette image fixe ne montre pas une saisie ou un dépôt en cours.

## 4. Séance 3 — Cohabitation avec un visiteur

J’ai choisi **[À COMPLÉTER : comportement testé]** et écarté **[alternative]**, car **[raison]**. Le code prévoit l’annonce d’activité lorsque le visiteur est proche, dans le champ de vision et regarde l’opérateur. Il prévoit aussi une demande de passage si l’opérateur est bloqué, un contournement annoncé et un ralentissement. Les seuils inscrits dans le script (notamment 6 m de vision, 2 m pour le passage, 1,2 m pour ralentir et 0,45 m de zone intime) sont des paramètres du code ; ils ne prouvent pas les distances obtenues en essai.

Le lien avec le CM est **[À COMPLÉTER : notion réellement étudiée — distances, attention ou perception]**. **Distance minimale mesurée :** [valeur] m, sur [nombre] essais. **Limite constatée :** [À COMPLÉTER].

![TP3_01 — Vue de dessus de deux personnages dans la zone de travail.](Captures/TP3_01_cohabitation.png)

**Légende :** `TP3_01_cohabitation.png` — Vue de la disposition des personnages ; cette image fixe ne montre ni annonce, ni demande de passage, ni contournement.

## 5. Bonus et bilan

### Bonus — Des doigts qui tiennent vraiment le carton

Le calque `Doigts`, limité aux mains par le masque `Mains`, joue un Blend Tree entre `Prise_Ouverte` et `Prise_Fermee` selon la largeur mesurée sur les Renderer du carton. `DoigtsPortage` place les deux cibles IK à partir de ces limites et reconstruit le rig une fois l’état `Porter` stabilisé. Sur le carton testé (environ 0,44 m de large), les deux poignets atteignent leurs cibles et le rig IK reste à poids 1. En gros plan, les doigts touchent les côtés, les pouces reposent sur le dessus et aucune traversée visible n’apparaît.

| Vue | Avant | Après |
|---|---|---|
| Côté | ![Avant — vue latérale](Captures/BonusDoigts_Avant_Cote.png) | ![Après — vue latérale](Captures/BonusDoigts_Apres_Cote.png) |
| Subjective | ![Avant — vue subjective](Captures/BonusDoigts_Avant_Subjective.png) | ![Après — vue subjective](Captures/BonusDoigts_Apres_Subjective.png) |

**Limite :** le contact est vérifié visuellement dans la séquence testée ; aucun rayon ni collision par phalange ne garantit le contact pour toutes les tailles et orientations de carton.

Les autres scripts présents comprennent notamment un suivi de tête et un portage avec IK ; leur présence dans le projet ne permet pas d’affirmer qu’ils ont tous été testés ou terminés.

J’ai retenu que **[À COMPLÉTER : enseignement tiré de vos essais]**. Trois limites constatées :

1. [À COMPLÉTER : limite de la simulation ou de l’essai].
2. [À COMPLÉTER : limite de la mesure ou du scénario].
3. [À COMPLÉTER : problème restant].

Les blend shapes et certaines corrections ont été réalisés avec l’aide d’une IA.

### Contrôle des captures

J’ai enregistré des captures de la scène dans `Captures`, dans l’ordre d’apparition, sous les noms `TP<séance>_<numéro>_<sujet>.png`. Les quatre images du bonus montrent la prise avant et après, de côté et en vue subjective. Les autres vues fixes illustrent l’implantation, mais ne remplacent pas des captures des comportements en cours d’exécution.

### Liste de contrôle du rendu

- [ ] PDF `Conception_[NomA]_[NomB].pdf`, sans page de garde, 5 pages maximum ; nombre de pages à vérifier après validation.
- [ ] ZIP des captures renommées et légendées.
- [ ] ZIP du projet Unity sans `Library`, `Temp`, `Logs` ni `obj`.
- [ ] Archive extraite et projet réouvert dans Unity Hub.
