# Journal des changements

## 2 décembre 2026 — Interface vitrée et espace d’écriture

- Refonte des styles WPF et des icônes SVG pour rapprocher l’interface de conventions SwiftUI/Liquid Glass, tout en gardant les comportements Windows natifs.
- Ajout de surfaces translucides reposant sur le backdrop DWM quand il est disponible, avec un thème opaque de repli.
- Actualisation du tableau de bord, de l’agenda, de l’explorateur de documents, du relevé de notes, des notes rapides et des paramètres.
- Modernisation de l’éditeur : barre d’outils flottante, bibliothèque filtrable par matière et catégorie, titre éditable, insertion de blocs, équations, formes et sections repliables.
- L’éditeur garde une page claire et lisible au centre de l’espace de travail.
- Ajout des états de recherche vide et de liste vide, et indication que matière et catégorie sont choisies lors du premier enregistrement.
- Création de SchoolDesk Markup (`.sdesk`), un format XML texte versionné avec sa propre syntaxe pour les blocs, styles, listes, tableaux, images intégrées, formes et équations. Les nouveaux fichiers et sauvegardes utilisent ce format.
- Les anciens DOCX restent importables comme source; une sauvegarde convertit vers `.sdesk` sans toucher au fichier Word original.
- Mise à jour de `PRODUCT.md`, `DESIGN.md` et des documents de direction visuelle.

## 2 décembre 2026 — Format natif SchoolDesk

- Remplacement du format de sauvegarde par SchoolDesk Markup (`.sdesk`), une syntaxe XML versionnée avec métadonnées, styles, blocs, listes, tableaux, images intégrées, équations et formes.
- Le nouvel éditeur crée et sauvegarde uniquement en `.sdesk`. L’import DOCX reste une conversion de compatibilité; le fichier original n’est jamais modifié.
- Documentation de la syntaxe dans `FORMAT.md` et mise à jour des instructions et descriptions dans `README.md`, `PRODUCT.md` et `DESIGN.md`.

### Vérifications

- Compilation Release : réussie, 0 avertissement et 0 erreur.
- Compilation Release après le format natif : réussie, 0 avertissement et 0 erreur.
- Smoke tests SchoolDesk Markup (aller-retour du texte structuré, des métadonnées, images, équations, formes et tableaux), import DOCX de compatibilité, emploi du temps, relevé de notes et apparence : réussis.
- `git diff --check` : réussi.
- Détecteur Impeccable : terminé avec le code 0.

### État de livraison

- Exécutable Release vérifié : `bin\SchoolDeskMarkup\SchoolDesk.exe` (les fichiers de dépendances nécessaires sont dans le même dossier).
- Les changements sont locaux et non commités.
- La PR [#1](https://github.com/Xzolth-ADM/SchoolDesk/pull/1) est ouverte ; les changements locaux de cette passe n’y sont pas encore inclus.
- Le backdrop Liquid Glass est une approximation Windows/WPF, pas une exécution de SwiftUI ni une copie pixel-identique.
