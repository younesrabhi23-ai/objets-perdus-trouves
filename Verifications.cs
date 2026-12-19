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

    private static void VerifierCampus()
    {
        var mail = new BoiteTest();
        var objets = new List<Objet>();
        var service = new ServiceCorrespondance(objets, mail);
        var formulaire = new ControleurDeclaration(objets, service);
        var personne = new Etudiant(101, "a@example.invalid", "DEMO-101");
        var compte = new Utilisateur(personne.Courriel, "essai");
        Verifier(!compte.SeConnecter("x") && compte.SeConnecter("essai") && compte.NbEchecs == 0, "connexion");
        for (int i = 0; i < 3; i++) compte.SeConnecter("x");
        Verifier(compte.EstBloque && !compte.SeConnecter("essai"), "blocage après trois échecs");

        var donnees = new DonneesDeclaration("Clé", "Porte-clés vert", "Clés", "Hall", DateTime.Today);
        try { formulaire.Declarer(donnees with { Lieu = "" }, true, personne.Courriel); }
        catch (ArgumentException) { }
        Verifier(objets.Count == 0, "déclaration invalide sans enregistrement");
        var trouve = formulaire.Declarer(donnees, false, personne.Courriel);
        Verifier(trouve.Objet is ObjetTrouve && trouve.Suggestions.Count == 0, "découverte sans suggestion");
        var photo = new Photo("test.png", [1, 2]);
        var perte = formulaire.Declarer(donnees with { Photo = photo }, true, personne.Courriel);
        Verifier(perte.Objet.Photo == photo && perte.Suggestions.Single().Score == 100, "photo et suggestion immédiate");
        var bureau = new Bureau(objets, [personne], mail);
        Verifier(!bureau.Reclamer(101, 2, "preuve").Succes, "un objet perdu ne peut pas être réclamé");
        Verifier(!bureau.Reclamer(101, 1, " ").Succes, "preuve obligatoire");
        var rec = bureau.Reclamer(101, 1, "vert").Reclamation;
        Verifier(!bureau.Reclamer(101, 1, "vert").Succes, "doublon rejeté");
        Verifier(bureau.Verifier(rec.IdReclamation, false, "incomplet").Contains("incomplet") &&
            mail.Destinataires.Count == 2, "motif de refus et notification");
        rec = bureau.Reclamer(101, 1, "porte-clés vert").Reclamation;
        bureau.Verifier(rec.IdReclamation, true);
        Verifier(bureau.Acceptees(101).Single() == rec && mail.Destinataires.Count == 3, "acceptation et notification");
        Verifier(!bureau.Acceptees(102).Any(), "autre matricule");
        bureau.Remettre(101, rec.IdReclamation, "erreur", "agent");
        Verifier(bureau.Historique.Count == 0 && rec.Statut == StatutReclamation.ACCEPTEE, "pièce non conforme");
        bureau.Remettre(101, rec.IdReclamation, "DEMO-101", "agent");
        Verifier(trouve.Objet.Statut == StatutObjet.RESTITUE && rec.Statut == StatutReclamation.CLOTUREE &&
            !service.SuggestionsPour(personne.Courriel).Any(), "restitution et clôture");
        bureau.Remettre(101, rec.IdReclamation, "DEMO-101", "agent");
        Verifier(bureau.Historique.Count == 1 && !bureau.Reclamer(101, 1, "vert").Succes, "remise unique");
    }

    public static void Executer()
    {
        VerifierCampus();
        var catalogue = new List<Objet>
        {
            new Objet { Titre = "Sac bleu", Categorie = "Sacs" },
            new Objet { Description = "Dans un sac vert", Categorie = "Clés" },
            new Objet { Titre = "Montre", Categorie = "Autre" }
        };
        var recherche = new ControleurRecherche(catalogue);
        Verifier(recherche.Rechercher("  sAc  ").SequenceEqual(catalogue.Take(2)),
            "espaces et casse dans le titre et la description");
        Verifier(recherche.Rechercher("  sac ", "Clés").Single() == catalogue[1],
            "recherche avec filtre");
        Verifier(recherche.Rechercher("   ").SequenceEqual(catalogue), "mot-clé vide");
        Verifier(!recherche.Rechercher("rouge").Any(), "mot-clé absent");
        var perdu = new ObjetPerdu { IdObjet = 1, Titre = "Sac", Categorie = "Sacs",
            Lieu = "Hall", CourrielProprietaire = "a@example.invalid" };
        var trouve = new ObjetTrouve { IdObjet = 2, Titre = " SAC ", Categorie = "sacs" };
        var autre = new ObjetPerdu { IdObjet = 3, Titre = "Sac", Categorie = "Sport",
            Lieu = "Hall", CourrielProprietaire = "b@example.invalid" };
        var objets = new List<Objet> { perdu, trouve, autre };
        Verifier(perdu.ObtenirResume().Contains("Perdu") && trouve.ObtenirResume().Contains("Trouvé"),
            "nature des deux sacs dans la liste");
        Verifier(Consulter(objets, "2").Contains("Nature      : Trouvé") &&
            Consulter(objets, "1").Contains("Nature      : Perdu"), "nature dans la fiche sélectionnée");
        Verifier(catalogue[0].ObtenirDetails().Contains("Non précisé"), "objet générique");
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
