// MH — Ticket OTP-12 : Scénarios 1 (Authentification) et 6 (Récupération)
public enum StatutObjet { DECLARE, RECLAM, RESTITUE, ARCHIVE }
public enum StatutReclamation { EN_ATTENTE, ACCEPTEE, REFUSEE, ANNULEE, CLOTUREE }

public class Utilisateur
{
    public string Courriel { get; set; } = "";
    private string _motDePasse;
    public int NbEchecs { get; private set; }
    public bool EstBloque { get; private set; }

    public Utilisateur(string courriel, string motDePasse)
    {
        Courriel = courriel;
        _motDePasse = motDePasse;
    }

    public bool SeConnecter(string motDePasse)
    {
        if (EstBloque) return false;
        if (_motDePasse == motDePasse) { NbEchecs = 0; return true; }

        NbEchecs++;
        if (NbEchecs >= 3) EstBloque = true;
        return false;
    }
}

public class ServiceRecuperation
{
    public DateTime? DerniereDateRecuperation { get; private set; }

    public bool ConfirmerRecuperation(
        string numeroPieceAttendu,
        string numeroPiecePresente,
        ref StatutObjet statutObjet,
        ref StatutReclamation statutReclamation,
        DateTime? dateRecuperation = null)
    {
        if (statutReclamation != StatutReclamation.ACCEPTEE) return false;
        if (string.IsNullOrWhiteSpace(numeroPiecePresente) || numeroPiecePresente != numeroPieceAttendu) return false;

        statutObjet = StatutObjet.RESTITUE;
        statutReclamation = StatutReclamation.CLOTUREE;
        DerniereDateRecuperation = dateRecuperation ?? DateTime.UtcNow;
        return true;
    }
}
