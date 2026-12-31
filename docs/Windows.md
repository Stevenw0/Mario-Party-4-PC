# 🎮 Guide Windows

[Retour à l’accueil](../README.md) · [Compilation](Compilation.md)

Ce guide décrit la branche de développement. Chaque joueur doit fournir sa propre image du jeu.

## Premiers pas

1. Ouvrir `MP4.exe`. Conserver `Online.dll`, `Online.runtimeconfig.json` et le dossier `Jeu` à côté. Après une mise à jour, rediriger les anciens raccourcis vers `MP4.exe`. Utiliser les flèches et Entrée ou la croix directionnelle et le bouton du bas. Échap ou le bouton de droite permet de revenir.
2. Dans **Paramètres → Général**, choisir le disque personnel ISO ou CISO USA ou Europe Rev. 0. Pour jouer en français, choisir **Europe → Langue du jeu → Français**, puis **Enregistrer**. Si la région est déjà correcte, laisser le disque sélectionné.
3. Dans **Paramètres → Affichage**, commencer avec **Format → Auto** et **Qualité graphique → Moyen**. Le format automatique peut revenir au 4:3 selon la scène. Dans **Manettes**, choisir les pictogrammes. Enregistrer avant le lancement.
4. Dans **Partie locale**, sélectionner les règles et lancer le jeu. Sur plateau, choisir les personnages en jeu. Pour une manche directe, ouvrir **Mini-jeux**. Le sélecteur propose 60 titres. **Compétitions** regroupe les trois séries locales.
5. Pour jouer à distance, choisissez la même version, région et langue de jeu. Ouvrez **En ligne → Créer un salon** et partagez le mot de passe en privé. Les invités passent par **Rejoindre**. L’hôte valide les places puis les invités confirment.
6. Pour reprendre un plateau en réseau, ouvrir **En ligne → Reprendre**, choisir le début de tour et conserver le nombre de joueurs initial. Utiliser les mêmes pseudos. Vérifier les places avant de confirmer. Une reprise au début du tour fait rejouer les actions de ce tour.
7. Pour essayer un pack, placer son dossier dans `Jeu/Mods`, ouvrir **Paramètres → Mods**, actualiser puis choisir le profil 1, 2 ou 3. Valider pour activer le pack. Gauche et droite modifient la priorité. En cas de conflit sur une texture, le dernier pack chargé l’emporte. Le profil **Original** désactive tous les packs sans supprimer les fichiers.
8. En cas de problème, relever la région, la langue, le nom du mini-jeu ou du plateau, le tour et le format. Appuyer sur F4 en jeu pour enregistrer les mesures. Le sélecteur utilise `Jeu/profile/Selector/Diagnostics/performance.txt`. Conserver une copie de `Jeu/profile` avant tout déplacement manuel du jeu.

### Ce qui a été vérifié

Le lanceur lit les 60 noms des mini-jeux sur le disque européen dans la langue du jeu choisie (anglais, allemand, français, espagnol ou italien). Les titres suivent le dernier réglage de langue modifié. **Langue du lanceur** change les menus et les titres sans modifier la langue en jeu. **Langue du jeu** change les titres et les textes en jeu sans modifier les menus. Les identifiants des favoris et des records restent les mêmes. Si un titre est absent ou illisible, les noms anglais restent disponibles.

Les contrôles locaux couvrent le lancement des 60 mini-jeux en français et la lecture des 60 titres dans les cinq langues. Les pages de règles, de commandes et de conseils de Domination ont servi de contrôle visuel. Les essais sur les six plateaux couvrent des dialogues de boutique, de Boo, de loterie et d’étoile. Les variantes de dialogue et les autres pages ne sont pas toutes vérifiées. Les essais à deux PC sont réservés au joueur.

Pour vérifier les références de messages des cinq langues avec les sources moteur présentes, exécuter `python qa/messages.py "chemin-du-disque.ciso" --check-eu`. Les options `--check-en`, `--check-de`, `--check-fr`, `--check-es` et `--check-it` isolent une langue. Ces contrôles ne produisent aucun fichier de traduction.

### Lanceur Windows

Ouvrir `MP4.exe` sous Windows. Le menu démarre en anglais sur une nouvelle installation. Les profils existants conservent leur langue. Dans **Settings → General → Launcher language** (Paramètres → Général → Langue du lanceur), utiliser gauche et droite pour choisir Français, English, Deutsch, Español ou Italiano. Le lanceur mémorise ce choix, même avec le disque USA. La croix directionnelle et le stick gauche permettent de naviguer. Le bouton du bas valide et celui de droite revient en arrière. À la saisie, le bouton gauche efface et le bouton du haut colle. Les flèches du clavier, Entrée, Échap, la souris et la molette sont également disponibles. Sur l’accueil, Tab et la molette parcourent les six cases. Cliquer sur la région en haut à gauche ouvre le choix du disque. Échap ou B permet de quitter depuis l’accueil.

- **Partie locale** démarre le jeu avec les règles choisies. Pour les règles personnalisées, activer les interactions souhaitées dans la liste des 24 options.
- **Mini-jeux** propose 60 titres en local, sans déblocage. Choisir le filtre avec gauche/droite. Sélectionner un titre pour régler le nombre de joueurs, les personnages et le niveau CPU, ou pour créer une liste locale. Le bouton vert **Lancer le jeu**, **F5** ou **Start** à la manette lance directement une manche locale depuis la liste ou la fiche du mini-jeu. Pour jouer en ligne, utiliser **Créer un salon**. Le profil de jeu isolé se trouve sous `Jeu/profile/Selector`. Les favoris, les 30 derniers retours et la liste sont dans `Jeu/profile/minigames.json`. Fermer la fenêtre interrompt la série. Les retours au menu ne certifient pas une victoire.
- **En ligne → Créer un salon** permet de choisir un plateau ou un des 43 mini-jeux. Donnez un nom au salon et choisissez un mot de passe unique de 8 à 16 caractères. Laissez le mode Direct en réseau local.
- **En ligne → Rejoindre** affiche les salons LAN et ceux des amis enregistrés. Pour Internet, sélectionnez **Ajouter une IP** puis entrez l’IPv4 publique de l’hôte, avec le port si nécessaire. Sélectionnez le salon, saisissez son mot de passe et vérifiez les règles.
- **En ligne → Reprendre** héberge une sauvegarde réseau. Conserver le nombre de joueurs du tour choisi. Les invités reçoivent automatiquement l’état du tour manquant après contrôle des règles, de l’intégrité et du moteur. Seul l’état de jeu est transmis, sans carte mémoire ni miniature.

### Disque européen et français

Dans **Paramètres → Général**, changer **Région du jeu** avec gauche ou droite. Le lanceur retrouve le dernier disque enregistré de chaque région ou cherche un autre fichier Mario Party dans le même dossier. Seules les révisions 0 USA et Europe sont acceptées.

Depuis l’accueil, cliquer sur **Choisir un disque** ou sur la région en haut à gauche ouvre la fenêtre Windows. Sélectionner un ISO ou CISO valide enregistre immédiatement le disque. Annuler conserve le disque précédent.

Dans **Paramètres → Général**, **Disque du jeu** ouvre cette même fenêtre à la souris ou au clavier. À la manette, le navigateur intégré s’ouvre directement. Utiliser **Parcourir les dossiers** pour y accéder avec la souris ou **Chemin du disque** pour saisir le chemin. Valider les modifications avec **Enregistrer**.

Sur Europe, sélectionner **Langue du jeu → Français**, puis **Enregistrer**. Les cinq langues proviennent du disque. La langue du lanceur est indépendante. Les cartes mémoire USA et EUR, les compétitions et les tours compatibles sont séparés. En salon, tous les participants utilisent la même région, la même langue de jeu et un moteur compatible. Les anciens tours sans empreinte restent réservés aux USA.

### Mods

Dans **Paramètres → Mods**, choisir un profil de 1 à 3. Valider un pack pour l’activer ou le retirer. Gauche et droite changent son ordre de chargement. **Actualiser** relit les fichiers. **Original** désactive les packs sans effacer les profils. Aucun pack de traduction n’est fourni pour le disque USA. En Europe, le jeu utilise directement les textes officiels du disque, même en salon.

Un pack est un dossier `Jeu/Mods/<id>` contenant `pack.json`. Utiliser 1 à 40 minuscules ASCII, chiffres, tirets ou traits de soulignement. Exemple de thème :

```json
{"Name":"Océan","Panel":"#2244AA","Accent":"#66DDDD","Requires":[],"Conflicts":[]}
```

- `Requires` liste les identifiants à activer auparavant. `Conflicts` indique les incompatibilités. La dernière valeur de couleur ou de texte l’emporte. Les profils sont enregistrés dans `Jeu/profile/packs.json`.
- `textures/` accepte les fichiers PNG et DDS au format de nommage Aurora, par exemple `tex1_64x64_0123456789abcdef_6.png`. Les packs suivants ont une priorité plus élevée. Utiliser uniquement des ressources de confiance.
- `Rules` impose un code de règles existant, par exemple `Q052000`. Le lanceur vérifie le choix avant de jouer. Les règles sont déjà comparées en salon. Les modules exécutables et les règles de simulation arbitraires ne sont pas pris en charge.
- `Text` associe des clés à des chaînes pour le disque USA en local. Générer son catalogue privé avec `python qa/messages.py disque.ciso catalogue.json`. Les clés combinent identifiant et empreinte du message original. Conserver les séparateurs `|` entre segments. Un segment vide garde le texte correspondant. Le moteur conserve commandes, pictogrammes et variables. Une entrée absente ou incompatible conserve le texte du jeu. Utiliser lettres latines, chiffres, espaces, apostrophe, point, virgule, tiret, point d’interrogation et point d’exclamation. Les accents sont simplifiés uniquement avec la police USA.

### Statistiques facultatives

Ouvrir **Statistiques → Activer le suivi**. Le suivi local est activé par défaut. Depuis RecompLauncher, le partage des succès du profil principal est activé par défaut. Le lancement direct reste local. Pour désactiver le partage, ouvrir **Mes résultats → Succès → RecompLauncher**. Les préférences déjà enregistrées sont conservées. Avant de jouer, utiliser gauche et droite sur chaque ligne **Manette** pour échanger les profils. Renommer un profil dans **Mes résultats** conserve son historique.

- **Plateaux** affiche les parties du mode Fête terminées en local ou en salon. Choisir un profil puis un plateau ou **Tous** pour consulter les victoires, les défaites, le taux de victoire, les étoiles après bonus, les pièces finales et les records. En équipe, chaque partenaire obtient le classement de son équipe. Le temps local inclut les menus et chargements depuis le lancement ou le dernier résultat. En salon, le temps de simulation cumule les tours déjà joués lors d’une reprise. Rejouer la fin d’une même partie depuis un tour suivi sur ce PC ne double pas le résultat.
- **Mes résultats** regroupe les mini-jeux du sélecteur, les trois compétitions locales et les mini-jeux lancés directement en salon. Les mini-jeux intégrés à une partie sur plateau ne sont pas ajoutés séparément. Pour les jeux 401 à 443, le gain maximal donne la victoire de manche, partagée si plusieurs joueurs arrivent en tête. Une égalité générale est exclue du taux de victoire. Sans score exploitable, une manche locale terminée compte comme participation. En salon, le résultat doit correspondre à la session. **Pièces et records** affiche les meilleurs gains par mini-jeu.
- **Classement local** permet de comparer les victoires en mini-jeu ou sur plateau. Six succès récompensent une première victoire de manche, cinq mini-jeux différents, une série remportée, cent pièces gagnées en mini-jeu, une victoire sur plateau et une partie terminée sur chacun des six plateaux.
- **Mes résultats → Exporter ce profil** écrit l’historique complet du profil en JSON dans `Jeu/profile/Stats`. Chaque historique à l’écran montre les 50 derniers résultats. Les joueurs CPU et les joueurs distants ne figurent pas dans les profils locaux. Chacun peut désactiver son suivi indépendamment en conservant ses données. Aucun compte requis, aucun envoi des profils ni des historiques.

### Partie rapide

Dans **Partie locale** ou **En ligne → Créer un salon**, choisir **Règles → Partie rapide → Régler la partie rapide**. Les flèches gauche et droite règlent la durée de **5 à 50 tours**, par pas de un, puis le rythme. Par défaut, la partie dure cinq tours en rythme Rapide. Le menu du plateau affiche la durée choisie et la verrouille. En ligne, les invités peuvent consulter ces réglages. Le salon utilise la même durée et le même rythme pour tous.

- **Normal** conserve les délais habituels.
- **Rapide** réduit de moitié certaines attentes des CPU et des cases bleues et rouges, et accélère les dialogues du plateau.
- **Express** réduit ces délais au quart et affiche immédiatement le texte concerné.

Les mini-jeux gardent leur vitesse habituelle. Le joueur conserve ses choix et les cinq derniers tours gardent leurs événements. Les sauvegardes se trouvent dans `Jeu/profile/Tours-Perso`. Le lanceur refuse une reprise si le nombre de tours enregistré ne correspond pas aux règles.

### Compétitions locales

Dans **Compétitions**, choisir le mode, le nombre de joueurs sur ce PC (1 à 4), les personnages et la difficulté des CPU. Créer la série puis valider **Jouer**. Les manches alternent chacun pour soi, 1 contre 3 et 2 contre 2. Les équipes changent sans déplacer les commandes des joueurs. Le tirage utilise les mini-jeux du sélecteur qui attribuent des gains dans ces trois catégories.

- **Marathon** additionne les pièces remportées pendant 1 à 30 manches. Les premiers ex æquo partagent la victoire.
- **Tournoi** qualifie les deux meilleurs aux pièces. Une égalité à la deuxième place prolonge les qualifications en chacun pour soi. En finale, chaque finaliste joue avec un partenaire CPU. Les personnages éliminés deviennent ces partenaires. Le gagnant de la finale remporte le tournoi, quels que soient ses points de qualification. En cas de nul, rejouer une finale.
- **Mort subite** se termine dès qu’un joueur atteint le seuil choisi et occupe seul la tête. Une égalité en tête déclenche des manches supplémentaires. Le meilleur gain positif vaut une victoire pour chaque premier, sauf égalité générale. Deux victoires cumulées valent une étoile de série. Ces étoiles restent propres à la compétition.

Une seule série locale est enregistrée dans `Jeu/profile/competition.json`. Le lanceur demande confirmation pour la remplacer. **Compétitions → Reprendre** restaure le prochain jeu, les équipes et le classement. En cas d’interruption ou de perte de manette détectée, fermer la fenêtre du jeu et rejouer la manche. Les points des manches précédentes sont conservés. L’enchaînement automatique s’arrête pour les départages et la finale. Le mode en ligne reste réservé aux salons habituels.

### Chaos+

Dans **Partie locale** ou **En ligne → Créer un salon**, sélectionner **Règles → Chaos+ → Régler Chaos+** dans le lanceur commun. Choisir les interactions parmi les 24 disponibles. Par défaut, elles ont chacune 50 % de chances de passer en Chaos à chaque tour.

- **Un tour sur** va de 1 à 5. Avec 2, les tours 1, 3, 5 et suivants sont éligibles. Les autres restent classiques.
- **Probabilité par événement** va de 0 à 100 % par pas de 5. Chaque règle cochée reçoit un tirage commun à tous les joueurs et CPU pour le tour. À 100 % tous les tours avec les 24 règles cochées, on retrouve Chaos.
- **Graine** va de 0 à 65535. Elle reproduit les activations sur un plateau donné. Les dés, récompenses et résultats des interactions suivent toujours le moteur du jeu.
- L’invitation et le tour enregistré conservent ces réglages. Les invités peuvent les consulter. Les tours Chaos+ sont dans `Tours-Perso`. Chaque combinaison, graine comprise, utilise sa propre carte mémoire locale. Pour retrouver sa carte, reprendre les mêmes réglages.

### Randomizer

Dans **Partie locale** ou **En ligne → Créer un salon**, sélectionner **Règles → Randomizer → Régler le Randomizer**. Choisir une graine de 0 à 65535 et activer les options souhaitées. La même graine reproduit les tirages dans les mêmes conditions de plateau, de tour et de partie. Les dés et les décisions du joueur restent indépendants de cette graine.

- **Prix** de 5 à 30 pièces, dont une offre à 5. Les libellés de boutique avec prix variables sont en anglais.
- **Stock** de cinq objets différents par tour, dont au moins un champignon de base.
- **Étoiles** parmi les positions admissibles. Les exclusions des premiers tours et les emplacements indisponibles restent pris en compte.
- **Cases bleues** de 1 à 6 pièces avant le multiplicateur des derniers tours.
- **Événements** pour le type de champignon et le choix entre les deux mini-jeux de bataille.
- **Catégories** avec la liste complète de mini-jeux. Les duos restent ensemble en mode équipe. Les listes restreintes utilisent la sélection du jeu.

Le mode concerne les six plateaux de fête. Les invités consultent la configuration avant de rejoindre. La sauvegarde enregistre les six options et la graine dans `Tours-Perso`. Pour retrouver la même carte mémoire locale, conserver la graine et les options. Les deux PC doivent utiliser le même moteur.

Les titres de l’écran des instructions utilisent désormais la police du disque chargé. Sur le disque européen en français, *Domination* apparaît sous le nom *Domino Whomp* et *Team Treasure Trek* sous le nom *Chasse au Trésor*.

### Salon privé et reprise

La découverte IPv4 locale utilise le port UDP 51905. Sur Internet, seul le port de jeu de l’hôte doit être joignable (UDP 51904 par défaut). Utilisez UPnP ou redirigez ce port. Si l’adresse publique change, mettez à jour l’entrée. Le lanceur interroge jusqu’à 16 adresses enregistrées tant que la liste est ouverte. Toute personne pouvant joindre le port du jeu peut demander les détails du salon. Pour le masquer, choisissez **Réglages avancés → Sur invitation uniquement**. Le relais utilise aussi les invitations.

**Chat du salon** est activé par défaut. L’hôte peut le désactiver dans **En ligne → Créer un salon**. Le chat apparaît quand tous les PC attendus sont connectés et disposent de cette fonction. Ouvrir **Chat du salon → Écrire un message** au clavier ou à la manette. Les messages sont visibles par tous les participants du salon privé. La limite est de 72 caractères par message. Les 20 derniers messages restent en mémoire jusqu’au lancement ou à la fermeture du salon. Revenir au salon pour confirmer sa place. Une interruption de la connexion peut fermer le chat pendant la reprise.

Dans le lanceur commun, choisir des pseudos distincts et les conserver. L’hôte peut déplacer les groupes de manettes avec gauche et droite. Après la mesure du ping, il peut ajuster le délai de 0 à 10 images. **Valider les places** verrouille ces choix. Le compteur **PC prêts** avance une fois les places et la sauvegarde de chaque PC vérifiées. Chaque invité vérifie ses places et sélectionne **Je suis prêt**. Pour une nouvelle partie, choisir le plateau, les équipes et les personnages dans le jeu. La durée se règle aussi dans le jeu, sauf en Partie rapide.

En cas de coupure, garder le jeu et le lanceur ouverts. Les commandes restent suspendues pendant la reconnexion. Après le premier tour enregistré, l’hôte peut confier à un CPU les places du PC absent. Si celui-ci se reconnecte, le rattrapage commence au prochain début de tour. Le jeu attend pendant le rejeu des commandes et vérifie chaque image avant de rendre la main. Le rattrapage peut durer aussi longtemps que l’absence. Une absence prolongée au-delà de 216 000 images, une divergence, un dernier tour sans tour suivant ou la fermeture du processus invité peuvent nécessiter une reprise par sauvegarde.

**Sauvegarder et quitter** conserve le début du dernier tour confirmé. Si l’hôte est perdu, fermer la session et héberger manuellement un tour depuis un autre PC. Les actions postérieures au tour enregistré seront à rejouer.

Dans **En ligne → Reprendre**, choisir un emplacement de 1 à 3 et une fréquence de 1, 2 ou 5 tours. Par défaut, le premier emplacement conserve tous les tours. Le premier et le dernier tour sont toujours enregistrés. Chaque PC choisit sa fréquence. L’historique propose les tours compatibles, classés par date. Le temps affiché est une estimation à 60 images par seconde, sans temps de pause. Une ancienne partie reprise compte à partir de sa reprise. La capture facultative de 160 × 120 pixels arrive environ 90 images après le début du tour et reste locale.

**Exporter une copie** crée un nouveau fichier dans `Jeu/profile/Exports`. Sur le PC destinataire, ouvrir **En ligne → Reprendre → Importer un tour**. Les nouveaux fichiers incluent les règles et l’empreinte du moteur. Les deux PC doivent avoir un moteur compatible. Les anciens fichiers Classique et Chaos doivent être lus depuis leurs dossiers d’origine avant export. Le lanceur consulte la copie `.bak` si le fichier principal est absent ou endommagé. Les copies sur le même disque ne protègent pas contre une panne du disque.

- **Paramètres** regroupe la langue, les thèmes, la navigation lente, le disque, la vidéo, le son, les icônes par port et les diagnostics. Les paramètres avancés des manettes et la sortie audio restent accessibles dans le jeu.

Les préférences du lanceur sont conservées dans `Jeu/profile/launcher.json`. La configuration précédente est copiée dans `config.json.deck-backup` avant un enregistrement modifié. Utiliser **Paramètres → Diagnostics et outils** pour la restaurer ou ouvrir l’ancien lanceur. Accès direct par `dotnet Online.dll --legacy` sous Windows.

### Réglages locaux en cours de validation

Dans le lanceur Windows, choisir **Affichage → Qualité graphique**, régler avec gauche ou droite puis sélectionner **Enregistrer** avant de lancer le jeu. Le format, la taille de fenêtre et la synchronisation verticale restent indépendants.

| Profil | Résolution interne | Anticrénelage | Filtrage anisotrope | Ombres lissées | Particules décoratives |
| --- | --- | --- | --- | --- | --- |
| Faible | 1× | Aucun | 1× | Non | 50 % |
| Moyen | 2× | FXAA | 4× | Oui | 75 % |
| Élevé | 3× | FXAA | 8× | Oui | 100 % |
| Ultra | 4× | MSAA 4× | 16× | Oui | 100 % |

Le lanceur affiche **Personnalisé** si les réglages diffèrent de ces profils. **Original** conserve le filtrage demandé par le jeu. Le réglage anisotrope ne concerne que les textures compatibles. Le lissage modifie le filtrage des ombres projetées standard. La densité réduit uniquement certains effets décoratifs des personnages. Les anciens réglages sont conservés au démarrage. Ultra demande davantage de mémoire vidéo.

**Profil conseillé** indique le GPU matériel Windows qui déclare le plus de mémoire vidéo dédiée via DXGI. Le jeu peut utiliser un autre GPU sur un PC hybride. Le lanceur estime le profil à partir de la mémoire dédiée seule. Il propose Faible sous 1 536 Mio, Moyen jusqu’à 4 095 Mio et Élevé à partir de 4 096 Mio. Ultra reste manuel. Valider puis enregistrer pour appliquer la proposition. Si la détection échoue, les profils manuels restent disponibles. La [spécification WebGPU](https://www.w3.org/TR/webgpu/#texture-creation) limite les textures de rendu à 1 ou 4 échantillons par pixel. Les modes MSAA 2× et 8× ne sont donc pas proposés.

**Fenêtre** ajoute 1440 × 900, 1680 × 1050 et 1920 × 1200 en 16:10, ainsi que 1680 × 720, 2560 × 1080 et 3440 × 1440 en ultralarge. En **Auto**, les scènes compatibles suivent le format de la fenêtre entre 4:3 et 16:9. Au-delà, le rendu 16:9 est centré. Les scènes non compatibles restent en 4:3. **Forcer en local** autorise une caméra expérimentale jusqu’à 2,4:1. L’export F4 indique la fenêtre et la résolution de rendu interne sur la ligne `Render`.

Pour tester sur Windows depuis le dépôt, définir `MP4_DISC` avec le chemin absolu du disque et lancer `python qa/framing.py partyboard/build/local`. Le script ouvre sept scènes de test dans une copie isolée et vérifie les dimensions relevées avec F4. Il conserve les diagnostics sous `tests/framing-*` pour inspection.


- **Settings → Input → Controller Layout** propose Auto, GameCube, Xbox, PlayStation et Keyboard. **Configure Controller → Button icons** permet un choix par port. Global reprend le choix général. Les messages qui ciblent un seul joueur utilisent son port local. Les instructions communes et les messages des joueurs distants conservent les icônes GameCube. Les images intégrées aux décors restent inchangées.
- Les affectations, zones mortes et intensités des vibrations sont enregistrées par modèle et identifiant de manette, ou par modèle et port si le périphérique ne fournit pas de numéro de série exploitable. Les anciens profils servent de base lors de la première utilisation. Pour deux manettes identiques sans identifiant, conserver les mêmes ports après reconnexion.
- **Settings → Audio** permet de régler le volume général, les séquences musicales, les flux, les effets avec les voix et les fanfares de résultat identifiées (flux 1 et 4). La sortie suit le périphérique par défaut ou le nom choisi. En cas de débranchement, le jeu essaie la sortie système et recherche le périphérique toutes les deux secondes. Le tampon audio cible 40 ms par défaut, réglable de 15 à 100 ms. Ce réglage ne mesure pas la latence totale. **Mute in background** coupe le son du jeu en arrière-plan.
- **Settings → Video → Aspect Ratio → Auto** élargit la caméra des six plateaux et des 60 mini-jeux du sélecteur en local, en 16:9 ou 16:10. Dans le lanceur, choisir **Affichage → Format → Auto**. En ligne, les jeux 404, 406, 429, 439 et 450 reviennent au 4:3 pour éviter de dévoiler le parcours à l’avance. Les menus et les scènes hors sélection restent en 4:3. Les anciens profils conservent leur choix explicite. Pour essayer, sélectionner Auto puis 1280 × 720 ou 1280 × 800.
- Le [relevé de cadrage Windows](../qa/framing-results.csv) recense les images comparées en 4:3 et 16:9 sur les 60 mini-jeux et les six plateaux. Après correction, cinq scènes ont été rejouées en 16:9 et 16:10 avec des joueurs CPU. Le [contrôle des plateaux](../qa/board-view-results.csv) couvre la boutique, Boo, la loterie et l’étoile en français sur chaque plateau en 16:9. Les autres événements restent couverts par échantillonnage.
- **Force wide (local)** est expérimental jusqu’au 21:9. Au-delà du 16:9, les mini-jeux 411, 414, 421, 439, 455 et 456 gardent un cadre 16:9 centré pour éviter les bords de décor manquants. Des éléments du décor ou de l’interface peuvent manquer. En ligne, ce choix suit les mêmes restrictions qu’Auto. **Stretch (legacy)** déforme l’image.
- **Settings → Video → Native fullscreen (4:3)** utilise le bureau en conservant les proportions. F11 rétablit la fenêtre. **Internal Resolution** règle la résolution du rendu indépendamment de la fenêtre. **Anti-aliasing (MSAA 4x)** nécessite un redémarrage. Laisser cette option désactivée sur petite configuration.
- Les réglages visuels peuvent différer entre clients. Les moteurs doivent être identiques pour rejoindre une partie avec cette compilation de travail.

### Performances et diagnostic

**F3** affiche ou masque les détails sans modifier le réglage habituel du compteur FPS. **F4** active le panneau et remplace le dernier relevé dans `Jeu/profile/Diagnostics/performance.txt`. Attendre quelques secondes après l’ouverture pour laisser les compteurs se stabiliser.

Le temps moyen par image est calculé sur la fenêtre glissante du compteur FPS. RAM indique la mémoire résidente du jeu. Les CSV du lanceur mesurent séparément la mémoire privée. CPU correspond à la part du processeur utilisée par le jeu, tous cœurs confondus. Sous Windows, GPU indique le moteur le plus occupé du processus et VRAM sa mémoire dédiée. Cache indique la taille du cache de contenu des textures. Les compteurs indisponibles affichent N/A.

En ligne, Sync mesure l’attente du dernier échange avec le lanceur. Le ping réseau reste indisponible. Le relevé contient des valeurs techniques sans chemin, nom de joueur, invitation ou adresse réseau.

Le code de sortie 42 signale que le moteur a obtenu le rendu Null. Le message indique si Null était sélectionné, si une bibliothèque graphique a échoué au chargement ou si aucun adaptateur utilisable n’a été trouvé. Vérifier le pilote graphique et le réglage Auto du moteur.

### Correctif des vibrations en ligne

Utiliser le dossier complet de la même version sur chaque PC. Assigner la première manette au port local 1. Les vibrations restent locales.

Branche `main`, disque GMPE01 USA ou GMPP01 Europe Rev. 0 requis. Sous Windows, extraire dans un nouveau dossier et ouvrir `MP4.exe` avec .NET Desktop 10.

- **Local** ouvre le jeu avec les règles choisies. L’accès direct par `Jeu/partyboard.exe` propose aussi le choix sur le menu de démarrage et un onglet **Settings → Rules**.
- **Classique** conserve les interactions d’origine. **Chaos** applique les tirages de Chaos 1. **Personnalisé** permet de combiner 24 règles entre ces deux variantes. Les choix inchangés comme les achats et les intersections restent manuels. Les effets et participants de Fortune forment un seul réglage, ainsi que l’équité et l’absence de paiement pour la roulette Goomba.
- En réseau, l’hôte choisit les règles et les invités les confirment avant la connexion. Les invitations des anciennes versions sont incompatibles. Les règles restent fixes pendant la partie.
- Les cartes locales et les sauvegardes réseau sont séparées. Copier les anciens dossiers `Tours` et `Tours-Chaos1` dans `Jeu/profile` sans écraser d’autres fichiers. Les tours personnalisés dans `Tours-Perso` incluent leurs règles. Le salon synchronise le tour choisi. Une ancienne carte locale Chaos 1 peut être copiée sous le nom `MemoryCardA.USA-Chaos1.raw`.
- Trois essais de cinq tours avec quatre CPU sur Goomba ont abouti sous Windows, un par mode sur deux instances locales. Les cinq sauvegardes sont identiques entre instances pour chaque essai. La reprise personnalisée au cinquième tour a aussi abouti.
- La compilation Linux, le crossplay et le parcours manuel des six plateaux restent à vérifier. Les tests de lanceur Linux sous Windows utilisent une simulation.
- Pour tester les tirages, compiler `qa/chaos_rules.c` en C11 avec `partyboard/include`. Pour les archives actuelles, utiliser `windows/Package.ps1`. Le script historique `qa/mixed/package.py OUTPUT LEGACY_ZIP EXPECTED_SHA256` nécessite le moteur de l’époque et l’empreinte du ZIP d’origine.
