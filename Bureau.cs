namespace ObjetsPerdusTrouves;

public record Etudiant(int Matricule, string Courriel, string ReferencePiece);
public record Recuperation(int IdReclamation, string Agent, DateTime Date);

/// <summary>Relie les scénarios 5 et 6 au même catalogue que les déclarations.</summary>
public class Bureau(List<Objet> objets, IEnumerable<Etudiant> etudiants, IServiceMessagerie messagerie)
{
    private readonly ControleurReclamation demandes = new();
    private readonly ServiceRecuperation remise = new();
    private readonly List<Recuperation> historique = new();
    public IReadOnlyList<Recuperation> Historique => historique.AsReadOnly();

    public (bool Succes, string Message, Reclamation Reclamation) Reclamer(int matricule, int id, string preuve)
    {
        if (!etudiants.Any(e => e.Matricule == matricule))
            return (false, "Étudiant inconnu", null);
        if (!objets.OfType<ObjetTrouve>().Any(t => t.IdObjet == id && t.Statut == StatutObjet.DECLARE))
            return (false, "Objet indisponible", null);
        return demandes.SoumettreReclamation(matricule, id, preuve);
    }

    public string Details(int id) => demandes.ObtenirReclamation(id)?.ObtenirDetails()
        ?? "Réclamation introuvable.";

    public string Verifier(int id, bool identiteConfirmee, string motif = "")
    {
        var demande = demandes.ObtenirReclamation(id);
        if (demande == null || demande.Statut != StatutReclamation.EN_ATTENTE)
            return "Réclamation absente ou déjà traitée";
        var objet = objets.OfType<ObjetTrouve>().Single(o => o.IdObjet == demande.IdObjetTrouve);
        if (identiteConfirmee && objet.Statut != StatutObjet.DECLARE) return "Objet indisponible";
        var message = demandes.EnregistrerVerification(id, identiteConfirmee, motif);
        if (demande.Statut == StatutReclamation.EN_ATTENTE) return message;
        if (identiteConfirmee) objet.Statut = StatutObjet.RECLAM;
        else message += " — " + demande.MotifRefus;

        var etudiant = etudiants.Single(e => e.Matricule == demande.IdEtudiant);
        try { messagerie.EnvoyerCourriel(etudiant.Courriel, $"Demande #{id} — {message}"); }
        catch (System.Net.Mail.SmtpException) { message += " (notification non envoyée)"; }
        return message;
    }

    public IEnumerable<Reclamation> Acceptees(int matricule) =>
        demandes.ParEtudiant(matricule).Where(r => r.Statut == StatutReclamation.ACCEPTEE);

    /// <summary>Ne modifier les deux états qu'après validation de la pièce par le service.</summary>
    public string Remettre(int matricule, int id, string piece, string agent)
    {
        var demande = Acceptees(matricule).SingleOrDefault(r => r.IdReclamation == id);
        if (demande == null) return "Aucune réclamation acceptée";
        var etudiant = etudiants.Single(e => e.Matricule == matricule);
        var objet = objets.OfType<ObjetTrouve>().Single(o => o.IdObjet == demande.IdObjetTrouve);
        if (objet.Statut != StatutObjet.RECLAM) return "Objet indisponible";
        var statutObjet = objet.Statut;
        var statutDemande = demande.Statut;
        if (!remise.ConfirmerRecuperation(etudiant.ReferencePiece, piece, ref statutObjet, ref statutDemande))
            return "Identité non conforme, objet non remis";

        objet.Statut = statutObjet;
        demande.Cloturer();
        historique.Add(new Recuperation(id, agent, remise.DerniereDateRecuperation.Value));
        return "Récupération confirmée";
    }
}

/// <summary>Interface de démonstration. Deux comptes fictifs partagent une session de programme.</summary>
internal static class Campus
{
    private static string Lire(string question)
    {
        Console.Write(question + " > ");
        return Console.ReadLine()?.Trim() ?? "";
    }

    private static int Numero(string question) => int.TryParse(Lire(question), out int id) ? id : -1;

    public static void Ouvrir(List<Objet> objets)
    {
        var etudiant = new Etudiant(101, "etudiant@example.invalid", "DEMO-101");
        var comptes = new[] { new Utilisateur(etudiant.Courriel, "demo101"),
            new Utilisateur("agent@example.invalid", "demo202") };
        var courrier = new MessagerieDemo();
        var service = new ServiceCorrespondance(objets, courrier);
        var bureau = new Bureau(objets, [etudiant], courrier);
        var formulaire = new FormulaireDeclaration(new ControleurDeclaration(objets, service));
        var tableau = new TableauDeBordAgent(objets, service);
        foreach (var trouve in objets.OfType<ObjetTrouve>()) service.IdentifierCorrespondances(trouve);

        while (true)
        {
            string adresse = Lire("Courriel fictif (Entrée pour quitter)");
            if (adresse == "") return;
            var compte = comptes.FirstOrDefault(c => c.Courriel == adresse);
            string mdp = Lire("Mot de passe de démonstration");
            if (compte == null || !compte.SeConnecter(mdp))
            {
                Console.WriteLine(compte?.EstBloque == true ? "Compte bloqué" : "Identifiants incorrects");
                continue;
            }
            bool agent = adresse != etudiant.Courriel;
            while (true)
            {
                string choix = Lire(agent
                    ? "Agent — 1 Analyser | 2 Vérifier une demande | 3 Remettre | 0 Déconnexion"
                    : "Étudiant — 1 Perte | 2 Découverte | 3 Rechercher | 4 Suggestions | 5 Réclamer | 0 Déconnexion");
                if (choix is "0" or "") break;
                switch (agent, choix)
                {
                    case (false, "1" or "2"): formulaire.OuvrirFormulaire(choix == "1", adresse); break;
                    case (false, "3"): new PageRecherche(new ControleurRecherche(objets)).LancerRecherche(); break;
                    case (false, "4"):
                        var liens = service.SuggestionsPour(adresse).ToList();
                        if (liens.Count == 0) Console.WriteLine("Aucune correspondance trouvée");
                        foreach (var lien in liens)
                            Console.WriteLine(objets.Single(o => o.IdObjet == lien.IdTrouve).ObtenirResume());
                        break;
                    case (false, "5"):
                        var resultat = bureau.Reclamer(etudiant.Matricule, Numero("Objet trouvé"), Lire("Preuve"));
                        Console.WriteLine(resultat.Message + (resultat.Succes ? $" #{resultat.Reclamation.IdReclamation}" : ""));
                        break;
                    case (true, "1"): tableau.LancerAnalyse(Numero("Objet trouvé")); break;
                    case (true, "2"):
                        int id = Numero("Réclamation");
                        Console.WriteLine(bureau.Details(id));
                        string action = Lire("Identité confirmée (o/n ou Entrée pour annuler)");
                        if (action is "o" or "n")
                            Console.WriteLine(bureau.Verifier(id, action == "o", action == "n" ? Lire("Motif") : ""));
                        break;
                    case (true, "3"):
                        int matricule = Numero("Matricule");
                        var demandes = bureau.Acceptees(matricule).ToList();
                        if (demandes.Count == 0) { Console.WriteLine("Aucune réclamation acceptée"); break; }
                        foreach (var demande in demandes) Console.WriteLine(demande.ObtenirDetails());
                        Console.WriteLine(bureau.Remettre(matricule, Numero("Réclamation"), Lire("Pièce fictive"), adresse));
                        break;
                    default: Console.WriteLine("Option inconnue."); break;
                }
            }
        }
    }
}
