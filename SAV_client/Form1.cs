using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text;
using System.Windows.Forms;
using System.IO;
using System.Linq;
using Microsoft.Data.Sqlite;

namespace SAV_client
{
    /// <summary>Fenêtre principale : liste des tickets SAV.</summary>
    public partial class Form1 : Form
    {
        private static readonly Color CFond = Theme.FondSombre;
        private static readonly Color CPanneau = Theme.SurfaceSombre;
        private static readonly Color CCarte = Theme.CarteSombre;
        private static readonly Color CBordure = Theme.BordureSombre;
        private static readonly Color COr = Theme.OrChampagne;
        private static readonly Color CTexte = Theme.TexteClair;
        private static readonly Color CTexteSec = Theme.GrisChaud;

        private readonly DataGridView grille = new();
        private readonly DarkCombo cboStatut = new();
        private readonly DarkCombo cboPriorite = new();
        private readonly TextBox txtRecherche = new();
        private readonly Label lblBonjour = new();
        private readonly Label lblCompteurs = new();
        private bool _init;
        private readonly Label[] _nbCartes = new Label[4];
        private const int TaillePage = 25;
        private static readonly Font FBadge = new("Segoe UI", 9f, FontStyle.Bold);
        private int _page;
        public bool DeconnexionDemandee;   // lu par Program.cs pour réafficher la connexion
        private readonly Panel _vue = new();
        private readonly Panel _zoneVue = new();
        private readonly Label lblTitreVue = new();
        private Control[] _elementsListe = Array.Empty<Control>();
        private Form? _formIntegre;
        private readonly CheckBox chkMes = new();
        private readonly Label lblPage = new();
        private readonly BoutonOr btnPrec = new();
        private readonly BoutonOr btnSuiv = new();

        public Form1()
        {
            InitializeComponent();
            ConstruireInterface();
            Load += (s, e) => { ClotureAutomatique(); Charger(); };
        }

        private void ConstruireInterface()
        {
            Text = "SAV – Lumoura";
            BarreSombre.Appliquer(this);
            BackColor = CFond;
            ForeColor = CTexte;
            Font = new Font("Segoe UI", 10f);
            MinimumSize = new Size(1000, 600);
            ClientSize = new Size(1200, 720);
            StartPosition = FormStartPosition.CenterScreen;

            // ----- En-tête -----
            var entete = new Panel { Dock = DockStyle.Top, Height = 190, BackColor = CFond };
            var titre = new Label
            {
                Text = "Tickets SAV",
                Font = new Font("Georgia", 22f, FontStyle.Bold),
                ForeColor = COr,
                AutoSize = true,
                Location = new Point(28, 16)
            };
            lblBonjour.Text = $"Connecté : {Session.Courant?.NomComplet} ({Session.Courant?.Role})";
            lblBonjour.ForeColor = CTexteSec;
            lblBonjour.AutoSize = true;
            lblBonjour.Location = new Point(30, 62);

            entete.Controls.AddRange(new Control[] { titre, lblBonjour });

            // ----- Cartes de compteurs -----
            string[] noms = { "Ouverts", "En cours", "En attente client", "Résolus" };
            Color[] couleurs = { COr, Color.FromArgb(111, 168, 220), Color.FromArgb(181, 146, 217), Color.FromArgb(111, 175, 139) };
            for (int i = 0; i < 4; i++)
            {
                var carte = new Panel { Size = new Size(210, 70), Location = new Point(30 + i * 222, 104), BackColor = CCarte };
                var barre = new Panel { Dock = DockStyle.Left, Width = 4, BackColor = couleurs[i] };
                _nbCartes[i] = new Label
                {
                    Text = "0",
                    Font = new Font("Georgia", 20f, FontStyle.Bold),
                    ForeColor = CTexte,
                    AutoSize = true,
                    Location = new Point(18, 6)
                };
                var nom = new Label
                {
                    Text = noms[i],
                    ForeColor = CTexteSec,
                    Font = new Font("Segoe UI", 9f),
                    AutoSize = true,
                    Location = new Point(20, 45)
                };
                carte.Controls.AddRange(new Control[] { barre, _nbCartes[i], nom });
                entete.Controls.Add(carte);
            }

            // ----- Déconnexion (tous les rôles) -----
            var btnDeco = new BoutonOr
            {
                Text = "Se déconnecter",
                Width = 150,
                Height = 32,
                FlatStyle = FlatStyle.Flat,
                BackColor = CFond,
                ForeColor = CTexteSec,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Location = new Point(0, Session.Courant?.Role == "admin" ? 70 : 24)
            };
            btnDeco.FlatAppearance.BorderColor = CBordure;
            btnDeco.Click += (s, e) => { DeconnexionDemandee = true; Close(); };
            entete.Controls.Add(btnDeco);
            entete.Resize += (s, e) => btnDeco.Left = entete.ClientSize.Width - 28 - btnDeco.Width;

            // ----- Bouton réservé à l'administrateur -----
            if (Session.Courant?.Role == "admin")
            {
                var btnDash = new BoutonOr
                {
                    Text = "Tableau de bord",
                    Width = 170,
                    Height = 38,
                    FlatStyle = FlatStyle.Flat,
                    BackColor = COr,
                    ForeColor = CFond,
                    Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                    Cursor = Cursors.Hand,
                    Location = new Point(0, 24)
                };
                btnDash.FlatAppearance.BorderSize = 0;
                btnDash.Click += (s, e) => AfficherVue(new FormTableauDeBord(), "Tableau de bord");
                entete.Controls.Add(btnDash);

                var btnMotifs = new BoutonOr
                {
                    Text = "Motifs",
                    Width = 130,
                    Height = 38,
                    FlatStyle = FlatStyle.Flat,
                    BackColor = CPanneau,
                    ForeColor = COr,
                    Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                    Cursor = Cursors.Hand,
                    Location = new Point(0, 24)
                };
                btnMotifs.FlatAppearance.BorderColor = COr;
                btnMotifs.Click += (s, e) => AfficherVue(new FormMotifs(), "Motifs de réclamation");
                entete.Controls.Add(btnMotifs);

                var btnDemo = new BoutonOr
                {
                    Text = "Jeu de démo",
                    Width = 130,
                    Height = 38,
                    FlatStyle = FlatStyle.Flat,
                    BackColor = CPanneau,
                    ForeColor = CTexteSec,
                    Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                    Cursor = Cursors.Hand,
                    Location = new Point(0, 24)
                };
                btnDemo.FlatAppearance.BorderColor = CBordure;
                btnDemo.Click += (s, e) =>
                {
                    if (MessageBox.Show("Générer 30 tickets de démonstration (clients, commandes, messages, décisions) ?\n\n" +
                                        "À ne faire qu'une fois, pour préparer la soutenance.", "Jeu de démonstration",
                                        MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    try
                    {
                        int n = DonneesDemo.Generer(30);
                        _page = 0;
                        ClotureAutomatique();
                        Charger();
                        MessageBox.Show($"{n} tickets de démonstration ont été créés.", "Jeu de démonstration",
                                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Génération impossible : " + ex.Message, "Erreur",
                                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                };
                entete.Controls.Add(btnDemo);

                BoutonOr BoutonAdmin(string texte, int largeur)
                {
                    var b = new BoutonOr
                    {
                        Text = texte,
                        Width = largeur,
                        Height = 38,
                        FlatStyle = FlatStyle.Flat,
                        BackColor = CPanneau,
                        ForeColor = COr,
                        Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                        Cursor = Cursors.Hand,
                        Location = new Point(0, 24)
                    };
                    b.FlatAppearance.BorderColor = COr;
                    entete.Controls.Add(b);
                    return b;
                }
                var btnAudit = BoutonAdmin("Journal", 110);
                btnAudit.Click += (s, e) => AfficherVue(new FormJournalAudit(), "Journal d'audit");
                var btnSauvegardes = BoutonAdmin("Sauvegardes", 140);
                btnSauvegardes.Click += (s, e) => AfficherVue(new FormSauvegardes(), "Sauvegardes");

                // Collés au bord droit, quelle que soit la largeur de la fenêtre
                void Placer()
                {
                    btnDash.Left = entete.ClientSize.Width - 28 - btnDash.Width;
                    btnMotifs.Left = btnDash.Left - 10 - btnMotifs.Width;
                    btnDemo.Left = btnMotifs.Left - 10 - btnDemo.Width;
                    btnSauvegardes.Left = btnDemo.Left - 10 - btnSauvegardes.Width;
                    btnAudit.Left = btnSauvegardes.Left - 10 - btnAudit.Width;
                }
                entete.Resize += (s, e) => Placer();
                Placer();
            }

            // ----- Barre de filtres -----
            var filtres = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 66,
                BackColor = CPanneau,
                Padding = new Padding(28, 16, 28, 0)
            };
            Preparer(cboStatut, "Tous les statuts", "Ouvert", "En cours", "En attente client", "Résolu", "Clos");
            Preparer(cboPriorite, "Toutes priorités", "P1", "P2", "P3");
            txtRecherche.Width = 280;
            txtRecherche.Font = new Font("Segoe UI", 11f);
            txtRecherche.PlaceholderText = "Rechercher (référence, client, motif)…";
            txtRecherche.BackColor = CCarte;
            txtRecherche.ForeColor = CTexte;
            txtRecherche.BorderStyle = BorderStyle.FixedSingle;
            txtRecherche.TextChanged += (s, e) => { _page = 0; Charger(); };
            var btnRafraichir = new BoutonOr
            {
                Text = "Actualiser",
                Width = 110,
                Height = 28,
                FlatStyle = FlatStyle.Flat,
                BackColor = COr,
                ForeColor = CFond,
                Cursor = Cursors.Hand
            };
            btnRafraichir.FlatAppearance.BorderSize = 0;
            btnRafraichir.Click += (s, e) => { ClotureAutomatique(); Charger(); };
            chkMes.Text = "Mes tickets";
            chkMes.AutoSize = true;
            chkMes.ForeColor = CTexte;
            chkMes.Margin = new Padding(14, 7, 0, 0);
            chkMes.CheckedChanged += (s, e) => { _page = 0; Charger(); };
            filtres.Controls.AddRange(new Control[] { cboStatut, cboPriorite, txtRecherche, btnRafraichir, chkMes });

            // ----- Grille -----
            grille.Dock = DockStyle.Fill;
            grille.ReadOnly = true;
            grille.AllowUserToAddRows = false;
            grille.AllowUserToResizeRows = false;
            grille.RowHeadersVisible = false;
            grille.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grille.MultiSelect = false;
            grille.BorderStyle = BorderStyle.None;
            grille.BackgroundColor = CFond;
            grille.GridColor = CBordure;
            grille.EnableHeadersVisualStyles = false;
            grille.ColumnHeadersHeight = 40;
            grille.ColumnHeadersDefaultCellStyle.BackColor = CPanneau;
            grille.ColumnHeadersDefaultCellStyle.ForeColor = COr;
            grille.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            grille.ColumnHeadersDefaultCellStyle.SelectionBackColor = CPanneau;
            grille.DefaultCellStyle.BackColor = CCarte;
            grille.DefaultCellStyle.ForeColor = CTexte;
            grille.DefaultCellStyle.SelectionBackColor = Color.FromArgb(70, 60, 45);
            grille.DefaultCellStyle.SelectionForeColor = CTexte;
            grille.RowTemplate.Height = 44;
            grille.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            grille.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grille.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grille.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(29, 26, 22);
            grille.DefaultCellStyle.Padding = new Padding(8, 0, 8, 0);
            grille.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 0, 8, 0);
            grille.DefaultCellStyle.Font = new Font("Segoe UI", 10f);
            grille.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            grille.Columns.Add("id", "id");
            grille.Columns["id"]!.Visible = false;
            grille.Columns.Add("ref", "Référence");
            grille.Columns.Add("date", "Créé le");
            grille.Columns.Add("client", "Client");
            grille.Columns.Add("motif", "Motif");
            grille.Columns.Add("prio", "Priorité");
            grille.Columns.Add("statut", "Statut");
            grille.Columns.Add("agent", "Agent");
            grille.Columns.Add("sla", "1re réponse");
            grille.Columns["date"]!.SortMode = DataGridViewColumnSortMode.NotSortable;
            grille.Columns["ref"]!.FillWeight = 125;
            grille.Columns["ref"]!.MinimumWidth = 140;
            grille.Columns["date"]!.FillWeight = 150;
            grille.Columns["date"]!.MinimumWidth = 170;
            grille.Columns["client"]!.FillWeight = 120;
            grille.Columns["client"]!.MinimumWidth = 150;
            grille.Columns["motif"]!.FillWeight = 150;
            grille.Columns["motif"]!.MinimumWidth = 195;
            grille.Columns["prio"]!.FillWeight = 65;
            grille.Columns["prio"]!.MinimumWidth = 95;
            grille.Columns["statut"]!.FillWeight = 95;
            grille.Columns["statut"]!.MinimumWidth = 140;
            grille.Columns["agent"]!.FillWeight = 120;
            grille.Columns["agent"]!.MinimumWidth = 120;
            grille.Columns["sla"]!.FillWeight = 125;
            grille.Columns["sla"]!.MinimumWidth = 150;

            grille.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) Ouvrir(); };
            grille.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { Ouvrir(); e.Handled = true; } };
            grille.CellFormatting += Grille_CellFormatting;
            grille.CellFormatting += FormatSla;
            grille.CellPainting += Grille_CellPainting;

            // L'ordre d'ajout compte : Fill d'abord, puis les panneaux du haut
            // ----- Barre de pagination (25 tickets par page) -----
            var barrePages = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 58,
                BackColor = CPanneau,
                Padding = new Padding(28, 11, 28, 0)
            };
            foreach (var (b, t) in new[] { (btnPrec, "‹  Précédent"), (btnSuiv, "Suivant  ›") })
            {
                b.Text = t;
                b.Width = 130;
                b.Height = 34;
                b.FlatStyle = FlatStyle.Flat;
                b.BackColor = CPanneau;
                b.ForeColor = COr;
                b.Cursor = Cursors.Hand;
                b.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
                b.FlatAppearance.BorderColor = COr;
            }
            btnPrec.Click += (s, e) => { _page--; Charger(); };
            btnSuiv.Click += (s, e) => { _page++; Charger(); };
            lblPage.AutoSize = true;
            lblPage.ForeColor = CTexteSec;
            lblPage.Margin = new Padding(18, 8, 18, 0);
            var btnExport = new BoutonOr
            {
                Text = "Exporter CSV",
                Width = 140,
                Height = 34,
                FlatStyle = FlatStyle.Flat,
                BackColor = CPanneau,
                ForeColor = COr,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Margin = new Padding(40, 3, 0, 0)
            };
            btnExport.FlatAppearance.BorderColor = COr;
            btnExport.Click += (s, e) => Exporter();
            barrePages.Controls.AddRange(new Control[] { btnPrec, lblPage, btnSuiv, btnExport });

            Controls.Add(barrePages);
            Controls.Add(grille);
            Controls.Add(filtres);
            Controls.Add(entete);
            grille.BringToFront();

            // ----- Zone intégrée : tableau de bord, motifs et détail s'affichent ici, dans la même fenêtre -----
            _elementsListe = new Control[] { entete, filtres, grille, barrePages };
            var barreVue = new Panel { Dock = DockStyle.Top, Height = 60, BackColor = CPanneau };
            var btnRetour = new BoutonOr
            {
                Text = "‹  Retour à la liste",
                Width = 200,
                Height = 36,
                Location = new Point(28, 12),
                FlatStyle = FlatStyle.Flat,
                BackColor = CPanneau,
                ForeColor = COr,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnRetour.FlatAppearance.BorderColor = COr;
            btnRetour.Click += (s, e) => RetourListe();
            lblTitreVue.Font = new Font("Georgia", 15f, FontStyle.Bold);
            lblTitreVue.ForeColor = COr;
            lblTitreVue.AutoSize = true;
            lblTitreVue.Location = new Point(250, 16);
            barreVue.Controls.AddRange(new Control[] { btnRetour, lblTitreVue });

            _zoneVue.Dock = DockStyle.Fill;
            _vue.Dock = DockStyle.Fill;
            _vue.Visible = false;
            _vue.Controls.Add(_zoneVue);
            _vue.Controls.Add(barreVue);
            Controls.Add(_vue);
            _vue.BringToFront();
            _init = true;
        }

        private void Preparer(ComboBox cbo, params string[] items)
        {
            cbo.Width = 180;
            cbo.DropDownStyle = ComboBoxStyle.DropDownList;
            cbo.FlatStyle = FlatStyle.Flat;
            cbo.BackColor = CCarte;
            cbo.ForeColor = CTexte;
            cbo.Items.AddRange(items);
            cbo.SelectedIndex = 0;
            cbo.SelectedIndexChanged += (s, e) => { _page = 0; Charger(); };
        }

        private void Charger()
        {
            if (!_init) return;
            try
            {
                using var cn = DatabaseHelper.OuvrirConnexion();

                // Compteurs
                var compte = new Dictionary<string, long>();
                using (var c = cn.CreateCommand())
                {
                    c.CommandText = "SELECT statut, COUNT(*) FROM sav_ticket GROUP BY statut";
                    using var r = c.ExecuteReader();
                    while (r.Read()) compte[r.GetString(0)] = r.GetInt64(1);
                }
                long N(string s) => compte.TryGetValue(s, out var v) ? v : 0;
                _nbCartes[0].Text = N("Ouvert").ToString();
                _nbCartes[1].Text = N("En cours").ToString();
                _nbCartes[2].Text = N("En attente client").ToString();
                _nbCartes[3].Text = N("Résolu").ToString();

                // Liste filtrée (requête paramétrée)
                string statut = cboStatut.SelectedIndex > 0 ? cboStatut.Text : "";
                string prio = cboPriorite.SelectedIndex > 0 ? cboPriorite.Text : "";
                string q = txtRecherche.Text.Trim();

                // Nombre total de tickets correspondant aux filtres
                long total;
                using (var cc = cn.CreateCommand())
                {
                    cc.CommandText = @"SELECT COUNT(*) FROM sav_ticket t
                                       JOIN utilisateur u ON u.idUtilisateur = t.idUtilisateur
                                       JOIN sav_motif m   ON m.idMotif = t.idMotif
                                       WHERE (@s = '' OR t.statut = @s)
                                         AND (@p = '' OR t.priorite = @p)
                    AND (@mes = 0 OR t.idAgent = @agent)
                                         AND (@q = '' OR t.reference LIKE @like OR u.nom LIKE @like
                                                      OR u.prenom LIKE @like OR m.libelle LIKE @like)";
                    cc.Parameters.AddWithValue("@s", statut);
                    cc.Parameters.AddWithValue("@p", prio);
                    cc.Parameters.AddWithValue("@mes", chkMes.Checked ? 1 : 0);
                    cc.Parameters.AddWithValue("@agent", Session.Courant?.IdUtilisateur ?? 0);
                    cc.Parameters.AddWithValue("@q", q);
                    cc.Parameters.AddWithValue("@like", "%" + q + "%");
                    total = Convert.ToInt64(cc.ExecuteScalar());
                }
                int pages = (int)Math.Max(1, (total + TaillePage - 1) / TaillePage);
                _page = Math.Clamp(_page, 0, pages - 1);
                lblPage.Text = $"Page {_page + 1} / {pages}   ·   {total} ticket(s)";
                btnPrec.Enabled = _page > 0;
                btnSuiv.Enabled = _page < pages - 1;

                using var cmd = cn.CreateCommand();
                cmd.CommandText = @"
                    SELECT t.idTicket, t.reference, t.dateCreation, u.prenom || ' ' || u.nom,
                           m.libelle, t.priorite, t.statut,
                           COALESCE(a.prenom || ' ' || a.nom, '—'), m.delaiReponseH, t.datePremiereReponse
                    FROM sav_ticket t
                    JOIN utilisateur u ON u.idUtilisateur = t.idUtilisateur
                    JOIN sav_motif m   ON m.idMotif = t.idMotif
                    LEFT JOIN utilisateur a ON a.idUtilisateur = t.idAgent
                    WHERE (@s = '' OR t.statut = @s)
                      AND (@p = '' OR t.priorite = @p)
                    AND (@mes = 0 OR t.idAgent = @agent)
                      AND (@q = '' OR t.reference LIKE @like OR u.nom LIKE @like
                                   OR u.prenom LIKE @like OR m.libelle LIKE @like)
                    ORDER BY t.priorite, t.dateCreation DESC
                    LIMIT @lim OFFSET @off";
                cmd.Parameters.AddWithValue("@s", statut);
                cmd.Parameters.AddWithValue("@p", prio);
                cmd.Parameters.AddWithValue("@mes", chkMes.Checked ? 1 : 0);
                cmd.Parameters.AddWithValue("@agent", Session.Courant?.IdUtilisateur ?? 0);
                cmd.Parameters.AddWithValue("@q", q);
                cmd.Parameters.AddWithValue("@like", "%" + q + "%");
                cmd.Parameters.AddWithValue("@lim", TaillePage);
                cmd.Parameters.AddWithValue("@off", _page * TaillePage);

                grille.Rows.Clear();
                using var rd = cmd.ExecuteReader();
                while (rd.Read())
                {
                    string date = DateTime.TryParse(rd.GetString(2), out var d) ? d.ToString("dd/MM/yyyy HH:mm") : rd.GetString(2);
                    string sla = "—";
                    if (DateTime.TryParse(rd.GetString(2), out var cree))
                    {
                        DateTime? rep = null;
                        if (!rd.IsDBNull(9) && DateTime.TryParse(rd.GetString(9), out var dRep)) rep = dRep;
                        sla = SlaService.Etat(cree, (int)rd.GetInt64(8), rep, rd.GetString(6));
                    }
                    grille.Rows.Add(rd.GetInt64(0), rd.GetString(1), date, rd.GetString(3),
                                    rd.GetString(4), rd.GetString(5), rd.GetString(6), rd.GetString(7), sla);
                }
                grille.ClearSelection();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Impossible de charger les tickets : " + ex.Message, "Erreur",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Grille_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.Value is not string v) return;
            string col = grille.Columns[e.ColumnIndex].Name;
            if (col == "prio")
                e.CellStyle!.ForeColor = v == "P1" ? Color.FromArgb(230, 90, 90)
                                      : v == "P2" ? Color.FromArgb(235, 160, 70) : CTexteSec;
            else if (col == "statut")
                e.CellStyle!.ForeColor = v switch
                {
                    "Ouvert" => COr,
                    "En cours" => Color.FromArgb(111, 168, 220),
                    "En attente client" => Color.FromArgb(181, 146, 217),
                    "Résolu" => Color.FromArgb(111, 175, 139),
                    _ => Color.FromArgb(138, 143, 152)
                };
        }

        private static Color CouleurBadge(string col, string v) => col switch
        {
            "prio" => v == "P1" ? Color.FromArgb(230, 90, 90) : v == "P2" ? Color.FromArgb(235, 160, 70) : CTexteSec,
            "statut" => v switch
            {
                "Ouvert" => COr,
                "En cours" => Color.FromArgb(111, 168, 220),
                "En attente client" => Color.FromArgb(181, 146, 217),
                "Résolu" => Color.FromArgb(111, 175, 139),
                _ => Color.FromArgb(138, 143, 152)
            },
            _ => v switch   // 1re réponse
            {
                "En retard" => Color.FromArgb(230, 90, 90),
                "Bientôt dépassé" => Color.FromArgb(235, 160, 70),
                "Respecté" => Color.FromArgb(111, 175, 139),
                "Dépassé" => Color.FromArgb(190, 120, 110),
                _ => CTexteSec
            }
        };

        // Priorité, statut et délai de réponse dessinés comme des pastilles colorées
        private void Grille_CellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || e.Value is not string v || v.Length == 0 || v == "—") return;
            string col = grille.Columns[e.ColumnIndex].Name;
            if (col is not ("prio" or "statut" or "sla")) return;

            Color c = CouleurBadge(col, v);
            e.PaintBackground(e.ClipBounds, true);
            var g = e.Graphics!;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int largeur = TextRenderer.MeasureText(g, v, FBadge).Width + 22;
            var zone = new Rectangle(e.CellBounds.X + 8, e.CellBounds.Y + (e.CellBounds.Height - 26) / 2,
                                     Math.Min(largeur, e.CellBounds.Width - 12), 26);
            using (var chemin = Formes.RectArrondi(zone, 13))
            using (var fond = new SolidBrush(Color.FromArgb(40, c)))
                g.FillPath(fond, chemin);
            TextRenderer.DrawText(g, v, FBadge, zone, c,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            e.Handled = true;
        }

        private void FormatSla(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || grille.Columns[e.ColumnIndex].Name != "sla" || e.Value is not string v) return;
            e.CellStyle!.ForeColor = v switch
            {
                "En retard" => Color.FromArgb(230, 90, 90),
                "Bientôt dépassé" => Color.FromArgb(235, 160, 70),
                "Respecté" => Color.FromArgb(111, 175, 139),
                "Dépassé" => Color.FromArgb(190, 120, 110),
                _ => CTexteSec
            };
        }

        /// <summary>Règle 6.3 : un ticket « Résolu » passe automatiquement en « Clos » 7 jours après sa résolution.</summary>
        private void ClotureAutomatique()
        {
            try
            {
                using var cn = DatabaseHelper.OuvrirConnexion();
                string seuil = DateTime.Now.AddDays(-7).ToString("yyyy-MM-dd HH:mm:ss");

                var ids = new List<long>();
                using (var c = cn.CreateCommand())
                {
                    c.CommandText = @"SELECT idTicket FROM sav_ticket
                                      WHERE statut = 'Résolu' AND dateResolution IS NOT NULL AND dateResolution <= @s";
                    c.Parameters.AddWithValue("@s", seuil);
                    using var r = c.ExecuteReader();
                    while (r.Read()) ids.Add(r.GetInt64(0));
                }
                if (ids.Count == 0) return;

                using var tx = cn.BeginTransaction();
                string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                foreach (long id in ids)
                {
                    using var up = cn.CreateCommand();
                    up.Transaction = tx;
                    up.CommandText = "UPDATE sav_ticket SET statut = 'Clos', dateCloture = @now WHERE idTicket = @id";
                    up.Parameters.AddWithValue("@now", now);
                    up.Parameters.AddWithValue("@id", id);
                    up.ExecuteNonQuery();

                    using var h = cn.CreateCommand();
                    h.Transaction = tx;
                    h.CommandText = @"INSERT INTO sav_historique_statut (idTicket, statutPrecedent, statutNouveau, dateChangement)
                                      VALUES (@id, 'Résolu', 'Clos', @now)";
                    h.Parameters.AddWithValue("@id", id);
                    h.Parameters.AddWithValue("@now", now);
                    h.ExecuteNonQuery();
                }
                tx.Commit();

                lblBonjour.Text = $"Connecté : {Session.Courant?.NomComplet} ({Session.Courant?.Role})   ·   " +
                                  $"{ids.Count} ticket(s) clos automatiquement (7 jours après résolution)";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Clôture automatique impossible : " + ex.Message, "Erreur",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>Exporte la liste filtrée (tous les tickets, pas seulement la page) au format CSV pour Excel.</summary>
        private void Exporter()
        {
            using var dlg = new SaveFileDialog
            {
                Title = "Exporter la liste des tickets",
                Filter = "Fichier CSV (*.csv)|*.csv",
                FileName = $"tickets_sav_{DateTime.Now:yyyyMMdd_HHmm}.csv"
            };
            if (dlg.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                string statut = cboStatut.SelectedIndex > 0 ? cboStatut.Text : "";
                string prio = cboPriorite.SelectedIndex > 0 ? cboPriorite.Text : "";
                string q = txtRecherche.Text.Trim();

                using var cn = DatabaseHelper.OuvrirConnexion();
                using var cmd = cn.CreateCommand();
                cmd.CommandText = @"
                    SELECT t.reference, t.dateCreation, u.prenom || ' ' || u.nom, m.libelle, t.priorite, t.statut,
                           COALESCE(a.prenom || ' ' || a.nom, ''), m.delaiReponseH, t.datePremiereReponse
                    FROM sav_ticket t
                    JOIN utilisateur u ON u.idUtilisateur = t.idUtilisateur
                    JOIN sav_motif m   ON m.idMotif = t.idMotif
                    LEFT JOIN utilisateur a ON a.idUtilisateur = t.idAgent
                    WHERE (@s = '' OR t.statut = @s)
                      AND (@p = '' OR t.priorite = @p)
                      AND (@mes = 0 OR t.idAgent = @agent)
                      AND (@q = '' OR t.reference LIKE @like OR u.nom LIKE @like
                                   OR u.prenom LIKE @like OR m.libelle LIKE @like)
                    ORDER BY t.priorite, t.dateCreation DESC";
                cmd.Parameters.AddWithValue("@s", statut);
                cmd.Parameters.AddWithValue("@p", prio);
                cmd.Parameters.AddWithValue("@mes", chkMes.Checked ? 1 : 0);
                cmd.Parameters.AddWithValue("@agent", Session.Courant?.IdUtilisateur ?? 0);
                cmd.Parameters.AddWithValue("@q", q);
                cmd.Parameters.AddWithValue("@like", "%" + q + "%");

                using var r = cmd.ExecuteReader();
                using var w = new StreamWriter(dlg.FileName, false, new UTF8Encoding(true));   // BOM : accents corrects dans Excel
                w.WriteLine("Référence;Créé le;Client;Motif;Priorité;Statut;Agent;Délai réponse (h);1re réponse");

                int n = 0;
                while (r.Read())
                {
                    string sla = "—";
                    if (DateTime.TryParse(r.GetString(1), out var cree))
                    {
                        DateTime? rep = null;
                        if (!r.IsDBNull(8) && DateTime.TryParse(r.GetString(8), out var dRep)) rep = dRep;
                        sla = SlaService.Etat(cree, (int)r.GetInt64(7), rep, r.GetString(5));
                    }
                    var colonnes = new[]
                    {
                        r.GetString(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetString(4),
                        r.GetString(5), r.GetString(6), r.GetInt64(7).ToString(), sla
                    };
                    w.WriteLine(string.Join(";", colonnes.Select(Csv)));
                    n++;
                }
                MessageBox.Show($"{n} ticket(s) exporté(s).", "Export CSV", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Export impossible : " + ex.Message, "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static string Csv(string v)
        {
            if (v.Length > 0 && "=+-@".IndexOf(v[0]) >= 0) v = "'" + v;   // empêche l'exécution d'une formule dans Excel
            return v.IndexOfAny(new[] { ';', '"', '\n', '\r' }) >= 0 ? "\"" + v.Replace("\"", "\"\"") + "\"" : v;
        }

        /// <summary>Affiche un écran à l'intérieur de la fenêtre principale (au lieu d'ouvrir une nouvelle fenêtre).</summary>
        private void AfficherVue(Form f, string titre)
        {
            if (_formIntegre != null) RetourListe();

            _formIntegre = f;
            f.TopLevel = false;
            f.FormBorderStyle = FormBorderStyle.None;
            f.MinimumSize = Size.Empty;
            f.Dock = DockStyle.Fill;
            f.TextChanged += (s, e) => { if (!string.IsNullOrEmpty(f.Text)) lblTitreVue.Text = f.Text; };
            lblTitreVue.Text = titre;

            _zoneVue.Controls.Add(f);
            foreach (var c in _elementsListe) c.Visible = false;
            _vue.Visible = true;
            _vue.BringToFront();
            f.Show();
        }

        /// <summary>Ferme l'écran intégré, réaffiche la liste et la rafraîchit.</summary>
        private void RetourListe()
        {
            if (_formIntegre != null)
            {
                _zoneVue.Controls.Remove(_formIntegre);
                _formIntegre.Dispose();
                _formIntegre = null;
            }
            _vue.Visible = false;
            foreach (var c in _elementsListe) c.Visible = true;
            Charger();
        }

        private void Ouvrir()
        {
            if (grille.CurrentRow?.Cells["id"].Value is not long id) return;
            AfficherVue(new FormDetailTicket(id), "Ticket");
        }
    }

    /// <summary>
    /// Détail d'un ticket : informations, fil de discussion, changement de statut,
    /// décision de traitement et suivi du retour produit (règles 6.3 et 6.4 du cahier des charges).
    /// </summary>
    public class FormDetailTicket : Form
    {
        // ---------- Palette (identique à Form1) ----------
        private static readonly Color CFond = Theme.FondSombre;
        private static readonly Color CPanneau = Theme.SurfaceSombre;
        private static readonly Color CCarte = Theme.CarteSombre;
        private static readonly Color CBordure = Theme.BordureSombre;
        private static readonly Color COr = Theme.OrChampagne;
        private static readonly Color CTexte = Theme.TexteClair;
        private static readonly Color CTexteSec = Theme.GrisChaud;
        private static readonly Color CSucces = Color.FromArgb(111, 175, 139);
        private static readonly Color CBleu = Color.FromArgb(111, 168, 220);
        private static readonly Color CViolet = Color.FromArgb(181, 146, 217);
        private static readonly Color CGris = Color.FromArgb(138, 143, 152);

        private static readonly Font FTitre = new("Georgia", 22f, FontStyle.Bold);
        private static readonly Font FGras = new("Segoe UI", 10f, FontStyle.Bold);
        private static readonly Font FNormal = new("Segoe UI", 10f);

        // Valeurs exactes imposées par le CHECK de sav_decision, et libellés affichés
        private static readonly string[] TypesValeurs = { "Remboursement", "Echange", "Avoir", "GesteCommercial", "Refus" };
        private static readonly string[] TypesLibelles = { "Remboursement", "Échange", "Avoir", "Geste commercial", "Refus motivé" };

        // Réponses types : {prenom} = prénom du client, {agent} = prénom de l'agent connecté
        private static readonly (string Titre, string Texte)[] Modeles =
        {
            ("Prise en charge de la demande",
             "Bonjour {prenom},\n\nNous avons bien reçu votre demande et nous la traitons dans les meilleurs délais.\n\nCordialement,\n{agent} – Service après-vente Lumoura"),
            ("Demande de photos",
             "Bonjour {prenom},\n\nAfin de poursuivre l'analyse de votre dossier, pourriez-vous nous envoyer une ou plusieurs photos du produit et de son emballage ?\n\nCordialement,\n{agent} – Service après-vente Lumoura"),
            ("Échange : retour du produit (14 jours)",
             "Bonjour {prenom},\n\nNous vous proposons l'échange de votre article. Merci de nous le renvoyer sous 14 jours ; les modalités d'expédition vous seront précisées dans ce fil de discussion.\n\nCordialement,\n{agent} – Service après-vente Lumoura"),
            ("Remboursement accepté",
             "Bonjour {prenom},\n\nNous avons accepté le remboursement de votre commande. Il sera effectué dans les meilleurs délais.\n\nCordialement,\n{agent} – Service après-vente Lumoura"),
            ("Geste commercial",
             "Bonjour {prenom},\n\nPour vous remercier de votre patience et nous excuser de la gêne occasionnée, nous vous proposons un geste commercial sur votre prochaine commande.\n\nCordialement,\n{agent} – Service après-vente Lumoura"),
            ("Refus motivé",
             "Bonjour {prenom},\n\nAprès analyse de votre dossier, nous ne pouvons malheureusement pas donner une suite favorable à votre demande, pour la raison suivante : ...\n\nCordialement,\n{agent} – Service après-vente Lumoura"),
            ("Relance : sans nouvelle de votre part",
             "Bonjour {prenom},\n\nNous n'avons pas reçu de réponse à notre dernier message. Sans retour de votre part, nous serons amenés à clore votre dossier.\n\nCordialement,\n{agent} – Service après-vente Lumoura"),
            ("Clôture du dossier",
             "Bonjour {prenom},\n\nVotre dossier est désormais clos. N'hésitez pas à nous recontacter si besoin.\n\nCordialement,\n{agent} – Service après-vente Lumoura")
        };

        // ---------- Contrôles ----------
        private readonly Label lblRef = new();
        private readonly Label lblMeta = new();
        private readonly Label lblStatut = new();
        private readonly Label lblDecision = new();
        private readonly Label lblAideDecision = new();
        private readonly RichTextBox fil = new();
        private readonly TextBox txtReponse = new();
        private readonly TextBox txtMotivation = new();
        private readonly DarkCombo cboPriorite = new();
        private readonly DarkCombo cboTransition = new();
        private readonly DarkCombo cboType = new();
        private readonly CheckBox chkRetour = new();
        private readonly BoutonOr btnEnvoyer = new();
        private readonly BoutonOr btnStatut = new();
        private readonly BoutonOr btnDecision = new();
        private readonly BoutonOr btnReception = new();
        private readonly DarkCombo cboAgent = new();
        private readonly BoutonOr btnAssigner = new();
        private readonly Label lblAgent = new();
        private readonly FlowLayoutPanel flowPieces = new();
        private readonly DarkCombo cboModeles = new();
        private readonly Label lblPieces = new();
        private readonly BoutonOr btnJoindre = new();
        private readonly ToolTip infoBulle = new();
        private int _nbPieces;

        // ---------- État ----------
        private readonly long _idTicket;
        private bool _chargement;
        private string _reference = "", _statut = "", _priorite = "";
        private string _client = "", _description = "", _dateCreation = "";
        private long? _idDecision;
        private bool _retourEnAttente;
        private string _texteDecision = "";
        private long? _idAgent;
        private string? _nomAgent;
        private readonly List<long> _idsAgents = new();

        public FormDetailTicket(long idTicket)
        {
            _idTicket = idTicket;
            ConstruireInterface();
            Load += (s, e) => Charger();
        }

        // =====================================================================
        //  INTERFACE
        // =====================================================================
        private void ConstruireInterface()
        {
            Text = "Détail du ticket";
            BarreSombre.Appliquer(this);
            BackColor = CFond;
            ForeColor = CTexte;
            Font = FNormal;
            MinimumSize = new Size(1000, 640);
            ClientSize = new Size(1180, 840);
            StartPosition = FormStartPosition.CenterParent;

            // ----- Colonne droite : actions -----
            var droite = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                Width = 360,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = CPanneau,
                Padding = new Padding(24, 24, 24, 16)
            };

            lblStatut.Font = new Font("Segoe UI", 14f, FontStyle.Bold);
            lblStatut.AutoSize = true;
            droite.Controls.Add(Section("STATUT", 0));
            droite.Controls.Add(lblStatut);

            droite.Controls.Add(Section("PRIORITÉ", 14));
            RemplirCombo(cboPriorite, "P1", "P2", "P3");
            cboPriorite.SelectedIndexChanged += (s, e) => ChangerPriorite();
            droite.Controls.Add(cboPriorite);

            droite.Controls.Add(Section("AGENT ASSIGNÉ", 14));
            lblAgent.Font = FGras;
            lblAgent.AutoSize = true;
            droite.Controls.Add(lblAgent);

            if (Session.Courant?.Role == "admin")   // réassignation réservée à l'administrateur
            {
                RemplirCombo(cboAgent);
                cboAgent.Margin = new Padding(0, 8, 0, 0);
                droite.Controls.Add(cboAgent);
                StyleBouton(btnAssigner, "Réassigner", false);
                btnAssigner.Click += (s, e) => Reassigner();
                droite.Controls.Add(btnAssigner);
            }

            droite.Controls.Add(Section("CHANGER LE STATUT", 14));
            RemplirCombo(cboTransition);
            droite.Controls.Add(cboTransition);
            StyleBouton(btnStatut, "Appliquer", false);
            btnStatut.Click += (s, e) => AppliquerStatut();
            droite.Controls.Add(btnStatut);

            droite.Controls.Add(Section("DÉCISION DE TRAITEMENT", 22));
            RemplirCombo(cboType, TypesLibelles);
            cboType.SelectedIndexChanged += (s, e) =>
            {
                chkRetour.Checked = cboType.SelectedIndex == 1;   // un échange implique un retour
                MajRetour();
            };
            droite.Controls.Add(cboType);

            txtMotivation.Multiline = true;
            txtMotivation.Width = 310;
            txtMotivation.Height = 64;
            txtMotivation.PlaceholderText = "Justification (obligatoire en cas de refus)";
            StyleSaisie(txtMotivation);
            txtMotivation.Margin = new Padding(0, 4, 0, 4);
            droite.Controls.Add(txtMotivation);

            chkRetour.Text = "Retour du produit requis (14 jours)";
            chkRetour.AutoSize = true;
            chkRetour.ForeColor = CTexteSec;
            chkRetour.Margin = new Padding(0, 4, 0, 4);
            droite.Controls.Add(chkRetour);

            StyleBouton(btnDecision, "Enregistrer la décision", true);
            btnDecision.Click += (s, e) => EnregistrerDecision();
            droite.Controls.Add(btnDecision);

            lblAideDecision.AutoSize = true;
            lblAideDecision.MaximumSize = new Size(310, 0);
            lblAideDecision.ForeColor = CTexteSec;
            lblAideDecision.Font = new Font("Segoe UI", 9f);
            lblAideDecision.Margin = new Padding(0, 4, 0, 4);
            droite.Controls.Add(lblAideDecision);

            lblDecision.AutoSize = true;
            lblDecision.MaximumSize = new Size(310, 0);
            lblDecision.ForeColor = CTexte;
            lblDecision.Margin = new Padding(0, 10, 0, 4);
            droite.Controls.Add(lblDecision);

            StyleBouton(btnReception, "Confirmer la réception du retour", true);
            btnReception.Click += (s, e) => ConfirmerReception();
            droite.Controls.Add(btnReception);

            if (Session.Courant?.Role is "agent" or "admin")
            {
                var btnNotes = new BoutonOr();
                StyleBouton(btnNotes, "Notes internes", false);
                btnNotes.Margin = new Padding(0, 18, 0, 4);
                btnNotes.Click += (s, e) => { using var f = new FormNotesInternes(_idTicket, _reference); f.ShowDialog(this); };
                droite.Controls.Add(btnNotes);

                var btnFiche = new BoutonOr();
                StyleBouton(btnFiche, "Fiche client 360°", false);
                btnFiche.Click += (s, e) => { using var f = new FormFicheClient(_idTicket); f.ShowDialog(this); };
                droite.Controls.Add(btnFiche);
            }

            // ----- Colonne gauche : en-tête, fil, réponse -----
            var gauche = new Panel { Dock = DockStyle.Fill, BackColor = CFond, Padding = new Padding(28, 24, 28, 20) };

            // fil de discussion (Fill)
            var cadreFil = new Panel { Dock = DockStyle.Fill, BackColor = CCarte, Padding = new Padding(18) };
            fil.Dock = DockStyle.Fill;
            fil.ReadOnly = true;
            fil.BorderStyle = BorderStyle.None;
            fil.BackColor = CCarte;
            fil.ForeColor = CTexte;
            fil.Font = FNormal;
            cadreFil.Controls.Add(fil);

            // zone de réponse (Bottom)
            var zoneReponse = new Panel { Dock = DockStyle.Bottom, Height = 172, BackColor = CFond, Padding = new Padding(0, 14, 0, 0) };
            txtReponse.Multiline = true;
            txtReponse.Dock = DockStyle.Fill;
            txtReponse.PlaceholderText = "Répondre au client…";
            StyleSaisie(txtReponse);
            StyleBouton(btnEnvoyer, "Envoyer", true);
            btnEnvoyer.Dock = DockStyle.Right;
            btnEnvoyer.Width = 130;
            btnEnvoyer.Click += (s, e) => EnvoyerMessage();
            zoneReponse.Controls.Add(txtReponse);
            zoneReponse.Controls.Add(btnEnvoyer);

            // liste des réponses types, au-dessus de la zone de saisie
            cboModeles.Font = FNormal;
            cboModeles.BackColor = CCarte;
            cboModeles.ForeColor = CTexte;
            cboModeles.PlaceholderTexte = "Insérer une réponse type…";
            cboModeles.Dock = DockStyle.Top;
            cboModeles.Items.AddRange(Modeles.Select(m => m.Titre).ToArray());
            cboModeles.SelectedIndexChanged += (s, e) =>
            {
                int i = cboModeles.SelectedIndex;
                if (i < 0) return;
                string prenom = _client.Split(' ')[0];
                string agent = Session.Courant?.Prenom ?? "";
                txtReponse.Text = Modeles[i].Texte
                    .Replace("{prenom}", prenom).Replace("{agent}", agent)
                    .Replace("\n", Environment.NewLine);
                txtReponse.Focus();
                txtReponse.SelectionStart = txtReponse.TextLength;
                cboModeles.SelectedIndex = -1;
            };
            zoneReponse.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 8, BackColor = CFond });
            zoneReponse.Controls.Add(cboModeles);

            // en-tête (Top)
            var entete = new Panel { Dock = DockStyle.Top, Height = 104, BackColor = CFond };
            lblMeta.Dock = DockStyle.Fill;
            lblMeta.ForeColor = CTexteSec;
            lblRef.Dock = DockStyle.Top;
            lblRef.Height = 48;
            lblRef.Font = FTitre;
            lblRef.ForeColor = COr;
            entete.Controls.Add(lblMeta);
            entete.Controls.Add(lblRef);

            // pièces jointes (Bottom, au-dessus de la zone de réponse)
            var zonePieces = new Panel { Dock = DockStyle.Bottom, Height = 136, BackColor = CFond, Padding = new Padding(0, 14, 0, 0) };
            lblPieces.Dock = DockStyle.Top;
            lblPieces.Height = 24;
            lblPieces.ForeColor = COr;
            lblPieces.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            lblPieces.Text = "PIÈCES JOINTES";
            flowPieces.Dock = DockStyle.Fill;
            flowPieces.WrapContents = false;
            flowPieces.BackColor = CFond;
            flowPieces.Padding = new Padding(0, 6, 0, 0);
            StyleBouton(btnJoindre, "+ Joindre une photo", false);
            btnJoindre.Width = 190;
            btnJoindre.Margin = new Padding(0, 25, 0, 0);
            btnJoindre.Click += (s, e) => Joindre();
            zonePieces.Controls.Add(flowPieces);
            zonePieces.Controls.Add(lblPieces);

            gauche.Controls.Add(cadreFil);
            gauche.Controls.Add(zonePieces);
            gauche.Controls.Add(zoneReponse);
            gauche.Controls.Add(entete);

            Controls.Add(gauche);
            Controls.Add(droite);
        }

        private Label Section(string texte, int margeHaut) => new()
        {
            Text = texte,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            ForeColor = COr,
            AutoSize = true,
            Margin = new Padding(0, margeHaut, 0, 6)
        };

        private void RemplirCombo(ComboBox cbo, params string[] items)
        {
            cbo.Width = 310;
            cbo.DropDownStyle = ComboBoxStyle.DropDownList;
            cbo.FlatStyle = FlatStyle.Flat;
            cbo.Font = FNormal;
            cbo.BackColor = CCarte;
            cbo.ForeColor = CTexte;
            cbo.Items.AddRange(items);
            if (items.Length > 0) cbo.SelectedIndex = 0;
        }

        private void StyleSaisie(TextBox tb)
        {
            tb.Font = FNormal;
            tb.BackColor = CCarte;
            tb.ForeColor = CTexte;
            tb.BorderStyle = BorderStyle.FixedSingle;
        }

        private void StyleBouton(Button b, string texte, bool principal)
        {
            b.Text = texte;
            b.Width = 310;
            b.Height = 38;
            b.FlatStyle = FlatStyle.Flat;
            b.Cursor = Cursors.Hand;
            b.Font = FGras;
            b.Margin = new Padding(0, 6, 0, 4);
            Color cFond = principal ? COr : CPanneau;
            Color cTxt = principal ? CFond : COr;
            b.EnabledChanged += (s, e) =>
            {
                b.BackColor = b.Enabled ? cFond : Color.FromArgb(45, 40, 35);
                b.ForeColor = b.Enabled ? cTxt : Color.FromArgb(110, 104, 96);
                b.FlatAppearance.BorderColor = b.Enabled ? COr : Color.FromArgb(70, 64, 56);
            };
            if (principal)
            {
                b.BackColor = COr;
                b.ForeColor = CFond;
                b.FlatAppearance.BorderSize = 0;
            }
            else
            {
                b.BackColor = CPanneau;
                b.ForeColor = COr;
                b.FlatAppearance.BorderColor = COr;
            }
        }

        // =====================================================================
        //  CHARGEMENT
        // =====================================================================
        private void Charger()
        {
            try
            {
                _chargement = true;
                using var cn = DatabaseHelper.OuvrirConnexion();
                ChargerTicket(cn);
                ChargerAgents(cn);
                ChargerPieces(cn);
                ChargerFil(cn);
                ChargerDecision(cn);
                MettreAJourEtat();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Impossible de charger le ticket : " + ex.Message, "Erreur",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _chargement = false;
            }
        }

        private void ChargerTicket(SqliteConnection cn)
        {
            using var cmd = cn.CreateCommand();
            cmd.CommandText = @"
                SELECT t.reference, t.description, t.statut, t.priorite, t.dateCreation,
                       m.libelle, u.prenom || ' ' || u.nom, u.email,
                       c.idCommande, c.dateCommande, c.montant,
                       t.idAgent, a.prenom || ' ' || a.nom
                FROM sav_ticket t
                JOIN sav_motif m   ON m.idMotif = t.idMotif
                JOIN utilisateur u ON u.idUtilisateur = t.idUtilisateur
                JOIN commande c    ON c.idCommande = t.idCommande
                LEFT JOIN utilisateur a ON a.idUtilisateur = t.idAgent
                WHERE t.idTicket = @id";
            cmd.Parameters.AddWithValue("@id", _idTicket);
            using var r = cmd.ExecuteReader();
            if (!r.Read()) throw new InvalidOperationException("Ticket introuvable.");

            _reference = r.GetString(0);
            _description = r.GetString(1);
            _statut = r.GetString(2);
            _priorite = r.GetString(3);
            _dateCreation = r.GetString(4);
            _client = r.GetString(6);
            _idAgent = r.IsDBNull(11) ? null : r.GetInt64(11);
            _nomAgent = r.IsDBNull(12) ? null : r.GetString(12);

            Text = $"Ticket {_reference}";
            lblRef.Text = _reference;
            lblMeta.Text =
                $"{_client} ({r.GetString(7)})  ·  {r.GetString(5)}\n" +
                $"Commande n°{r.GetInt64(8)} du {Fmt(r.GetString(9), false)}  ·  {r.GetDouble(10):0.00} €  ·  " +
                $"Ticket créé le {Fmt(_dateCreation)}";
        }

        private void ChargerAgents(SqliteConnection cn)
        {
            _idsAgents.Clear();
            cboAgent.Items.Clear();
            using var cmd = cn.CreateCommand();
            cmd.CommandText = @"SELECT idUtilisateur, prenom || ' ' || nom, role
                                FROM utilisateur WHERE role IN ('agent','admin') ORDER BY nom";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                _idsAgents.Add(r.GetInt64(0));
                cboAgent.Items.Add($"{r.GetString(1)} ({r.GetString(2)})");
            }
        }

        private void ChargerPieces(SqliteConnection cn)
        {
            foreach (var pb in flowPieces.Controls.OfType<PictureBox>().ToList())
            {
                pb.Image?.Dispose();
                pb.Dispose();
            }
            flowPieces.Controls.Clear();
            _nbPieces = 0;

            using var cmd = cn.CreateCommand();
            cmd.CommandText = @"SELECT nomStockage, nomOriginal, tailleOctets
                                FROM sav_piece_jointe WHERE idTicket = @id ORDER BY idPiece";
            cmd.Parameters.AddWithValue("@id", _idTicket);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                _nbPieces++;
                string chemin = UploadService.CheminComplet(r.GetString(0));
                string nom = r.GetString(1);

                var vignette = new PictureBox
                {
                    Size = new Size(84, 84),
                    BackColor = CCarte,
                    Margin = new Padding(0, 0, 10, 0),
                    Cursor = Cursors.Hand,
                    Image = Miniature(chemin, 84)
                };
                infoBulle.SetToolTip(vignette, $"{nom} ({r.GetInt64(2) / 1024} Ko)");
                vignette.Click += (s, e) => { if (File.Exists(chemin)) AfficherApercu(chemin, nom); };
                flowPieces.Controls.Add(vignette);
            }
            flowPieces.Controls.Add(btnJoindre);
            lblPieces.Text = $"PIÈCES JOINTES ({_nbPieces}/{UploadService.NbMax})";
        }

        /// <summary>Affiche la photo en grand par-dessus le ticket, avec un bouton de retour (pas de nouvelle fenêtre).</summary>
        private void AfficherApercu(string chemin, string nom)
        {
            var voile = new Panel
            {
                Location = Point.Empty,
                Size = ClientSize,
                BackColor = CFond,
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };
            var pb = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, BackColor = CFond };
            using (var fs = File.OpenRead(chemin))
            using (var img = Image.FromStream(fs))
                pb.Image = new Bitmap(img);   // copie : le fichier n'est pas verrouillé

            var barre = new Panel { Dock = DockStyle.Top, Height = 56, BackColor = CPanneau };
            var btn = new BoutonOr
            {
                Text = "‹  Retour au ticket",
                Width = 190,
                Height = 34,
                Location = new Point(24, 11),
                FlatStyle = FlatStyle.Flat,
                BackColor = CPanneau,
                ForeColor = COr,
                Font = FGras,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = COr;
            var titre = new Label { Text = nom, ForeColor = CTexteSec, AutoSize = true, Location = new Point(236, 19) };
            btn.Click += (s, e) =>
            {
                Controls.Remove(voile);
                pb.Image?.Dispose();
                voile.Dispose();
            };
            barre.Controls.AddRange(new Control[] { btn, titre });
            voile.Controls.Add(pb);
            voile.Controls.Add(barre);
            Controls.Add(voile);
            voile.BringToFront();
        }

        private static Image? Miniature(string chemin, int taille)
        {
            try
            {
                if (!File.Exists(chemin)) return null;
                using var fs = File.OpenRead(chemin);
                using var img = Image.FromStream(fs);
                var bmp = new Bitmap(taille, taille);
                using var g = Graphics.FromImage(bmp);
                g.Clear(Color.FromArgb(34, 30, 26));
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                float ratio = Math.Min((float)taille / img.Width, (float)taille / img.Height);
                int w = (int)(img.Width * ratio), h = (int)(img.Height * ratio);
                g.DrawImage(img, (taille - w) / 2, (taille - h) / 2, w, h);
                return bmp;
            }
            catch { return null; }
        }

        private void Joindre()
        {
            using var dlg = new OpenFileDialog
            {
                Title = "Choisir une photo justificative",
                Filter = "Images (*.jpg;*.jpeg;*.png;*.webp)|*.jpg;*.jpeg;*.png;*.webp|Tous les fichiers (*.*)|*.*"
            };
            if (dlg.ShowDialog(this) != DialogResult.OK) return;

            var (ok, message) = UploadService.Ajouter(_idTicket, dlg.FileName);
            if (!ok)
            {
                MessageBox.Show(message, "Pièce jointe refusée", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            Charger();
        }

        private void ChargerFil(SqliteConnection cn)
        {
            fil.Clear();

            // Chronologie complète : messages + changements de statut, triés par date
            var evenements = new List<(DateTime Date, int Ordre, Action Dessiner)>();

            // Le message initial du client est la description saisie à la création
            DateTime.TryParse(_dateCreation, out var dCreation);
            evenements.Add((dCreation, 0, () => AjouterMessage(_client, "client", _dateCreation, _description)));

            using (var cmd = cn.CreateCommand())
            {
                cmd.CommandText = @"
                    SELECT m.dateEnvoi, m.roleAuteur, u.prenom || ' ' || u.nom, m.contenu
                    FROM sav_message m
                    JOIN utilisateur u ON u.idUtilisateur = m.idUtilisateur
                    WHERE m.idTicket = @id
                    ORDER BY m.dateEnvoi, m.idMessage";
                cmd.Parameters.AddWithValue("@id", _idTicket);
                using var r = cmd.ExecuteReader();
                int n = 1;
                while (r.Read())
                {
                    string date = r.GetString(0), role = r.GetString(1), auteur = r.GetString(2), contenu = r.GetString(3);
                    DateTime.TryParse(date, out var d);
                    evenements.Add((d, n++, () => AjouterMessage(auteur, role, date, contenu)));
                }
            }

            using (var cmd = cn.CreateCommand())
            {
                cmd.CommandText = @"SELECT dateChangement, statutPrecedent, statutNouveau
                                    FROM sav_historique_statut WHERE idTicket = @id
                                    ORDER BY dateChangement, idHistorique";
                cmd.Parameters.AddWithValue("@id", _idTicket);
                using var r = cmd.ExecuteReader();
                int n = 1000;
                while (r.Read())
                {
                    string date = r.GetString(0);
                    string avant = r.IsDBNull(1) ? "—" : r.GetString(1);
                    string apres = r.GetString(2);
                    DateTime.TryParse(date, out var d);
                    evenements.Add((d, n++, () => AjouterEvenement(date, $"Statut : {avant} → {apres}")));
                }
            }

            foreach (var ev in evenements.OrderBy(x => x.Date).ThenBy(x => x.Ordre))
                ev.Dessiner();

            fil.SelectionStart = fil.TextLength;
            fil.ScrollToCaret();
        }

        private void AjouterEvenement(string date, string texte)
        {
            fil.SelectionStart = fil.TextLength;
            fil.SelectionLength = 0;
            fil.SelectionColor = CTexteSec;
            fil.SelectionFont = new Font("Segoe UI", 9f, FontStyle.Italic);
            fil.AppendText($"— {Fmt(date)} · {texte} —\n\n");
        }

        private void AjouterMessage(string auteur, string role, string date, string contenu)
        {
            fil.SelectionStart = fil.TextLength;
            fil.SelectionLength = 0;
            fil.SelectionColor = role == "agent" ? COr : CBleu;
            fil.SelectionFont = FGras;
            fil.AppendText($"{auteur} · {(role == "agent" ? "Agent SAV" : "Client")} · {Fmt(date)}\n");

            fil.SelectionStart = fil.TextLength;
            fil.SelectionLength = 0;
            fil.SelectionColor = CTexte;
            fil.SelectionFont = FNormal;
            fil.AppendText(contenu + "\n\n");   // texte brut : pas d'interprétation HTML, pas de risque XSS
        }

        private void ChargerDecision(SqliteConnection cn)
        {
            _idDecision = null;
            _retourEnAttente = false;
            _texteDecision = "";

            using var cmd = cn.CreateCommand();
            cmd.CommandText = @"
                SELECT idDecision, typeDecision, motivation, dateDecision, retourRequis, dateLimite, statutRetour
                FROM sav_decision WHERE idTicket = @id
                ORDER BY idDecision DESC LIMIT 1";
            cmd.Parameters.AddWithValue("@id", _idTicket);
            using var r = cmd.ExecuteReader();
            if (!r.Read()) return;

            _idDecision = r.GetInt64(0);
            int idx = Array.IndexOf(TypesValeurs, r.GetString(1));
            string libelle = idx >= 0 ? TypesLibelles[idx] : r.GetString(1);

            var sb = new StringBuilder();
            sb.AppendLine($"Dernière décision : {libelle}");
            sb.AppendLine($"Enregistrée le {Fmt(r.GetString(3))}");
            if (!r.IsDBNull(2)) sb.AppendLine($"Justification : {r.GetString(2)}");

            bool retour = r.GetInt64(4) == 1;
            string? statutRetour = r.IsDBNull(6) ? null : r.GetString(6);
            if (retour)
            {
                sb.AppendLine(statutRetour == "recu"
                    ? "Retour : reçu"
                    : $"Retour attendu avant le {(r.IsDBNull(5) ? "?" : Fmt(r.GetString(5), false))}");
            }
            _retourEnAttente = retour && statutRetour == "en_attente";
            _texteDecision = sb.ToString().TrimEnd();
        }

        // =====================================================================
        //  ÉTAT DE L'INTERFACE (règles 6.3 / 6.4)
        // =====================================================================
        private static string[] Transitions(string statut) => statut switch
        {
            "Ouvert" => new[] { "En cours" },              // prise en charge
            "En cours" => new[] { "En attente client" },    // "Résolu" passe par la décision
            "Résolu" => new[] { "Clos" },
            _ => Array.Empty<string>()                      // "En attente client" : le client doit répondre ; "Clos" : terminal
        };

        private static Color CouleurStatut(string statut) => statut switch
        {
            "Ouvert" => COr,
            "En cours" => CBleu,
            "En attente client" => CViolet,
            "Résolu" => CSucces,
            _ => CGris
        };

        private void MettreAJourEtat()
        {
            lblStatut.Text = "● " + _statut;
            lblStatut.ForeColor = CouleurStatut(_statut);

            cboPriorite.SelectedItem = _priorite;
            cboPriorite.Enabled = _statut != "Clos";

            cboTransition.Items.Clear();
            foreach (var t in Transitions(_statut)) cboTransition.Items.Add(t);
            bool aTransition = cboTransition.Items.Count > 0;
            if (aTransition) cboTransition.SelectedIndex = 0;
            cboTransition.Enabled = aTransition;
            btnStatut.Enabled = aTransition;

            bool ouvert = _statut != "Clos";
            txtReponse.Enabled = ouvert;
            btnEnvoyer.Enabled = ouvert;
            cboModeles.Enabled = ouvert;

            bool peutDecider = _statut == "En cours" && !_retourEnAttente;
            cboType.Enabled = peutDecider;
            txtMotivation.Enabled = peutDecider;
            btnDecision.Enabled = peutDecider;
            MajRetour();

            lblAideDecision.Text = peutDecider ? "" :
                _retourEnAttente ? "Le ticket reste « En cours » jusqu'à la réception du retour du produit." :
                _statut == "En attente client" ? "En attente de la réponse du client." :
                _statut == "Résolu" ? "Décision enregistrée : le ticket sera clos automatiquement 7 jours après sa résolution." :
                _statut == "Clos" ? "Ticket clos : plus aucune modification possible." :
                "Une décision peut être enregistrée lorsque le ticket est « En cours ».";

            lblAgent.Text = _nomAgent ?? "Non assigné";
            lblAgent.ForeColor = _nomAgent == null ? CTexteSec : CTexte;
            cboAgent.SelectedIndex = _idAgent is long ida ? _idsAgents.IndexOf(ida) : -1;
            cboAgent.Enabled = _statut != "Clos";
            btnAssigner.Enabled = _statut != "Clos";
            btnJoindre.Enabled = _statut != "Clos" && _nbPieces < UploadService.NbMax;

            lblDecision.Text = _texteDecision;
            btnReception.Visible = _retourEnAttente && _statut == "En cours";
        }

        private void MajRetour()
        {
            chkRetour.Enabled = cboType.Enabled && cboType.SelectedIndex is 0 or 1;
            if (!chkRetour.Enabled) chkRetour.Checked = false;
        }

        // =====================================================================
        //  ACTIONS
        // =====================================================================
        private void EnvoyerMessage()
        {
            string texte = txtReponse.Text.Trim();
            if (texte.Length == 0) return;

            bool ok = Executer((cn, tx) =>
            {
                string now = Maintenant();
                int agent = Session.Courant!.IdUtilisateur;

                // roleAuteur est limité à 'client' / 'agent' par le CHECK : l'admin écrit en tant qu'agent
                Cmd(cn, tx, @"INSERT INTO sav_message (idTicket, idUtilisateur, contenu, roleAuteur, dateEnvoi, lu)
                              VALUES (@id, @u, @c, 'agent', @now, 0)",
                    ("@id", _idTicket), ("@u", agent), ("@c", texte), ("@now", now));

                // KPI : date de première réponse ; assignation à l'agent s'il n'y en a pas encore
                Cmd(cn, tx, @"UPDATE sav_ticket
                              SET datePremiereReponse = COALESCE(datePremiereReponse, @now),
                                  idAgent = COALESCE(idAgent, @u)
                              WHERE idTicket = @id",
                    ("@id", _idTicket), ("@u", agent), ("@now", now));

                if (_statut == "Ouvert") ChangerStatut(cn, tx, "En cours");
            });
            if (ok)
            {
                txtReponse.Clear();
                PremiumServices.Journaliser("Message envoyé au client", _reference, Session.Courant?.IdUtilisateur);
            }
        }

        private void AppliquerStatut()
        {
            if (cboTransition.SelectedItem is not string nouveau) return;

            if (nouveau == "Clos" &&
                MessageBox.Show("Clôturer ce ticket ? Cette action est irréversible.", "Confirmation",
                                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            bool ok = Executer((cn, tx) =>
            {
                ChangerStatut(cn, tx, nouveau);
                if (nouveau == "En cours")
                    Cmd(cn, tx, "UPDATE sav_ticket SET idAgent = COALESCE(idAgent, @u) WHERE idTicket = @id",
                        ("@u", Session.Courant!.IdUtilisateur), ("@id", _idTicket));
            });
            if (ok) PremiumServices.Journaliser("Changement de statut", $"{_reference} → {nouveau}", Session.Courant?.IdUtilisateur);
        }

        private void ChangerPriorite()
        {
            if (_chargement || cboPriorite.SelectedItem is not string p || p == _priorite) return;
            Executer((cn, tx) =>
                Cmd(cn, tx, "UPDATE sav_ticket SET priorite = @p WHERE idTicket = @id", ("@p", p), ("@id", _idTicket)));
        }

        private void Reassigner()
        {
            if (Session.Courant?.Role != "admin") return;   // contrôle côté code, pas seulement côté interface

            int i = cboAgent.SelectedIndex;
            if (i < 0)
            {
                MessageBox.Show("Choisissez l'agent à qui confier le ticket.", "Réassignation",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            long idAgent = _idsAgents[i];
            if (idAgent == _idAgent) return;   // rien à changer

            Executer((cn, tx) =>
                Cmd(cn, tx, "UPDATE sav_ticket SET idAgent = @a WHERE idTicket = @id",
                    ("@a", idAgent), ("@id", _idTicket)));
        }

        private void EnregistrerDecision()
        {
            int i = cboType.SelectedIndex;
            if (i < 0) return;
            string type = TypesValeurs[i];
            string motivation = txtMotivation.Text.Trim();

            if (type == "Refus")
            {
                if (motivation.Length == 0)
                {
                    MessageBox.Show("Une justification est obligatoire pour un refus.", "Décision",
                                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (MessageBox.Show("Enregistrer un refus ? Cette action est irréversible.", "Confirmation",
                                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                    return;
            }

            bool retour = chkRetour.Enabled && chkRetour.Checked;

            bool ok = Executer((cn, tx) =>
            {
                Cmd(cn, tx, @"INSERT INTO sav_decision
                                (idTicket, dateDecision, statutRetour, typeDecision, motivation, retourRequis, dateLimite)
                              VALUES (@id, @now, @sr, @t, @m, @r, @dl)",
                    ("@id", _idTicket),
                    ("@now", Maintenant()),
                    ("@sr", retour ? "en_attente" : null),
                    ("@t", type),
                    ("@m", motivation.Length == 0 ? null : motivation),
                    ("@r", retour ? 1 : 0),
                    ("@dl", retour ? DateTime.Now.AddDays(14).ToString("yyyy-MM-dd") : null));

                // Sans retour physique : le ticket passe en "Résolu" (départ du délai de 7 jours).
                // Avec retour : il reste "En cours" jusqu'à confirmation de réception (règle 6.4).
                if (!retour) ChangerStatut(cn, tx, "Résolu");
            });

            if (ok)
            {
                txtMotivation.Clear();
                PremiumServices.Journaliser("Décision enregistrée", $"{_reference} : {type}", Session.Courant?.IdUtilisateur);
            }
        }

        private void ConfirmerReception()
        {
            if (_idDecision is null) return;
            long idDecision = _idDecision.Value;

            Executer((cn, tx) =>
            {
                Cmd(cn, tx, @"UPDATE sav_decision SET dateReceptionRetour = @now, statutRetour = 'recu'
                              WHERE idDecision = @d",
                    ("@now", Maintenant()), ("@d", idDecision));
                ChangerStatut(cn, tx, "Résolu");
            });
        }

        // =====================================================================
        //  OUTILS BASE DE DONNÉES
        // =====================================================================
        /// <summary>Change le statut, renseigne les dates et écrit l'historique (traçabilité).</summary>
        private void ChangerStatut(SqliteConnection cn, SqliteTransaction tx, string nouveau)
        {
            string now = Maintenant();

            Cmd(cn, tx, @"UPDATE sav_ticket
                          SET statut = @n,
                              dateResolution = CASE WHEN @n = 'Résolu' THEN @now ELSE dateResolution END,
                              dateCloture    = CASE WHEN @n = 'Clos'   THEN @now ELSE dateCloture END
                          WHERE idTicket = @id",
                ("@n", nouveau), ("@now", now), ("@id", _idTicket));

            Cmd(cn, tx, @"INSERT INTO sav_historique_statut (idTicket, statutPrecedent, statutNouveau, dateChangement)
                          VALUES (@id, @old, @n, @now)",
                ("@id", _idTicket), ("@old", _statut), ("@n", nouveau), ("@now", now));

            _statut = nouveau;
        }

        /// <summary>Exécute des écritures dans une transaction, puis recharge l'écran.</summary>
        private bool Executer(Action<SqliteConnection, SqliteTransaction> action)
        {
            try
            {
                using (var cn = DatabaseHelper.OuvrirConnexion())
                using (var tx = cn.BeginTransaction())
                {
                    action(cn, tx);
                    tx.Commit();
                }
                Charger();
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Opération impossible : " + ex.Message, "Erreur",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
                Charger();   // revient à l'état réel de la base
                return false;
            }
        }

        private static void Cmd(SqliteConnection cn, SqliteTransaction tx, string sql, params (string nom, object? valeur)[] ps)
        {
            using var cmd = cn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = sql;
            foreach (var (nom, valeur) in ps)
                cmd.Parameters.AddWithValue(nom, valeur ?? DBNull.Value);   // requêtes toujours paramétrées
            cmd.ExecuteNonQuery();
        }

        private static string Maintenant() => DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

        private static string Fmt(string iso, bool avecHeure = true) =>
            DateTime.TryParse(iso, out var d) ? d.ToString(avecHeure ? "dd/MM/yyyy HH:mm" : "dd/MM/yyyy") : iso;
    }
    /// <summary>Liste déroulante au thème sombre (la ComboBox standard reste blanche).</summary>
    public class DarkCombo : ComboBox
    {
        private static readonly Color Fond = Color.FromArgb(34, 30, 26);
        private static readonly Color Bord = Color.FromArgb(58, 51, 43);
        private static readonly Color Or = Color.FromArgb(201, 169, 110);
        private static readonly Color Grise = Color.FromArgb(120, 115, 108);

        [System.ComponentModel.Browsable(false)]
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public string PlaceholderTexte { get; set; } = "";

        public DarkCombo()
        {
            DropDownStyle = ComboBoxStyle.DropDownList;
            DrawMode = DrawMode.OwnerDrawFixed;
            ItemHeight = 26;
            FlatStyle = FlatStyle.Flat;
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (IsHandleCreated && m.Msg is 0xF or 0x14 or 0x85 or 0x7 or 0x8 or 0x202)   // peinture, focus, clic : on redessine par-dessus
            {
                using var g = Graphics.FromHwnd(Handle);
                Dessiner(g);
            }
        }

        private void Dessiner(Graphics g)
        {
            g.Clear(Fond);
            using (var pen = new Pen(Enabled ? Bord : Color.FromArgb(45, 40, 35)))
                g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);

            TextRenderer.DrawText(g, SelectedItem?.ToString() ?? PlaceholderTexte, Font,
                new Rectangle(8, 0, Width - 30, Height),
                Enabled && SelectedItem != null ? ForeColor : Grise,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);

            int cx = Width - 16, cy = Height / 2;
            using var br = new SolidBrush(Enabled ? Or : Grise);
            g.FillPolygon(br, new[] { new Point(cx - 4, cy - 2), new Point(cx + 4, cy - 2), new Point(cx, cy + 3) });
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            bool sel = (e.State & DrawItemState.Selected) != 0 && (e.State & DrawItemState.ComboBoxEdit) == 0;
            using var b = new SolidBrush(sel ? Color.FromArgb(70, 60, 45) : Fond);
            e.Graphics.FillRectangle(b, e.Bounds);
            TextRenderer.DrawText(e.Graphics, Items[e.Index]?.ToString() ?? "", Font,
                new Rectangle(e.Bounds.X + 6, e.Bounds.Y, e.Bounds.Width - 6, e.Bounds.Height),
                ForeColor, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
        }

        protected override void OnSelectedIndexChanged(EventArgs e) { base.OnSelectedIndexChanged(e); Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
    }
    /// <summary>Diagramme à barres horizontales dessiné à la main (aucune bibliothèque).</summary>
    public class BarresPanel : Panel
    {
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public List<(string Libelle, long Valeur, Color Couleur)> Donnees { get; set; } = new();

        public BarresPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Color.FromArgb(34, 30, 26);
            Font = new Font("Segoe UI", 10f);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            var texte = Color.FromArgb(245, 239, 230);

            if (Donnees.Count == 0)
            {
                TextRenderer.DrawText(g, "Aucune donnée", Font, new Point(12, 12), Color.FromArgb(167, 159, 148));
                return;
            }

            long max = Math.Max(1, Donnees.Max(d => d.Valeur));
            int labelW = 170, y = 12;
            int largeurMax = Math.Max(20, Width - labelW - 80);

            foreach (var d in Donnees)
            {
                TextRenderer.DrawText(g, d.Libelle, Font, new Rectangle(12, y, labelW - 8, 28), texte,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);

                int w = Math.Max(6, (int)(largeurMax * d.Valeur / (double)max));
                using (var b = new SolidBrush(d.Couleur))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    using var chemin = Formes.RectArrondi(new Rectangle(labelW, y + 4, w, 20), 8);
                    g.FillPath(b, chemin);
                }

                TextRenderer.DrawText(g, d.Valeur.ToString(), Font, new Point(labelW + w + 8, y + 4), texte);
                y += 40;
            }
        }
    }

    /// <summary>Tableau de bord administrateur : indicateurs et répartitions (cahier des charges 2.3 / 5.3).</summary>
    public class FormTableauDeBord : Form
    {
        private static readonly Color CFond = Theme.FondSombre;
        private static readonly Color CPanneau = Theme.SurfaceSombre;
        private static readonly Color CCarte = Theme.CarteSombre;
        private static readonly Color COr = Theme.OrChampagne;
        private static readonly Color CTexte = Theme.TexteClair;
        private static readonly Color CTexteSec = Theme.GrisChaud;

        private readonly Label[] _valeurs = new Label[5];
        private readonly BarresPanel barresMotif = new() { Dock = DockStyle.Fill };
        private readonly BarresPanel barresStatut = new() { Dock = DockStyle.Fill };

        public FormTableauDeBord()
        {
            Text = "Tableau de bord";
            BarreSombre.Appliquer(this);
            BackColor = CFond;
            ForeColor = CTexte;
            Font = new Font("Segoe UI", 10f);
            ClientSize = new Size(1120, 640);
            MinimumSize = new Size(800, 560);
            StartPosition = FormStartPosition.CenterParent;

            // ----- Cartes d'indicateurs -----
            var haut = new Panel { Dock = DockStyle.Top, Height = 190, BackColor = CFond };
            haut.Controls.Add(new Label
            {
                Text = "Tableau de bord",
                Font = new Font("Georgia", 22f, FontStyle.Bold),
                ForeColor = COr,
                AutoSize = true,
                Location = new Point(28, 16)
            });
            string[] noms = { "Tickets au total", "Délai moyen 1re réponse", "Taux de résolution", "P1 en traitement", "Alertes SLA" };
            for (int i = 0; i < 5; i++)
            {
                var carte = new Panel { Size = new Size(200, 76), Location = new Point(30 + i * 210, 84), BackColor = CCarte };
                carte.Controls.Add(new Panel { Dock = DockStyle.Left, Width = 4, BackColor = COr });
                _valeurs[i] = new Label
                {
                    Text = "–",
                    Font = new Font("Georgia", 20f, FontStyle.Bold),
                    ForeColor = CTexte,
                    AutoSize = true,
                    Location = new Point(18, 6)
                };
                carte.Controls.Add(_valeurs[i]);
                carte.Controls.Add(new Label
                {
                    Text = noms[i],
                    ForeColor = CTexteSec,
                    Font = new Font("Segoe UI", 9f),
                    AutoSize = true,
                    Location = new Point(20, 50)
                });
                haut.Controls.Add(carte);
            }

            // ----- Deux diagrammes côte à côte -----
            var grille = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(28, 0, 28, 24),
                BackColor = CFond
            };
            grille.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            grille.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            grille.Controls.Add(Bloc("RÉPARTITION PAR MOTIF", barresMotif), 0, 0);
            grille.Controls.Add(Bloc("RÉPARTITION PAR STATUT", barresStatut), 1, 0);

            Controls.Add(grille);
            Controls.Add(haut);
            Load += (s, e) => Charger();
        }

        private Panel Bloc(string titre, Control contenu)
        {
            var p = new Panel { Dock = DockStyle.Fill, BackColor = CPanneau, Padding = new Padding(16), Margin = new Padding(0, 0, 12, 0) };
            var t = new Label
            {
                Text = titre,
                Dock = DockStyle.Top,
                Height = 30,
                ForeColor = COr,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };
            p.Controls.Add(contenu);
            p.Controls.Add(t);
            return p;
        }

        private void Charger()
        {
            try
            {
                using var cn = DatabaseHelper.OuvrirConnexion();

                long Scalaire(string sql)
                {
                    using var c = cn.CreateCommand();
                    c.CommandText = sql;
                    return Convert.ToInt64(c.ExecuteScalar() ?? 0);
                }

                long total = Scalaire("SELECT COUNT(*) FROM sav_ticket");
                long termines = Scalaire("SELECT COUNT(*) FROM sav_ticket WHERE statut IN ('Résolu','Clos')");
                long p1 = Scalaire("SELECT COUNT(*) FROM sav_ticket WHERE priorite = 'P1' AND statut NOT IN ('Résolu','Clos')");

                // Délai moyen de première réponse (KPI cible : < 24 h)
                var heures = new List<double>();
                using (var c = cn.CreateCommand())
                {
                    c.CommandText = "SELECT dateCreation, datePremiereReponse FROM sav_ticket WHERE datePremiereReponse IS NOT NULL";
                    using var r = c.ExecuteReader();
                    while (r.Read())
                        if (DateTime.TryParse(r.GetString(0), out var a) && DateTime.TryParse(r.GetString(1), out var b))
                            heures.Add((b - a).TotalHours);
                }

                _valeurs[0].Text = total.ToString();
                _valeurs[1].Text = heures.Count == 0 ? "–" : $"{heures.Average():0.#} h";
                _valeurs[2].Text = total == 0 ? "–" : $"{100.0 * termines / total:0} %";
                _valeurs[3].Text = p1.ToString();

                // Alertes SLA : tickets sans 1re réponse déjà en retard ou sur le point de l'être (règle 6.1)
                int alertes = 0;
                using (var c = cn.CreateCommand())
                {
                    c.CommandText = @"SELECT t.dateCreation, m.delaiReponseH, t.datePremiereReponse, t.statut
                                      FROM sav_ticket t JOIN sav_motif m ON m.idMotif = t.idMotif";
                    using var r = c.ExecuteReader();
                    while (r.Read())
                    {
                        if (!DateTime.TryParse(r.GetString(0), out var cree)) continue;
                        DateTime? rep = null;
                        if (!r.IsDBNull(2) && DateTime.TryParse(r.GetString(2), out var dRep)) rep = dRep;
                        if (SlaService.EstAlerte(SlaService.Etat(cree, (int)r.GetInt64(1), rep, r.GetString(3)))) alertes++;
                    }
                }
                _valeurs[4].Text = alertes.ToString();
                _valeurs[4].ForeColor = alertes > 0 ? Color.FromArgb(230, 90, 90) : CTexte;

                // Par motif
                barresMotif.Donnees.Clear();
                using (var c = cn.CreateCommand())
                {
                    c.CommandText = @"SELECT m.libelle, COUNT(*) FROM sav_ticket t
                                      JOIN sav_motif m ON m.idMotif = t.idMotif
                                      GROUP BY m.idMotif ORDER BY COUNT(*) DESC";
                    using var r = c.ExecuteReader();
                    while (r.Read()) barresMotif.Donnees.Add((r.GetString(0), r.GetInt64(1), COr));
                }

                // Par statut
                barresStatut.Donnees.Clear();
                var couleurs = new Dictionary<string, Color>
                {
                    ["Ouvert"] = COr,
                    ["En cours"] = Color.FromArgb(111, 168, 220),
                    ["En attente client"] = Color.FromArgb(181, 146, 217),
                    ["Résolu"] = Color.FromArgb(111, 175, 139),
                    ["Clos"] = Color.FromArgb(138, 143, 152)
                };
                var parStatut = new Dictionary<string, long>();
                using (var c = cn.CreateCommand())
                {
                    c.CommandText = "SELECT statut, COUNT(*) FROM sav_ticket GROUP BY statut";
                    using var r = c.ExecuteReader();
                    while (r.Read()) parStatut[r.GetString(0)] = r.GetInt64(1);
                }
                foreach (var kv in couleurs)
                    barresStatut.Donnees.Add((kv.Key, parStatut.TryGetValue(kv.Key, out var n) ? n : 0, kv.Value));

                barresMotif.Invalidate();
                barresStatut.Invalidate();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Impossible de charger le tableau de bord : " + ex.Message, "Erreur",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
    /// <summary>Gestion des motifs de réclamation (administrateur) : ajout, modification, désactivation.</summary>
    public class FormMotifs : Form
    {
        private static readonly Color CFond = Theme.FondSombre;
        private static readonly Color CPanneau = Theme.SurfaceSombre;
        private static readonly Color CCarte = Theme.CarteSombre;
        private static readonly Color CBordure = Theme.BordureSombre;
        private static readonly Color COr = Theme.OrChampagne;
        private static readonly Color CTexte = Theme.TexteClair;
        private static readonly Color CTexteSec = Theme.GrisChaud;
        private static readonly Color CSucces = Color.FromArgb(111, 175, 139);

        // Matrice de priorité et SLA (cahier des charges 6.2)
        private static readonly string[] Categories =
        {
            "Produit endommagé / défectueux", "Colis perdu / non reçu", "Erreur de référence livrée",
            "Colis en retard", "Produit non conforme à la description", "Autre / question générale"
        };
        private static readonly (string Priorite, int Heures)[] Regles =
            { ("P1", 4), ("P1", 4), ("P2", 12), ("P2", 24), ("P2", 24), ("P3", 48) };
        private readonly DataGridView grille = new();
        private readonly TextBox txtLibelle = new();
        private readonly DarkCombo cboCategorie = new();
        private readonly DarkCombo cboPriorite = new();
        private readonly NumericUpDown numDelai = new();
        private readonly CheckBox chkActif = new();
        private readonly Label lblTitreForm = new();
        private readonly Label lblEtat = new();
        private readonly BoutonOr btnEnregistrer = new();
        private readonly BoutonOr btnNouveau = new();

        private long? _idSel;
        private bool _chargement;

        public FormMotifs()
        {
            Text = "Gestion des motifs";
            BarreSombre.Appliquer(this);
            BackColor = CFond;
            ForeColor = CTexte;
            Font = new Font("Segoe UI", 10f);
            ClientSize = new Size(1240, 640);
            MinimumSize = new Size(900, 560);
            StartPosition = FormStartPosition.CenterParent;

            // ----- Formulaire (droite) -----
            var droite = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                Width = 370,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = CPanneau,
                Padding = new Padding(24, 24, 24, 16)
            };

            lblTitreForm.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            lblTitreForm.ForeColor = COr;
            lblTitreForm.AutoSize = true;
            droite.Controls.Add(lblTitreForm);

            droite.Controls.Add(Etiquette("LIBELLÉ AFFICHÉ AU CLIENT"));
            txtLibelle.Width = 320;
            txtLibelle.MaxLength = 100;
            txtLibelle.BackColor = CCarte;
            txtLibelle.ForeColor = CTexte;
            txtLibelle.BorderStyle = BorderStyle.FixedSingle;
            droite.Controls.Add(txtLibelle);

            droite.Controls.Add(Etiquette("CATÉGORIE (MATRICE DE PRIORITÉ)"));
            PreparerCombo(cboCategorie, Categories);
            cboCategorie.SelectedIndexChanged += (s, e) =>
            {
                int i = cboCategorie.SelectedIndex;
                if (_chargement || i < 0 || i >= Regles.Length) return;
                cboPriorite.SelectedItem = Regles[i].Priorite;    // pré-remplit selon la matrice 6.2
                numDelai.Value = Regles[i].Heures;
            };
            droite.Controls.Add(cboCategorie);

            droite.Controls.Add(Etiquette("PRIORITÉ PAR DÉFAUT"));
            PreparerCombo(cboPriorite, "P1", "P2", "P3");
            droite.Controls.Add(cboPriorite);

            droite.Controls.Add(Etiquette("DÉLAI DE 1RE RÉPONSE (HEURES OUVRÉES)"));
            numDelai.Width = 320;
            numDelai.Minimum = 1;
            numDelai.Maximum = 240;
            numDelai.Value = 24;
            numDelai.BackColor = CCarte;
            numDelai.ForeColor = CTexte;
            numDelai.BorderStyle = BorderStyle.FixedSingle;
            droite.Controls.Add(numDelai);
            chkActif.Text = "Motif actif (proposé aux clients)";
            chkActif.AutoSize = true;
            chkActif.ForeColor = CTexteSec;
            chkActif.Margin = new Padding(0, 16, 0, 4);
            droite.Controls.Add(chkActif);

            StyleBouton(btnEnregistrer, true);
            btnEnregistrer.Click += (s, e) => Enregistrer();
            droite.Controls.Add(btnEnregistrer);

            StyleBouton(btnNouveau, false);
            btnNouveau.Text = "Nouveau motif";
            btnNouveau.Click += (s, e) => Nouveau();
            droite.Controls.Add(btnNouveau);

            lblEtat.AutoSize = true;
            lblEtat.MaximumSize = new Size(320, 0);
            lblEtat.ForeColor = CSucces;
            lblEtat.Margin = new Padding(0, 10, 0, 0);
            droite.Controls.Add(lblEtat);

            // ----- Liste (gauche) -----
            var entete = new Panel { Dock = DockStyle.Top, Height = 90, BackColor = CFond };
            entete.Controls.Add(new Label
            {
                Text = "Motifs de réclamation",
                Font = new Font("Georgia", 22f, FontStyle.Bold),
                ForeColor = COr,
                AutoSize = true,
                Location = new Point(28, 16)
            });
            entete.Controls.Add(new Label
            {
                Text = "Cliquez sur un motif pour le modifier. Un motif désactivé n'est plus proposé.",
                ForeColor = CTexteSec,
                AutoSize = true,
                Location = new Point(30, 58)
            });

            grille.Dock = DockStyle.Fill;
            grille.ReadOnly = true;
            grille.AllowUserToAddRows = false;
            grille.AllowUserToResizeRows = false;
            grille.RowHeadersVisible = false;
            grille.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grille.MultiSelect = false;
            grille.BorderStyle = BorderStyle.None;
            grille.BackgroundColor = CFond;
            grille.GridColor = CBordure;
            grille.EnableHeadersVisualStyles = false;
            grille.ColumnHeadersHeight = 40;
            grille.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            grille.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            grille.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grille.ColumnHeadersDefaultCellStyle.BackColor = CPanneau;
            grille.ColumnHeadersDefaultCellStyle.ForeColor = COr;
            grille.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            grille.ColumnHeadersDefaultCellStyle.SelectionBackColor = CPanneau;
            grille.ColumnHeadersDefaultCellStyle.Padding = new Padding(10, 0, 10, 0);
            grille.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grille.DefaultCellStyle.BackColor = CCarte;
            grille.DefaultCellStyle.ForeColor = CTexte;
            grille.DefaultCellStyle.SelectionBackColor = Color.FromArgb(70, 60, 45);
            grille.DefaultCellStyle.SelectionForeColor = CTexte;
            grille.DefaultCellStyle.Padding = new Padding(10, 0, 10, 0);
            grille.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(29, 26, 22);
            grille.RowTemplate.Height = 42;
            grille.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            grille.Columns.Add("id", "id");
            grille.Columns["id"]!.Visible = false;
            grille.Columns.Add("motif", "Motif");
            grille.Columns.Add("cat", "Catégorie");
            grille.Columns.Add("prio", "Priorité");
            grille.Columns.Add("delai", "Délai (h)");
            grille.Columns.Add("actif", "Actif");
            grille.Columns["motif"]!.FillWeight = 160;
            grille.Columns["cat"]!.FillWeight = 190;
            grille.Columns["prio"]!.FillWeight = 95;
            grille.Columns["prio"]!.MinimumWidth = 100;
            grille.Columns["delai"]!.FillWeight = 95;
            grille.Columns["delai"]!.MinimumWidth = 110;
            grille.Columns["actif"]!.FillWeight = 70;
            grille.Columns["actif"]!.MinimumWidth = 80;

            grille.SelectionChanged += (s, e) => Selectionner();
            grille.CellFormatting += (s, e) =>
            {
                if (e.Value is not string v) return;
                string col = grille.Columns[e.ColumnIndex].Name;
                if (col == "prio")
                    e.CellStyle!.ForeColor = v == "P1" ? Color.FromArgb(230, 90, 90)
                                          : v == "P2" ? Color.FromArgb(235, 160, 70) : CTexteSec;
                else if (col == "actif")
                    e.CellStyle!.ForeColor = v == "Oui" ? CSucces : CTexteSec;
            };

            Controls.Add(grille);
            Controls.Add(entete);
            Controls.Add(droite);
            grille.BringToFront();

            Load += (s, e) => Charger();
        }

        private Label Etiquette(string texte) => new()
        {
            Text = texte,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            ForeColor = CTexteSec,
            AutoSize = true,
            Margin = new Padding(0, 14, 0, 4)
        };

        private void PreparerCombo(DarkCombo cbo, params string[] items)
        {
            cbo.Width = 320;
            cbo.Font = new Font("Segoe UI", 10f);
            cbo.BackColor = CCarte;
            cbo.ForeColor = CTexte;
            cbo.Items.AddRange(items);
        }

        private void StyleBouton(Button b, bool principal)
        {
            b.Width = 320;
            b.Height = 40;
            b.FlatStyle = FlatStyle.Flat;
            b.Cursor = Cursors.Hand;
            b.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            b.Margin = new Padding(0, 14, 0, 0);
            if (principal)
            {
                b.BackColor = COr;
                b.ForeColor = CFond;
                b.FlatAppearance.BorderSize = 0;
            }
            else
            {
                b.BackColor = CPanneau;
                b.ForeColor = COr;
                b.FlatAppearance.BorderColor = COr;
            }
        }

        // ---------------------------------------------------------------
        private void Charger(long? selection = null)
        {
            try
            {
                _chargement = true;
                using var cn = DatabaseHelper.OuvrirConnexion();
                using var cmd = cn.CreateCommand();
                cmd.CommandText = @"SELECT idMotif, libelle, categorieGenerique, prioriteDefaut,
                                           delaiReponseH, actif
                                    FROM sav_motif
                                    ORDER BY actif DESC, libelle";
                grille.Rows.Clear();
                using var r = cmd.ExecuteReader();
                while (r.Read())
                    grille.Rows.Add(r.GetInt64(0), r.GetString(1), r.IsDBNull(2) ? "" : r.GetString(2),
                                    r.GetString(3), r.GetInt64(4), r.GetInt64(5) == 1 ? "Oui" : "Non");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Impossible de charger les motifs : " + ex.Message, "Erreur",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _chargement = false;
            }

            if (selection is long id)
            {
                foreach (DataGridViewRow row in grille.Rows)
                    if (Convert.ToInt64(row.Cells["id"].Value) == id)
                    {
                        row.Selected = true;
                        grille.CurrentCell = row.Cells["motif"];
                        break;
                    }
                Selectionner();
            }
            else Nouveau();
        }

        private void Selectionner()
        {
            if (_chargement) return;
            var row = grille.CurrentRow;
            if (row == null || !row.Selected) return;

            _chargement = true;
            _idSel = Convert.ToInt64(row.Cells["id"].Value);
            txtLibelle.Text = row.Cells["motif"].Value?.ToString() ?? "";

            string cat = row.Cells["cat"].Value?.ToString() ?? "";
            if (cat != "" && !cboCategorie.Items.Contains(cat)) cboCategorie.Items.Add(cat);
            cboCategorie.SelectedItem = cat == "" ? null : cat;

            cboPriorite.SelectedItem = row.Cells["prio"].Value?.ToString();
            numDelai.Value = Math.Clamp(Convert.ToDecimal(row.Cells["delai"].Value), numDelai.Minimum, numDelai.Maximum);
            chkActif.Checked = (row.Cells["actif"].Value as string) == "Oui";

            lblTitreForm.Text = "MODIFIER LE MOTIF";
            btnEnregistrer.Text = "Enregistrer les modifications";
            lblEtat.Text = "";
            _chargement = false;
        }

        private void Nouveau()
        {
            _chargement = true;
            _idSel = null;
            grille.ClearSelection();
            txtLibelle.Clear();
            cboCategorie.SelectedIndex = -1;
            cboPriorite.SelectedIndex = 1;
            numDelai.Value = 24;
            chkActif.Checked = true;
            lblTitreForm.Text = "NOUVEAU MOTIF";
            btnEnregistrer.Text = "Ajouter le motif";
            lblEtat.Text = "";
            _chargement = false;
            txtLibelle.Focus();
        }

        private void Enregistrer()
        {
            string libelle = txtLibelle.Text.Trim();
            if (libelle.Length == 0)
            {
                MessageBox.Show("Le libellé est obligatoire.", "Motif", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (cboCategorie.SelectedItem is not string categorie)
            {
                MessageBox.Show("Choisissez une catégorie : elle détermine la priorité et le délai de réponse.",
                                "Motif", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string prio = cboPriorite.SelectedItem as string ?? "P3";
            try
            {
                long idFinal;
                using (var cn = DatabaseHelper.OuvrirConnexion())
                {
                    using var cmd = cn.CreateCommand();
                    if (_idSel is long id)
                    {
                        cmd.CommandText = @"UPDATE sav_motif
                                            SET libelle = @l, categorieGenerique = @c, prioriteDefaut = @p,
                                                delaiReponseH = @d, actif = @a
                                            WHERE idMotif = @id";
                        cmd.Parameters.AddWithValue("@id", id);
                    }
                    else
                    {
                        cmd.CommandText = @"INSERT INTO sav_motif
                                              (libelle, categorieGenerique, prioriteDefaut, delaiReponseH, boutique, actif)
                                            VALUES (@l, @c, @p, @d, 'Lumoura', @a)";
                    }
                    cmd.Parameters.AddWithValue("@l", libelle);
                    cmd.Parameters.AddWithValue("@c", categorie);
                    cmd.Parameters.AddWithValue("@p", prio);
                    cmd.Parameters.AddWithValue("@d", (int)numDelai.Value);
                    cmd.Parameters.AddWithValue("@a", chkActif.Checked ? 1 : 0);
                    cmd.ExecuteNonQuery();

                    if (_idSel is long existant) idFinal = existant;
                    else
                    {
                        using var last = cn.CreateCommand();
                        last.CommandText = "SELECT last_insert_rowid()";
                        idFinal = Convert.ToInt64(last.ExecuteScalar());
                    }
                }
                Charger(idFinal);
                lblEtat.Text = "✔ Motif enregistré.";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Enregistrement impossible : " + ex.Message, "Erreur",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
    /// <summary>Calcul du délai de première réponse en heures ouvrées (lun-ven, 9h-18h) — matrice 6.2.</summary>
    public static class SlaService
    {
        private const int Debut = 9, Fin = 18;

        public static DateTime Echeance(DateTime creation, int heures)
        {
            var t = Normaliser(creation);
            double restant = heures;
            while (restant > 0)
            {
                double dispo = (t.Date.AddHours(Fin) - t).TotalHours;
                if (restant <= dispo) return t.AddHours(restant);
                restant -= dispo;
                t = Normaliser(t.Date.AddDays(1));
            }
            return t;
        }

        // Ramène une date dans une plage ouvrée (week-end ou nuit -> prochain jour ouvré à 9h)
        private static DateTime Normaliser(DateTime t)
        {
            while (true)
            {
                if (t.DayOfWeek == DayOfWeek.Saturday) { t = t.Date.AddDays(2).AddHours(Debut); continue; }
                if (t.DayOfWeek == DayOfWeek.Sunday) { t = t.Date.AddDays(1).AddHours(Debut); continue; }
                if (t.Hour < Debut) return t.Date.AddHours(Debut);
                if (t.Hour >= Fin) { t = t.Date.AddDays(1).AddHours(Debut); continue; }
                return t;
            }
        }

        public static string Etat(DateTime creation, int heures, DateTime? premiereReponse, string statut)
        {
            var echeance = Echeance(creation, heures);

            if (premiereReponse is DateTime rep)
                return rep <= echeance ? "Respecté" : "Dépassé";
            if (statut is "Résolu" or "Clos") return "—";

            var maintenant = DateTime.Now;
            if (maintenant > echeance) return "En retard";

            double reste = (echeance - maintenant).TotalHours;
            double total = Math.Max(1, (echeance - creation).TotalHours);
            return reste <= Math.Max(1, total * 0.25) ? "Bientôt dépassé" : "Dans les temps";
        }

        public static bool EstAlerte(string etat) => etat is "En retard" or "Bientôt dépassé";
    }
    /// <summary>Génère des tickets de démonstration cohérents (dates, SLA, historique, messages, décisions).</summary>
    public static class DonneesDemo
    {
        private static readonly string[] Descriptions =
        {
            "Le produit est arrivé abîmé, l'emballage était écrasé.",
            "Je n'ai toujours pas reçu ma commande alors que le suivi indique une livraison.",
            "Le colis a une semaine de retard, pouvez-vous me donner des nouvelles ?",
            "L'article reçu ne correspond pas à ma commande.",
            "Le fermoir s'est cassé après quelques jours seulement.",
            "La taille ne convient pas, je souhaite un échange.",
            "Le produit ne correspond pas à la description du site.",
            "Le métal a noirci après deux semaines de port.",
            "Une pierre est tombée de la bague.",
            "Question sur le suivi de mon remboursement."
        };

        private static readonly string[,] NouveauxClients =
        {
            { "Moreau", "Camille", "camille@mail.fr" }, { "Petit", "Julien", "julien@mail.fr" },
            { "Leroy", "Emma", "emma@mail.fr" }, { "Roux", "Hugo", "hugo@mail.fr" },
            { "Fournier", "Léa", "lea@mail.fr" }, { "Girard", "Noah", "noah@mail.fr" }
        };

        private static readonly string[] Types = { "Remboursement", "Echange", "Avoir", "GesteCommercial", "Refus" };

        public static int Generer(int nombre)
        {
            var rnd = new Random();
            using var cn = DatabaseHelper.OuvrirConnexion();
            using var tx = cn.BeginTransaction();

            // 1. Clients supplémentaires (ignorés s'ils existent déjà)
            string hash = DatabaseHelper.Hasher("Test1234!");
            for (int k = 0; k < NouveauxClients.GetLength(0); k++)
                Exec(cn, tx, @"INSERT OR IGNORE INTO utilisateur (nom, prenom, email, motDePasseHash, role)
                               VALUES (@n, @p, @e, @h, 'client')",
                     ("@n", NouveauxClients[k, 0]), ("@p", NouveauxClients[k, 1]),
                     ("@e", NouveauxClients[k, 2]), ("@h", hash));

            // 2. Données existantes
            var clients = new List<long>();
            var agents = new List<long>();
            using (var c = Creer(cn, tx, "SELECT idUtilisateur, role FROM utilisateur"))
            using (var r = c.ExecuteReader())
                while (r.Read())
                    (r.GetString(1) == "client" ? clients : agents).Add(r.GetInt64(0));

            var motifs = new List<(long Id, string Libelle)>();
            using (var c = Creer(cn, tx, "SELECT idMotif, libelle FROM sav_motif WHERE actif = 1"))
            using (var r = c.ExecuteReader())
                while (r.Read()) motifs.Add((r.GetInt64(0), r.GetString(1)));

            if (clients.Count == 0 || agents.Count == 0 || motifs.Count == 0)
                throw new InvalidOperationException("Il faut au moins un client, un agent et un motif actif.");

            long baseNum = Scalaire(cn, tx, "SELECT COALESCE(MAX(idTicket), 0) FROM sav_ticket");
            if (baseNum > 10)
                throw new InvalidOperationException(
                    "Des tickets de démonstration existent déjà. Pour repartir de zéro, fermez l'application et supprimez le fichier sav.db.");
            var maintenant = DateTime.Now;

            for (int i = 1; i <= nombre; i++)
            {
                var motif = motifs[rnd.Next(motifs.Count)];
                long idMotif = motif.Id;
                long client = clients[rnd.Next(clients.Count)];
                long agent = agents[rnd.Next(agents.Count)];

                int tirage = rnd.Next(100);
                string statut = tirage < 15 ? "Ouvert" : tirage < 40 ? "En cours" : tirage < 50 ? "En attente client"
                              : tirage < 70 ? "Résolu" : "Clos";

                DateTime creation, resolution = default, cloture = default;
                switch (statut)
                {
                    case "Ouvert":
                        creation = maintenant.AddHours(-rnd.Next(1, 120));
                        break;
                    case "En cours":
                    case "En attente client":
                        creation = maintenant.AddDays(-rnd.Next(1, 25)).AddHours(-rnd.Next(0, 12));
                        break;
                    case "Résolu":   // reste « Résolu » : moins de 7 jours, sinon la clôture automatique le fermerait
                        resolution = maintenant.AddDays(-rnd.Next(0, 6)).AddHours(-rnd.Next(1, 10));
                        creation = resolution.AddDays(-rnd.Next(2, 15));
                        break;
                    default:         // Clos
                        resolution = maintenant.AddDays(-rnd.Next(9, 35));
                        creation = resolution.AddDays(-rnd.Next(2, 15));
                        cloture = resolution.AddDays(7);
                        break;
                }

                bool aReponse = statut != "Ouvert";
                bool termine = statut is "Résolu" or "Clos";
                DateTime premiere = default;
                if (aReponse)
                {
                    DateTime limite = termine ? resolution.AddHours(-1) : maintenant.AddHours(-1);
                    premiere = creation.AddHours(rnd.Next(1, 40));
                    if (premiere > limite) premiere = creation.AddMinutes(rnd.Next(30, 180));
                }

                // Commande liée
                Exec(cn, tx, @"INSERT INTO commande (dateCommande, montant, statut, idUtilisateur)
                               VALUES (@d, @m, 'Livrée', @u)",
                     ("@d", F(creation.AddDays(-rnd.Next(3, 10)))),
                     ("@m", Math.Round(40 + rnd.NextDouble() * 860, 2)), ("@u", client));
                long idCommande = Scalaire(cn, tx, "SELECT last_insert_rowid()");

                // Priorité = priorité par défaut du motif
                string prio = Convert.ToString(Valeur(cn, tx, "SELECT prioriteDefaut FROM sav_motif WHERE idMotif = @id", ("@id", idMotif))) ?? "P2";

                Exec(cn, tx, @"INSERT INTO sav_ticket
                                 (reference, description, statut, priorite, dateCreation, dateCloture,
                                  datePremiereReponse, dateResolution, idUtilisateur, idCommande, idMotif, idAgent)
                               VALUES (@ref, @desc, @st, @pr, @dc, @cl, @p1, @res, @u, @cmd, @m, @ag)",
                     ("@ref", $"SAV-2026-{baseNum + i:0000}"),
                     ("@desc", DescriptionPour(motif.Libelle, rnd)),
                     ("@st", statut), ("@pr", prio), ("@dc", F(creation)),
                     ("@cl", statut == "Clos" ? F(cloture) : null),
                     ("@p1", aReponse ? F(premiere) : null),
                     ("@res", termine ? F(resolution) : null),
                     ("@u", client), ("@cmd", idCommande), ("@m", idMotif),
                     ("@ag", aReponse ? (object)agent : null));
                long idTicket = Scalaire(cn, tx, "SELECT last_insert_rowid()");

                // Historique des statuts
                void Histo(string avant, string apres, DateTime quand) =>
                    Exec(cn, tx, @"INSERT INTO sav_historique_statut (idTicket, statutPrecedent, statutNouveau, dateChangement)
                                   VALUES (@t, @a, @n, @d)",
                         ("@t", idTicket), ("@a", avant), ("@n", apres), ("@d", F(quand)));

                if (aReponse)
                {
                    Histo("Ouvert", "En cours", premiere);
                    Exec(cn, tx, @"INSERT INTO sav_message (idTicket, idUtilisateur, contenu, roleAuteur, dateEnvoi, lu)
                                   VALUES (@t, @u, @c, 'agent', @d, 1)",
                         ("@t", idTicket), ("@u", agent),
                         ("@c", "Bonjour, nous avons bien reçu votre demande et nous la traitons dans les meilleurs délais."),
                         ("@d", F(premiere)));
                }
                if (statut == "En attente client")
                {
                    Histo("En cours", "En attente client", premiere.AddHours(2));
                    Exec(cn, tx, @"INSERT INTO sav_message (idTicket, idUtilisateur, contenu, roleAuteur, dateEnvoi, lu)
                                   VALUES (@t, @u, @c, 'agent', @d, 1)",
                         ("@t", idTicket), ("@u", agent),
                         ("@c", "Pouvez-vous nous envoyer une photo du produit afin de poursuivre l'analyse ?"),
                         ("@d", F(premiere.AddHours(2))));
                }

                if (termine)
                {
                    // Décision de traitement (un échange implique un retour physique, reçu avant la résolution)
                    string type = Types[rnd.Next(Types.Length)];
                    bool retour = type == "Echange";
                    DateTime dDecision = retour
                        ? (resolution.AddDays(-3) > premiere ? resolution.AddDays(-3) : premiere.AddMinutes(10))
                        : resolution.AddMinutes(-5);

                    Exec(cn, tx, @"INSERT INTO sav_decision
                                     (idTicket, dateDecision, dateReceptionRetour, statutRetour, typeDecision,
                                      motivation, retourRequis, dateLimite)
                                   VALUES (@t, @d, @rec, @sr, @ty, @mo, @r, @dl)",
                         ("@t", idTicket), ("@d", F(dDecision)),
                         ("@rec", retour ? F(resolution.AddMinutes(-10)) : null),
                         ("@sr", retour ? "recu" : null), ("@ty", type),
                         ("@mo", type == "Refus" ? "Produit hors garantie : usure normale." : null),
                         ("@r", retour ? 1 : 0),
                         ("@dl", retour ? dDecision.AddDays(14).ToString("yyyy-MM-dd") : null));

                    Histo("En cours", "Résolu", resolution);
                    if (statut == "Clos") Histo("Résolu", "Clos", cloture);
                }
            }

            tx.Commit();
            return nombre;
        }

        private static string DescriptionPour(string libelle, Random rnd)
        {
            string l = libelle.ToLowerInvariant();
            string[] choix =
                l.Contains("taille")
                    ? new[] { "La taille ne convient pas, je souhaite un échange.",
                              "La bague est trop petite par rapport à la taille commandée.",
                              "Le bracelet est trop grand, pouvez-vous me proposer une autre taille ?" }
                : l.Contains("reçu") || l.Contains("boite") || l.Contains("livr")
                    ? new[] { "Je n'ai toujours pas reçu ma commande alors que le suivi indique une livraison.",
                              "Le colis est introuvable : le transporteur parle d'un dépôt en boîte aux lettres.",
                              "Dix jours après la commande, rien n'est arrivé." }
                : l.Contains("défectueux") || l.Contains("defectueux")
                    ? new[] { "Le fermoir du collier s'est cassé après quelques jours.",
                              "Une pierre est tombée de la bague.",
                              "Le produit est arrivé abîmé, l'emballage était écrasé." }
                : Descriptions;
            return choix[rnd.Next(choix.Length)];
        }

        private static string F(DateTime d) => d.ToString("yyyy-MM-dd HH:mm:ss");

        private static SqliteCommand Creer(SqliteConnection cn, SqliteTransaction tx, string sql,
                                           params (string nom, object? valeur)[] ps)
        {
            var c = cn.CreateCommand();
            c.Transaction = tx;
            c.CommandText = sql;
            foreach (var (nom, valeur) in ps) c.Parameters.AddWithValue(nom, valeur ?? DBNull.Value);
            return c;
        }

        private static void Exec(SqliteConnection cn, SqliteTransaction tx, string sql, params (string, object?)[] ps)
        {
            using var c = Creer(cn, tx, sql, ps);
            c.ExecuteNonQuery();
        }

        private static object? Valeur(SqliteConnection cn, SqliteTransaction tx, string sql, params (string, object?)[] ps)
        {
            using var c = Creer(cn, tx, sql, ps);
            return c.ExecuteScalar();
        }

        private static long Scalaire(SqliteConnection cn, SqliteTransaction tx, string sql)
            => Convert.ToInt64(Valeur(cn, tx, sql) ?? 0);
    }
    /// <summary>Contrôles de sécurité des pièces jointes (cahier des charges 4.3).</summary>
    public static class UploadService
    {
        public const long TailleMax = 2 * 1024 * 1024;   // 2 Mo
        public const int NbMax = 3;

        // Stockage dans un dossier dédié, jamais servi directement : accès uniquement via l'application
        private static readonly string Dossier = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "pieces_jointes");

        public static string CheminComplet(string nomStockage) => Path.Combine(Dossier, nomStockage);

        public static (bool Ok, string Message) Ajouter(long idTicket, string cheminSource)
        {
            var info = new FileInfo(cheminSource);
            if (!info.Exists) return (false, "Fichier introuvable.");

            // 1. Liste blanche d'extensions
            string ext = info.Extension.ToLowerInvariant();
            if (ext is not (".jpg" or ".jpeg" or ".png" or ".webp"))
                return (false, "Format refusé : seuls les fichiers jpg, jpeg, png et webp sont acceptés.");

            // 2. Taille
            if (info.Length == 0) return (false, "Le fichier est vide.");
            if (info.Length > TailleMax) return (false, "Fichier trop volumineux : 2 Mo maximum.");

            // 3. Type réel contrôlé sur le contenu (un .php renommé en .jpg est refusé)
            string? mime = DetecterMime(cheminSource);
            if (mime == null)
                return (false, "Le contenu du fichier n'est pas une image valide.");
            bool coherent = mime switch
            {
                "image/jpeg" => ext is ".jpg" or ".jpeg",
                "image/png" => ext == ".png",
                _ => ext == ".webp"
            };
            if (!coherent) return (false, "L'extension du fichier ne correspond pas à son contenu.");

            // 4. Nombre maximum par ticket
            using var cn = DatabaseHelper.OuvrirConnexion();
            using (var c = cn.CreateCommand())
            {
                c.CommandText = "SELECT COUNT(*) FROM sav_piece_jointe WHERE idTicket = @id";
                c.Parameters.AddWithValue("@id", idTicket);
                if (Convert.ToInt64(c.ExecuteScalar()) >= NbMax)
                    return (false, $"{NbMax} pièces jointes maximum par ticket.");
            }

            // 5. Nom de stockage aléatoire : le nom d'origine ne sert qu'à l'affichage
            string extStockage = mime switch { "image/jpeg" => ".jpg", "image/png" => ".png", _ => ".webp" };
            string nomStockage = Guid.NewGuid().ToString("N") + extStockage;
            Directory.CreateDirectory(Dossier);
            File.Copy(cheminSource, CheminComplet(nomStockage));

            using var ins = cn.CreateCommand();
            ins.CommandText = @"INSERT INTO sav_piece_jointe
                                  (idTicket, nomStockage, nomOriginal, typeMime, tailleOctets, dateUpload)
                                VALUES (@t, @ns, @no, @m, @ta, @d)";
            ins.Parameters.AddWithValue("@t", idTicket);
            ins.Parameters.AddWithValue("@ns", nomStockage);
            ins.Parameters.AddWithValue("@no", info.Name);
            ins.Parameters.AddWithValue("@m", mime);
            ins.Parameters.AddWithValue("@ta", info.Length);
            ins.Parameters.AddWithValue("@d", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            ins.ExecuteNonQuery();
            return (true, "Pièce jointe ajoutée.");
        }

        // Lit les premiers octets : signatures JPEG, PNG et WEBP
        private static string? DetecterMime(string chemin)
        {
            var t = new byte[12];
            int n;
            using (var fs = File.OpenRead(chemin)) n = fs.Read(t, 0, t.Length);

            if (n >= 3 && t[0] == 0xFF && t[1] == 0xD8 && t[2] == 0xFF) return "image/jpeg";
            if (n >= 8 && t[0] == 0x89 && t[1] == 0x50 && t[2] == 0x4E && t[3] == 0x47
                       && t[4] == 0x0D && t[5] == 0x0A && t[6] == 0x1A && t[7] == 0x0A) return "image/png";
            if (n >= 12 && t[0] == 'R' && t[1] == 'I' && t[2] == 'F' && t[3] == 'F'
                        && t[8] == 'W' && t[9] == 'E' && t[10] == 'B' && t[11] == 'P') return "image/webp";
            return null;
        }
    }

    /// <summary>Affiche une pièce jointe en grand.</summary>
    public class FormApercu : Form
    {
        public FormApercu(string chemin, string titre)
        {
            Text = titre;
            BarreSombre.Appliquer(this);
            BackColor = Color.FromArgb(15, 13, 11);
            ClientSize = new Size(900, 650);
            StartPosition = FormStartPosition.CenterParent;

            var pb = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, BackColor = BackColor };
            using (var fs = File.OpenRead(chemin))
            using (var img = Image.FromStream(fs))
                pb.Image = new Bitmap(img);   // copie : le fichier n'est pas verrouillé
            Controls.Add(pb);
            FormClosed += (s, e) => pb.Image?.Dispose();
        }
    }
    /// <summary>Formes arrondies partagées (boutons, pastilles, barres).</summary>
    internal static class Formes
    {
        public static GraphicsPath RectArrondi(Rectangle r, int rayon)
        {
            int d = Math.Max(1, Math.Min(rayon * 2, Math.Min(r.Width, r.Height)));
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    /// <summary>Passe la barre de titre de Windows en mode sombre.</summary>
    internal static class BarreSombre
    {
        [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribut, ref int valeur, int taille);

        public static void Appliquer(Form f)
        {
            void Poser()
            {
                int v = 1;
                DwmSetWindowAttribute(f.Handle, 20, ref v, sizeof(int));
            }
            if (f.IsHandleCreated) Poser();
            else f.HandleCreated += (s, e) => Poser();
        }
    }

    /// <summary>Bouton arrondi avec effet de survol, aux couleurs du thème.</summary>
    public class BoutonOr : Button
    {
        private bool _survol;
        private float _progression;
        private readonly System.Windows.Forms.Timer _animation = new() { Interval = 16 };

        public BoutonOr()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                   | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            _animation.Tick += (s, e) =>
            {
                float cible = _survol ? 1f : 0f;
                _progression += (cible - _progression) * 0.22f;
                if (Math.Abs(cible - _progression) < 0.02f) { _progression = cible; _animation.Stop(); }
                Invalidate();
            };
        }

        protected override void OnMouseEnter(EventArgs e) { _survol = true; _animation.Start(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _survol = false; _animation.Start(); base.OnMouseLeave(e); }
        protected override void Dispose(bool disposing) { if (disposing) _animation.Dispose(); base.Dispose(disposing); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent?.BackColor ?? Color.Black);

            var zone = new Rectangle(0, 0, Width - 1, Height - 1);
            Color baseFond = BackColor;
            Color survol = Theme.Interpoler(baseFond, Theme.OrClair, _progression);
            Color fond = Enabled ? survol : Color.FromArgb(80, 76, 70);

            using (var chemin = Formes.RectArrondi(zone, 8))
            {
                using (var b = new SolidBrush(fond)) g.FillPath(b, chemin);
                if (FlatAppearance.BorderSize > 0 && FlatAppearance.BorderColor != Color.Empty)
                {
                    using var stylo = new Pen(Theme.Interpoler(FlatAppearance.BorderColor, Theme.OrChampagne, _progression));
                    g.DrawPath(stylo, chemin);
                }
            }

            Color texte = Enabled ? ForeColor : Color.FromArgb(150, 145, 136);
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, texte,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
              | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
    }

    // =====================================================================
    //  FENÊTRES PREMIUM (Notes internes, Fiche client, Journal, Sauvegardes)
    // =====================================================================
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