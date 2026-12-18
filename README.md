# Objets perdus et trouvés

Ce prototype en C# aide les étudiants à retrouver un objet et les agents à comparer les déclarations du campus. Les exemples utilisent des données fictives en mémoire. La fermeture du programme efface les données de la démonstration.

## Installation et exécution

Installer Git et le SDK .NET 11, puis ouvrir un terminal.

```sh
git clone https://github.com/younesrabhi23-ai/objets-perdus-trouves.git
cd objets-perdus-trouves
dotnet build
dotnet run
```

Avant la fusion de la branche, exécuter `git switch codex/rf-consultation-correspondances` après le changement de dossier et avant la compilation.

| Commande | Résultat attendu |
| --- | --- |
| `dotnet run` | Le sac bleu obtient 80/100 et déclenche un courriel simulé. La clé ne donne aucune correspondance. |
| `dotnet run -- --recherche` | Saisir `sac`, puis `Sacs`, puis `2` pour afficher les détails du sac trouvé. |
| `dotnet run -- --test` | Les 12 contrôles affichent OK. Une erreur interrompt le programme. |

## Fonctionnalités et scénarios UML

- **Authentification et récupération** — `mh_otp12.cs` contient la logique de connexion, de blocage et de confirmation de la remise.
- **Recherche et consultation** — `recherche.cs` recherche dans les titres et descriptions, filtre par catégorie et affiche les résumés. La sélection facultative doit appartenir aux résultats affichés (scénario 3, OTP-8).
- **Correspondances** — `correspondance.cs` compare un objet trouvé aux pertes de même catégorie encore déclarées ou en réclamation. Le tableau de bord classe les résultats par score décroissant (scénario 4, OTP-9).
- **Réclamations** — `reclamation.cs` traite la soumission, les doublons et la vérification de l’identité.

La console expose la recherche et l’analyse. Les autres fonctionnalités sont des classes métier. La saisie de nouvelles déclarations et le stockage permanent restent à intégrer.

## Calcul et notification

Le diagramme impose un seuil sans fixer sa valeur. Le prototype attribue 50 points au même titre, 30 au même lieu et 20 au même jour. Il ignore la casse et les espaces aux extrémités. Les valeurs absentes ne rapportent aucun point. Le seuil par défaut est de 60 points, égalité comprise.

Pour chaque paire retenue, le service conserve une correspondance en mémoire. Une nouvelle analyse évite de renvoyer une notification réussie. Un échec SMTP permet un nouvel essai. La démo utilise `MessagerieDemo` et ne contacte aucun serveur. Pour un envoi réel, injecter `MessagerieSmtp` avec un client SMTP configuré et un expéditeur autorisé. Garder les identifiants hors du dépôt.
