using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Mail;

namespace ObjetsPerdusTrouves;

public class ObjetPerdu : Objet
{
    public required string CourrielProprietaire { get; init; }

    // Une réclamation en cours ne constitue pas encore une restitution.
    public static IEnumerable<ObjetPerdu> ListerNonResolus(IEnumerable<Objet> objets, string categorie)
    {
        return objets.OfType<ObjetPerdu>().Where(p =>
            p.Statut is StatutObjet.DECLARE or StatutObjet.RECLAM &&
            !string.IsNullOrWhiteSpace(categorie) &&
            string.Equals(p.Categorie?.Trim(), categorie.Trim(), StringComparison.OrdinalIgnoreCase));
    }
}

public class ObjetTrouve : Objet
{
    public string LieuDepot { get; set; }
    public bool EstDepose { get; set; }
}

public record Correspondance(int IdPerdu, int IdTrouve, int Score, DateTime DateDetection)
{
    public bool Notifiee { get; internal set; }
}

public interface IServiceMessagerie
{
    void EnvoyerCourriel(string courriel, string message);
}

// Le client SMTP et son expéditeur sont fournis par l'application hôte.
public class MessagerieSmtp(SmtpClient client, string expediteur) : IServiceMessagerie
{
    public void EnvoyerCourriel(string courriel, string message)
    {
        client.Send(expediteur, courriel, "Objet trouvé à vérifier", message);
    }
}

public static class Notification
{
    public static void Envoyer(IServiceMessagerie messagerie, ObjetPerdu perdu, Correspondance lien)
    {
        messagerie.EnvoyerCourriel(perdu.CourrielProprietaire,
            $"Un objet pourrait correspondre à votre déclaration #{perdu.IdObjet}. " +
            $"Contactez le bureau des objets trouvés avec la référence #{lien.IdTrouve}.");
        // Un échec d'envoi laisse la notification disponible pour un nouvel essai.
        lien.Notifiee = true;
    }
}

/// <summary>Scénario 4 : comparer les déclarations et conserver un lien par paire.</summary>
public class ServiceCorrespondance
{
    private readonly IEnumerable<Objet> objets;
    private readonly IServiceMessagerie messagerie;
    private readonly int seuil;
    private readonly Dictionary<(int, int), Correspondance> historique = new();

    public ServiceCorrespondance(IEnumerable<Objet> objets, IServiceMessagerie messagerie, int seuil = 60)
    {
        if (seuil is < 1 or > 100) throw new ArgumentOutOfRangeException(nameof(seuil));
        this.objets = objets;
        this.messagerie = messagerie;
        this.seuil = seuil;
    }

    /// <summary>Score sur 100. Deux valeurs absentes ne donnent aucun point.</summary>
    public static int CalculerScore(ObjetPerdu perdu, ObjetTrouve trouve)
    {
        static bool MemeTexte(string a, string b) =>
            !string.IsNullOrWhiteSpace(a) && string.Equals(a.Trim(), b?.Trim(), StringComparison.OrdinalIgnoreCase);

        // OTP-29 : proportion de mots significatifs communs (indice de Jaccard).
        static HashSet<string> Mots(string texte) => System.Text.RegularExpressions.Regex
            .Matches(texte ?? "", @"[\p{L}\p{N}]+").Select(m => m.Value)
            .Where(m => m.Length >= 3).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var a = Mots(perdu.Description);
        var b = Mots(trouve.Description);
        int communs = a.Count(b.Contains);
        int total = a.Count + b.Count - communs;
        int score = total == 0 ? 0 : 40 * communs / total;
        if (MemeTexte(perdu.Titre, trouve.Titre)) score += 30;
        if (MemeTexte(perdu.Lieu, trouve.Lieu)) score += 20;
        if (perdu.Date != default && perdu.Date.Date == trouve.Date.Date) score += 10;
        return score;
    }

    /// <summary>OTP-30 : limiter les propositions aux pertes de la session courante.</summary>
    public IEnumerable<Correspondance> SuggestionsPour(string courriel)
    {
        if (string.IsNullOrWhiteSpace(courriel)) yield break;
        var pertes = objets.OfType<ObjetPerdu>().Where(p =>
            string.Equals(p.CourrielProprietaire, courriel, StringComparison.OrdinalIgnoreCase))
            .Select(p => p.IdObjet).ToHashSet();
        foreach (var lien in historique.Values.OrderByDescending(c => c.Score))
        {
            if (pertes.Contains(lien.IdPerdu) &&
                objets.OfType<ObjetPerdu>().Any(p => p.IdObjet == lien.IdPerdu &&
                    p.Statut is StatutObjet.DECLARE or StatutObjet.RECLAM) &&
                objets.OfType<ObjetTrouve>().Any(t => t.IdObjet == lien.IdTrouve &&
                    t.Statut is StatutObjet.DECLARE or StatutObjet.RECLAM))
                yield return lien;
        }
    }

    public List<Correspondance> IdentifierCorrespondances(ObjetTrouve trouve, int? idPerdu = null)
    {
        var resultats = new List<Correspondance>();
        if (trouve.Statut is StatutObjet.RESTITUE or StatutObjet.ARCHIVE) return resultats;

        foreach (var perdu in ObjetPerdu.ListerNonResolus(objets, trouve.Categorie))
        {
            if (idPerdu.HasValue && perdu.IdObjet != idPerdu.Value) continue;
            int score = CalculerScore(perdu, trouve);
            if (score < seuil) continue;

            var cle = (perdu.IdObjet, trouve.IdObjet);
            if (!historique.TryGetValue(cle, out var lien))
            {
                lien = new Correspondance(perdu.IdObjet, trouve.IdObjet, score, DateTime.UtcNow);
            }
            else if (lien.Score != score)
            {
                lien = lien with { Score = score };
            }
            historique[cle] = lien;
            if (!lien.Notifiee)
            {
                try { Notification.Envoyer(messagerie, perdu, lien); }
                catch (SmtpException) { /* Le tableau signale les envois à reprendre. */ }
                catch (FormatException) { /* Adresse incorrecte à corriger. */ }
            }
            resultats.Add(lien);
        }
        return resultats.OrderByDescending(c => c.Score).ToList();
    }
}

public class TableauDeBordAgent(IEnumerable<Objet> objets, ServiceCorrespondance service)
{
    /// <summary>L'agent sélectionne un objet trouvé par son identifiant.</summary>
    public void LancerAnalyse(int idObjetTrouve)
    {
        var trouve = objets.OfType<ObjetTrouve>().FirstOrDefault(o => o.IdObjet == idObjetTrouve);
        if (trouve == null)
        {
            Console.WriteLine("Objet trouvé introuvable.");
            return;
        }

        var liens = service.IdentifierCorrespondances(trouve);
        if (liens.Count == 0) Console.WriteLine("Aucune correspondance trouvée");
        foreach (var lien in liens)
        {
            string etat = lien.Notifiee ? "notification envoyée" : "envoi à reprendre";
            Console.WriteLine($"Perdu #{lien.IdPerdu} / trouvé #{lien.IdTrouve} — {lien.Score}/100 — {etat}");
        }
    }
}
