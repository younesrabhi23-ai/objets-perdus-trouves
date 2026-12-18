using System;
using System.Collections.Generic;
using System.Linq;

namespace ObjetsPerdusTrouves
{
    /// <summary>
    /// Énumération des statuts possibles d'un objet déclaré.
    /// </summary>
    public enum StatutObjet
    {
        DECLARE,
        RECLAM,
        RESTITUE,
        ARCHIVE
    }

    /// <summary>
    /// Représente un objet (perdu ou trouvé) dans le système.
    /// </summary>
    public class Objet
    {
        public int IdObjet { get; set; }
        public Photo Photo { get; set; }

        // La nature de la déclaration reste la même lorsque le statut évolue.
        public string Nature => this switch
        {
            ObjetPerdu => "Perdu",
            ObjetTrouve => "Trouvé",
            _ => "Non précisé"
        };
        public string Titre { get; set; }
        public string Description { get; set; }
        public string Categorie { get; set; }
        public string Lieu { get; set; }
        public DateTime Date { get; set; }
        public StatutObjet Statut { get; set; }

        /// <summary>
        /// Retourne le résumé affiché dans la liste des résultats de recherche.
        /// </summary>
        public string ObtenirResume()
        {
            return $"[{IdObjet}] {Nature} | {Titre} | Catégorie : {Categorie} | Lieu : {Lieu} | Date : {Date:yyyy-MM-dd}";
        }

        /// <summary>
        /// Retourne les détails complets d'un objet sélectionné.
        /// </summary>
        public string ObtenirDetails()
        {
            return $"--- Détails de l'objet #{IdObjet} ---\n" +
                   $"Nature      : {Nature}\n" +
                   $"Titre       : {Titre}\n" +
                   $"Description : {Description}\n" +
                   $"Catégorie   : {Categorie}\n" +
                   $"Lieu        : {Lieu}\n" +
                   $"Date        : {Date:yyyy-MM-dd}\n" +
                   $"Statut      : {Statut}";
        }

        /// <summary>
        /// Recherche les objets dont le titre ou la description contient le mot-clé.
        /// </summary>
        public static List<Objet> RechercherParMotCle(List<Objet> baseObjets, string motCle)
        {
            if (string.IsNullOrWhiteSpace(motCle))
                return new List<Objet>(baseObjets);

            // Les espaces de saisie en début et fin ne font pas partie du mot-clé.
            motCle = motCle.Trim();
            return baseObjets
                .Where(o =>
                    (!string.IsNullOrEmpty(o.Titre) && o.Titre.Contains(motCle, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrEmpty(o.Description) && o.Description.Contains(motCle, StringComparison.OrdinalIgnoreCase)))
                .ToList();
        }
    }

    /// <summary>
    /// Contrôleur gérant la logique du Scénario 3 : Rechercher un objet par mot-clé.
    /// </summary>
    public class ControleurRecherche
    {
        private readonly List<Objet> _objets;

        public string[] Categories() => _objets.Select(o => o.Categorie)
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(c => c).ToArray();

        public ControleurRecherche(List<Objet> objets)
        {
            _objets = objets ?? new List<Objet>();
        }

        /// <summary>
        /// Exécute la recherche par mot-clé avec un filtre optionnel par catégorie.
        /// </summary>
        /// <param name="motCle">Mot-clé saisi par l'étudiant.</param>
        /// <param name="categorie">Catégorie optionnelle (null ou vide pour ne pas filtrer).</param>
        /// <returns>Liste des objets correspondants.</returns>
        public List<Objet> Rechercher(string motCle, string categorie = null)
        {
            // Étape 1 : Recherche par mot-clé
            List<Objet> objetsTrouves = Objet.RechercherParMotCle(_objets, motCle);

            // Étape 2 : Filtrage optionnel par catégorie
            if (!string.IsNullOrWhiteSpace(categorie))
            {
                objetsTrouves = FiltrerParCategorie(objetsTrouves, categorie);
            }

            return objetsTrouves;
        }

        /// <summary>
        /// Filtre une liste d'objets selon la catégorie choisie.
        /// </summary>
        public List<Objet> FiltrerParCategorie(List<Objet> objetsTrouves, string categorie)
        {
            return objetsTrouves
                .Where(o => string.Equals(o.Categorie, categorie, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        /// <summary>
        /// Récupère un objet précis à partir de son identifiant pour afficher ses détails.
        /// </summary>
        public Objet ConsulterObjet(int idObjet)
        {
            return _objets.FirstOrDefault(o => o.IdObjet == idObjet);
        }
    }

    /// <summary>
    /// Interface console simulée correspondant à PageRecherche du diagramme de séquence.
    /// </summary>
    public class PageRecherche
    {
        private readonly ControleurRecherche _controleur;

        public PageRecherche(ControleurRecherche controleur)
        {
            _controleur = controleur;
        }

        /// <summary>
        /// Lance le déroulement complet du Scénario 3.
        /// </summary>
        public void LancerRecherche()
        {
            Console.Write("Entrez un mot-clé : ");
            string motCle = Console.ReadLine();

            // OTP-25 à OTP-27 : les choix proviennent des objets disponibles.
            var categories = _controleur.Categories();
            Console.WriteLine("0. Toutes les catégories");
            for (int i = 0; i < categories.Length; i++)
                Console.WriteLine($"{i + 1}. {categories[i]}");
            Console.Write("Catégorie (numéro, nom ou Entrée pour toutes) > ");
            string categorie = Console.ReadLine()?.Trim();
            if (int.TryParse(categorie, out int choix))
            {
                if (choix < 0 || choix > categories.Length)
                {
                    Console.WriteLine("Catégorie invalide.");
                    return;
                }
                categorie = choix == 0 ? null : categories[choix - 1];
            }

            List<Objet> resultats = _controleur.Rechercher(motCle, categorie);

            if (resultats.Count == 0)
            {
                Console.WriteLine("Aucun objet trouvé");
                return;
            }

            Console.WriteLine("\nRésultats :");
            foreach (var obj in resultats)
            {
                Console.WriteLine(obj.ObtenirResume());
            }

            // Consultation optionnelle des détails d'un objet sélectionné
            Console.Write("\nEntrez l'ID d'un objet pour voir ses détails (ou Entrée pour quitter) : ");
            string saisieId = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(saisieId)) return;

            // OTP-8 : seuls les objets de la liste affichée peuvent être sélectionnés.
            if (!int.TryParse(saisieId, out int idSelectionne) ||
                !resultats.Any(o => o.IdObjet == idSelectionne))
            {
                Console.WriteLine("Sélection invalide. Choisissez un ID dans les résultats.");
                return;
            }

            Objet detail = _controleur.ConsulterObjet(idSelectionne);
            Console.WriteLine(detail?.ObtenirDetails() ?? "Objet introuvable.");
        }
    }
}
