using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace SAV_client
{
    /// <summary>
    /// Création d'un ticket par un agent, pour le compte d'un client (cahier des charges 2.2 et 6.1) :
    /// client -> commande -> motif -> description -> photos (3 maximum).
    /// </summary>
    public class FormNouveauTicket : Form
    {
        private static readonly Color CFond = Color.FromArgb(15, 13, 11);
        private static readonly Color CPanneau = Color.FromArgb(26, 23, 20);
        private static readonly Color CCarte = Color.FromArgb(34, 30, 26);
        private static readonly Color COr = Color.FromArgb(201, 169, 110);
        private static readonly Color CTexte = Color.FromArgb(245, 239, 230);
        private static readonly Color CTexteSec = Color.FromArgb(167, 159, 148);

        private const int LargeurChamp = 520;

        private readonly DarkCombo cboClient = new();
        private readonly DarkCombo cboCommande = new();
        private readonly DarkCombo cboMotif = new();
        private readonly Label lblInfoMotif = new();
        private readonly TextBox txtDescription = new();
        private readonly ListBox lstPhotos = new();
        private readonly Button btnAjouterPhoto = new();
        private readonly Button btnRetirerPhoto = new();
        private readonly Button btnCreer = new();
        private readonly Button btnAnnuler = new();

        private readonly List<long> _idsClients = new();
        private readonly List<long> _idsCommandes = new();
        private readonly List<(long Id, string Priorite, int DelaiH)> _motifs = new();
        private readonly List<string> _photos = new();

        public FormNouveauTicket()
        {
            Text = "Nouveau ticket";
            BackColor = CFond;
            ForeColor = CTexte;
            Font = new Font("Segoe UI", 10f);
            ClientSize = new Size(620, 780);
            MinimumSize = new Size(620, 640);
            StartPosition = FormStartPosition.CenterParent;

            var contenu = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = CFond,
                Padding = new Padding(32, 20, 32, 16)
            };

            contenu.Controls.Add(new Label
            {
                Text = "Nouveau ticket",
                Font = new Font("Georgia", 22f, FontStyle.Bold),
                ForeColor = COr,
                AutoSize = true
            });
            contenu.Controls.Add(new Label
            {
                Text = "Saisie d'une réclamation reçue d'un client (e-mail, téléphone, boutique).",
                ForeColor = CTexteSec,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 6)
            });

            // ----- Client -----
            contenu.Controls.Add(Etiquette("CLIENT"));
            PreparerCombo(cboClient);
            cboClient.SelectedIndexChanged += (s, e) => ChargerCommandes();
            contenu.Controls.Add(cboClient);

            // ----- Commande -----
            contenu.Controls.Add(Etiquette("COMMANDE CONCERNÉE"));
            PreparerCombo(cboCommande);
            contenu.Controls.Add(cboCommande);

            // ----- Motif -----
            contenu.Controls.Add(Etiquette("MOTIF DE LA RÉCLAMATION"));
            PreparerCombo(cboMotif);
            cboMotif.SelectedIndexChanged += (s, e) => MajInfoMotif();
            contenu.Controls.Add(cboMotif);

            lblInfoMotif.AutoSize = true;
            lblInfoMotif.ForeColor = CTexteSec;
            lblInfoMotif.Font = new Font("Segoe UI", 9f);
            lblInfoMotif.Margin = new Padding(0, 4, 0, 0);
            contenu.Controls.Add(lblInfoMotif);

            // ----- Description -----
            contenu.Controls.Add(Etiquette("DESCRIPTION DU PROBLÈME"));
            txtDescription.Multiline = true;
            txtDescription.Width = LargeurChamp;
            txtDescription.Height = 120;
            txtDescription.ScrollBars = ScrollBars.Vertical;
            txtDescription.BackColor = CCarte;
            txtDescription.ForeColor = CTexte;
            txtDescription.BorderStyle = BorderStyle.FixedSingle;
            contenu.Controls.Add(txtDescription);

            // ----- Photos -----
            contenu.Controls.Add(Etiquette($"PHOTOS JUSTIFICATIVES (FACULTATIF, {UploadService.NbMax} MAXIMUM, 2 MO CHACUNE)"));
            lstPhotos.Width = LargeurChamp;
            lstPhotos.Height = 76;
            lstPhotos.BackColor = CCarte;
            lstPhotos.ForeColor = CTexte;
            lstPhotos.BorderStyle = BorderStyle.FixedSingle;
            contenu.Controls.Add(lstPhotos);

            var ligneBoutons = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.LeftToRight,
                AutoSize = true,
                Margin = new Padding(0, 6, 0, 0),
                WrapContents = false
            };
            StyleBouton(btnAjouterPhoto, "+ Ajouter une photo", false, 200);
            btnAjouterPhoto.Margin = new Padding(0, 0, 10, 0);
            btnAjouterPhoto.Click += (s, e) => AjouterPhoto();
            StyleBouton(btnRetirerPhoto, "Retirer", false, 120);
            btnRetirerPhoto.Margin = new Padding(0);
            btnRetirerPhoto.Click += (s, e) => RetirerPhoto();
            ligneBoutons.Controls.Add(btnAjouterPhoto);
            ligneBoutons.Controls.Add(btnRetirerPhoto);
            contenu.Controls.Add(ligneBoutons);

            // ----- Actions -----
            var actions = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.LeftToRight,
                AutoSize = true,
                Margin = new Padding(0, 22, 0, 0),
                WrapContents = false
            };
            StyleBouton(btnCreer, "Créer le ticket", true, 250);
            btnCreer.Margin = new Padding(0, 0, 10, 0);
            btnCreer.Click += (s, e) => CreerTicket();
            StyleBouton(btnAnnuler, "Annuler", false, 150);
            btnAnnuler.Margin = new Padding(0);
            btnAnnuler.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
            actions.Controls.Add(btnCreer);
            actions.Controls.Add(btnAnnuler);
            contenu.Controls.Add(actions);

            Controls.Add(contenu);
            Load += (s, e) => ChargerListes();
        }

        // =====================================================================
        //  CHARGEMENT DES LISTES
        // =====================================================================
        private void ChargerListes()
        {
            try
            {
                using var cn = DatabaseHelper.OuvrirConnexion();

                using (var c = cn.CreateCommand())
                {
                    c.CommandText = @"SELECT idUtilisateur, prenom || ' ' || nom, email
                                      FROM utilisateur WHERE role = 'client' ORDER BY nom, prenom";
                    using var r = c.ExecuteReader();
                    while (r.Read())
                    {
                        _idsClients.Add(r.GetInt64(0));
                        cboClient.Items.Add($"{r.GetString(1)}  ({r.GetString(2)})");
                    }
                }

                // Motifs actifs proposés pour cette boutique (Éclat d'Or) + motifs communs
                using (var c = cn.CreateCommand())
                {
                    c.CommandText = @"SELECT idMotif, libelle, prioriteDefaut, delaiReponseH
                                      FROM sav_motif
                                      WHERE actif = 1 AND boutique IN ('commun','EclatOr')
                                      ORDER BY libelle";
                    using var r = c.ExecuteReader();
                    while (r.Read())
                    {
                        _motifs.Add((r.GetInt64(0), r.GetString(2), (int)r.GetInt64(3)));
                        cboMotif.Items.Add(r.GetString(1));
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Impossible de charger les listes : " + ex.Message, "Erreur",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ChargerCommandes()
        {
            _idsCommandes.Clear();
            cboCommande.Items.Clear();
            cboCommande.SelectedIndex = -1;

            int i = cboClient.SelectedIndex;
            if (i < 0) return;

            try
            {
                using var cn = DatabaseHelper.OuvrirConnexion();
                using var c = cn.CreateCommand();
                c.CommandText = @"SELECT idCommande, dateCommande, montant
                                  FROM commande WHERE idUtilisateur = @u ORDER BY dateCommande DESC";
                c.Parameters.AddWithValue("@u", _idsClients[i]);
                using var r = c.ExecuteReader();
                while (r.Read())
                {
                    string date = DateTime.TryParse(r.GetString(1), out var d) ? d.ToString("dd/MM/yyyy") : r.GetString(1);
                    _idsCommandes.Add(r.GetInt64(0));
                    cboCommande.Items.Add($"Commande n°{r.GetInt64(0)} du {date}  ·  {r.GetDouble(2):0.00} €");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Impossible de charger les commandes : " + ex.Message, "Erreur",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (_idsCommandes.Count == 0)
                MessageBox.Show("Ce client n'a aucune commande : un ticket doit être rattaché à une commande.",
                                "Nouveau ticket", MessageBoxButtons.OK, MessageBoxIcon.Information);
            else
                cboCommande.SelectedIndex = 0;
        }

        private void MajInfoMotif()
        {
            int i = cboMotif.SelectedIndex;
            lblInfoMotif.Text = i < 0 ? "" :
                $"Priorité {_motifs[i].Priorite}  ·  première réponse sous {_motifs[i].DelaiH} h ouvrées";
        }

        // =====================================================================
        //  PHOTOS
        // =====================================================================
        private void AjouterPhoto()
        {
            if (_photos.Count >= UploadService.NbMax)
            {
                MessageBox.Show($"{UploadService.NbMax} photos maximum par ticket.", "Photos",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using var dlg = new OpenFileDialog
            {
                Title = "Choisir une photo justificative",
                Filter = "Images (*.jpg;*.jpeg;*.png;*.webp)|*.jpg;*.jpeg;*.png;*.webp"
            };
            if (dlg.ShowDialog(this) != DialogResult.OK) return;

            var info = new FileInfo(dlg.FileName);
            string ext = info.Extension.ToLowerInvariant();
            if (ext is not (".jpg" or ".jpeg" or ".png" or ".webp"))
            {
                MessageBox.Show("Format refusé : jpg, jpeg, png ou webp uniquement.", "Photos",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (info.Length > UploadService.TailleMax)
            {
                MessageBox.Show("Fichier trop volumineux : 2 Mo maximum.", "Photos",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (_photos.Contains(dlg.FileName)) return;

            _photos.Add(dlg.FileName);
            lstPhotos.Items.Add(info.Name);
        }

        private void RetirerPhoto()
        {
            int i = lstPhotos.SelectedIndex;
            if (i < 0) return;
            _photos.RemoveAt(i);
            lstPhotos.Items.RemoveAt(i);
        }

        // =====================================================================
        //  CRÉATION DU TICKET
        // =====================================================================
        private void CreerTicket()
        {
            // Contrôle côté code : seuls les agents et administrateurs créent des tickets
            if (Session.Courant?.Role is not ("agent" or "admin"))
            {
                MessageBox.Show("Action réservée au personnel SAV.", "Nouveau ticket",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (cboClient.SelectedIndex < 0) { Avertir("Choisissez le client."); return; }
            if (cboCommande.SelectedIndex < 0) { Avertir("Choisissez la commande concernée."); return; }
            if (cboMotif.SelectedIndex < 0) { Avertir("Choisissez le motif de la réclamation."); return; }

            string description = txtDescription.Text.Trim();
            if (description.Length == 0) { Avertir("La description du problème est obligatoire."); return; }

            long idClient = _idsClients[cboClient.SelectedIndex];
            long idCommande = _idsCommandes[cboCommande.SelectedIndex];
            var motif = _motifs[cboMotif.SelectedIndex];

            string reference;
            long idTicket;
            try
            {
                using var cn = DatabaseHelper.OuvrirConnexion();
                using var tx = cn.BeginTransaction();
                string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

                // Règle 6.1 : la commande doit appartenir au client
                using (var v = cn.CreateCommand())
                {
                    v.Transaction = tx;
                    v.CommandText = "SELECT COUNT(*) FROM commande WHERE idCommande = @c AND idUtilisateur = @u";
                    v.Parameters.AddWithValue("@c", idCommande);
                    v.Parameters.AddWithValue("@u", idClient);
                    if (Convert.ToInt64(v.ExecuteScalar()) == 0)
                        throw new InvalidOperationException("Cette commande n'appartient pas à ce client.");
                }

                // Référence lisible : SAV-AAAA-NNNN (numéro suivant de l'année en cours)
                string prefixe = $"SAV-{DateTime.Now.Year}-";
                long suivant;
                using (var n = cn.CreateCommand())
                {
                    n.Transaction = tx;
                    n.CommandText = @"SELECT COALESCE(MAX(CAST(SUBSTR(reference, @len) AS INTEGER)), 0)
                                      FROM sav_ticket WHERE reference LIKE @p";
                    n.Parameters.AddWithValue("@len", prefixe.Length + 1);
                    n.Parameters.AddWithValue("@p", prefixe + "%");
                    suivant = Convert.ToInt64(n.ExecuteScalar()) + 1;
                }
                reference = $"{prefixe}{suivant:0000}";

                // Le ticket : statut « Ouvert », priorité héritée du motif (règle 6.2)
                using (var ins = cn.CreateCommand())
                {
                    ins.Transaction = tx;
                    ins.CommandText = @"INSERT INTO sav_ticket
                                          (reference, description, statut, priorite, dateCreation,
                                           idUtilisateur, idCommande, idMotif)
                                        VALUES (@ref, @desc, 'Ouvert', @prio, @now, @u, @c, @m)";
                    ins.Parameters.AddWithValue("@ref", reference);
                    ins.Parameters.AddWithValue("@desc", description);
                    ins.Parameters.AddWithValue("@prio", motif.Priorite);
                    ins.Parameters.AddWithValue("@now", now);
                    ins.Parameters.AddWithValue("@u", idClient);
                    ins.Parameters.AddWithValue("@c", idCommande);
                    ins.Parameters.AddWithValue("@m", motif.Id);
                    ins.ExecuteNonQuery();
                }

                using (var last = cn.CreateCommand())
                {
                    last.Transaction = tx;
                    last.CommandText = "SELECT last_insert_rowid()";
                    idTicket = Convert.ToInt64(last.ExecuteScalar());
                }

                // Traçabilité : première entrée de l'historique des statuts
                using (var h = cn.CreateCommand())
                {
                    h.Transaction = tx;
                    h.CommandText = @"INSERT INTO sav_historique_statut (idTicket, statutPrecedent, statutNouveau, dateChangement)
                                      VALUES (@t, NULL, 'Ouvert', @now)";
                    h.Parameters.AddWithValue("@t", idTicket);
                    h.Parameters.AddWithValue("@now", now);
                    h.ExecuteNonQuery();
                }

                tx.Commit();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Création impossible : " + ex.Message, "Erreur",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // Photos : chaque fichier est contrôlé par UploadService (extension, taille, contenu réel)
            var refus = new List<string>();
            foreach (string chemin in _photos)
            {
                var (ok, message) = UploadService.Ajouter(idTicket, chemin);
                if (!ok) refus.Add($"• {Path.GetFileName(chemin)} : {message}");
            }

            string bilan = $"Le ticket {reference} a été créé.";
            if (refus.Count > 0)
                bilan += "\n\nCertaines photos ont été refusées (vous pourrez les rejoindre depuis le détail du ticket) :\n"
                         + string.Join("\n", refus);

            MessageBox.Show(bilan, "Nouveau ticket", MessageBoxButtons.OK,
                            refus.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);

            DialogResult = DialogResult.OK;
            Close();
        }

        private static void Avertir(string message) =>
            MessageBox.Show(message, "Nouveau ticket", MessageBoxButtons.OK, MessageBoxIcon.Warning);

        // =====================================================================
        //  STYLE
        // =====================================================================
        private Label Etiquette(string texte) => new()
        {
            Text = texte,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            ForeColor = COr,
            AutoSize = true,
            Margin = new Padding(0, 16, 0, 5)
        };

        private void PreparerCombo(DarkCombo cbo)
        {
            cbo.Width = LargeurChamp;
            cbo.Font = new Font("Segoe UI", 10f);
            cbo.BackColor = CCarte;
            cbo.ForeColor = CTexte;
        }

        private void StyleBouton(Button b, string texte, bool principal, int largeur)
        {
            b.Text = texte;
            b.Width = largeur;
            b.Height = 38;
            b.FlatStyle = FlatStyle.Flat;
            b.Cursor = Cursors.Hand;
            b.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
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
    }
}