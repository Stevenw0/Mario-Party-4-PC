# Historique de la version classique

> [!WARNING]
> Archives anciennes. Les versions Linux et Windows décrites ici utilisent un ancien protocole. Pour la version en développement, voir le [README](../README.md).


Les téléchargements et mesures ci-dessous concernent Online 5 classique.


Version expérimentale pour Windows x64 et Linux x86-64, même région et même langue sur chaque PC (GMPE01 ou GMPP01 Rev. 0).

## Ancienne version publiée pour Windows et Linux

Ces archives utilisent un protocole antérieur. Sur la branche de développement, le salon du jalon 8 exige une nouvelle invitation et des moteurs identiques. Le crossplay de cette branche attend la validation du moteur Linux.

[Release Crossplay pour Windows et Linux](https://github.com/Stevenw0/Mario-Party-4-PC/releases/tag/online-5-crossplay-launchers) · [Empreintes SHA-256](https://github.com/Stevenw0/Mario-Party-4-PC/releases/download/online-5-crossplay-launchers/SHA256-Crossplay.txt)

| Plateforme | Installation complète | Mise à jour pour Online 5 Crossplay |
|---|---|---|
| Windows x64 | [Archive Windows](https://github.com/Stevenw0/Mario-Party-4-PC/releases/download/online-5-crossplay-launchers/Online5-Crossplay-Windows-x64.zip) | [Interface et UPnP](https://github.com/Stevenw0/Mario-Party-4-PC/releases/download/online-5-crossplay-launchers/Online5-Crossplay-Interface-Windows.zip) |
| Linux x86-64 | [Archive Linux](https://github.com/Stevenw0/Mario-Party-4-PC/releases/download/online-5-crossplay-launchers/Online5-Crossplay-Linux-Interface-x86_64.tar.gz) | [Lanceur et profils Toshiba](https://github.com/Stevenw0/Mario-Party-4-PC/releases/download/online-5-crossplay-launchers/Online5-Linux-Launcher-Toshiba.tar.gz) |

Pour une première installation, extraire l’archive complète dans un nouveau dossier accessible en écriture. Pour une mise à jour, fermer le jeu et extraire le correctif à côté de l’exécutable de la même plateforme. Le dossier Jeu/profile est conservé.

- Windows utilise `Online.exe` et .NET Desktop Runtime 10 x64.
- Linux utilise `python3 Launcher.py` avec python3-tk, ou `./Online` en terminal. Installer libmsquic pour les salons. Voir le [guide Linux](../linux/README.md).

Sous Windows, « UPnP temporaire » demande une redirection UDP à la box pour dix minutes, renouvelée toutes les cinq minutes. Saisissez votre IPv4 publique comme adresse de secours. En cas de refus, le salon reste ouvert en mode manuel. Une redirection manuelle et une autorisation du pare-feu peuvent être nécessaires. Le lanceur ne modifie pas le pare-feu.

1. Sur le PC hôte, choisir deux PC, un joueur local et la connexion directe. Sélectionner « Menus et plateaux » dans le lanceur graphique ou le mode 0 dans le terminal Linux.
2. Partager l’invitation en privé. Sur l’autre PC, choisir « En ligne → Rejoindre » avec un joueur local et saisir l’invitation. Utiliser une adresse IPv4 ou IPv6 accessible depuis le second PC sur le port UDP choisi (51904 par défaut).
3. Dans le jeu, sélectionner un plateau et régler la durée sur 20 tours. Si le jeu signale une divergence, conserver les journaux des deux postes dans `Jeu/profile/Diagnostics`.

Les deux moteurs publiés partagent un identifiant de simulation. Une compilation inconnue doit toujours correspondre à l’identique sur les deux postes. Les contrôles par image et la vérification des sauvegardes restent actifs. Une partie complète entre les deux systèmes reste à confirmer.

Les sauvegardes se trouvent dans `Jeu/profile`. Aucun disque ni profil de joueur n’est fourni.

## Changements

- Générateur aléatoire distinct pour les particules de The Final Battle! en réseau.
- Cache de textures réduit à 16 Mio en option par PC. Valeur par défaut de 128 Mio.
- [Bilan des essais locaux](Online5.md). Le fonctionnement sur Internet reste à valider.

## Tests de cette ancienne version

- Deux instances Windows automatisées sur Goomba ont terminé 20 tours avec 20 paires de sauvegardes identiques, classement et retour au menu à 262 058 images. Le moteur d’essai accélère la partie. Le contrôle associé est dans `qa/mixed/verify20.py`.
- Une manche de Domination à vitesse normale avec les modules Windows livrés et les lanceurs de contrôle a terminé à 2 997 images sur les deux postes simulés.
- [Contrôles sur Ubuntu](https://github.com/Stevenw0/Mario-Party-4-PC/actions/runs/50496179719) avec les fichiers des deux moteurs, 2 000 trames synthétiques et une reconnexion dans chaque sens sur la boucle locale. Le moteur Linux a accepté les 20 états synthétiques au format attendu et rejeté les variantes invalides. Ces essais ne simulent pas la physique des deux moteurs en parallèle.

Les [neuf contrôles de mini-jeux](Online5-controles.csv) ont abouti deux fois. Les [180 résultats cumulés](Online5-mini-jeux.csv) distinguent les versions Online 4 et Online 5.

Sur [50 tours de Goomba](Online5-goomba50.csv), les deux instances ont produit 50 sauvegardes identiques. Les pics de mémoire privée ont atteint 1 632 Mio avec le cache normal et 1 482 Mio avec le cache réduit. Ces mesures concernent une partie automatisée locale.

[Reproduire les essais](../qa/README.md)
