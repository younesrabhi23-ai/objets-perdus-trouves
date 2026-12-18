namespace ObjetsPerdusTrouves;

internal static class Verifications
{
    private class BoiteTest : IServiceMessagerie
    {
        public List<string> Destinataires = new();
        public bool Indisponible;
        public void EnvoyerCourriel(string courriel, string message)
        {
            if (Indisponible) throw new System.Net.Mail.SmtpException();
            Destinataires.Add(courriel);
        }
    }

    private static void Verifier(bool condition, string nom)
    {
        if (!condition) throw new Exception("Échec du test — " + nom);
        Console.WriteLine("OK — " + nom);
    }

    // Simule les entrées de l'étudiant et récupère la sortie de la page console.
    private static string Consulter(List<Objet> objets, string selection)
    {
        var entree = Console.In;
        var sortie = Console.Out;
        using var capture = new StringWriter();
        try
        {
            Console.SetIn(new StringReader($"sac\nSacs\n{selection}\n"));
            Console.SetOut(capture);
            new PageRecherche(new ControleurRecherche(objets)).LancerRecherche();
            return capture.ToString();
        }
        finally { Console.SetIn(entree); Console.SetOut(sortie); }
    }

    public static void Executer()
    {
        var perdu = new ObjetPerdu { IdObjet = 1, Titre = "Sac", Categorie = "Sacs",
            Lieu = "Hall", CourrielProprietaire = "a@example.invalid" };
        var trouve = new ObjetTrouve { IdObjet = 2, Titre = " SAC ", Categorie = "sacs" };
        var autre = new ObjetPerdu { IdObjet = 3, Titre = "Sac", Categorie = "Sport",
            Lieu = "Hall", CourrielProprietaire = "b@example.invalid" };
        var objets = new List<Objet> { perdu, trouve, autre };
        Verifier(Consulter(objets, "1").Contains("Détails de l'objet #1"), "consultation");
        Verifier(Consulter(objets, "3").Contains("Sélection invalide"), "hors catégorie");
        Verifier(Consulter(objets, "abc").Contains("Sélection invalide"), "saisie non numérique");
        Verifier(!Consulter(objets, "").Contains("Sélection invalide"), "sélection facultative");

        var boite = new BoiteTest();
        var service = new ServiceCorrespondance(objets, boite, 80);
        Verifier(ServiceCorrespondance.CalculerScore(perdu, trouve) == 30, "dates absentes ignorées");
        Verifier(service.IdentifierCorrespondances(trouve).Count == 0 && boite.Destinataires.Count == 0,
            "score insuffisant");
        Verifier(ServiceCorrespondance.CalculerScore(perdu, trouve) == 30, "descriptions vides");
        perdu.Description = autre.Description = "sac bleu cuir poche";
        trouve.Description = "BLEU cuir poche";
        trouve.Lieu = "Hall";
        Verifier(ServiceCorrespondance.CalculerScore(perdu, trouve) == 80, "description partielle");
        Verifier(new ControleurRecherche(objets).Categories().Length == 2, "catégories sans doublons");
        var liens = service.IdentifierCorrespondances(trouve);
        Verifier(liens.Single().Score == 80 && boite.Destinataires.Single() == perdu.CourrielProprietaire,
            "seuil inclus et destinataire de même catégorie");
        service.IdentifierCorrespondances(trouve);
        Verifier(boite.Destinataires.Count == 1, "analyse répétée sans doublon");
        Verifier(service.SuggestionsPour(perdu.CourrielProprietaire).Single().IdTrouve == 2 &&
            !service.SuggestionsPour(autre.CourrielProprietaire).Any(), "suggestions personnelles");
        perdu.Statut = StatutObjet.RESTITUE;
        Verifier(service.IdentifierCorrespondances(trouve).Count == 0, "objet restitué exclu");
        autre.Categorie = "Sacs";
        boite.Indisponible = true;
        Verifier(!service.IdentifierCorrespondances(trouve).Single().Notifiee, "échec SMTP");
        boite.Indisponible = false;
        Verifier(service.IdentifierCorrespondances(trouve).Single().Notifiee &&
            boite.Destinataires.Last() == autre.CourrielProprietaire, "reprise après échec");
        trouve.Statut = StatutObjet.ARCHIVE;
        Verifier(service.IdentifierCorrespondances(trouve).Count == 0, "objet trouvé archivé exclu");
    }
}
