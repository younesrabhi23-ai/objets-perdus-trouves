using System;
using System.Collections.Generic;

namespace ObjetsPerdusTrouves
{
    public enum StatutReclamation
    {
        EN_ATTENTE,
        ACCEPTEE,
        REFUSEE,
        ANNULEE,
        CLOTUREE
    }

    public class Reclamation
    {
        public int IdReclamation { get; set; }
        public int IdEtudiant { get; set; }
        public int IdObjetTrouve { get; set; }
        public string Preuve { get; set; }
        public DateTime DateReclamation { get; set; }
        public StatutReclamation Statut { get; private set; }
        public string MotifRefus { get; private set; }

        public Reclamation(int id, int idEtudiant, int idObjetTrouve, string preuve)
        {
            IdReclamation = id;
            IdEtudiant = idEtudiant;
            IdObjetTrouve = idObjetTrouve;
            Preuve = preuve;
            DateReclamation = DateTime.UtcNow;
            Statut = StatutReclamation.EN_ATTENTE;
        }

        public string ObtenirDetails()
        {
            return $"Réclamation #{IdReclamation} | Objet #{IdObjetTrouve} | Étudiant #{IdEtudiant} | Statut: {Statut} | Preuve: {Preuve}";
        }

        public void Accepter()
        {
            Statut = StatutReclamation.ACCEPTEE;
        }

        public void Refuser(string motif)
        {
            MotifRefus = motif;
            Statut = StatutReclamation.REFUSEE;
        }

        public void Annuler()
        {
            Statut = StatutReclamation.ANNULEE;
        }

        public void Cloturer()
        {
            Statut = StatutReclamation.CLOTUREE;
        }
    }

    public class ControleurReclamation
    {
        private readonly List<Reclamation> _reclamations = new List<Reclamation>();
        private int _prochainId = 1;

        public IEnumerable<Reclamation> ParEtudiant(int matricule) =>
            _reclamations.Where(r => r.IdEtudiant == matricule);

        public bool VerifierDoublon(int idEtudiant, int idObjetTrouve)
        {
            return _reclamations.Exists(r =>
                r.IdEtudiant == idEtudiant &&
                r.IdObjetTrouve == idObjetTrouve &&
                r.Statut != StatutReclamation.ANNULEE &&
                r.Statut != StatutReclamation.REFUSEE);
        }

        public (bool Succes, string Message, Reclamation Reclamation) SoumettreReclamation(
            int idEtudiant, int idObjetTrouve, string preuve)
        {
            if (string.IsNullOrWhiteSpace(preuve))
                return (false, "Preuve obligatoire", null);
            if (_reclamations.Any(r => r.IdObjetTrouve == idObjetTrouve &&
                r.Statut is StatutReclamation.ACCEPTEE or StatutReclamation.CLOTUREE))
                return (false, "Objet indisponible", null);
            if (VerifierDoublon(idEtudiant, idObjetTrouve))
            {
                return (false, "Réclamation déjà soumise", null);
            }

            var rec = new Reclamation(_prochainId++, idEtudiant, idObjetTrouve, preuve);
            _reclamations.Add(rec);
            return (true, "Réclamation enregistrée (EN_ATTENTE)", rec);
        }

        public Reclamation ObtenirReclamation(int idReclamation)
        {
            return _reclamations.Find(r => r.IdReclamation == idReclamation);
        }

        public string EnregistrerVerification(int idReclamation, bool identiteConfirmee, string motifRefus = "")
        {
            var rec = ObtenirReclamation(idReclamation);
            if (rec == null)
            {
                return "Réclamation introuvable.";
            }

            if (rec.Statut != StatutReclamation.EN_ATTENTE)
                return "Réclamation déjà traitée";
            if (identiteConfirmee && _reclamations.Any(r => r.IdObjetTrouve == rec.IdObjetTrouve &&
                r.Statut is StatutReclamation.ACCEPTEE or StatutReclamation.CLOTUREE))
                return "Objet indisponible";
            if (identiteConfirmee)
            {
                rec.Accepter();
                return "Réclamation acceptée";
            }

            rec.Refuser(string.IsNullOrWhiteSpace(motifRefus) ? "Identité non confirmée" : motifRefus);
            return "Réclamation refusée";
        }
    }

    public class PageObjet
    {
        private readonly ControleurReclamation _controleur;

        public PageObjet(ControleurReclamation controleur)
        {
            _controleur = controleur;
        }

        public string Reclamer(int idEtudiant, int idObjetTrouve, string preuve)
        {
            var resultat = _controleur.SoumettreReclamation(idEtudiant, idObjetTrouve, preuve);
            return resultat.Message;
        }
    }
}
