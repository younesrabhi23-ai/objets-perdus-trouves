-- OTP-40. Exécuter dans une base SQLite vide. Activer les clés étrangères à chaque connexion.
PRAGMA foreign_keys = ON;
BEGIN;
CREATE TABLE categorie (
    id INTEGER PRIMARY KEY,
    nom TEXT NOT NULL UNIQUE CHECK(length(trim(nom)) > 0)
);
INSERT INTO categorie(nom) VALUES ('Sacs'), ('Clés'), ('Électronique'), ('Vêtements'), ('Documents'), ('Autre');

CREATE TABLE utilisateur (
    id INTEGER PRIMARY KEY,
    courriel TEXT NOT NULL COLLATE NOCASE UNIQUE,
    role TEXT NOT NULL CHECK(role IN ('ETUDIANT','AGENT','ADMIN'))
);

CREATE TABLE objet (
    id INTEGER PRIMARY KEY,
    type TEXT NOT NULL CHECK(type IN ('PERDU','TROUVE')),
    declarant INTEGER NOT NULL REFERENCES utilisateur(id),
    titre TEXT NOT NULL CHECK(length(trim(titre)) > 0),
    description TEXT NOT NULL CHECK(length(trim(description)) > 0),
    categorie INTEGER NOT NULL REFERENCES categorie(id),
    date_evenement TEXT NOT NULL CHECK(date(date_evenement) IS NOT NULL AND date(date_evenement) = date_evenement),
    lieu TEXT NOT NULL CHECK(length(trim(lieu)) > 0),
    statut TEXT NOT NULL DEFAULT 'DECLARE' CHECK(statut IN ('DECLARE','RECLAM','RESTITUE','ARCHIVE')),
    UNIQUE(id,type)
);
CREATE INDEX idx_objets_actifs ON objet(categorie,type,statut);
CREATE TABLE photo (
    objet INTEGER NOT NULL REFERENCES objet(id),
    position INTEGER NOT NULL CHECK(position BETWEEN 1 AND 3),
    chemin TEXT NOT NULL,
    PRIMARY KEY(objet,position)
);

-- Les références composées empêchent d'inverser un objet perdu et un objet trouvé.
CREATE TABLE correspondance (
    perdu INTEGER NOT NULL,
    trouve INTEGER NOT NULL,
    type_perdu TEXT NOT NULL DEFAULT 'PERDU' CHECK(type_perdu='PERDU'),
    type_trouve TEXT NOT NULL DEFAULT 'TROUVE' CHECK(type_trouve='TROUVE'),
    score INTEGER NOT NULL CHECK(score BETWEEN 0 AND 100),
    detection TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
    notifiee INTEGER NOT NULL DEFAULT 0 CHECK(notifiee IN (0,1)),
    PRIMARY KEY(perdu,trouve),
    FOREIGN KEY(perdu,type_perdu) REFERENCES objet(id,type),
    FOREIGN KEY(trouve,type_trouve) REFERENCES objet(id,type)
);

CREATE TABLE reclamation (
    id INTEGER PRIMARY KEY,
    etudiant INTEGER NOT NULL REFERENCES utilisateur(id),
    trouve INTEGER NOT NULL,
    type_trouve TEXT NOT NULL DEFAULT 'TROUVE' CHECK(type_trouve='TROUVE'),
    preuve TEXT NOT NULL CHECK(length(trim(preuve)) > 0),
    creation TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
    statut TEXT NOT NULL DEFAULT 'EN_ATTENTE'
        CHECK(statut IN ('EN_ATTENTE','ACCEPTEE','REFUSEE','ANNULEE','CLOTUREE')),
    motif TEXT,
    CHECK(statut <> 'REFUSEE' OR length(trim(coalesce(motif,''))) > 0),
    FOREIGN KEY(trouve,type_trouve) REFERENCES objet(id,type)
);
CREATE UNIQUE INDEX idx_demande_active ON reclamation(etudiant,trouve)
    WHERE statut NOT IN ('ANNULEE','REFUSEE');
CREATE UNIQUE INDEX idx_demande_retenue ON reclamation(trouve)
    WHERE statut IN ('ACCEPTEE','CLOTUREE');

-- La remise conserve sa date et l'agent, sans enregistrer le numéro de pièce.
CREATE TABLE recuperation (
    reclamation INTEGER PRIMARY KEY REFERENCES reclamation(id),
    agent INTEGER NOT NULL REFERENCES utilisateur(id),
    remise TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
);
COMMIT;
