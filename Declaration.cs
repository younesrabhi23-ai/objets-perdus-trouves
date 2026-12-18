namespace ObjetsPerdusTrouves;

public record Photo(string Nom, byte[] Contenu);
public record DonneesDeclaration(string Titre, string Description, string Categorie,
    string Lieu, DateTime Date, Photo Photo = null);

public static class Categorie
{
    public static IReadOnlyList<string> ListerCategories() =>
        ["Sacs", "Clés", "Électronique", "Vêtements", "Documents", "Autre"];
}

/// <summary>Scénario 2. Les déclarations alimentent directement la recherche et l'analyse.</summary>
public class ControleurDeclaration(List<Objet> objets, ServiceCorrespondance service)
{
    public (Objet Objet, List<Correspondance> Suggestions) Declarer(
        DonneesDeclaration donnees, bool perdu, string courriel)
    {
        var erreurs = new List<string>();
        if (string.IsNullOrWhiteSpace(donnees.Titre)) erreurs.Add("titre");
        if (string.IsNullOrWhiteSpace(donnees.Description)) erreurs.Add("description");
        if (!Categorie.ListerCategories().Contains(donnees.Categorie)) erreurs.Add("catégorie");
        if (string.IsNullOrWhiteSpace(donnees.Lieu)) erreurs.Add("lieu");
        if (donnees.Date == default || donnees.Date.Date > DateTime.Today) erreurs.Add("date");
        if (perdu && !System.Net.Mail.MailAddress.TryCreate(courriel, out _)) erreurs.Add("courriel");
        if (donnees.Photo is { Contenu: null or { Length: 0 } }) erreurs.Add("photo");
        if (erreurs.Count > 0)
            throw new ArgumentException("Champs à corriger — " + string.Join(", ", erreurs));

        Objet objet = perdu ? new ObjetPerdu { CourrielProprietaire = courriel }
                            : new ObjetTrouve();
        objet.IdObjet = objets.Count == 0 ? 1 : objets.Max(o => o.IdObjet) + 1;
        objet.Titre = donnees.Titre.Trim();
        objet.Description = donnees.Description.Trim();
        objet.Categorie = donnees.Categorie;
        objet.Lieu = donnees.Lieu.Trim();
        objet.Date = donnees.Date.Date;
        objet.Statut = StatutObjet.DECLARE;
        objet.Photo = donnees.Photo;
        objets.Add(objet);

        // Ne jamais présenter à l'étudiant les suggestions d'un autre déclarant.
        var suggestions = objet is ObjetTrouve trouve
            ? service.IdentifierCorrespondances(trouve)
            : objets.OfType<ObjetTrouve>()
                .SelectMany(t => service.IdentifierCorrespondances(t, objet.IdObjet)).ToList();
        return (objet, suggestions);
    }
}

public class FormulaireDeclaration(ControleurDeclaration controleur)
{
    public void OuvrirFormulaire(bool perdu, string courriel)
    {
        var categories = Categorie.ListerCategories();
        while (true)
        {
            Console.WriteLine(string.Join(" / ", categories));
            Console.Write("Titre (Entrée pour annuler) > ");
            string titre = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(titre)) return;
            Console.Write("Description > ");
            string description = Console.ReadLine();
            Console.Write("Catégorie > ");
            string categorie = Console.ReadLine()?.Trim();
            Console.Write("Lieu > ");
            string lieu = Console.ReadLine();
            Console.Write("Date (aaaa-mm-jj) > ");
            DateTime.TryParseExact(Console.ReadLine(), "yyyy-MM-dd",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out DateTime date);
            Console.Write("Photo facultative (chemin local JPG ou PNG) > ");
            string chemin = Console.ReadLine()?.Trim('"');
            try
            {
                Photo photo = null;
                if (!string.IsNullOrWhiteSpace(chemin))
                {
                    var fichier = new FileInfo(chemin);
                    if (!fichier.Exists || fichier.Length > 5 * 1024 * 1024 ||
                        fichier.Extension.ToLowerInvariant() is not (".jpg" or ".jpeg" or ".png"))
                        throw new ArgumentException("Choisir un fichier JPG ou PNG de 5 Mio maximum.");
                    photo = new Photo(fichier.Name, File.ReadAllBytes(fichier.FullName));
                }
                var resultat = controleur.Declarer(
                    new(titre, description, categorie, lieu, date, photo), perdu, courriel);
                Console.WriteLine($"Déclaration #{resultat.Objet.IdObjet} enregistrée.");
                foreach (var lien in resultat.Suggestions)
                    Console.WriteLine($"Suggestion — objet #{(perdu ? lien.IdTrouve : lien.IdPerdu)}, {lien.Score}/100");
                return;
            }
            catch (ArgumentException e) { Console.WriteLine(e.Message); }
            catch (IOException) { Console.WriteLine("Photo illisible."); }
            catch (UnauthorizedAccessException) { Console.WriteLine("Photo inaccessible."); }
        }
    }
}
