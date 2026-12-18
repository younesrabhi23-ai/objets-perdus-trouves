"""Contrôles OTP-40 sur une base éphémère, sans dépendance externe."""
from pathlib import Path
import sqlite3

db = sqlite3.connect(":memory:")
db.executescript(Path(__file__).with_name("schema.sql").read_text(encoding="utf-8-sig"))
db.execute("INSERT INTO utilisateur VALUES (1,'test@example.invalid','ETUDIANT')")
for ident, nature in enumerate(["PERDU", "TROUVE"], 1):
    db.execute("""INSERT INTO objet(id,type,declarant,titre,description,categorie,date_evenement,lieu)
                  VALUES(?,?,1,'Sac','Sac bleu',1,'2026-10-09','Hall')""", (ident, nature))
db.execute("INSERT INTO correspondance(perdu,trouve,score) VALUES(1,2,90)")
demande = "INSERT INTO reclamation(etudiant,trouve,preuve) VALUES(1,2,'Poche')"
db.execute(demande)
for requete in [
    demande,
    "INSERT INTO correspondance(perdu,trouve,score) VALUES(2,1,80)",
    "UPDATE correspondance SET score=101",
    "UPDATE objet SET statut='INVALIDE'",
    "UPDATE objet SET categorie=999",
    "UPDATE reclamation SET statut='REFUSEE'",
    "UPDATE objet SET titre=' '",
]:
    try:
        db.execute(requete)
    except sqlite3.IntegrityError:
        print("OK — rejet attendu", requete)
    else:
        raise AssertionError(requete)
db.close()
