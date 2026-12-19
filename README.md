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

Le clonage ouvre la branche `main`. Pour lancer le parcours étudiant et agent, exécuter `dotnet run -- --campus` depuis le dossier du projet.

| Commande | Résultat attendu |
| --- | --- |
| `dotnet run` | Le sac bleu obtient 90/100 et déclenche un courriel simulé. La clé ne donne aucune correspondance. |
| `dotnet run -- --recherche` | Saisir `sac`, puis `Sacs`, puis `2` pour afficher les détails du sac trouvé. |
| `dotnet run -- --test` | Les 37 contrôles affichent OK. Une erreur interrompt le programme. |

## Fonctionnalités et scénarios UML

- **Authentification et récupération** — `mh_otp12.cs` contient la logique de connexion, de blocage et de confirmation de la remise.
- **Recherche et consultation** — `recherche.cs` recherche dans les titres et descriptions en ignorant les espaces autour du mot-clé, propose un menu de catégories, filtre les résultats et affiche les résumés. Le résumé et la fiche distinguent les objets perdus des objets trouvés. La sélection facultative doit appartenir aux résultats affichés (scénario 3, OTP-8).
- **Correspondances** — `correspondance.cs` compare un objet trouvé aux pertes de même catégorie encore déclarées ou en réclamation. Le tableau de bord classe les résultats par score décroissant (scénario 4, OTP-9).
- **Réclamations** — `reclamation.cs` traite la soumission, les doublons et la vérification de l’identité.

- **Déclaration** — `Declaration.cs` valide les champs, associe une photo facultative et déclenche la comparaison.
- **Bureau** — `Bureau.cs` relie les comptes fictifs aux réclamations, aux notifications et aux remises.

## Démonstration des six scénarios

Lancer `dotnet run -- --campus` et garder le programme ouvert entre les deux connexions. Utiliser uniquement les données fictives de cette démonstration.

1. Se connecter avec `etudiant@example.invalid` et `demo101`. Trois échecs consécutifs bloquent le compte pour la session.
2. Choisir 1 ou 2 pour déclarer une perte ou une découverte. Pour tester la validation, laisser le lieu vide, puis recommencer avec le lieu renseigné. La photo est facultative (PNG ou JPG, 5 Mio maximum).
3. Choisir 3 pour rechercher le sac bleu, puis 4 pour consulter les suggestions.
4. Choisir 5 pour réclamer l’objet 2 avec la preuve « poche avant ». Noter le numéro de la demande. Choisir 0 pour se déconnecter.
5. Se connecter avec `agent@example.invalid` et `demo202`. Choisir 1 puis 2 pour analyser le sac. Choisir ensuite le menu 2 et saisir le numéro de la demande. Répondre `o` pour accepter ou `n` pour refuser avec un motif.
6. Après acceptation, choisir 3, saisir le matricule `101`, le numéro de la demande et la pièce fictive `DEMO-101`. Une mauvaise pièce laisse la demande ouverte. Une remise réussie clôt la demande.

## Base de données et tests

Le fichier `schema.sql` définit la structure SQLite proposée pour OTP-40. L’exécuter dans une base vide avec SQLite ou lancer `python test_schema.py` avec Python 3 pour vérifier sept contraintes en mémoire. La console C# reste indépendante de SQLite. Les 37 contrôles de `Verifications.cs` couvrent notamment le rejet des doublons, le refus motivé, les notifications et la remise unique (OTP-42).

## Calcul et notification

Le diagramme impose un seuil sans fixer sa valeur. Le prototype attribue 40 points au prorata des mots communs aux descriptions (intersection divisée par union, mots de trois caractères ou plus), 30 au même titre, 20 au même lieu et 10 au même jour. Il ignore la casse et les espaces aux extrémités. Les valeurs absentes ne rapportent aucun point. Le seuil par défaut est de 60 points, égalité comprise.

Pour chaque paire retenue, le service conserve une correspondance en mémoire. Une nouvelle analyse évite de renvoyer une notification réussie. Un échec SMTP permet un nouvel essai. La démo utilise `MessagerieDemo` et ne contacte aucun serveur. Pour un envoi réel, injecter `MessagerieSmtp` avec un client SMTP configuré et un expéditeur autorisé. Garder les identifiants hors du dépôt.

## Maquettes interactives (OTP-41)

Ouvrir `maquettes.html` dans un navigateur après avoir téléchargé le dépôt. Aucun serveur requis. Essayer le filtre Sacs, ouvrir une fiche, consulter Mes suggestions et déclarer un objet. Les données restent locales à la page. La maquette illustre les suggestions par égalité de catégorie et de description. Le programme C# applique le score détaillé ci-dessus.
