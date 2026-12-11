using System;
using System.Drawing;
using System.Windows.Forms;

namespace SAV_client
{
    /// <summary>Formulaire simple de création d'une réclamation par un client.</summary>
    public sealed class FormClientNouveauTicket : Form
    {
        private static readonly Color Fond = Color.FromArgb(15, 13, 11);
        private static readonly Color Carte = Color.FromArgb(34, 30, 26);
        private static readonly Color Or = Color.FromArgb(201, 169, 110);
        private static readonly Color Texte = Color.FromArgb(245, 239, 230);
        private static readonly Color Secondaire = Color.FromArgb(167, 159, 148);
        private readonly ComboBox cboCommande = new();
        private readonly ComboBox cboMotif = new();
        private readonly TextBox txtDescription = new();
        private readonly System.Collections.Generic.List<long> idsCommandes = new();
        private readonly System.Collections.Generic.List<long> idsMotifs = new();

        public FormClientNouveauTicket()
        {
            Text = "Lumoura - Nouvelle réclamation";
            BackColor = Color.FromArgb(15, 13, 11);
            ForeColor = Texte;
            Font = new Font("Segoe UI", 10f);
            ClientSize = new Size(640, 590);
            MinimumSize = new Size(640, 590);
            StartPosition = FormStartPosition.CenterParent;

            var contenu = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = Color.FromArgb(15, 13, 11), Padding = new Padding(32, 24, 32, 20) };
            contenu.Controls.Add(new Label { Text = "Nouvelle réclamation", Font = new Font("Georgia", 22f, FontStyle.Bold), ForeColor = Or, AutoSize = true });
            contenu.Controls.Add(new Label { Text = "Décrivez votre problème, nous vous répondrons rapidement.", ForeColor = Secondaire, AutoSize = true, Margin = new Padding(0, 0, 0, 14) });

            contenu.Controls.Add(Etiquette("COMMANDE CONCERNÉE"));
            PreparerCombo(cboCommande);
            contenu.Controls.Add(cboCommande);

            contenu.Controls.Add(Etiquette("MOTIF DE LA RÉCLAMATION"));
            PreparerCombo(cboMotif);
            contenu.Controls.Add(cboMotif);

            contenu.Controls.Add(Etiquette("DESCRIPTION"));
            txtDescription.Multiline = true;
            txtDescription.Width = 550;
            txtDescription.Height = 170;
            txtDescription.ScrollBars = ScrollBars.Vertical;
            txtDescription.BackColor = Color.FromArgb(34, 30, 26);
            txtDescription.ForeColor = Texte;
            txtDescription.BorderStyle = BorderStyle.FixedSingle;
            contenu.Controls.Add(txtDescription);

            var actions = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 20, 0, 0) };
            var creer = new Button { Text = "Envoyer la réclamation" };
            StyleBouton(creer, true, 235);
            creer.Click += (s, e) => Creer();
            var annuler = new Button { Text = "Annuler" };
            StyleBouton(annuler, false, 130);
            annuler.Margin = new Padding(12, 0, 0, 0);
            annuler.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
            actions.Controls.Add(creer);
            actions.Controls.Add(annuler);
            contenu.Controls.Add(actions);
            Controls.Add(contenu);
            Load += (s, e) => ChargerListes();
        }

        private void ChargerListes()
        {
            using var cn = DatabaseHelper.OuvrirConnexion();
            using (var commande = cn.CreateCommand())
            {
                commande.CommandText = "SELECT idCommande, dateCommande, montant FROM commande WHERE idUtilisateur = @id ORDER BY dateCommande DESC";
                commande.Parameters.AddWithValue("@id", Session.Courant?.IdUtilisateur ?? 0);
                using var rd = commande.ExecuteReader();
                while (rd.Read())
                {
                    idsCommandes.Add(rd.GetInt64(0));
                    cboCommande.Items.Add($"Commande n°{rd.GetInt64(0)} · {rd.GetString(1)} · {rd.GetDouble(2):0.00} €");
                }
            }
            using (var motif = cn.CreateCommand())
            {
                motif.CommandText = "SELECT idMotif, libelle FROM sav_motif WHERE actif = 1 ORDER BY libelle";
                using var rd = motif.ExecuteReader();
                while (rd.Read())
                {
                    idsMotifs.Add(rd.GetInt64(0));
                    cboMotif.Items.Add(rd.GetString(1));
                }
            }
            if (cboCommande.Items.Count > 0) cboCommande.SelectedIndex = 0;
            if (cboMotif.Items.Count > 0) cboMotif.SelectedIndex = 0;
        }

        private void Creer()
        {
            if (cboCommande.SelectedIndex < 0 || cboMotif.SelectedIndex < 0)
            {
                MessageBox.Show("Choisissez une commande et un motif.", "Nouvelle réclamation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string description = txtDescription.Text.Trim();
            if (description.Length < 10)
            {
                MessageBox.Show("Décrivez votre problème en quelques mots.", "Nouvelle réclamation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using var cn = DatabaseHelper.OuvrirConnexion();
                using var tx = cn.BeginTransaction();
                string prefixe = $"SAV-{DateTime.Now.Year}-";
                long suivant;
                using (var n = cn.CreateCommand())
                {
                    n.Transaction = tx;
                    n.CommandText = "SELECT COALESCE(MAX(CAST(SUBSTR(reference, @len) AS INTEGER)), 0) FROM sav_ticket WHERE reference LIKE @p";
                    n.Parameters.AddWithValue("@len", prefixe.Length + 1);
                    n.Parameters.AddWithValue("@p", prefixe + "%");
                    suivant = Convert.ToInt64(n.ExecuteScalar()) + 1;
                }
                string reference = $"{prefixe}{suivant:0000}";
                string now = DateTime.Now.ToString("s");
                long idTicket;
                using (var insert = cn.CreateCommand())
                {
                    insert.Transaction = tx;
                    insert.CommandText = @"INSERT INTO sav_ticket (reference, description, statut, priorite, dateCreation, idUtilisateur, idCommande, idMotif)
                                           SELECT @ref, @description, 'Ouvert', prioriteDefaut, @date, @user, @commande, idMotif
                                           FROM sav_motif WHERE idMotif = @motif AND actif = 1;";
                    insert.Parameters.AddWithValue("@ref", reference);
                    insert.Parameters.AddWithValue("@description", description);
                    insert.Parameters.AddWithValue("@date", now);
                    insert.Parameters.AddWithValue("@user", Session.Courant!.IdUtilisateur);
                    insert.Parameters.AddWithValue("@commande", idsCommandes[cboCommande.SelectedIndex]);
                    insert.Parameters.AddWithValue("@motif", idsMotifs[cboMotif.SelectedIndex]);
                    insert.ExecuteNonQuery();
                }
                using (var last = cn.CreateCommand())
                {
                    last.Transaction = tx;
                    last.CommandText = "SELECT last_insert_rowid()";
                    idTicket = Convert.ToInt64(last.ExecuteScalar());
                }
                using (var history = cn.CreateCommand())
                {
                    history.Transaction = tx;
                    history.CommandText = "INSERT INTO sav_historique_statut (idTicket, statutPrecedent, statutNouveau, dateChangement) VALUES (@id, NULL, 'Ouvert', @date)";
                    history.Parameters.AddWithValue("@id", idTicket);
                    history.Parameters.AddWithValue("@date", now);
                    history.ExecuteNonQuery();
                }
                tx.Commit();
                MessageBox.Show($"Votre réclamation {reference} a été envoyée.", "Lumoura", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Impossible de créer la réclamation : " + ex.Message, "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static Label Etiquette(string texte) => new() { Text = texte, Font = new Font("Segoe UI", 9f, FontStyle.Bold), ForeColor = Or, AutoSize = true, Margin = new Padding(0, 14, 0, 5) };
        private static void PreparerCombo(ComboBox combo) { combo.Width = 550; combo.DropDownStyle = ComboBoxStyle.DropDownList; combo.BackColor = Color.FromArgb(34, 30, 26); combo.ForeColor = Texte; }
        private static void StyleBouton(Button bouton, bool principal, int largeur) { bouton.Width = largeur; bouton.Height = 40; bouton.FlatStyle = FlatStyle.Flat; bouton.Font = new Font("Segoe UI", 10f, FontStyle.Bold); bouton.BackColor = principal ? Or : Fond; bouton.ForeColor = principal ? Fond : Or; bouton.FlatAppearance.BorderColor = Or; bouton.Cursor = Cursors.Hand; }
    }
}