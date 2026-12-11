using System;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Data.Sqlite;

namespace SAV_client
{
    /// <summary>Styles partagés par les écrans premium (notes, fiche client, audit, sauvegardes).</summary>
    internal static class StylePremium
    {
        public static readonly Font Titre = new("Georgia", 16f, FontStyle.Bold);
        public static readonly Font SousTitre = new("Georgia", 11.5f, FontStyle.Bold);
        public static readonly Font Texte = new("Segoe UI", 10f);
        public static readonly Font Gras = new("Segoe UI", 10f, FontStyle.Bold);

        public static void PreparerFenetre(Form f, string titre, int largeur, int hauteur)
        {
            f.Text = titre;
            f.BackColor = Theme.FondSombre;
            f.ForeColor = Theme.TexteClair;
            f.Font = Texte;
            f.StartPosition = FormStartPosition.CenterParent;
            f.Size = new Size(largeur, hauteur);
            f.MinimumSize = new Size(Math.Min(largeur, 760), Math.Min(hauteur, 480));
            f.AutoScaleMode = AutoScaleMode.Dpi;
        }

        public static Label Libelle(string texte, Font police, Color couleur) => new()
        {
            Text = texte,
            Font = police,
            ForeColor = couleur,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 6)
        };

        public static DataGridView Grille()
        {
            var g = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Theme.SurfaceSombre,
                BorderStyle = BorderStyle.None,
                GridColor = Theme.BordureSombre,
                EnableHeadersVisualStyles = false,
                ColumnHeadersHeight = 36,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal
            };
            g.ColumnHeadersDefaultCellStyle.BackColor = Theme.CarteSombre;
            g.ColumnHeadersDefaultCellStyle.ForeColor = Theme.OrChampagne;
            g.ColumnHeadersDefaultCellStyle.Font = Gras;
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Theme.CarteSombre;
            g.DefaultCellStyle.BackColor = Theme.SurfaceSombre;
            g.DefaultCellStyle.ForeColor = Theme.TexteClair;
            g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(70, 60, 40);
            g.DefaultCellStyle.SelectionForeColor = Theme.TexteClair;
            g.DefaultCellStyle.Padding = new Padding(6, 0, 6, 0);
            g.RowTemplate.Height = 32;

            // Survol des lignes : légère mise en lumière dorée
            g.CellMouseEnter += (s, e) =>
            {
                if (e.RowIndex >= 0 && !g.Rows[e.RowIndex].Selected)
                    g.Rows[e.RowIndex].DefaultCellStyle.BackColor = Theme.CarteSombre;
            };
            g.CellMouseLeave += (s, e) =>
            {
                if (e.RowIndex >= 0) g.Rows[e.RowIndex].DefaultCellStyle.BackColor = Theme.SurfaceSombre;
            };
            return g;
        }

        public static BoutonOr Bouton(string texte, bool principal, int largeur = 190)
        {
            var b = new BoutonOr
            {
                Text = texte,
                Width = largeur,
                Height = 38,
                FlatStyle = FlatStyle.Flat,
                BackColor = principal ? Theme.OrChampagne : Theme.SurfaceSombre,
                ForeColor = principal ? Theme.FondSombre : Theme.OrChampagne,
                Font = Gras,
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 0, 10, 0)
            };
            b.FlatAppearance.BorderSize = principal ? 0 : 1;
            b.FlatAppearance.BorderColor = Theme.OrChampagne;
            return b;
        }

        public static DataTable Requete(string sql, params (string nom, object valeur)[] parametres)
        {
            using var cn = DatabaseHelper.OuvrirConnexion();
            using var cmd = cn.CreateCommand();
            cmd.CommandText = sql;
            foreach (var (nom, valeur) in parametres) cmd.Parameters.AddWithValue(nom, valeur);
            using var r = cmd.ExecuteReader();
            var dt = new DataTable();
            dt.Load(r);
            return dt;
        }

        public static object? Scalaire(string sql, params (string nom, object valeur)[] parametres)
        {
            using var cn = DatabaseHelper.OuvrirConnexion();
            using var cmd = cn.CreateCommand();
            cmd.CommandText = sql;
            foreach (var (nom, valeur) in parametres) cmd.Parameters.AddWithValue(nom, valeur);
            return cmd.ExecuteScalar();
        }
    }

    // =====================================================================
    // 1. NOTES INTERNES : visibles uniquement par les agents et l'administrateur
    // =====================================================================
    public class FormNotesInternes : Form
    {
        private readonly long _idTicket;
        private readonly DataGridView _grille = StylePremium.Grille();
        private readonly TextBox _saisie = new();

        public FormNotesInternes(long idTicket, string reference)
        {
            _idTicket = idTicket;
            StylePremium.PreparerFenetre(this, $"Notes internes · {reference}", 820, 560);

            var haut = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 74, Padding = new Padding(24, 18, 24, 0), FlowDirection = FlowDirection.TopDown };
            haut.Controls.Add(StylePremium.Libelle("Notes internes", StylePremium.Titre, Theme.OrChampagne));
            haut.Controls.Add(StylePremium.Libelle("Ces notes ne sont jamais visibles par le client.", StylePremium.Texte, Theme.GrisChaud));

            var bas = new Panel { Dock = DockStyle.Bottom, Height = 130, Padding = new Padding(24, 10, 24, 18), BackColor = Theme.SurfaceSombre };
            _saisie.Multiline = true;
            _saisie.Dock = DockStyle.Fill;
            _saisie.BackColor = Theme.CarteSombre;
            _saisie.ForeColor = Theme.TexteClair;
            _saisie.BorderStyle = BorderStyle.FixedSingle;
            _saisie.PlaceholderText = "Écrire une note interne (ex. : client déjà indemnisé le mois dernier)…";
            var actions = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 210, Padding = new Padding(12, 0, 0, 0) };
            var btnAjouter = StylePremium.Bouton("Ajouter la note", true);
            btnAjouter.Click += (s, e) => Ajouter();
            actions.Controls.Add(btnAjouter);
            bas.Controls.Add(_saisie);
            bas.Controls.Add(actions);

            var centre = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 6, 24, 12) };
            centre.Controls.Add(_grille);

            Controls.Add(centre);
            Controls.Add(bas);
            Controls.Add(haut);
            Load += (s, e) => Charger();
        }

        private void Charger()
        {
            _grille.DataSource = StylePremium.Requete(@"
                SELECT n.dateCreation AS 'Date', u.prenom || ' ' || u.nom AS 'Auteur', n.contenu AS 'Note'
                FROM sav_note_interne n
                JOIN utilisateur u ON u.idUtilisateur = n.idUtilisateur
                WHERE n.idTicket = @id
                ORDER BY n.dateCreation DESC, n.idNote DESC", ("@id", _idTicket));
            if (_grille.Columns.Count == 3)
            {
                _grille.Columns[0].FillWeight = 28;
                _grille.Columns[1].FillWeight = 24;
                _grille.Columns[2].FillWeight = 100;
            }
        }

        private void Ajouter()
        {
            string texte = _saisie.Text.Trim();
            if (texte.Length == 0) return;
            if (texte.Length > 2000)
            {
                MessageBox.Show("La note ne peut pas dépasser 2 000 caractères.", "Note interne", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                using var cn = DatabaseHelper.OuvrirConnexion();
                using var cmd = cn.CreateCommand();
                cmd.CommandText = @"INSERT INTO sav_note_interne (idTicket, idUtilisateur, contenu, dateCreation)
                                    VALUES (@t, @u, @c, @d)";
                cmd.Parameters.AddWithValue("@t", _idTicket);
                cmd.Parameters.AddWithValue("@u", Session.Courant!.IdUtilisateur);
                cmd.Parameters.AddWithValue("@c", texte);
                cmd.Parameters.AddWithValue("@d", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                cmd.ExecuteNonQuery();
                PremiumServices.Journaliser("Note interne ajoutée", $"Ticket {_idTicket}", Session.Courant?.IdUtilisateur);
                _saisie.Clear();
                Charger();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Impossible d'enregistrer la note : " + ex.Message, "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    // =====================================================================
    // 2. FICHE CLIENT 360° : identité, indicateurs, commandes, tickets, décisions
    // =====================================================================
    public class FormFicheClient : Form
    {
        public FormFicheClient(long idTicket)
        {
            StylePremium.PreparerFenetre(this, "Fiche client 360°", 1060, 720);

            object? idObj = StylePremium.Scalaire("SELECT idUtilisateur FROM sav_ticket WHERE idTicket = @id", ("@id", idTicket));
            if (idObj is null) { Load += (s, e) => Close(); return; }
            long idClient = Convert.ToInt64(idObj);

            var identite = StylePremium.Requete("SELECT prenom, nom, email FROM utilisateur WHERE idUtilisateur = @c", ("@c", idClient));
            string nom = identite.Rows.Count > 0 ? $"{identite.Rows[0]["prenom"]} {identite.Rows[0]["nom"]}" : "Client";
            string email = identite.Rows.Count > 0 ? identite.Rows[0]["email"].ToString() ?? "" : "";
            Text = $"Fiche client 360° · {nom}";

            long nbTickets = Convert.ToInt64(StylePremium.Scalaire("SELECT COUNT(*) FROM sav_ticket WHERE idUtilisateur = @c", ("@c", idClient)) ?? 0);
            long nbOuverts = Convert.ToInt64(StylePremium.Scalaire("SELECT COUNT(*) FROM sav_ticket WHERE idUtilisateur = @c AND statut NOT IN ('Résolu','Clos')", ("@c", idClient)) ?? 0);
            long nbCommandes = Convert.ToInt64(StylePremium.Scalaire("SELECT COUNT(*) FROM commande WHERE idUtilisateur = @c", ("@c", idClient)) ?? 0);
            double total = Convert.ToDouble(StylePremium.Scalaire("SELECT COALESCE(SUM(montant),0) FROM commande WHERE idUtilisateur = @c", ("@c", idClient)) ?? 0);
            long nbGestes = Convert.ToInt64(StylePremium.Scalaire(@"SELECT COUNT(*) FROM sav_decision d JOIN sav_ticket t ON t.idTicket = d.idTicket
                                                                    WHERE t.idUtilisateur = @c AND d.typeDecision <> 'Refus'", ("@c", idClient)) ?? 0);

            // En-tête : identité
            var entete = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 84, Padding = new Padding(24, 16, 24, 0), FlowDirection = FlowDirection.TopDown };
            entete.Controls.Add(StylePremium.Libelle(nom, StylePremium.Titre, Theme.OrChampagne));
            entete.Controls.Add(StylePremium.Libelle(email, StylePremium.Texte, Theme.GrisChaud));

            // Cartes d'indicateurs
            var kpis = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 104, Padding = new Padding(24, 6, 24, 6) };
            kpis.Controls.Add(Carte("Tickets SAV", nbTickets.ToString()));
            kpis.Controls.Add(Carte("Tickets ouverts", nbOuverts.ToString()));
            kpis.Controls.Add(Carte("Commandes", nbCommandes.ToString()));
            kpis.Controls.Add(Carte("Montant commandé", total.ToString("N2") + " €"));
            kpis.Controls.Add(Carte("Gestes accordés", nbGestes.ToString()));

            // Onglets
            var onglets = new TabControl { Dock = DockStyle.Fill, Font = StylePremium.Gras, Padding = new Point(16, 6) };
            onglets.TabPages.Add(Onglet("Tickets", StylePremium.Requete(@"
                SELECT t.reference AS 'Référence', m.libelle AS 'Motif', t.priorite AS 'Priorité',
                       t.statut AS 'Statut', t.dateCreation AS 'Créé le'
                FROM sav_ticket t JOIN sav_motif m ON m.idMotif = t.idMotif
                WHERE t.idUtilisateur = @c ORDER BY t.dateCreation DESC", ("@c", idClient))));
            onglets.TabPages.Add(Onglet("Commandes", StylePremium.Requete(@"
                SELECT idCommande AS 'N° commande', dateCommande AS 'Date', printf('%.2f €', montant) AS 'Montant', statut AS 'Statut'
                FROM commande WHERE idUtilisateur = @c ORDER BY dateCommande DESC", ("@c", idClient))));
            onglets.TabPages.Add(Onglet("Décisions", StylePremium.Requete(@"
                SELECT t.reference AS 'Ticket', d.typeDecision AS 'Décision', d.dateDecision AS 'Date',
                       COALESCE(d.motivation, '') AS 'Motivation'
                FROM sav_decision d JOIN sav_ticket t ON t.idTicket = d.idTicket
                WHERE t.idUtilisateur = @c ORDER BY d.dateDecision DESC", ("@c", idClient))));

            var centre = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 8, 24, 20) };
            centre.Controls.Add(onglets);

            Controls.Add(centre);
            Controls.Add(kpis);
            Controls.Add(entete);
        }

        private static Control Carte(string titre, string valeur)
        {
            var carte = new Panel { Width = 186, Height = 84, BackColor = Theme.CarteSombre, Margin = new Padding(0, 0, 12, 0), Cursor = Cursors.Default };
            var lTitre = new Label { Text = titre.ToUpperInvariant(), Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), ForeColor = Theme.GrisChaud, Location = new Point(14, 12), AutoSize = true };
            var lValeur = new Label { Text = valeur, Font = new Font("Georgia", 18f, FontStyle.Bold), ForeColor = Theme.TexteClair, Location = new Point(14, 36), AutoSize = true };
            carte.Controls.Add(lTitre);
            carte.Controls.Add(lValeur);

            // Bordure dorée au survol
            bool survol = false;
            carte.Paint += (s, e) =>
            {
                using var stylo = new Pen(survol ? Theme.OrChampagne : Theme.BordureSombre, survol ? 2 : 1);
                e.Graphics.DrawRectangle(stylo, 0, 0, carte.Width - 1, carte.Height - 1);
            };
            void Entrer(object? s, EventArgs e) { survol = true; carte.Invalidate(); }
            void Sortir(object? s, EventArgs e)
            {
                if (carte.ClientRectangle.Contains(carte.PointToClient(Cursor.Position))) return;
                survol = false; carte.Invalidate();
            }
            foreach (Control c in new Control[] { carte, lTitre, lValeur }) { c.MouseEnter += Entrer; c.MouseLeave += Sortir; }
            return carte;
        }

        private static TabPage Onglet(string titre, DataTable donnees)
        {
            var page = new TabPage(titre) { BackColor = Theme.SurfaceSombre, Padding = new Padding(8) };
            var grille = StylePremium.Grille();
            grille.DataSource = donnees;
            page.Controls.Add(grille);
            return page;
        }
    }

    // =====================================================================
    // 3. JOURNAL D'AUDIT : qui a fait quoi et quand (administrateur)
    // =====================================================================
    public class FormJournalAudit : Form
    {
        private readonly DataGridView _grille = StylePremium.Grille();
        private readonly TextBox _recherche = new();

        public FormJournalAudit()
        {
            StylePremium.PreparerFenetre(this, "Journal d'audit", 1000, 640);

            var haut = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 64, Padding = new Padding(24, 16, 24, 0) };
            _recherche.Width = 340;
            _recherche.BackColor = Theme.CarteSombre;
            _recherche.ForeColor = Theme.TexteClair;
            _recherche.BorderStyle = BorderStyle.FixedSingle;
            _recherche.PlaceholderText = "Rechercher une action, un utilisateur, un ticket…";
            _recherche.Margin = new Padding(0, 6, 12, 0);
            _recherche.TextChanged += (s, e) => Charger();
            var btnActualiser = StylePremium.Bouton("Actualiser", false, 140);
            btnActualiser.Click += (s, e) => Charger();
            var btnLogs = StylePremium.Bouton("Ouvrir le dossier des logs", false, 230);
            btnLogs.Click += (s, e) =>
            {
                Directory.CreateDirectory(PremiumServices.DossierLogs);
                Process.Start(new ProcessStartInfo("explorer.exe", PremiumServices.DossierLogs) { UseShellExecute = true });
            };
            haut.Controls.Add(_recherche);
            haut.Controls.Add(btnActualiser);
            haut.Controls.Add(btnLogs);

            var centre = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 8, 24, 20) };
            centre.Controls.Add(_grille);
            Controls.Add(centre);
            Controls.Add(haut);
            Load += (s, e) => Charger();
        }

        private void Charger()
        {
            string filtre = "%" + _recherche.Text.Trim() + "%";
            _grille.DataSource = StylePremium.Requete(@"
                SELECT a.dateAction AS 'Date',
                       COALESCE(u.prenom || ' ' || u.nom, 'Système') AS 'Utilisateur',
                       COALESCE(u.role, '') AS 'Rôle',
                       a.action AS 'Action',
                       COALESCE(a.details, '') AS 'Détails'
                FROM sav_audit a
                LEFT JOIN utilisateur u ON u.idUtilisateur = a.idUtilisateur
                WHERE a.action LIKE @f OR COALESCE(a.details,'') LIKE @f
                   OR COALESCE(u.nom,'') LIKE @f OR COALESCE(u.prenom,'') LIKE @f
                ORDER BY a.idAudit DESC
                LIMIT 500", ("@f", filtre));
        }
    }

    // =====================================================================
    // 4. SAUVEGARDE ET RESTAURATION DE LA BASE (administrateur)
    // =====================================================================
    public class FormSauvegardes : Form
    {
        private readonly DataGridView _grille = StylePremium.Grille();

        public FormSauvegardes()
        {
            StylePremium.PreparerFenetre(this, "Sauvegardes", 900, 600);

            var haut = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 118, Padding = new Padding(24, 16, 24, 0) };
            var info = StylePremium.Libelle("Une sauvegarde automatique est créée à chaque démarrage (10 dernières conservées).",
                                            StylePremium.Texte, Theme.GrisChaud);
            info.Width = 820;
            info.AutoSize = false;
            info.Height = 26;
            haut.Controls.Add(info);
            haut.SetFlowBreak(info, true);

            var btnSauver = StylePremium.Bouton("Sauvegarder maintenant", true, 220);
            btnSauver.Click += (s, e) => Sauvegarder();
            var btnRestaurer = StylePremium.Bouton("Restaurer la sélection", false, 220);
            btnRestaurer.Click += (s, e) => Restaurer();
            var btnDossier = StylePremium.Bouton("Ouvrir le dossier", false, 170);
            btnDossier.Click += (s, e) =>
            {
                Directory.CreateDirectory(PremiumServices.DossierSauvegardes);
                Process.Start(new ProcessStartInfo("explorer.exe", PremiumServices.DossierSauvegardes) { UseShellExecute = true });
            };
            haut.Controls.Add(btnSauver);
            haut.Controls.Add(btnRestaurer);
            haut.Controls.Add(btnDossier);

            var centre = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 8, 24, 20) };
            centre.Controls.Add(_grille);
            Controls.Add(centre);
            Controls.Add(haut);
            Load += (s, e) => Charger();
        }

        private void Charger()
        {
            var dt = new DataTable();
            dt.Columns.Add("Fichier");
            dt.Columns.Add("Date");
            dt.Columns.Add("Taille");
            if (Directory.Exists(PremiumServices.DossierSauvegardes))
            {
                foreach (var f in new DirectoryInfo(PremiumServices.DossierSauvegardes).GetFiles("sav_*.db")
                                                                                     .OrderByDescending(x => x.LastWriteTime))
                    dt.Rows.Add(f.Name, f.LastWriteTime.ToString("dd/MM/yyyy HH:mm:ss"), $"{f.Length / 1024.0:N0} Ko");
            }
            _grille.DataSource = dt;
        }

        private void Sauvegarder()
        {
            string? chemin = PremiumServices.SauvegarderMaintenant();
            if (chemin is null)
            {
                MessageBox.Show("La sauvegarde a échoué.", "Sauvegarde", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            PremiumServices.Journaliser("Sauvegarde manuelle", Path.GetFileName(chemin), Session.Courant?.IdUtilisateur);
            Charger();
            MessageBox.Show("Sauvegarde créée :\n" + Path.GetFileName(chemin), "Sauvegarde", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void Restaurer()
        {
            if (_grille.CurrentRow?.Cells["Fichier"].Value is not string fichier) return;
            if (MessageBox.Show($"Restaurer la sauvegarde « {fichier} » ?\n\nLa base actuelle sera d'abord sauvegardée, puis l'application redémarrera.",
                                "Restauration", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            string source = Path.Combine(PremiumServices.DossierSauvegardes, fichier);
            if (PremiumServices.SauvegarderMaintenant("avant_restauration") is null)
            {
                MessageBox.Show("Sauvegarde de sécurité impossible : restauration annulée.", "Restauration", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            try
            {
                SqliteConnection.ClearAllPools();
                File.Copy(source, DatabaseHelper.CheminBase, overwrite: true);
                Application.Restart();
                Environment.Exit(0);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Restauration impossible : " + ex.Message, "Restauration", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}