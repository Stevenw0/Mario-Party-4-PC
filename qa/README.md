# Contrôles automatisés d’Online 5

Les deux campagnes utilisent des jeux masqués sur la boucle locale et des profils jetables. Utiliser Python sans option d’optimisation pour conserver les assertions. Les fichiers de commandes sont des valeurs numériques issues des essais, sans données de disque.

Depuis la racine du dépôt sous PowerShell, préparer les sources PartyBoard et MusyX selon le [guide de compilation](../docs/Compilation.md). Utiliser un dossier de compilation dédié aux essais. Définir `MP4_DISC` avec le chemin absolu de sa propre image USA Rev. 0.

```powershell
$env:MP4_DISC = Read-Host "Chemin de l’image ISO ou CISO"
pwsh -File launcher/compile.ps1
```

## Campagne Windows du jalon 12

Sur une copie de travail réservée aux essais, appliquer `qa/minigames.patch`, puis le seul fichier `mentDll` de `qa/board.patch`. Le moteur de test permet ainsi les files de mini-jeux et les parties CPU. La version installée et ses profils restent séparés. Les commandes suivantes partent de la racine du dépôt.

```powershell
git apply --directory=partyboard --ignore-space-change qa/minigames.patch
git apply --directory=partyboard --include=partyboard/src/REL/mentDll/main.c --ignore-space-change qa/board.patch
Select-String -Path partyboard/src/REL/mentDll/main.c -Pattern PB_TURNS_TEST
```

Compiler cette copie et le lanceur de test, puis définir `MP_QA_BUILD` et `MP_QA_RUNNER` sur leurs dossiers respectifs. Le chemin du moteur contient partyboard.exe et les ressources. Celui du lanceur contient Online.dll et Online.runtimeconfig.json. Utiliser un identifiant neuf à chaque série. Le filtre Git inclut le préfixe partyboard. Sans ce préfixe, Git peut ignorer le fichier demandé sans erreur.

```powershell
$env:MP_QA_SEED='451432'
$env:MP_PORT='54113'
python qa/sweep.py 2 essai01 401 402 403 404 405 406
python qa/check_sweep.py tests/online-v5essai01
$lots=(Get-ChildItem tests -Directory -Filter 'online-v5essai*').FullName
python qa/sweep_report.py tests/essai.csv @lots
python qa/board_matrix.py campagne --turns 10 20 30 50
```

Pour le balayage complet, tester les ID 401 à 443, 445 à 450, 453 et 455 à 463 en lots indépendants. Lancer 451 seul avec `MP_SCRIPT` pointant sur `qa/inputs/jigsaw.csv` puis retirer cette variable. Tester 444 séparément comme bonus de plateau. Les entrées 452 et 454 renvoient à 450. Les essais forcés au-delà de 443 ne rendent pas ces jeux disponibles en salon. Le rapport échoue tant qu’un des 60 jeux du sélecteur manque. Le retour en scène 1 et les transitions comparées à chaque image ne valident pas la qualité du rendu, le son ou les commandes physiques.

Le contrôle des plateaux compare tous les états de début de tour et les transitions relevées, exige les résultats puis le retour au menu et écrit `tests/campagne-boards.csv`. Les valeurs indiquent les pics de mémoire privée par processus et les médianes au retour sur le plateau à partir du tour 3. La durée réelle est lue dans les sauvegardes. Une partie interrompue garde son dossier. Pour reprendre uniquement un dernier tour en test, positionner `MP_QA_RESUME` sur un fichier .mp4turn de test dans sa banque d’origine, puis `MP_TEST_TURN` sur son numéro avant `qa/trial.py`. Seul l’hôte reçoit une copie initiale. Enlever les deux variables après l’essai. Un tel rejeu ne constitue pas une partie complète.

Après une interruption, attendre l’arrêt des deux clients avant de reprendre avec `python qa/board_matrix.py campagne --resume`. Le script recontrôle les parties terminées et relance chaque partie incomplète au premier tour dans un dossier distinct. Conserver la même graine et les mêmes versions. Le rapport de reprise est écrit dans `tests/campagne-resume-boards.csv`. Le mode `--report-only` vérifie les traces sans lancer le jeu et produit un rapport distinct. Le contrôle compare les identifiants de scène et de tour de chaque image des deux fichiers `pace.csv`. Le contenu graphique de chaque image demande un contrôle séparé.

Pour rejouer les neuf anciens cas à deux, trois et quatre instances avec les modules installés, définir `MP_QA_MODULES` sur le sous-dossier `Jeu` de l’installation avant de lancer `python qa/regression.py`. Les fichiers sont copiés vers le dossier de test puis comparés aux originaux. Les lanceurs instrumentés restent sous `tests`.

### Contrôle d’une reprise sur Bowser

Pour les reprises de plateau, le dernier argument facultatif de `qa/check_party.py` donne le premier tour à vérifier. Par exemple, `python qa/check_party.py tests/online-reprise C 20 5 9` exige les douze sauvegardes des tours 9 à 20, les mêmes scènes aux mêmes images et le retour depuis les résultats. Sans dernier argument, les vingt tours sont requis. Utiliser uniquement des sauvegardes compatibles avec le moteur de test.

Rejouer les épreuves de Bowser avec des budgets de cache différents. L’effet 0x3D précédant le choix entre les mini-jeux 457 et 458 ne doit pas retarder une seule des deux simulations après le fondu. Le même effet en local conserve son attente de fin audio.

## Slime Time avec deux formats d’image

Après compilation du lanceur de test, pointer `MP_QA_BUILD` sur le dossier contenant le moteur Windows et ses ressources. Choisir trois noms de dossiers encore libres. Les indices 1, 3 et 6 désignent respectivement 640 × 480, 1280 × 720 et 1280 × 800. Le premier indice désigne l’hôte.

```powershell
$env:MP_QA_SEED='407041'
$env:MP_QA_WINDOWS='3,1'
python qa/trial.py view169 2 38989 402 1
$env:MP_QA_WINDOWS='6,1'
python qa/trial.py view1610 2 38990 402 1
$env:MP_QA_WINDOWS='1,3'
python qa/trial.py viewGuest 2 38991 402 1
Remove-Item Env:MP_QA_WINDOWS
python qa/check_views.py 10 tests/online-view169 tests/online-view1610 tests/online-viewGuest
```

Le contrôle exige deux fins par essai, le passage par la scène 10, le retour à la scène 1 et les mêmes transitions aux mêmes images. Le cadrage, les états intermédiaires et la qualité du rendu restent à contrôler séparément.

## Neuf contrôles de mini-jeux

Ce test historique nécessite une copie locale de la livraison Online 5 d’origine. Adapter le chemin ci-dessous. Les modules des quatre jeux testés proviennent de cette archive. Les contrôles comparent leurs octets et les images de retour de chaque instance.

```powershell
$env:MP_QA_MODULES = (Resolve-Path 'D:\Archives\Online5-USA-Rev0\Jeu').Path
git -C partyboard apply ../qa/minigames.patch
./Build.ps1 -Configure
python qa/regression.py
```

Le bilan se trouve dans `tests/controles-*.csv`. Chaque nouvelle série crée un dossier horodaté. Le script fixe la graine du jeu et reproduit les commandes des deux jeux de parcours et de puzzle. Les deux autres tests simulent les gâchettes.

## Goomba sur 50 tours

Les deux correctifs de test sont exclusifs. Si le précédent a été appliqué, le retirer avec `git -C partyboard apply -R ../qa/minigames.patch` avant de continuer. Utiliser un répertoire de résultats neuf pour chaque campagne longue.

```powershell
git -C partyboard apply ../qa/board.patch
./Build.ps1 -Configure
$env:MP_COMPARE = '1'
$env:MP_TURNS = '50'
$env:MP_TEST_BOARD = '1'
$env:MP_TEST_CPU = '1'
python qa/trial.py v5long50 2 38951 0 1
python qa/compare.py save
```

Le contrôle compare les 50 sauvegardes, le classement, le retour au menu et les mesures de mémoire. Le tableau est écrit dans `tests/Online5-goomba50.csv`. Les événements et les consommations peuvent varier entre les parties.

Après les essais, retirer le correctif actif avec `git -C partyboard apply -R ../qa/board.patch` ou son équivalent pour les mini-jeux. Recompiler le jeu et le lanceur avec les instructions de production avant toute distribution.

## Rendu, deux clients locaux et profils temporaires

Dans un arbre réservé aux tests, après les correctifs de production et avant de compiler le jeu, appliquer dans cet ordre les trois correctifs et la partie du scénario plateau qui configure les CPU. Les captures demandent un GPU avec lecture asynchrone disponible et MSAA désactivé. Lancer les commandes depuis la racine du dépôt.

```powershell
git apply --directory=partyboard qa/minigames.patch
git apply --directory=partyboard qa/capture.patch
git apply --directory=partyboard --include=partyboard/src/REL/mentDll/main.c qa/board.patch
git apply --directory=partyboard qa/ticket.patch
pwsh -File launcher/compile.ps1
./Build.ps1 -Configure
```

Utiliser une nouvelle session PowerShell avec MP4_DISC configuré et trois noms de dossiers neufs. MP_QA_BUILD permet de changer le répertoire de compilation de test. Par défaut, le programme utilise partyboard/build/install.

```powershell
$env:MP_QA_SEED='407041'
$env:PB_CAPTURE='1'
$env:PB_BOTS='1'
$env:PB_QUEUE='427402404'
$env:PB_TRACE_SWAP='0'
python qa/trial.py trace3 2 38986 407 1
$env:PB_TRACE_SWAP='1'
python qa/trial.py trace2 2 38986 407 1
Remove-Item Env:PB_QUEUE
$env:MP_COMPARE='1'
$env:MP_TEST_CPU='1'
$env:PB_TICKET='1'
python qa/trial.py ticket 2 38987 0 1
python qa/check_graphics.py tests/online-trace3 tests/online-trace2 tests/online-ticket
./qa/readframe.ps1 ticket
```

Le scénario de loterie force le déplacement, les pièces et le ticket pour cette seule épreuve. Il s'arrête 180 images après la loterie. Le comparateur vérifie les passages de scènes, les masques et quatre images identiques entre clients sur la même machine. Une différence exige une inspection visuelle. Les numéros d'images dépendent de la graine et de la séquence. Examiner les fichiers BMP du premier client pour les faisceaux de la scène 35, les éclats de la scène 10, les quatre tracés de la scène 12 et le grattage de la scène 89. Garder les captures et les profils hors du dépôt. Ne jamais livrer une compilation de test.

## Diagnostic et mémoire

Utiliser `python qa/check_diagnostic.py chemin/vers/performance.txt` après un export F4. Le test exige un format fermé et vérifie aussi un relevé avec compteurs indisponibles et le rejet de champs libres.

Pour Goomba, comparer les CSV du même plateau et de même durée dans les répertoires `profile/Diagnostics`. Séparer les budgets de cache et conserver le même scénario pour les comparaisons de régression.

```powershell
python qa/memory.py 90 essai.csv --baseline reference1.csv reference2.csv
```

Le script exclut les deux premiers tours, calcule la médiane des mesures de la scène demandée par tour et la médiane des écarts entre tours. Le pic porte sur toute la session. Le code de sortie 1 indique un dépassement du plus haut pic ou de la plus forte pente des références. Une hausse doit être reproduite et étudiée avant toute conclusion sur une fuite. Une session interrompue ou un tour manquant invalide la comparaison.

## Manettes et audio

Ces correctifs instrumentent uniquement une compilation de test. Utiliser un profil temporaire distinct pour chaque client. Partir du moteur avec les correctifs du guide principal et du lanceur compilé sans `-Production`. Régler `MP_QA_BUILD` si le chemin du moteur diffère du dossier par défaut. Les tests utilisent une sortie SDL muette.

```powershell
git -C partyboard/extern/aurora apply ../../../qa/virtual-rumble.patch
git -C partyboard apply --ignore-space-change ../qa/controls.patch
./Build.ps1 -Configure
$env:PB_VIRTUAL_RUMBLE='1'
$env:MP_QA_SEED='407041'
python qa/trial.py controls407 2 39124 407 1
python qa/check_controls.py tests/online-controls407
git -C partyboard apply --ignore-space-change ../qa/board.patch
./Build.ps1
$env:MP_TEST_BOARD='1'
$env:MP_TEST_CPU='0'
$env:PB_DICE_ONLY='1'
python qa/trial.py controlsGoomba 2 39127 0 1
python qa/check_controls.py tests/online-controlsGoomba
git -C partyboard apply --reverse --ignore-space-change ../qa/board.patch
git -C partyboard apply --reverse --ignore-space-change ../qa/controls.patch
git -C partyboard/extern/aurora apply --reverse ../../../qa/virtual-rumble.patch
Remove-Item Env:PB_VIRTUAL_RUMBLE,Env:PB_DICE_ONLY,Env:MP_TEST_BOARD,Env:MP_TEST_CPU
```

Le test Goomba s’arrête volontairement après 8 700 images. Le contrôle exige des impulsions suivies d’un arrêt sur les deux manettes virtuelles. Il vérifie aussi le choix du port, les préférences d’icônes, une touche K, la création du profil, les niveaux internes du mixage et la reprise du flux après arrêt forcé. Il reste à écouter les transitions, tester le débranchement réel et ressentir le dé et les mini-jeux sur manette USB puis Bluetooth. Recompiler le moteur et le lanceur de production avant toute installation.

## Lanceur commun

Sous Windows, exécuter `./qa/deck.ps1 -GameFolder partyboard/build/local` ou indiquer le dossier de compilation contenant SDL3.dll. Le test génère un profil, un disque factice et un tour synthétique dans `tests/deck`. Il contrôle les menus, les deux langues, la restauration, les événements clavier et la manette virtuelle SDL. Le test réseau ouvre une connexion QUIC en boucle locale et vérifie que les deux participants ont chargé le tour 3 avant de remplacer le démarrage du moteur par un contrôle du contenu. Le processus local est un substitut sans jeu. Les captures PNG restent dans `tests/deck`. Vérifier séparément le lancement et la fermeture du vrai jeu, la reprise sur plateau et le rendu sur Linux.

## Sélecteur de mini-jeux

- `python qa/check_selector.py` compare le catalogue au tableau natif, au bilan des anciens essais et au lanceur Linux de secours.
- `./qa/deck.ps1 -GameFolder partyboard/build/local` contrôle les fiches, les filtres, les échanges de personnages, les listes, la relance et le salon. Le moteur de cette suite est simulé.
- Pour tester réellement la série 442 puis 463, copier les sources du lanceur sauf `Main.cs` dans un dossier de test avec `qa/SelectorRun.cs`, `compile.ps1`, `Launcher.txt` et `MP4.ico`. Compiler avec `-Production` et placer une installation de test dans `bin/Jeu`, avec son propre `portable.flag`, une configuration USA Rev. 0 et une carte jetable `profile/MemoryCardA.USA.raw`. Exécuter `dotnet bin/Online.dll` dans ce dossier. Le test modifie la liste de lecture de cette installation, compare le SHA-256 de la carte et vérifie les retours des deux processus.
- Le code local 46 identifie le retour depuis un mini-jeu. Une fermeture de fenêtre interrompt la liste. Le code 45 signale une erreur de préparation du profil isolé. Le dernier relevé local se trouve dans `profile/Diagnostics/selector.json`. Le pic en Mio correspond à la mémoire résidente du processus. Les scores et victoires ne sont pas déduits du code de sortie.

## Salon privé et reprise au tour suivant

- Exécuter `./qa/rejoin8.ps1` sous Windows avec QUIC. La boucle locale utilise les ports UDP 39401 à 39404. Les scénarios simulent les images, une coupure, le retard, une requête répétée, la substitution temporaire et une divergence. Vérifier aussi la protection des CPU permanents.
- Exécuter `./qa/deck.ps1 -GameFolder partyboard/build/local -InterruptTransfer`. Le test interrompt la première copie du tour, vérifie la reprise, la conservation des fichiers, le changement d’hôte et le retour de J2. Pour vérifier aussi la migration, définir MP_TEST_LEGACY sur un dossier Jeu du jalon 7.
- Avec le moteur réel, isoler les profils, charger deux places humaines, couper la connexion de J2 sans fermer son jeu et demander un CPU sur l’hôte. Rétablir la connexion, attendre le tour suivant et vérifier le retour de J2. Comparer les 444 octets après les 32 octets de somme de contrôle des fichiers .mp4turn, y compris les indicateurs humain et CPU.
- Répéter sur deux réseaux et sur 20 tours avant publication. Contrôler les manettes physiques et les deux rôles de chaque système.

## Randomizer

- Compiler `qa/randomizer.c` en C11 avec `partyboard/include` et les assertions actives. Exécuter le résultat. Les 65 536 graines doivent produire l’empreinte `EAF685FD` pour ce parcours.
- Depuis la racine du dépôt, exécuter `python qa/randomizer_stars.py`, puis compiler et exécuter `tests/star-selector.c` avec les mêmes options. Ce test extrait la fonction native de choix des étoiles, simule les emplacements bloqués et examine 114 688 états sur les six plateaux.
- Exécuter la suite du lanceur avec `-InterruptTransfer`. Le test de sauvegarde parcourt les 64 combinaisons de réglages. Vérifier également en jeu le coût annoncé, la déduction et les groupes du mini-jeu. Reprendre un tour avec un invité dont le profil ne contient pas ce tour et comparer les 444 octets de jeu après le tour suivant.

## Compétitions locales

La suite du lanceur vérifie les scores, les seuils, la rotation des places, les égalités, la reprise, les résultats périmés et les interruptions. Pour vérifier le moteur Windows avec quatre CPU, définir `MP4_DISC` puis lancer depuis la racine du dépôt sous PowerShell 7.

```powershell
./qa/competition.ps1 -GameFolder partyboard/build/local
```

Le script copie le moteur compilé avec le correctif series.patch et crée un profil jetable sous `tests/cup-*`. Chaque manche démarre dans un nouveau processus. Le parcours couvre les qualifications et la finale en Tournoi, un Marathon de trois manches et la Mort subite aux pièces. Le test impose les épreuves 408, 418 et 425 pour vérifier les trois formats d’équipe. Les gains sont lus depuis le moteur. Le code de sortie 10 demande une nouvelle manche, 0 termine la série. Les journaux sont séparés par mode et par manche. Vérifier séparément les manettes physiques et le son.

## Jalon 9 · Partie rapide

Compiler `qa/quick.c` en C11 avec `partyboard/include` dans les chemins d’inclusion. Ce test contrôle les 1 000 combinaisons numériques, les codes mal formés et les arrondis des délais. Le lanceur est couvert par `qa/deck.ps1`.

Pour tester une partie entièrement automatisée, utiliser une copie du moteur compilée avec `qa/board.patch`, le lanceur de test et la variable `MP4_DISC`. Les valeurs ci-dessous vérifient que la durée rapide prime sur la durée du banc de test.

```powershell
$env:MP_TEST_MODE='Q061000'
$env:MP_TEST_CPU='1'
$env:MP_TEST_BOARD='0'
$env:MP_TURNS='20'
python qa/trial.py rapide6 2 53974 0 1
python qa/check_party.py tests/online-rapide6 Q061000 6 0
```

Le code commence par Q, suivi des deux chiffres de durée, du rythme (0, 1 ou 2) et de trois zéros réservés. Le vérificateur compare les sauvegardes, le déclenchement des cinq derniers tours, les scènes, le classement et le retour au menu des deux instances. Garder les assertions Python actives. Tester aussi les durées terminant par 6 à 9, car les chiffres du menu et du classement utilisent des ressources distinctes.

## Jalon 10 · Europe et packs

Avec `qa/board.patch` sur une copie de test et le lanceur de test, définir `MP4_DISC` sur le disque européen Rev. 0. Définir `MP_QA_LANGUAGE` à 2 pour le français (0 anglais, 1 allemand, 3 espagnol, 4 italien).

```powershell
$env:MP_QA_LANGUAGE='2'
$env:MP_TEST_MODE='Q052000'
$env:MP_TEST_CPU='1'
$env:MP_TEST_BOARD='1'
python qa/trial.py europe5 2 53988 0 1
python qa/check_party.py tests/online-europe5 Q052000 5 1
```

Contrôler dans les sorties moteur la présence de `Message bank mess/board_f.dat`. Les fichiers de carte doivent porter EUR. Vérifier la réouverture des cartes USA après retour sur le disque USA. Le test du lanceur crée un pack de test fictif, vérifie les dépendances, les conflits, la désactivation, la priorité des textes PAL et la séparation des tours anciens. Les profils et exports de messages restent locaux.

### Statistiques facultatives

`qa/deck.ps1 -GameFolder partyboard/build/local -InterruptTransfer` utilise des profils jetables. Le test vérifie les échanges de manettes, l’export individuel, le classement en équipe, les joueurs distants et CPU, la déduplication après reprise, les résultats incomplets ou périmés et la lecture des sauvegardes des deux régions. Il vérifie également la conservation des données illisibles.

Pour un essai du moteur en salon sur le même PC Windows, définir `MP4_DISC` sur son disque USA ou Europe Rev. 0 et compiler le moteur courant dans `partyboard/build/local`. Python doit être dans le PATH. Exécuter depuis la racine du dépôt.

```powershell
./qa/online-stats.ps1 -Game 408 -Seats 2
./qa/online-stats.ps1 -Game 425 -Seats 2 -Port 53981
./qa/online-stats.ps1 -Game 407 -Seats 1 -HostOnly -Port 53980
```

Le script compile une copie du lanceur sous `tests`, démarre deux instances en boucle locale et inverse les deux premières affectations de profils. Il compare les données enregistrées aux gains du moteur pour chaque place locale, vérifie la suppression du résultat temporaire et, avec `-HostOnly`, l’absence d’historique chez l’invité. Le nombre de places est indiqué par PC. Utiliser une ou deux places pour ces essais. Les traces restent sous `tests/online-stats-*`. Ces contrôles ne valident ni deux machines physiques ni la liaison Windows/Linux.

## Mémoire et comparaison des cadrages sous Windows

Ces deux essais utilisent des compilations séparées, avec les modules de test et un profil neuf par instance. Conserver les exécutables et les captures dans `tests`. Ne pas appliquer ces correctifs à la livraison.

### Mémoire

Après `qa/minigames.patch` et le module de sélection de durée de `qa/board.patch`, appliquer `qa/memory.patch`. Le jeu enregistre dans `memory.csv` une mesure toutes les 300 images quand la variable est présente. Utiliser une étiquette inédite pour chaque campagne.

```powershell
$env:PB_MEMORY_TRACE='1'
python qa/board_matrix.py memA --boards 0 --turns 50 --port 54139
python qa/board_memory.py 0 50 tests/memA.csv tests/online-memA-t50-b0
Remove-Item Env:PB_MEMORY_TRACE
```

Le rapport utilise les médianes de chaque tour sur le plateau, à image, scène et tour identiques. Les tas internes sont inclus dans la mémoire privée du processus. Les octets de textures représentent un budget logique. Le nombre de pipelines créés est cumulatif, y compris les recompilations. Ces compteurs ne se somment pas. Pour comparer deux essais, fournir les deux dossiers à la dernière commande Python et choisir un nouveau nom de fichier de sortie.

### Grand écran automatique sur Windows

Sur une copie de test, appliquer `qa/auto-view.patch` après `qa/capture.patch`, sans `qa/compare-view.patch`. Utiliser le lanceur de test et les correctifs de file de mini-jeux. Pour jouer aussi les plateaux, inclure le module `mentDll` de `qa/board.patch`. Définir les chemins MP4_DISC, MP_QA_BUILD et MP_QA_RUNNER comme pour les autres essais.

```powershell
$env:MP_QA_WINDOWS='3,6'
$env:MP_QA_AUTO_VIEW='1'
$env:PB_CAPTURE='1'
$env:PB_QUEUE='402403404'
python qa/trial.py auto-example 2 54202 407 1
python qa/check_auto_view.py tests/online-auto-example
Remove-Item Env:PB_QUEUE,Env:PB_CAPTURE,Env:MP_QA_AUTO_VIEW,Env:MP_QA_WINDOWS
```

Par défaut, le test applique les restrictions en ligne. Pour vérifier le cadrage local dans les mêmes fenêtres, définir `$env:MP_QA_LOCAL_VIEW='1'` avant le lancement et passer `--local` à `check_auto_view.py`. Cette option de test modifie seulement la décision de cadrage. Retirer la variable pour le test suivant. Passer `--complete` avec tous les dossiers d’une campagne pour exiger les 60 jeux du sélecteur. Lancer le puzzle 451 seul avec `MP_SCRIPT` comme indiqué plus haut.

Le contrôle lit `view.csv` sur les deux fenêtres (1280 × 720 et 1280 × 800). Il vérifie la largeur de projection, les transitions, la présence de captures et le retour des mini-jeux. Pour les plateaux, compléter par `qa/check_party.py` pour contrôler la fin de partie. Examiner aussi les captures, notamment les bords du décor et les panneaux de score. La mesure de projection seule ne valide pas le rendu final.

### Comparaison 4:3 et 16:9

Après les correctifs de capture, appliquer `qa/compare-view.patch`. Utiliser deux instances d’une place chacune. Le test impose la projection standard à la première et la projection large à la seconde, indépendamment du format de la fenêtre. Il ne valide ni le mode automatique ni le rendu final du moniteur.

```powershell
$env:PB_COMPARE_VIEW='1'
$env:PB_CAPTURE='1'
python qa/sweep.py 2 angleA01 401 402 403 404 405 406
# Lancer les autres lots sous le même préfixe, avec une étiquette distincte.
python qa/view_samples.py angleA
Remove-Item Env:PB_COMPARE_VIEW,Env:PB_CAPTURE
```

Le rapport nécessite NumPy et Pillow. Le script vérifie les transitions des deux clients, retient les lots terminés et produit une planche par groupe de dix jeux et un inventaire des paires toutes les 300 images. La commande signale une couverture incomplète tant que les 60 jeux ne figurent pas dans un lot valide. Conserver aussi les journaux des essais interrompus. Examiner les limites du décor, les séparateurs, les informations visibles hors cadre et les fenêtres de résultat avant d’activer un jeu en mode automatique.

### Duel de dés du plateau Goomba

Sous Windows, appliquer `qa/goomba-dice.patch` après `qa/capture.patch`, dans la copie de test uniquement. La variable `PB_CAPTURE` active la lecture vidéo. Le module du plateau signale la durée du duel au moteur via l’environnement Windows partagé. Le fichier `dice.log` contient le tour puis le résultat de Goomba. Les faces qui défilent pendant le lancer ne représentent pas encore le résultat. Les captures sont espacées de dix images et couvrent aussi le lancer du joueur si Goomba n’a pas obtenu 10.

```powershell
$env:PB_CAPTURE='1'
python qa/board_matrix.py desA --boards 1 --turns 10 --seed 451432 --port 54157
Remove-Item Env:PB_CAPTURE
```

Conserver une sauvegarde de début de tour et vérifier la présence de `dice.log` sur les deux instances. Une partie terminée ne garantit pas le passage devant Goomba. Examiner les faces avant, supérieure et latérale en mouvement, puis le chiffre affiché après le lancer.


### Cadrage des événements sur les six plateaux Windows

Dans une copie de travail dédiée aux essais, partir du moteur de production corrigé et appliquer séparément, dans cet ordre, `qa/capture.patch` puis `qa/board-view.patch`. Recompiler les cibles `dol` et `bootDll` et placer leurs DLL dans une copie du moteur avec les ressources. Garder ces fichiers de test hors des livraisons. Définir `MP4_DISC` sur le disque européen personnel.

```powershell
python qa/board_view.py tests/events/engine tests/events/serie1 --preset 3 --jobs 3
```

Le test crée un dossier neuf par couple plateau et événement. Il lance quatre CPU, place le joueur actif devant le service avec 60 pièces et quitte après le retour de la fonction et 60 images. Le mode 3 utilise le 16:9 automatique, le 6 le 16:10 automatique et le 12 le 21:9 forcé. La colonne `frames` compte les captures de toute la scène, introduction comprise. Les compteurs de début et fin sont globaux. Les fichiers de capture utilisent le compteur de la scène, remis à zéro après le démarrage.

Vérifier visuellement les portraits, les choix et leur curseur, les prix et les descriptions de la boutique, les cibles de Boo, la loterie et le déplacement de l’étoile. Examiner le retour de la caméra sur le plateau. Les variantes dépendent des tirages CPU. Le script contrôle le passage dans chaque événement et la présence de captures. Il ne valide ni le contenu visuel ni la fin d’un tour naturel.

Le [relevé Windows](board-view-results.csv) contient 24 événements et 2 907 captures en français au format 16:9. Les échantillons examinés incluent la roue et le ticket à gratter. Le test séparé `qa/framing.py` utilise le moteur de production, le disque USA Rev. 0 et les exports F4. Pour les cinq scènes limitées, il attend une deuxième mesure dans la scène après le changement de format.

### Comparaison des profils graphiques Windows

Sur une copie de travail dédiée, appliquer `qa/quality-bench.patch` à la racine de PartyBoard après les correctifs de production. Recompiler la cible `dol` et placer la DLL instrumentée dans une copie complète du moteur. Garder cette copie hors des livraisons. Définir `MP4_DISC` sur le disque USA Rev. 0 et laisser les fenêtres visibles. Le test utilise un nouveau dossier et ne modifie aucun profil existant.

```powershell
python qa/quality_bench.py tests/quality2/engine tests/quality2/matrix
python qa/check_quality_bench.py tests/quality2/matrix
```

Le premier script demande successivement le GPU haute performance et le GPU basse consommation. La préférence ne garantit pas la sélection. Le second script vérifie les adaptateurs réellement indiqués par D3D12, les dimensions, les 24 séries et les statistiques recalculées depuis les journaux bruts. Sur une machine à GPU unique, utiliser `--gpu discrete` ou `--gpu integrated` pour une série partielle. Le contrôle complet nécessite deux GPU.

Les essais utilisent quatre CPU, le son simulé et une fenêtre 1280 × 720 en mode Auto. Les quatre profils du lanceur donnent des rendus de 853 × 480, 1707 × 960, 2560 × 1440 et 3413 × 1920. Chaque passage mesure 960 intervalles dans le mini-jeu, hors écran d'instructions. Les 240 premiers sont écartés. Le chronomètre mesure le temps entre deux fins de boucle du moteur, synchronisation verticale et limiteur désactivés. Le débit ainsi calculé peut dépasser la fréquence de l'écran. Il ne mesure ni les images effectivement présentées ni la durée GPU seule.

Le [relevé de référence](quality-results.csv) contient une série par configuration sur Slime Time, Cliffhangers et Take a Breather. Le 95e centile indique le temps sous lequel se situent 95 % des intervalles. La colonne `over_16_67ms` compte les dépassements du budget de 60 images par seconde. Le cache est partagé entre les passages et les tirages CPU peuvent varier. Les scènes courtes ne permettent pas de prédire une partie entière, les performances à froid ou celles d'autres machines.

### Langues du disque Europe et pictogrammes

Le script `qa/messages.py` accepte `--check-eu` pour contrôler les références littérales des cinq langues. Le test du lanceur `qa/deck.ps1` lit les titres avec la variable `MP_TEST_FRENCH` pointant sur le disque européen personnel. Le nom historique de cette variable reste valable pour les cinq langues. Les titres sont lus à la demande et ne sont pas inclus dans le dépôt.

Pour les captures, appliquer `qa/pages.patch` sur la copie de test des événements de plateau décrite plus haut, puis reconstruire `instDll`. Le test simule la gâchette droite dans la fenêtre des consignes. Définir `MP4_DISC` sur le disque européen. Chaque série utilise un dossier neuf.

```powershell
python qa/pal_pages.py tests/lang3/engine tests/lang3/common
python qa/pal_pages.py tests/lang3/engine tests/lang3/personal --languages 2 --personal
```

Le contrôle par défaut porte sur le jeu 407. Les images 270, 405 et 585 correspondent aux règles, aux commandes et aux conseils. Pour les messages communs, le corps du texte doit rester identique avec les trois réglages de manette. L’option `--personal` cible le port 1 dans la copie de test. Les deux pages qui affichent un bouton doivent alors présenter trois rendus différents. Inspecter les images pour confirmer le symbole et la langue. Pour les plateaux, `qa/board_view.py --language` accepte 0 (anglais), 1 (allemand), 2 (français), 3 (espagnol) ou 4 (italien).
