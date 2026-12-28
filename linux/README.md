# 🐧 Linux · version expérimentale et non à jour

> [!WARNING]
> Le portage Linux en est à ses débuts. Cette version est en retard sur Windows. Les fonctionnalités et le protocole réseau peuvent différer. Le jeu en réseau avec la version Windows actuelle reste à valider.
>
> Ces notes sont conservées pour les essais et le développement. Chaque joueur doit fournir sa propre image du jeu. [Retour au projet](../README.md)

## Classique, Chaos et Personnalisé sous Linux

Avec une session graphique, `./Online` ouvre le lanceur commun. Il utilise `Jeu/libSDL3.so.0`, construite à partir de la version de SDL du moteur, et `libcairo.so.2` pour le dessin. La bibliothèque du lanceur reste séparée du moteur de jeu. Le script de construction Linux est à valider sur une machine Linux.

Utiliser la croix, le stick gauche ou les flèches. Le bouton du bas confirme et celui de droite revient en arrière. Dans un champ, le bouton gauche efface et le haut colle. Les menus proposent le français et l’anglais. Certains messages du moteur restent en français.

Le lanceur précédent est accessible avec `python3 Launcher.py`. Utiliser `./Online --cli` pour retrouver le terminal. Les arguments techniques `--gui`, `--info` et `--check` conservent leur comportement.

## Ancienne interface

Dans le lanceur, utiliser le sélecteur de règles à côté du choix Local, Rejoindre ou Héberger. Sélectionner Personnalisé puis Règles pour modifier les 24 options. Les invités confirment les règles du salon. Le lanceur en ligne de commande propose aussi les trois modes.

Le moteur Linux et le crossplay avec Windows restent à valider. Les archives Online 5 citées ci-dessous sont celles de la version classique.

## Online 5 pour Linux x86-64

## Lanceur graphique Linux Mint XFCE

Pour mettre à jour Online 5 Crossplay Linux x86-64, fermez le jeu et extrayez le petit correctif dans le dossier contenant Online. Remplacez Online.dll. Le dossier Jeu/profile reste intact. Pour une installation complète, extrayez la grande archive dans un nouveau dossier accessible en écriture.

Dans ce dossier, lancez `python3 Launcher.py`. Si Tkinter manque, installez-le avec `sudo apt install python3-tk`. Dans Thunar, vous pouvez également autoriser l’exécution de Launcher.py dans les propriétés du fichier. Gardez Online et Jeu/partyboard exécutables.

1. Dans Jouer, sélectionnez votre ISO ou CISO USA ou Europe Rev. 0 avec Parcourir.
2. Dans Réglages, choisissez Toshiba pour une fenêtre 640 × 480 ou Équilibré pour 960 × 720. Les deux utilisent un rendu et des ombres à 1×, le format 4:3 et le compteur FPS. Ajustez le volume, la synchronisation verticale et le plein écran selon vos préférences. Enregistrez ou lancez directement la partie.
3. Choisissez Local, Rejoindre ou Héberger. Les invités collent leur invitation privée. L’hôte Linux doit disposer d’une adresse IPv4 joignable et, sur Internet, d’une redirection UDP adaptée. Le port par défaut est 51904. Pour reprendre une partie, chaque PC doit avoir le même tour sauvegardé.
4. Si le jeu saccade, comparez le même plateau avec les deux budgets de cache. Le choix Auto propose 16 Mio pour 4 Gio de RAM ou moins, ou si moins de 1,5 Gio restent disponibles, et 128 Mio sinon. Ce réglage concerne les salons et reste valable pour cette ouverture du lanceur.

Restaurer la vidéo rétablit les options graphiques sauvegardées dans Jeu/profile/video-original.json. Le volume et les autres paramètres sont conservés. Depuis le terminal, utilisez `./Online --video`, `./Online --toshiba`, `./Online --balanced` ou `./Online --restore-video`.

## Mode terminal et dépendances

Version expérimentale pour Ubuntu 24.04 x86-64 avec un environnement graphique, les pilotes Vulkan et les bibliothèques audio du système. Le lanceur en terminal inclut le runtime .NET. Pour le jeu réseau, il faut aussi libmsquic compatible .NET 10 sur chaque poste.

Extraire l’archive dans un dossier accessible en écriture et lancer `./Online` depuis un terminal. Indiquer le chemin absolu de votre ISO ou CISO USA ou Europe Rev. 0 sans guillemets. Pour changer le disque, utiliser `./Online --disc`.

Le mode local lance le jeu. Les salons directs utilisent le port UDP 51904. Pour jouer avec un PC Windows, les deux joueurs doivent utiliser les archives Online 5 Crossplay. Garder l’invitation privée. Sous Windows, choisir « Menus et plateaux ». Sous Linux, choisir le mode 0 en hébergeant. Régler la durée sur 20 tours dans le jeu. La compatibilité mixte est expérimentale. Les profils se trouvent dans `Jeu/profile`. Aucun disque inclus.

Pour diagnostiquer le lanceur, utiliser `./Online --check`. Le contrôle vérifie la présence du jeu et affiche la disponibilité de QUIC. La jouabilité et le réseau sous Linux restent à valider sur des PC avec le disque.

La compilation automatisée applique port.patch après les correctifs PartyBoard et MusyX. Voir le workflow du dépôt pour les dépendances.
