using System;
using System.IO;
using Microsoft.Data.Sqlite;
using System.Security.Cryptography;
using System.Text;

namespace SAV_client
{
    /// <summary>
    /// Gère la connexion et la création de la base de données SQLite du module SAV.
    /// </summary>
    public static class DatabaseHelper
    {
        // La base de données sera créée dans le dossier de l'exécutable (bin/Debug/net8.0-windows/)
        private static readonly string DbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "sav.db");
        public static readonly string ConnectionString = $"Data Source={DbPath}";

        /// <summary>
        /// Crée le fichier sav.db et toutes les tables si elles n'existent pas encore.
        /// À appeler une seule fois, au démarrage de l'application (ex: dans Form1).
        /// </summary>
        /// /// <summary>Ouvre une connexion avec les clés étrangères activées.</summary>
        public static SqliteConnection OuvrirConnexion()
        {
            var connection = new SqliteConnection(ConnectionString);
            connection.Open();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "PRAGMA foreign_keys = ON;";
            cmd.ExecuteNonQuery();
            return connection;
        }

        /// <summary>Transforme un mot de passe en empreinte SHA-256.</summary>
        public static string Hasher(string motDePasse) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(motDePasse)));
        /// <summary>Insère des données de démonstration, une seule fois.</summary>
        public static void InsererDonneesDeTest()
        {
            using var connection = OuvrirConnexion();

            using var check = connection.CreateCommand();
            check.CommandText = "SELECT COUNT(*) FROM utilisateur";
            if ((long)check.ExecuteScalar()! > 0) return;   // déjà rempli

            using var tx = connection.BeginTransaction();
            using var cmd = connection.CreateCommand();
            cmd.Transaction = tx;
            cmd.Parameters.AddWithValue("@hash", Hasher("Test1234!"));
            cmd.CommandText = @"
        INSERT INTO utilisateur (nom, prenom, email, motDePasseHash, role) VALUES
            ('Admin',   'Alice',  'admin@sav.fr',   @hash, 'admin'),
            ('Martin',  'Paul',   'agent@sav.fr',   @hash, 'agent'),
            ('Durand',  'Sophie', 'sophie@mail.fr', @hash, 'client'),
            ('Bernard', 'Lucas',  'lucas@mail.fr',  @hash, 'client');

        INSERT INTO commande (dateCommande, montant, statut, idUtilisateur) VALUES
            ('2026-09-01 10:00:00',  89.90, 'Livrée', 3),
            ('2026-09-05 14:30:00', 149.00, 'Livrée', 4);

        INSERT INTO sav_motif (libelle, prioriteDefaut, delaiReponseH, categorieGenerique, boutique) VALUES
            ('Produit défectueux', 'P1', 24, 'Qualité',   'commun'),
            ('Colis non reçu',     'P1', 24, 'Livraison', 'commun'),
            ('Erreur de taille',   'P2', 48, 'Commande',  'EclatOr');

        INSERT INTO sav_ticket (reference, description, statut, priorite, dateCreation, idUtilisateur, idCommande, idMotif) VALUES
            ('SAV-2026-0001', 'Le fermoir du collier est cassé.', 'Ouvert', 'P1', '2026-09-20 10:30:00', 3, 1, 1),
            ('SAV-2026-0002', 'Bague trop petite, échange souhaité.', 'En cours', 'P2', '2026-09-22 16:00:00', 4, 2, 3);
    ";
            cmd.ExecuteNonQuery();
            tx.Commit();
        }
        public static void InitialiserBaseDeDonnees()
        {
            using var connection = new SqliteConnection(ConnectionString);
            connection.Open();

            using var pragmaCmd = connection.CreateCommand();
            pragmaCmd.CommandText = "PRAGMA foreign_keys = ON;";
            pragmaCmd.ExecuteNonQuery();

            using var createCmd = connection.CreateCommand();
            createCmd.CommandText = @"
                -- Table existante côté boutique (Lumoura / Éclat d'Or)
                CREATE TABLE IF NOT EXISTS utilisateur (
                    idUtilisateur   INTEGER PRIMARY KEY AUTOINCREMENT,
                    nom             TEXT NOT NULL,
                    prenom          TEXT NOT NULL,
                    email           TEXT NOT NULL UNIQUE,
                    motDePasseHash  TEXT NOT NULL,
                    role            TEXT NOT NULL CHECK (role IN ('client','agent','admin'))
                );

                CREATE TABLE IF NOT EXISTS commande (
                    idCommande      INTEGER PRIMARY KEY AUTOINCREMENT,
                    dateCommande    TEXT NOT NULL,
                    montant         REAL NOT NULL,
                    statut          TEXT NOT NULL,
                    idUtilisateur   INTEGER NOT NULL,
                    FOREIGN KEY (idUtilisateur) REFERENCES utilisateur(idUtilisateur)
                );

                CREATE TABLE IF NOT EXISTS produit (
                    idProduit   INTEGER PRIMARY KEY AUTOINCREMENT,
                    nom         TEXT NOT NULL,
                    gamme       TEXT
                );

                -- Les 6 tables spécifiques au module SAV
                CREATE TABLE IF NOT EXISTS sav_motif (
                    idMotif             INTEGER PRIMARY KEY AUTOINCREMENT,
                    libelle             TEXT NOT NULL,
                    prioriteDefaut      TEXT NOT NULL CHECK (prioriteDefaut IN ('P1','P2','P3')),
                    delaiReponseH       INTEGER NOT NULL,
                    actif               INTEGER NOT NULL DEFAULT 1,
                    categorieGenerique  TEXT,
                    boutique            TEXT NOT NULL CHECK (boutique IN ('Lumoura','EclatOr','commun'))
                );

                CREATE TABLE IF NOT EXISTS sav_ticket (
                    idTicket            INTEGER PRIMARY KEY AUTOINCREMENT,
                    reference           TEXT NOT NULL UNIQUE,
                    description         TEXT NOT NULL,
                    statut              TEXT NOT NULL DEFAULT 'Ouvert'
                                        CHECK (statut IN ('Ouvert','En cours','En attente client','Résolu','Clos')),
                    priorite            TEXT NOT NULL CHECK (priorite IN ('P1','P2','P3')),
                    dateCreation        TEXT NOT NULL,
                    dateCloture         TEXT,
                    sousGaranti         INTEGER NOT NULL DEFAULT 0,
                    datePremiereReponse TEXT,
                    idUtilisateur       INTEGER NOT NULL,
                    idCommande          INTEGER NOT NULL,
                    idMotif             INTEGER NOT NULL,
                    FOREIGN KEY (idUtilisateur) REFERENCES utilisateur(idUtilisateur),
                    FOREIGN KEY (idCommande)    REFERENCES commande(idCommande),
                    FOREIGN KEY (idMotif)       REFERENCES sav_motif(idMotif)
                );

                CREATE TABLE IF NOT EXISTS sav_historique_statut (
                    idHistorique    INTEGER PRIMARY KEY AUTOINCREMENT,
                    idTicket        INTEGER NOT NULL,
                    statutPrecedent TEXT,
                    statutNouveau   TEXT NOT NULL,
                    dateChangement  TEXT NOT NULL,
                    FOREIGN KEY (idTicket) REFERENCES sav_ticket(idTicket)
                );

                CREATE TABLE IF NOT EXISTS sav_decision (
                    idDecision          INTEGER PRIMARY KEY AUTOINCREMENT,
                    idTicket            INTEGER NOT NULL,
                    dateDecision        TEXT NOT NULL,
                    dateReceptionRetour TEXT,
                    statutRetour        TEXT,
                    typeDecision        TEXT NOT NULL
                                        CHECK (typeDecision IN ('Remboursement','Echange','Avoir','GesteCommercial','Refus')),
                    motivation          TEXT,
                    retourRequis        INTEGER NOT NULL DEFAULT 0,
                    dateLimite          TEXT,
                    FOREIGN KEY (idTicket) REFERENCES sav_ticket(idTicket)
                );

                CREATE TABLE IF NOT EXISTS sav_message (
                    idMessage       INTEGER PRIMARY KEY AUTOINCREMENT,
                    idTicket        INTEGER NOT NULL,
                    idUtilisateur   INTEGER NOT NULL,
                    contenu         TEXT NOT NULL,
                    roleAuteur      TEXT NOT NULL CHECK (roleAuteur IN ('client','agent')),
                    dateEnvoi       TEXT NOT NULL,
                    lu              INTEGER NOT NULL DEFAULT 0,
                    FOREIGN KEY (idTicket)      REFERENCES sav_ticket(idTicket),
                    FOREIGN KEY (idUtilisateur) REFERENCES utilisateur(idUtilisateur)
                );

                CREATE TABLE IF NOT EXISTS sav_piece_jointe (
                    idPiece         INTEGER PRIMARY KEY AUTOINCREMENT,
                    idTicket        INTEGER NOT NULL,
                    nomStockage     TEXT NOT NULL,
                    nomOriginal     TEXT NOT NULL,
                    typeMime        TEXT NOT NULL,
                    tailleOctets    INTEGER NOT NULL,
                    dateUpload      TEXT NOT NULL,
                    FOREIGN KEY (idTicket) REFERENCES sav_ticket(idTicket)
                );
            ";
            createCmd.ExecuteNonQuery();
            AppliquerMigrations(connection);
        }
        /// <summary>Ajoute les colonnes nécessaires si elles n'existent pas encore (sécurité + cahier des charges).</summary>
        private static void AppliquerMigrations(SqliteConnection connection)
        {
            AjouterColonneSiAbsente(connection, "utilisateur", "tentativesEchouees", "INTEGER NOT NULL DEFAULT 0");
            AjouterColonneSiAbsente(connection, "utilisateur", "verrouilleJusqua", "TEXT");
            AjouterColonneSiAbsente(connection, "sav_ticket", "idAgent", "INTEGER");
            AjouterColonneSiAbsente(connection, "produit", "gamme", "TEXT");
            AjouterColonneSiAbsente(connection, "sav_ticket", "dateResolution", "TEXT");   // <-- la nouvelle ligne
        }

        /// <summary>Ajoute une colonne à une table si elle n'existe pas déjà (SQLite ne supporte pas ADD COLUMN IF NOT EXISTS).</summary>
        private static void AjouterColonneSiAbsente(SqliteConnection connection, string table, string colonne, string definition)
        {
            using var check = connection.CreateCommand();
            check.CommandText = $"PRAGMA table_info({table});";
            using var r = check.ExecuteReader();

            bool existeDeja = false;
            while (r.Read())
            {
                if (string.Equals(r.GetString(1), colonne, StringComparison.OrdinalIgnoreCase))
                {
                    existeDeja = true;
                    break;
                }
            }
            r.Close();

            if (!existeDeja)
            {
                using var alter = connection.CreateCommand();
                alter.CommandText = $"ALTER TABLE {table} ADD COLUMN {colonne} {definition};";
                alter.ExecuteNonQuery();
            }
        }

    }
}