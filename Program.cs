namespace ObjetsPerdusTrouves;

internal class Program
{
    static void Main(string[] args)
    {
        if (args.Contains("--test"))
        {
            Verifications.Executer();
            return;
        }

        var objets = new List<Objet>
        {
            new ObjetPerdu { IdObjet = 1, CourrielProprietaire = "etudiant@example.invalid",
                Titre = "Sac bleu", Description = "Sac bleu poche", Categorie = "Sacs",
                Lieu = "Bibliothèque", Date = new DateTime(2026, 10, 9) },
            new ObjetTrouve { IdObjet = 2, Titre = "Sac bleu", Description = "Sac bleu poche",
                Categorie = "Sacs", Lieu = "Bibliothèque", Date = new DateTime(2026, 10, 10) },
            new ObjetTrouve { IdObjet = 3, Titre = "Clé", Description = "Clé de vélo",
                Categorie = "Clés", Lieu = "Entrée", Date = new DateTime(2026, 10, 10) }
        };

        if (args.Contains("--campus"))
        {
            Campus.Ouvrir(objets);
            return;
        }

        if (args.Contains("--recherche"))
        {
            new PageRecherche(new ControleurRecherche(objets)).LancerRecherche();
            return;
        }

        var service = new ServiceCorrespondance(objets, new MessagerieDemo());
        var tableau = new TableauDeBordAgent(objets, service);
        Console.WriteLine("Analyse du sac bleu (objet trouvé #2)");
        tableau.LancerAnalyse(2);
        Console.WriteLine("Analyse de la clé (objet trouvé #3)");
        tableau.LancerAnalyse(3);
        Console.WriteLine("Mes suggestions");
        foreach (var suggestion in service.SuggestionsPour("etudiant@example.invalid"))
            Console.WriteLine(objets.Single(o => o.IdObjet == suggestion.IdTrouve).ObtenirResume());
    }
}

// La démonstration reste entièrement locale.
internal class MessagerieDemo : IServiceMessagerie
{
    public void EnvoyerCourriel(string courriel, string message) =>
        Console.WriteLine($"[Courriel simulé pour {courriel}] {message}");
}
