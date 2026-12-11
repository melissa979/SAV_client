using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Data.Sqlite;

namespace SAV_client
{
    /// <summary>
    /// Notes internes d'un ticket : visibles uniquement par l'équipe SAV (agents / admin),
    /// jamais par le client. Stockées dans la table sav_note_interne (créée automatiquement).
    /// </summary>
    public class FormNotesInternes : Form
    {
        private static readonly Color CFond = Color.FromArgb(15, 13, 11);
        private static readonly Color CPanneau = Color.FromArgb(26, 23, 20);
        private static readonly Color CCarte = Color.FromArgb(34, 30, 26);
        private static readonly Color COr = Color.FromArgb(201, 169, 110);
        private static readonly Color CTexte = Color.FromArgb(245, 239, 230);
        private static readonly Color CTexteSec = Color.FromArgb(167, 159, 148);
        private static readonly Font FTitre = new("Georgia", 18f, FontStyle.Bold);
        private static readonly Font FGras = new("Segoe UI", 10f, FontStyle.Bold);
        private static readonly Font FNormal = new("Segoe UI", 10f);

        private readonly long _idTicket;
        private string _reference;

        private readonly Label lblTitre = new();
        private readonly Label lblSousTitre = new();
        private readonly RichTextBox fil = new();
        private readonly TextBox txtNote = new();
        private readonly BoutonOr btnAjouter = new();
        private readonly BoutonOr btnFermer = new();

        public FormNotesInternes(long idTicket) : this(idTicket, "") { }

        public FormNotesInternes(long idTicket, string reference)
        {
            _idTicket = idTicket;
            _reference = reference ?? "";
            ConstruireInterface();
            Load += (s, e) => Charger();
        }

        /// <summary>Crée la table des notes si elle n'existe pas encore.</summary>
        public static void CreerTableSiAbsente(SqliteConnection cn)
        {
            using var cmd = cn.CreateCommand();
            cmd.CommandText = @"
                CREATE TABLE IF NOT EXISTS sav_note_interne (
                    idNote          INTEGER PRIMARY KEY AUTOINCREMENT,
                    idTicket        INTEGER NOT NULL,
                    idUtilisateur   INTEGER,
                    contenu         TEXT NOT NULL,
                    dateCreation    TEXT NOT NULL,
                    FOREIGN KEY (idTicket)      REFERENCES sav_ticket(idTicket),
                    FOREIGN KEY (idUtilisateur) REFERENCES utilisateur(idUtilisateur)
                );";
            cmd.ExecuteNonQuery();
        }

        // =====================================================================
        //  INTERFACE
        // =====================================================================
        private void ConstruireInterface()
        {
            Text = "Notes internes";
            BarreSombre.Appliquer(this);
            BackColor = CFond;
            ForeColor = CTexte;
            Font = FNormal;
            ClientSize = new Size(720, 620);
            MinimumSize = new Size(520, 420);
            StartPosition = FormStartPosition.CenterParent;
            Padding = new Padding(24);

            // en-tête
            var entete = new Panel { Dock = DockStyle.Top, Height = 78, BackColor = CFond };
            lblTitre.Dock = DockStyle.Top;
            lblTitre.Height = 40;
            lblTitre.Font = FTitre;
            lblTitre.ForeColor = COr;
            lblTitre.Text = "Notes internes";
            lblSousTitre.Dock = DockStyle.Fill;
            lblSousTitre.ForeColor = CTexteSec;
            lblSousTitre.Text = "Visibles uniquement par l'équipe SAV. Le client ne les voit jamais.";
            entete.Controls.Add(lblSousTitre);
            entete.Controls.Add(lblTitre);

            // liste des notes
            var cadre = new Panel { Dock = DockStyle.Fill, BackColor = CCarte, Padding = new Padding(16) };
            fil.Dock = DockStyle.Fill;
            fil.ReadOnly = true;
            fil.BorderStyle = BorderStyle.None;
            fil.BackColor = CCarte;
            fil.ForeColor = CTexte;
            fil.Font = FNormal;
            cadre.Controls.Add(fil);

            // saisie
            var zoneSaisie = new Panel { Dock = DockStyle.Bottom, Height = 170, BackColor = CFond, Padding = new Padding(0, 14, 0, 0) };
            txtNote.Multiline = true;
            txtNote.ScrollBars = ScrollBars.Vertical;
            txtNote.Dock = DockStyle.Fill;
            txtNote.Font = FNormal;
            txtNote.BackColor = CCarte;
            txtNote.ForeColor = CTexte;
            txtNote.BorderStyle = BorderStyle.FixedSingle;
            txtNote.PlaceholderText = "Ajouter une note interne… (Ctrl + Entrée pour enregistrer)";
            txtNote.KeyDown += (s, e) =>
            {
                if (e.Control && e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Ajouter(); }
            };

            var barreBoutons = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 52,
                FlowDirection = FlowDirection.RightToLeft,
                BackColor = CFond,
                Padding = new Padding(0, 8, 0, 0)
            };
            Styler(btnAjouter, "Ajouter la note", true);
            btnAjouter.Click += (s, e) => Ajouter();
            Styler(btnFermer, "Fermer", false);
            btnFermer.Click += (s, e) => Close();
            barreBoutons.Controls.Add(btnAjouter);
            barreBoutons.Controls.Add(btnFermer);

            zoneSaisie.Controls.Add(txtNote);
            zoneSaisie.Controls.Add(barreBoutons);

            Controls.Add(cadre);
            Controls.Add(zoneSaisie);
            Controls.Add(entete);

            // un client ne doit jamais pouvoir écrire de note interne
            if (Session.Courant?.Role == "client")
            {
                txtNote.Enabled = false;
                btnAjouter.Enabled = false;
            }
        }

        private static void Styler(BoutonOr b, string texte, bool principal)
        {
            b.Text = texte;
            b.Width = principal ? 170 : 110;
            b.Height = 38;
            b.Font = FGras;
            b.Cursor = Cursors.Hand;
            b.Margin = new Padding(10, 0, 0, 0);
            b.BackColor = principal ? COr : CPanneau;
            b.ForeColor = principal ? CFond : COr;
            b.FlatAppearance.BorderSize = principal ? 0 : 1;
            b.FlatAppearance.BorderColor = COr;
        }

        // =====================================================================
        //  DONNÉES
        // =====================================================================
        private void Charger()
        {
            try
            {
                using var cn = DatabaseHelper.OuvrirConnexion();
                CreerTableSiAbsente(cn);

                if (string.IsNullOrEmpty(_reference))
                {
                    using var cRef = cn.CreateCommand();
                    cRef.CommandText = "SELECT reference FROM sav_ticket WHERE idTicket = @id";
                    cRef.Parameters.AddWithValue("@id", _idTicket);
                    _reference = cRef.ExecuteScalar() as string ?? $"#{_idTicket}";
                }
                lblTitre.Text = $"Notes internes · {_reference}";
                Text = $"Notes internes · {_reference}";

                using var cmd = cn.CreateCommand();
                cmd.CommandText = @"
                    SELECT n.contenu, n.dateCreation,
                           COALESCE(u.prenom || ' ' || u.nom, 'Utilisateur inconnu')
                    FROM sav_note_interne n
                    LEFT JOIN utilisateur u ON u.idUtilisateur = n.idUtilisateur
                    WHERE n.idTicket = @id
                    ORDER BY n.dateCreation, n.idNote";
                cmd.Parameters.AddWithValue("@id", _idTicket);
                using var r = cmd.ExecuteReader();

                fil.Clear();
                int nb = 0;
                while (r.Read())
                {
                    AjouterBloc(r.GetString(2), r.GetString(1), r.GetString(0));
                    nb++;
                }
                if (nb == 0)
                {
                    fil.SelectionColor = CTexteSec;
                    fil.SelectionFont = FNormal;
                    fil.AppendText("Aucune note interne pour ce ticket.");
                }
                fil.SelectionStart = fil.TextLength;
                fil.ScrollToCaret();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Impossible de charger les notes :\n" + ex.Message,
                    "Notes internes", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void AjouterBloc(string auteur, string date, string contenu)
        {
            fil.SelectionStart = fil.TextLength;
            fil.SelectionColor = COr;
            fil.SelectionFont = FGras;
            fil.AppendText(auteur);
            fil.SelectionColor = CTexteSec;
            fil.SelectionFont = FNormal;
            fil.AppendText("   " + FormaterDate(date) + Environment.NewLine);
            fil.SelectionColor = CTexte;
            fil.SelectionFont = FNormal;
            fil.AppendText(contenu + Environment.NewLine + Environment.NewLine);
        }

        private static string FormaterDate(string iso) =>
            DateTime.TryParse(iso, out var d) ? d.ToString("dd/MM/yyyy 'à' HH:mm") : iso;

        private void Ajouter()
        {
            string texte = txtNote.Text.Trim();
            if (texte.Length == 0) { txtNote.Focus(); return; }

            try
            {
                using var cn = DatabaseHelper.OuvrirConnexion();
                CreerTableSiAbsente(cn);
                using var cmd = cn.CreateCommand();
                cmd.CommandText = @"INSERT INTO sav_note_interne (idTicket, idUtilisateur, contenu, dateCreation)
                                    VALUES (@t, @u, @c, @d)";
                cmd.Parameters.AddWithValue("@t", _idTicket);
                cmd.Parameters.AddWithValue("@u", (object?)Session.Courant?.IdUtilisateur ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@c", texte);
                cmd.Parameters.AddWithValue("@d", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                cmd.ExecuteNonQuery();

                txtNote.Clear();
                Charger();
                txtNote.Focus();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Impossible d'enregistrer la note :\n" + ex.Message,
                    "Notes internes", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    /// <summary>
    /// Fiche client : identité, indicateurs, historique des commandes et des tickets SAV.
    /// Utilisation :
    ///   new FormFicheClient(idTicket)              -> client du ticket
    ///   new FormFicheClient(idClient, true)        -> client par son idUtilisateur
    ///   new FormFicheClient("sophie@mail.fr")      -> client par e-mail ou "Prénom Nom"
    /// </summary>
    public class FormFicheClient : Form
    {
        private static readonly Color CFond = Color.FromArgb(15, 13, 11);
        private static readonly Color CPanneau = Color.FromArgb(26, 23, 20);
        private static readonly Color CCarte = Color.FromArgb(34, 30, 26);
        private static readonly Color CBordure = Color.FromArgb(58, 51, 43);
        private static readonly Color COr = Color.FromArgb(201, 169, 110);
        private static readonly Color CTexte = Color.FromArgb(245, 239, 230);
        private static readonly Color CTexteSec = Color.FromArgb(167, 159, 148);
        private static readonly Font FTitre = new("Georgia", 22f, FontStyle.Bold);
        private static readonly Font FGras = new("Segoe UI", 10f, FontStyle.Bold);
        private static readonly Font FNormal = new("Segoe UI", 10f);
        private static readonly Font FSection = new("Segoe UI", 8.5f, FontStyle.Bold);
        private static readonly Font FChiffre = new("Georgia", 18f, FontStyle.Bold);

        private readonly long? _idTicket;
        private readonly string? _recherche;
        private long _idClient;

        private readonly Label lblNom = new();
        private readonly Label lblMeta = new();
        private readonly Label lblNbTickets = new();
        private readonly Label lblNbOuverts = new();
        private readonly Label lblCommandes = new();
        private readonly DataGridView grilleTickets = CreerGrille();
        private readonly DataGridView grilleCommandes = CreerGrille();

        /// <param name="id">Par défaut un idTicket ; un idUtilisateur si <paramref name="idEstClient"/> vaut true.</param>
        public FormFicheClient(long id, bool idEstClient = false)
        {
            if (idEstClient) _idClient = id; else _idTicket = id;
            ConstruireInterface();
            Load += (s, e) => Charger();
        }

        /// <param name="emailOuNom">E-mail du client ou "Prénom Nom".</param>
        public FormFicheClient(string emailOuNom)
        {
            _recherche = emailOuNom?.Trim() ?? "";
            ConstruireInterface();
            Load += (s, e) => Charger();
        }

        // =====================================================================
        //  INTERFACE
        // =====================================================================
        private void ConstruireInterface()
        {
            Text = "Fiche client";
            BarreSombre.Appliquer(this);
            BackColor = CFond;
            ForeColor = CTexte;
            Font = FNormal;
            ClientSize = new Size(980, 720);
            MinimumSize = new Size(760, 560);
            StartPosition = FormStartPosition.CenterParent;
            Padding = new Padding(24);

            // en-tête
            var entete = new Panel { Dock = DockStyle.Top, Height = 84, BackColor = CFond };
            lblNom.Dock = DockStyle.Top;
            lblNom.Height = 46;
            lblNom.Font = FTitre;
            lblNom.ForeColor = COr;
            lblNom.Text = "Chargement…";
            lblMeta.Dock = DockStyle.Fill;
            lblMeta.ForeColor = CTexteSec;
            entete.Controls.Add(lblMeta);
            entete.Controls.Add(lblNom);

            // indicateurs
            var indicateurs = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 96,
                BackColor = CFond,
                WrapContents = false,
                Padding = new Padding(0, 6, 0, 6)
            };
            indicateurs.Controls.Add(Carte("TICKETS SAV", lblNbTickets));
            indicateurs.Controls.Add(Carte("TICKETS EN COURS", lblNbOuverts));
            indicateurs.Controls.Add(Carte("COMMANDES", lblCommandes));

            // grilles
            grilleTickets.Columns.Add("id", "id");
            grilleTickets.Columns["id"]!.Visible = false;
            grilleTickets.Columns.Add("ref", "Référence");
            grilleTickets.Columns.Add("date", "Créé le");
            grilleTickets.Columns.Add("motif", "Motif");
            grilleTickets.Columns.Add("prio", "Priorité");
            grilleTickets.Columns.Add("statut", "Statut");
            grilleTickets.Columns["motif"]!.FillWeight = 180;
            grilleTickets.Columns["prio"]!.FillWeight = 60;
            grilleTickets.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) OuvrirTicket(e.RowIndex); };

            grilleCommandes.Columns.Add("num", "N° commande");
            grilleCommandes.Columns.Add("date", "Date");
            grilleCommandes.Columns.Add("montant", "Montant");
            grilleCommandes.Columns.Add("statut", "Statut");

            var tableau = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4,
                BackColor = CFond
            };
            tableau.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            tableau.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
            tableau.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            tableau.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
            tableau.Controls.Add(Titre("TICKETS SAV  (double-clic pour ouvrir)"), 0, 0);
            tableau.Controls.Add(grilleTickets, 0, 1);
            tableau.Controls.Add(Titre("COMMANDES"), 0, 2);
            tableau.Controls.Add(grilleCommandes, 0, 3);

            // bas : bouton fermer
            var bas = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 54,
                FlowDirection = FlowDirection.RightToLeft,
                BackColor = CFond,
                Padding = new Padding(0, 10, 0, 0)
            };
            var btnFermer = new BoutonOr
            {
                Text = "Fermer",
                Width = 120,
                Height = 38,
                Font = FGras,
                Cursor = Cursors.Hand,
                BackColor = CPanneau,
                ForeColor = COr
            };
            btnFermer.FlatAppearance.BorderColor = COr;
            btnFermer.FlatAppearance.BorderSize = 1;
            btnFermer.Click += (s, e) => Close();
            bas.Controls.Add(btnFermer);

            Controls.Add(tableau);
            Controls.Add(bas);
            Controls.Add(indicateurs);
            Controls.Add(entete);
        }

        private static Label Titre(string texte) => new()
        {
            Text = texte,
            Dock = DockStyle.Fill,
            Font = FSection,
            ForeColor = COr,
            TextAlign = ContentAlignment.BottomLeft,
            Padding = new Padding(0, 0, 0, 6)
        };

        private static Panel Carte(string titre, Label valeur)
        {
            var p = new Panel
            {
                Width = 220,
                Height = 80,
                BackColor = CCarte,
                Margin = new Padding(0, 0, 14, 0),
                Padding = new Padding(14, 10, 14, 8)
            };
            valeur.Dock = DockStyle.Fill;
            valeur.Font = FChiffre;
            valeur.ForeColor = CTexte;
            valeur.Text = "–";
            var t = new Label { Text = titre, Dock = DockStyle.Top, Height = 20, Font = FSection, ForeColor = CTexteSec };
            p.Controls.Add(valeur);
            p.Controls.Add(t);
            return p;
        }

        private static DataGridView CreerGrille()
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
                BackgroundColor = CCarte,
                BorderStyle = BorderStyle.None,
                GridColor = CBordure,
                EnableHeadersVisualStyles = false,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                ColumnHeadersHeight = 34
            };
            g.RowTemplate.Height = 32;
            g.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = CPanneau,
                ForeColor = COr,
                SelectionBackColor = CPanneau,
                SelectionForeColor = COr,
                Font = FGras,
                Padding = new Padding(8, 0, 0, 0)
            };
            g.DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = CCarte,
                ForeColor = CTexte,
                SelectionBackColor = CBordure,
                SelectionForeColor = CTexte,
                Font = FNormal,
                Padding = new Padding(8, 0, 0, 0)
            };
            return g;
        }

        // =====================================================================
        //  DONNÉES
        // =====================================================================
        private void Charger()
        {
            try
            {
                using var cn = DatabaseHelper.OuvrirConnexion();

                if (!TrouverClient(cn))
                {
                    lblNom.Text = "Client introuvable";
                    lblMeta.Text = "Aucun client ne correspond à ce ticket ou à cette recherche.";
                    return;
                }

                // identité
                using (var cmd = cn.CreateCommand())
                {
                    cmd.CommandText = "SELECT prenom, nom, email, role FROM utilisateur WHERE idUtilisateur = @id";
                    cmd.Parameters.AddWithValue("@id", _idClient);
                    using var r = cmd.ExecuteReader();
                    if (r.Read())
                    {
                        string nomComplet = $"{r.GetString(0)} {r.GetString(1)}";
                        lblNom.Text = nomComplet;
                        lblMeta.Text = $"{r.GetString(2)}  ·  Compte {r.GetString(3)}  ·  Client n°{_idClient}";
                        Text = $"Fiche client · {nomComplet}";
                    }
                }

                // indicateurs tickets
                using (var cmd = cn.CreateCommand())
                {
                    cmd.CommandText = @"
                        SELECT COUNT(*),
                               COALESCE(SUM(CASE WHEN statut NOT IN ('Résolu','Clos') THEN 1 ELSE 0 END), 0)
                        FROM sav_ticket WHERE idUtilisateur = @id";
                    cmd.Parameters.AddWithValue("@id", _idClient);
                    using var r = cmd.ExecuteReader();
                    if (r.Read())
                    {
                        lblNbTickets.Text = r.GetInt64(0).ToString();
                        lblNbOuverts.Text = r.GetInt64(1).ToString();
                    }
                }

                // indicateurs commandes
                using (var cmd = cn.CreateCommand())
                {
                    cmd.CommandText = "SELECT COUNT(*), COALESCE(SUM(montant), 0) FROM commande WHERE idUtilisateur = @id";
                    cmd.Parameters.AddWithValue("@id", _idClient);
                    using var r = cmd.ExecuteReader();
                    if (r.Read())
                        lblCommandes.Text = $"{r.GetInt64(0)}  ·  {r.GetDouble(1):0.00} €";
                }

                // liste des tickets
                grilleTickets.Rows.Clear();
                using (var cmd = cn.CreateCommand())
                {
                    cmd.CommandText = @"
                        SELECT t.idTicket, t.reference, t.dateCreation, m.libelle, t.priorite, t.statut
                        FROM sav_ticket t
                        JOIN sav_motif m ON m.idMotif = t.idMotif
                        WHERE t.idUtilisateur = @id
                        ORDER BY t.dateCreation DESC";
                    cmd.Parameters.AddWithValue("@id", _idClient);
                    using var r = cmd.ExecuteReader();
                    while (r.Read())
                    {
                        int i = grilleTickets.Rows.Add(r.GetInt64(0), r.GetString(1), FormaterDate(r.GetString(2)),
                                                       r.GetString(3), r.GetString(4), r.GetString(5));
                        if (_idTicket.HasValue && r.GetInt64(0) == _idTicket.Value)
                            grilleTickets.Rows[i].DefaultCellStyle.ForeColor = COr;   // ticket d'origine en doré
                    }
                }

                // liste des commandes
                grilleCommandes.Rows.Clear();
                using (var cmd = cn.CreateCommand())
                {
                    cmd.CommandText = @"SELECT idCommande, dateCommande, montant, statut
                                        FROM commande WHERE idUtilisateur = @id
                                        ORDER BY dateCommande DESC";
                    cmd.Parameters.AddWithValue("@id", _idClient);
                    using var r = cmd.ExecuteReader();
                    while (r.Read())
                        grilleCommandes.Rows.Add($"n°{r.GetInt64(0)}", FormaterDate(r.GetString(1)),
                                                 $"{r.GetDouble(2):0.00} €", r.GetString(3));
                }

                grilleTickets.ClearSelection();
                grilleCommandes.ClearSelection();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Impossible de charger la fiche client :\n" + ex.Message,
                    "Fiche client", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>Détermine _idClient à partir du ticket ou de la recherche.</summary>
        private bool TrouverClient(SqliteConnection cn)
        {
            if (_idClient > 0) return true;

            using var cmd = cn.CreateCommand();
            if (_idTicket.HasValue)
            {
                cmd.CommandText = "SELECT idUtilisateur FROM sav_ticket WHERE idTicket = @v";
                cmd.Parameters.AddWithValue("@v", _idTicket.Value);
            }
            else if (!string.IsNullOrEmpty(_recherche))
            {
                cmd.CommandText = @"SELECT idUtilisateur FROM utilisateur
                                    WHERE email = @v COLLATE NOCASE
                                       OR (prenom || ' ' || nom) = @v COLLATE NOCASE
                                    LIMIT 1";
                cmd.Parameters.AddWithValue("@v", _recherche);
            }
            else return false;

            object? res = cmd.ExecuteScalar();
            if (res == null || res == DBNull.Value) return false;
            _idClient = Convert.ToInt64(res);
            return true;
        }

        private void OuvrirTicket(int ligne)
        {
            if (grilleTickets.Rows[ligne].Cells["id"].Value is not long id) return;
            using var f = new FormDetailTicket(id);
            IWin32Window proprietaire = TopLevelControl ?? (Control)this;
            f.ShowDialog(proprietaire);
            Charger();   // le statut a pu changer
        }

        private static string FormaterDate(string iso) =>
            DateTime.TryParse(iso, out var d) ? d.ToString("dd/MM/yyyy") : iso;
    }

    // =========================================================================
    //  JOURNAL D'AUDIT
    // =========================================================================
    /// <summary>Affiche la table du journal d'audit (détectée automatiquement : nom contenant "audit" ou "journal").</summary>
    public class FormJournalAudit : Form
    {
        private static readonly Color CFond = Color.FromArgb(15, 13, 11);
        private static readonly Color CPanneau = Color.FromArgb(26, 23, 20);
        private static readonly Color CCarte = Color.FromArgb(34, 30, 26);
        private static readonly Color CBordure = Color.FromArgb(58, 51, 43);
        private static readonly Color COr = Color.FromArgb(201, 169, 110);
        private static readonly Color CTexte = Color.FromArgb(245, 239, 230);
        private static readonly Color CTexteSec = Color.FromArgb(167, 159, 148);
        private static readonly Font FTitre = new("Georgia", 20f, FontStyle.Bold);
        private static readonly Font FGras = new("Segoe UI", 10f, FontStyle.Bold);
        private static readonly Font FNormal = new("Segoe UI", 10f);

        private readonly Label lblInfo = new();
        private readonly TextBox txtFiltre = new();
        private readonly DataGridView grille = new();

        public FormJournalAudit()
        {
            Text = "Journal d'audit";
            BarreSombre.Appliquer(this);
            BackColor = CFond;
            ForeColor = CTexte;
            Font = FNormal;
            ClientSize = new Size(1000, 680);
            StartPosition = FormStartPosition.CenterParent;
            Padding = new Padding(24);

            var titre = new Label { Text = "Journal d'audit", Dock = DockStyle.Top, Height = 44, Font = FTitre, ForeColor = COr };
            lblInfo.Dock = DockStyle.Top;
            lblInfo.Height = 26;
            lblInfo.ForeColor = CTexteSec;

            var barre = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48, BackColor = CFond, Padding = new Padding(0, 6, 0, 6) };
            txtFiltre.Width = 320;
            txtFiltre.Font = FNormal;
            txtFiltre.BackColor = CCarte;
            txtFiltre.ForeColor = CTexte;
            txtFiltre.BorderStyle = BorderStyle.FixedSingle;
            txtFiltre.PlaceholderText = "Filtrer (utilisateur, action, ticket…)";
            txtFiltre.TextChanged += (s, e) => Filtrer();
            var btnActualiser = new BoutonOr
            {
                Text = "Actualiser",
                Width = 120,
                Height = 30,
                Font = FGras,
                Cursor = Cursors.Hand,
                BackColor = COr,
                ForeColor = CFond,
                Margin = new Padding(12, 0, 0, 0)
            };
            btnActualiser.FlatAppearance.BorderSize = 0;
            btnActualiser.Click += (s, e) => Charger();
            barre.Controls.Add(txtFiltre);
            barre.Controls.Add(btnActualiser);

            StylerGrille(grille);

            Controls.Add(grille);
            Controls.Add(barre);
            Controls.Add(lblInfo);
            Controls.Add(titre);
            Load += (s, e) => Charger();
        }

        internal static void StylerGrille(DataGridView g)
        {
            g.Dock = DockStyle.Fill;
            g.ReadOnly = true;
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = false;
            g.AllowUserToResizeRows = false;
            g.RowHeadersVisible = false;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.MultiSelect = false;
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            g.BackgroundColor = CCarte;
            g.BorderStyle = BorderStyle.None;
            g.GridColor = CBordure;
            g.EnableHeadersVisualStyles = false;
            g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            g.ColumnHeadersHeight = 34;
            g.RowTemplate.Height = 30;
            g.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = CPanneau,
                ForeColor = COr,
                SelectionBackColor = CPanneau,
                SelectionForeColor = COr,
                Font = FGras,
                Padding = new Padding(8, 0, 0, 0)
            };
            g.DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = CCarte,
                ForeColor = CTexte,
                SelectionBackColor = CBordure,
                SelectionForeColor = CTexte,
                Font = FNormal,
                Padding = new Padding(8, 0, 0, 0)
            };
        }

        private void Charger()
        {
            try
            {
                grille.Rows.Clear();
                grille.Columns.Clear();
                using var cn = DatabaseHelper.OuvrirConnexion();

                string? table;
                using (var cmd = cn.CreateCommand())
                {
                    cmd.CommandText = @"SELECT name FROM sqlite_master
                                        WHERE type = 'table' AND (name LIKE '%audit%' OR name LIKE '%journal%')
                                        ORDER BY name LIMIT 1";
                    table = cmd.ExecuteScalar() as string;
                }
                if (table == null)
                {
                    lblInfo.Text = "Aucune action enregistrée pour le moment (table du journal introuvable).";
                    return;
                }

                using (var cmd = cn.CreateCommand())
                {
                    cmd.CommandText = $"SELECT * FROM \"{table}\" ORDER BY rowid DESC LIMIT 1000";
                    using var r = cmd.ExecuteReader();
                    for (int i = 0; i < r.FieldCount; i++)
                        grille.Columns.Add("c" + i, r.GetName(i));
                    while (r.Read())
                    {
                        var valeurs = new object[r.FieldCount];
                        for (int i = 0; i < r.FieldCount; i++)
                            valeurs[i] = r.IsDBNull(i) ? "" : Convert.ToString(r.GetValue(i)) ?? "";
                        grille.Rows.Add(valeurs);
                    }
                }
                lblInfo.Text = $"{grille.Rows.Count} entrée(s), les plus récentes en premier  ·  table « {table} »";
                Filtrer();
                grille.ClearSelection();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Impossible de charger le journal :\n" + ex.Message,
                    "Journal d'audit", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Filtrer()
        {
            string f = txtFiltre.Text.Trim();
            foreach (DataGridViewRow ligne in grille.Rows)
            {
                bool visible = f.Length == 0;
                if (!visible)
                    foreach (DataGridViewCell c in ligne.Cells)
                        if (Convert.ToString(c.Value)?.Contains(f, StringComparison.OrdinalIgnoreCase) == true)
                        { visible = true; break; }
                ligne.Visible = visible;
            }
        }
    }

    // =========================================================================
    //  SAUVEGARDES
    // =========================================================================
    /// <summary>Liste les sauvegardes de la base, permet d'en créer une et de restaurer.</summary>
    public class FormSauvegardes : Form
    {
        private static readonly Color CFond = Color.FromArgb(15, 13, 11);
        private static readonly Color CPanneau = Color.FromArgb(26, 23, 20);
        private static readonly Color COr = Color.FromArgb(201, 169, 110);
        private static readonly Color CTexte = Color.FromArgb(245, 239, 230);
        private static readonly Color CTexteSec = Color.FromArgb(167, 159, 148);
        private static readonly Font FTitre = new("Georgia", 20f, FontStyle.Bold);
        private static readonly Font FGras = new("Segoe UI", 10f, FontStyle.Bold);
        private static readonly Font FNormal = new("Segoe UI", 10f);

        private readonly Label lblInfo = new();
        private readonly DataGridView _grille = new();

        /// <summary>Chemin du fichier sav.db (lu dans la chaîne de connexion).</summary>
        private static string CheminBase =>
            new SqliteConnectionStringBuilder(DatabaseHelper.ConnectionString).DataSource;

        /// <summary>Dossier "Sauvegardes" placé à côté de sav.db.</summary>
        private static string DossierSauvegardes =>
            Path.Combine(Path.GetDirectoryName(Path.GetFullPath(CheminBase)) ?? AppDomain.CurrentDomain.BaseDirectory, "Sauvegardes");

        /// <summary>Copie à chaud de la base. Renvoie le chemin créé, ou null en cas d'échec.</summary>
        private static string? SauvegarderMaintenant(string suffixe)
        {
            try
            {
                Directory.CreateDirectory(DossierSauvegardes);
                string cible = Path.Combine(DossierSauvegardes, $"sav_{DateTime.Now:yyyyMMdd_HHmmss}_{suffixe}.db");
                using var source = DatabaseHelper.OuvrirConnexion();
                using var destination = new SqliteConnection($"Data Source={cible};Pooling=False");
                destination.Open();
                source.BackupDatabase(destination);
                return cible;
            }
            catch
            {
                return null;
            }
        }

        public FormSauvegardes()
        {
            Text = "Sauvegardes";
            BarreSombre.Appliquer(this);
            BackColor = CFond;
            ForeColor = CTexte;
            Font = FNormal;
            ClientSize = new Size(900, 620);
            StartPosition = FormStartPosition.CenterParent;
            Padding = new Padding(24);

            var titre = new Label { Text = "Sauvegardes de la base", Dock = DockStyle.Top, Height = 44, Font = FTitre, ForeColor = COr };
            lblInfo.Dock = DockStyle.Top;
            lblInfo.Height = 26;
            lblInfo.ForeColor = CTexteSec;

            var barre = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 52, BackColor = CFond, Padding = new Padding(0, 8, 0, 6) };
            barre.Controls.Add(Bouton("Sauvegarder maintenant", 210, true, (s, e) => Sauvegarder()));
            barre.Controls.Add(Bouton("Restaurer la sélection", 200, false, (s, e) => Restaurer()));
            barre.Controls.Add(Bouton("Ouvrir le dossier", 160, false, (s, e) => OuvrirDossier()));

            FormJournalAudit.StylerGrille(_grille);
            _grille.Columns.Add("Fichier", "Fichier");
            _grille.Columns.Add("Date", "Date");
            _grille.Columns.Add("Taille", "Taille");
            _grille.Columns["Fichier"]!.FillWeight = 200;

            Controls.Add(_grille);
            Controls.Add(barre);
            Controls.Add(lblInfo);
            Controls.Add(titre);
            Load += (s, e) => Charger();
        }

        private static BoutonOr Bouton(string texte, int largeur, bool principal, EventHandler clic)
        {
            var b = new BoutonOr
            {
                Text = texte,
                Width = largeur,
                Height = 34,
                Font = FGras,
                Cursor = Cursors.Hand,
                BackColor = principal ? COr : CPanneau,
                ForeColor = principal ? CFond : COr,
                Margin = new Padding(0, 0, 12, 0)
            };
            b.FlatAppearance.BorderSize = principal ? 0 : 1;
            b.FlatAppearance.BorderColor = COr;
            b.Click += clic;
            return b;
        }

        private void Charger()
        {
            try
            {
                _grille.Rows.Clear();
                string dossier = DossierSauvegardes;
                Directory.CreateDirectory(dossier);
                var fichiers = new DirectoryInfo(dossier).GetFiles("*.db")
                    .OrderByDescending(f => f.LastWriteTime).ToList();
                foreach (var f in fichiers)
                    _grille.Rows.Add(f.Name, f.LastWriteTime.ToString("dd/MM/yyyy HH:mm"), $"{f.Length / 1024.0:0.0} Ko");
                lblInfo.Text = $"{fichiers.Count} sauvegarde(s)  ·  {dossier}";
                _grille.ClearSelection();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Impossible de lister les sauvegardes :\n" + ex.Message,
                    "Sauvegardes", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Sauvegarder()
        {
            if (SauvegarderMaintenant("manuelle") is null)
                MessageBox.Show(this, "La sauvegarde a échoué.", "Sauvegardes", MessageBoxButtons.OK, MessageBoxIcon.Error);
            else
                MessageBox.Show(this, "Sauvegarde créée.", "Sauvegardes", MessageBoxButtons.OK, MessageBoxIcon.Information);
            Charger();
        }

        private void Restaurer()
        {
            if (_grille.CurrentRow?.Cells["Fichier"].Value is not string fichier) return;
            if (MessageBox.Show(this, $"Restaurer la sauvegarde « {fichier} » ?\n\nLa base actuelle sera d'abord sauvegardée, puis l'application redémarrera.",
                    "Restauration", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            string source = Path.Combine(DossierSauvegardes, fichier);
            if (SauvegarderMaintenant("avant_restauration") is null)
            {
                MessageBox.Show(this, "Sauvegarde de sécurité impossible : restauration annulée.", "Restauration",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            try
            {
                SqliteConnection.ClearAllPools();
                File.Copy(source, CheminBase, overwrite: true);
                Application.Restart();
                Environment.Exit(0);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Restauration impossible : " + ex.Message, "Restauration",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OuvrirDossier()
        {
            try
            {
                Directory.CreateDirectory(DossierSauvegardes);
                System.Diagnostics.Process.Start("explorer.exe", DossierSauvegardes);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Sauvegardes", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}