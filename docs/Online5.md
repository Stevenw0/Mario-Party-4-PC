# Mario Party 4 PC — Online 5

Version personnelle expérimentale USA Rev. 0. Tous les participants doivent lancer la même version depuis `Online5-USA-Rev0/Online.exe`. Online 4 et son profil sont conservés.

## The Final Battle!

Les quatre incidents précédents laissaient un écart de 27 tirages du générateur de jeu. Dans ce combat, chaque particule créée consommait trois tirages. Le rendu libère les emplacements et leur disponibilité peut varier. Le module du combat utilise désormais en ligne un générateur séparé pour ces trois tirages. Le chemin hors ligne conserve les appels au générateur du jeu. Les comparaisons de synchronisation restent actives.

Un essai a simulé sur les invités neuf allocations indisponibles au compteur interne 2 400. La version antérieure diverge à l’image réseau 2 407. Avec le correctif, les parties à deux et trois instances reviennent toutes à l’image 3 290. Ce test reproduit un mécanisme compatible avec les incidents, sans établir rétrospectivement leur cause exacte.

| Essai sans perturbation | Combats terminés |
|---|---:|
| Deux instances | 6/6 |
| Trois instances | 6/6 |
| Quatre instances | 6/6 |
| Deux instances et commandes CPU | 3/3 |

[Résultats des combats](Online5-combats.csv). Vérification de l’entrée dans le combat, du retour à la même image sur chaque instance et de la fermeture des sessions. Les 21 manches utilisent le module m450Dll.dll identique octet par octet à celui livré, avec un moteur de test accéléré. Le nombre d’instances ne modifie pas les règles du combat solo. La campagne initiale concernait ce combat. Les essais complémentaires sont détaillés plus bas.

## Option de mémoire

La case **Cache réduit (16 Mio)** ne concerne que le PC où elle est cochée. Par défaut, le cache de textures reste à 128 Mio. Décocher en cas de saccades.

Quatre séries de huit manches sur deux instances locales, budgets dans l’ordre 128, 16, 16 puis 128 Mio. Même ordre de jeux, durées variables. Le test porte sur Booksquirm, Trace Race et Domination avec le moteur instrumenté.

| Budget | Mémoire privée en fin de série | Médiane des intervalles | 99e centile |
|---|---:|---:|---:|
| 128 Mio | 1 131 à 1 136 Mio | 1,03 à 1,06 ms | 2,83 à 2,91 ms |
| 16 Mio | 1 025 à 1 046 Mio | 1,02 à 1,03 ms | 2,90 à 3,01 ms |

[Mesures par jeu et par instance](Online5-cadence.csv). Les mesures suivent les échanges entre jeu et lanceur, en mode accéléré, hors transitions. La charge du PC variait. Les chiffres ne mesurent ni la présentation à l’écran ni la mémoire totale du GPU. Le gain moyen final observé est d’environ 96 Mio par instance. La hausse résiduelle en partie longue reste à mesurer avec ce réglage.

## Livraison

Le manifeste initial couvre 142 fichiers. Le contrôle de démarrage du lanceur a réussi. Le disque et les sauvegardes personnelles sont absents du paquet. Les essais sont locaux, sans test sur Internet ni validation à la manette.

Domination à vitesse normale avec les binaires du jeu livrés, deux lanceurs de contrôle distincts et des commandes simulées. Hôte à 128 Mio, invité à 16 Mio. Les deux instances se sont fermées normalement après 2 997 images chacune.

## Reprise des neuf essais

Les neuf configurations qui dépassaient la durée du test automatique ont terminé deux fois de suite, avec retour à la même image sur chaque instance et à chaque passage. Les modules des quatre mini-jeux ont été comparés octet par octet à ceux de la livraison Online 5. L’enchaînement, la vitesse accélérée et les entrées automatisées utilisent le moteur d’essai sur la boucle locale.

| Mini-jeu | Instances | Commandes utilisées |
|---|---|---|
| Bowser Wrestling | 2, 3 et 4 | Clics numériques des gâchettes et bouton A |
| Bowser’s Bigger Blast | 3 | Déplacement et gâchette droite avec clic numérique |
| Jigsaw Jitters | 2, 3 et 4 | Rejeu des placements et des rotations du joueur actif |
| Dungeon Duos | 3 et 4 | Rejeu du parcours avec relâchement du saut et pompage prolongé à trois |

Pour les rejeux, les commandes d’origine viennent de parties CPU instrumentées. Pour Dungeon Duos, le générateur de commandes a été guidé vers les bons tuyaux de ce parcours. Les essais finaux réinjectent les seules commandes via le réseau avec une graine fixe (451432). Ils ne modifient ni les obstacles ni les conditions de victoire. Le nombre d’instances ne change pas les règles du jeu solo. Les essais ne couvrent pas les autres parcours aléatoires ou le ressenti à la manette.

[Neuf essais détaillés](Online5-controles.csv) · [Tableau cumulatif des 180 configurations](Online5-mini-jeux.csv)

Le tableau reprend 168 résultats d’Online 4 et 12 résultats d’Online 5, dont les trois configurations de The Final Battle!. La livraison et ses réglages de jeu sont restés identiques pendant cette campagne complémentaire. Les améliorations concernent le banc de test.

Pour reproduire les neuf contrôles sur le poste de développement, lancer `python qa/regression.py` depuis la racine du projet avec les outils de test et le disque local configurés. Le script crée de nouveaux profils de test et vérifie les retours de chaque instance. Les commandes enregistrées restent dans `qa/inputs`.

## Goomba sur 50 tours avec deux budgets de cache

Une partie automatisée accélérée avec quatre personnages CPU et deux instances locales. L’hôte utilisait le cache normal, l’invité le cache réduit. Les deux instances ont atteint le classement puis le menu sans reprise et se sont arrêtées à 635 303 images. Les 50 paires de sauvegardes sont identiques et leurs empreintes sont valides.

| Mémoire privée échantillonnée | Hôte 128 Mio | Invité 16 Mio |
|---|---:|---:|
| Médiane du premier tour | 1 035,5 Mio | 1 023 Mio |
| Médiane du dernier tour | 1 617 Mio | 1 463 Mio |
| Pic de la partie | 1 632 Mio | 1 482 Mio |

Sur 2 608 mesures aux mêmes images des tours 1 à 50, l’écart médian est de 131 Mio. L’écart entre les pics est de 150 Mio. La mesure porte sur tout le processus, avec des rôles réseau différents. Une partie ne permet pas d’attribuer tout cet écart au cache. La croissance résiduelle reste à étudier, notamment en inversant les rôles et en mesurant les allocations graphiques.

[Comparaison tour par tour](Online5-goomba50.csv)
