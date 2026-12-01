# SchoolDesk 0.5.6

Application scolaire native Windows 11 en C# / .NET 8 / WPF. Fonctionnement local, sans serveur ni dépendance réseau.

## Fonctionnalités
- Tableau de bord avec cours actuel, prochain cours, horloge et compte à rebours.
- Alternance A/B calculée automatiquement depuis le 11 novembre 2026 (semaine A) ; le planning livré est volontairement vide, sans cours fictifs ni données personnelles.
- Compteurs des tâches terminées et à faire sur l'accueil.
- Relevé de notes local : saisie des évaluations, matière, barème, coefficient et moyenne pondérée sur 20.
- Agenda organisé par journée, avec catégories Devoir, Évaluation, Cours et DM, matière, heure, description et état fait/pas fait.
- Agenda filtrable par jour, semaine (lundi à dimanche) ou mois ; l'heure d'une tâche est facultative.
- Liste des matières préremplies depuis l'emploi du temps, modifiable dans Paramètres. Retirer une matière ne supprime aucun fichier existant.
- Espace documentaire classé par matière et catégorie.
- Au premier enregistrement d'un nouveau DOCX, choix explicite du nom, de la matière et de la catégorie ; aucune matière n'est sélectionnée par défaut.
- Accès rapide depuis le tableau de bord au dernier cours DOCX enregistré pour chaque matière, ou création d'un nouveau cours si aucun n'existe.
- Explorateur des documents DOCX classés avec recherche, taille, date de modification et suppression réversible via la Corbeille Windows ; notes rapides locales avec sauvegarde automatique.
- Agenda filtrable par matière, état et recherche, avec navigation par jour, semaine ou mois et signalement des échéances dépassées.
- Éditeur WYSIWYG WPF avec ruban à onglets inspiré de Word, titres repliables, insertion de formules en texte mathématique, mise en forme, images, tableaux et formes simples.
- Outils DOCX regroupés et identifiés par icônes SVG intégrées, avec raccourcis visibles, surface d’écriture lisible et tailles de police cohérentes entre l’éditeur WPF et Word.
- Interface claire et épurée : surfaces mates, navigation latérale, contrôles cohérents et accent bleu discret.
- Icône Windows fournie, utilisée pour l'exécutable et la fenêtre principale.
- Navigation intégrée et réductible en mode icônes dans une fenêtre unique : tableau de bord, agenda, documents, explorateur, relevé de notes, notes et paramètres restent dans la zone principale.
- Emploi du temps personnalisable pour chaque utilisateur depuis Paramètres ; le fichier personnel est conservé dans `%LOCALAPPDATA%\\SchoolDesk\\schedule.json` et n'est jamais partagé avec le dépôt.
- Assistant de planning intégré aux paramètres : sélection du jour, de la semaine A/B, des horaires, de la matière, de la salle, du professeur et du type d’activité, créneau par créneau ; enregistrement local immédiat et refus des chevauchements.
- Contraste renforcé pour les listes déroulantes et menus ; fond clair opaque sur toute la fenêtre maximisée.
- Éditeur avec commandes de mise en forme regroupées et raccourcis Ctrl+N, Ctrl+O et Ctrl+S.
- Ouverture DOCX asynchrone ; la structure du document est capturée avant l'écriture ZIP en arrière-plan, sans désactiver la saisie pendant l'enregistrement automatique.
- Journal des erreurs inattendues dans `%LOCALAPPDATA%\\SchoolDesk\\errors.log`.
- Import/export des images intégrées au format PNG, JPEG ou autres formats décodés par WPF ; insertion de formes simples conservées comme images PNG dans le DOCX.
- Avertissement à l'ouverture des formes Word complexes, zones de texte, SmartArt, notes, champs avancés et mises en page non prises en charge ; le document source est conservé dans un fichier `.bak` avant son premier remplacement.
- Import/export DOCX local via les API intégrées de .NET, sans package NuGet.
- Prise en charge des paragraphes, styles de titres Word, mises en forme de texte, alignements et tableaux simples.
- Option de lancement à l'ouverture de session Windows, enregistrée dans la clé utilisateur HKCU, sans privilèges administrateur.
- Agenda et paramètres stockés dans `%LOCALAPPDATA%\\SchoolDesk`; documents dans `Documents\\SchoolDesk`.
- Relevé de notes stocké dans `%LOCALAPPDATA%\\SchoolDesk\\grades.json`; les moyennes sont calculées à partir des barèmes et coefficients saisis.
- Les fichiers JSON sauvegardés conservent une copie `.bak`; une donnée JSON illisible est préservée dans un fichier `.corrupt-*` et l'erreur est signalée au lieu d'afficher une liste vide.
- Les nouvelles tâches conservent leurs dates de création et de modification ; les documents modifiés ont une copie `.bak`.

## Compilation
Depuis le dossier contenant `SchoolDesk.csproj` :

```powershell
dotnet build -c Release
dotnet run
```

Aucun package NuGet externe n'est requis. Le traitement DOCX repose sur le format Open XML (archive ZIP et fichiers XML) avec les API intégrées de .NET.

Le test de non-régression vérifie l'aller-retour DOCX des titres Word, des images et des tableaux simples, ainsi que la persistance du relevé et le calcul des moyennes pondérées :

```powershell
dotnet run --project Tests\DocxRoundTripSmoke\DocxRoundTripSmoke.csproj -c Release
```

## Créer l’installateur Windows

Le script Inno Setup versionné est `installer\SchoolDesk.iss`. Après avoir installé Inno Setup manuellement, publier l’application autonome dans `bin\publish-0.5.4-final`, puis compiler le script depuis la racine du dépôt :

```powershell
dotnet publish SchoolDesk.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeAllContentForSelfExtract=true -o bin\publish-0.5.4-release
ISCC.exe installer\SchoolDesk.iss
```

Le setup installe SchoolDesk par utilisateur dans `%LOCALAPPDATA%\Programs\SchoolDesk`, sans privilèges administrateur, et conserve les données personnelles séparément dans `%LOCALAPPDATA%\SchoolDesk`.

## Configurer son emploi du temps

Dans **Paramètres**, ajoute et modifie les créneaux dans l’assistant de planning intégré ; chaque changement est enregistré immédiatement et appliqué au tableau de bord sans redémarrage. Le bouton principal du tableau de bord conduit aux paramètres tant qu’aucun planning n’est configuré. Le fichier `%LOCALAPPDATA%\\SchoolDesk\\schedule.json` reste local. Le modèle versionné `Assets/schedule.json` et l’installateur sont neutres et ne contiennent aucun horaire personnel.

Chaque entrée utilise les propriétés suivantes :

| Propriété | Valeurs |
|---|---|
| `day` | Jour anglais de la semaine : `Monday`, `Tuesday`, `Wednesday`, `Thursday`, `Friday`, `Saturday` ou `Sunday` |
| `week` | `A`, `B` ou `AB` pour les deux semaines |
| `start`, `end` | Heures au format `HH:mm` |
| `title` | Nom du cours, de la pause ou de l'événement |
| `room` | Salle, ou `null` |
| `teacher` | Professeur, ou `null` |
| `kind` | `Lesson`, `Break`, `Lunch`, `Free` ou `HomeMeal` |

Les horaires qui se chevauchent et les durées nulles ou négatives sont refusés. Un tableau vide `[]` est valide et affiche un message invitant à configurer le planning.

## Limites DOCX
SchoolDesk fournit un éditeur visuel WPF et un convertisseur DOCX local ciblant les éléments courants. Ce n'est pas un moteur de mise en page Word complet : les documents très complexes peuvent perdre des éléments lors de l'import/export. Conserver une copie du DOCX original avant de convertir un document important ou riche en objets intégrés.
