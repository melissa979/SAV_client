using System;
using System.Drawing;
using System.Windows.Forms;

namespace SAV_client
{
    /// <summary>Espace client premium : suivi des tickets et création d'une réclamation.</summary>
    public sealed class FormClient : Form
    {
        private static readonly Color Fond = Color.FromArgb(15, 13, 11);
        private static readonly Color Panneau = Color.FromArgb(26, 23, 20);
        private static readonly Color Carte = Color.FromArgb(34, 30, 26);
        private static readonly Color Or = Color.FromArgb(201, 169, 110);
        private static readonly Color Texte = Color.FromArgb(245, 239, 230);
        private static readonly Color Secondaire = Color.FromArgb(167, 159, 148);

        private readonly DataGridView grille = new();
        private readonly Label lblOuverts = new();
        private readonly Label lblTotal = new();
        private readonly Button btnNouveau = new();
        private readonly Button btnActualiser = new();
        private readonly Button btnDeconnexion = new();
        public bool DeconnexionDemandee { get; private set; }

        public FormClient()
        {
            Text = "Lumoura - Mon espace SAV";
            BackColor = Fond;
            ForeColor = Texte;
            Font = new Font("Segoe UI", 10f);
            MinimumSize = new Size(1050, 680);
            ClientSize = new Size(1280, 760);
            StartPosition = FormStartPosition.CenterScreen;
            ConstruireInterface();
            Load += (s, e) => ChargerTickets();
        }

        private void ConstruireInterface()
        {
            var marque = new PanneauMarque
            {
                Dock = DockStyle.Left,
                Width = 280,
                NomMarque = "LUMOURA",
                SousTitre = "SERVICE APRÈS-VENTE",
                Slogan = "Le raffinement d'un parfum mérite un service irréprochable."
            };

            var contenu = new Panel { Dock = DockStyle.Fill, BackColor = Fond };
            var entete = new Panel { Dock = DockStyle.Top, Height = 170, BackColor = Fond, Padding = new Padding(30, 24, 30, 0) };
            var titre = new Label { Text = "Mon espace SAV", Font = new Font("Georgia", 25f, FontStyle.Bold), ForeColor = Or, AutoSize = true, Location = new Point(30, 22) };
            var bonjour = new Label { Text = $"Bonjour {Session.Courant?.Prenom ?? "client"}, bienvenue chez Lumoura", Font = new Font("Segoe UI", 11f), ForeColor = Secondaire, AutoSize = true, Location = new Point(33, 65) };

            StyleBouton(btnDeconnexion, "Se déconnecter", false, 150, 36);
            btnDeconnexion.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnDeconnexion.Location = new Point(entete.ClientSize.Width - 180, 24);
            btnDeconnexion.Click += (s, e) => { DeconnexionDemandee = true; Close(); };
            entete.Resize += (s, e) => btnDeconnexion.Left = entete.ClientSize.Width - 180;

            var cartes = new FlowLayoutPanel { Location = new Point(30, 105), AutoSize = true, WrapContents = false, BackColor = Fond };
            cartes.Controls.Add(CreerCarte("Mes tickets", lblTotal, Or));
            cartes.Controls.Add(CreerCarte("Tickets ouverts", lblOuverts, Color.FromArgb(111, 168, 220)));
            entete.Controls.AddRange(new Control[] { titre, bonjour, btnDeconnexion, cartes });

            var barre = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = Panneau, Padding = new Padding(30, 14, 30, 10) };
            StyleBouton(btnNouveau, "+ Nouvelle réclamation", true, 220, 36);
            StyleBouton(btnActualiser, "Actualiser", false, 120, 36);
            btnActualiser.Margin = new Padding(12, 0, 0, 0);
            btnNouveau.Click += (s, e) => OuvrirNouveauTicket();
            btnActualiser.Click += (s, e) => ChargerTickets();
            barre.Controls.Add(btnNouveau);
            barre.Controls.Add(btnActualiser);

            ConfigurerGrille();
            contenu.Controls.Add(grille);
            contenu.Controls.Add(barre);
            contenu.Controls.Add(entete);
            Controls.Add(contenu);
            Controls.Add(marque);
        }

        private Panel CreerCarte(string titre, Label valeur, Color accent)
        {
            var carte = new Panel { Size = new Size(205, 54), BackColor = Carte, Margin = new Padding(0, 0, 12, 0) };
            var barre = new Panel { Dock = DockStyle.Left, Width = 4, BackColor = accent };
            valeur.Text = "0";
            valeur.Font = new Font("Georgia", 18f, FontStyle.Bold);
            valeur.ForeColor = Texte;
            valeur.AutoSize = true;
            valeur.Location = new Point(16, 4);
            var label = new Label { Text = titre, AutoSize = true, ForeColor = Secondaire, Location = new Point(18, 31) };
            carte.Controls.AddRange(new Control[] { barre, valeur, label });
            return carte;
        }

        private void ConfigurerGrille()
        {
            grille.Dock = DockStyle.Fill;
            grille.ReadOnly = true;
            grille.AllowUserToAddRows = false;
            grille.AllowUserToDeleteRows = false;
            grille.RowHeadersVisible = false;
            grille.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grille.MultiSelect = false;
            grille.BackgroundColor = Fond;
            grille.GridColor = Color.FromArgb(58, 51, 43);
            grille.BorderStyle = BorderStyle.None;
            grille.EnableHeadersVisualStyles = false;
            grille.ColumnHeadersDefaultCellStyle.BackColor = Panneau;
            grille.ColumnHeadersDefaultCellStyle.ForeColor = Or;
            grille.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            grille.ColumnHeadersHeight = 42;
            grille.DefaultCellStyle.BackColor = Carte;
            grille.DefaultCellStyle.ForeColor = Texte;
            grille.DefaultCellStyle.SelectionBackColor = Color.FromArgb(70, 60, 45);
            grille.DefaultCellStyle.SelectionForeColor = Texte;
            grille.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(29, 26, 22);
            grille.RowTemplate.Height = 44;
            grille.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grille.Columns.Add("reference", "Référence");
            grille.Columns.Add("date", "Créé le");
            grille.Columns.Add("motif", "Motif");
            grille.Columns.Add("priorite", "Priorité");
            grille.Columns.Add("statut", "Statut");
            grille.Columns.Add("commande", "Commande");
            grille.CellFormatting += FormaterCellule;
            grille.CellDoubleClick += (s, e) => AfficherSelection();
        }

        private void ChargerTickets()
        {
            try
            {
                using var cn = DatabaseHelper.OuvrirConnexion();
                using var cmd = cn.CreateCommand();
                cmd.CommandText = @"SELECT t.reference, t.dateCreation, m.libelle, t.priorite, t.statut, t.idCommande
                                    FROM sav_ticket t JOIN sav_motif m ON m.idMotif = t.idMotif
                                    WHERE t.idUtilisateur = @id ORDER BY t.dateCreation DESC";
                cmd.Parameters.AddWithValue("@id", Session.Courant?.IdUtilisateur ?? 0);
                grille.Rows.Clear();
                int total = 0, ouverts = 0;
                using var rd = cmd.ExecuteReader();
                while (rd.Read())
                {
                    total++;
                    string statut = rd.GetString(4);
                    if (statut is "Ouvert" or "En cours" or "En attente client") ouverts++;
                    string date = DateTime.TryParse(rd.GetString(1), out var d) ? d.ToString("dd/MM/yyyy HH:mm") : rd.GetString(1);
                    grille.Rows.Add(rd.GetString(0), date, rd.GetString(2), rd.GetString(3), statut, $"N° {rd.GetInt64(5)}");
                }
                lblTotal.Text = total.ToString();
                lblOuverts.Text = ouverts.ToString();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Impossible de charger vos tickets : " + ex.Message, "Espace client", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OuvrirNouveauTicket()
        {
            using var form = new FormClientNouveauTicket();
            if (form.ShowDialog(this) == DialogResult.OK) ChargerTickets();
        }

        private void AfficherSelection()
        {
            if (grille.SelectedRows.Count == 0) return;
            var row = grille.SelectedRows[0];
            MessageBox.Show($"Référence : {row.Cells["reference"].Value}\nMotif : {row.Cells["motif"].Value}\nStatut : {row.Cells["statut"].Value}\nPriorité : {row.Cells["priorite"].Value}", "Détail de votre ticket", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private static void FormaterCellule(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.Value is not string valeur) return;
            string nom = ((DataGridView)sender!).Columns[e.ColumnIndex].Name;
            if (nom == "priorite") e.CellStyle!.ForeColor = valeur == "P1" ? Color.FromArgb(230, 90, 90) : valeur == "P2" ? Color.FromArgb(235, 160, 70) : Color.LightGray;
            if (nom == "statut") e.CellStyle!.ForeColor = valeur switch { "Ouvert" => Or, "En cours" => Color.FromArgb(111, 168, 220), "En attente client" => Color.FromArgb(181, 146, 217), "Résolu" => Color.FromArgb(111, 175, 139), _ => Color.FromArgb(138, 143, 152) };
        }

        private static void StyleBouton(Button bouton, string texte, bool principal, int largeur, int hauteur)
        {
            bouton.Text = texte;
            bouton.Width = largeur;
            bouton.Height = hauteur;
            bouton.FlatStyle = FlatStyle.Flat;
            bouton.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            bouton.Cursor = Cursors.Hand;
            bouton.BackColor = principal ? Or : Panneau;
            bouton.ForeColor = principal ? Fond : Or;
            bouton.FlatAppearance.BorderColor = Or;
            bouton.FlatAppearance.BorderSize = principal ? 0 : 1;
        }
    }
}