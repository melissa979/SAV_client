namespace SAV_client
{
    public partial class FormConnexion : Form
    {
        private static readonly Color CFond = Color.FromArgb(15, 13, 11);
        private static readonly Color CCarte = Color.FromArgb(34, 30, 26);
        private static readonly Color CBordure = Color.FromArgb(58, 51, 43);
        private static readonly Color COr = Color.FromArgb(201, 169, 110);
        private static readonly Color CTexte = Color.FromArgb(245, 239, 230);
        private static readonly Color CTexteSec = Color.FromArgb(167, 159, 148);
        private static readonly Color CErreur = Color.FromArgb(230, 90, 90);

        private readonly TextBox txtEmail = new();
        private readonly TextBox txtMdp = new();
        private readonly CheckBox chkAfficher = new();
        private readonly BoutonOr btnConnexion = new();
        private readonly Label lblErreur = new();

        public FormConnexion()
        {
            ConstruireInterface();
        }

        // Champ de saisie sombre : cadre qui passe à l'or quand il a le focus
        private Panel Champ(TextBox tb, int x, int y)
        {
            var cadre = new Panel
            {
                Location = new Point(x, y),
                Size = new Size(380, 44),
                BackColor = CBordure,
                Padding = new Padding(1)
            };
            var fond = new Panel { Dock = DockStyle.Fill, BackColor = CCarte, Padding = new Padding(12, 10, 12, 0) };

            tb.BorderStyle = BorderStyle.None;
            tb.BackColor = CCarte;
            tb.ForeColor = CTexte;
            tb.Font = new Font("Segoe UI", 11f);
            tb.Dock = DockStyle.Top;
            tb.Enter += (s, e) => cadre.BackColor = COr;
            tb.Leave += (s, e) => cadre.BackColor = CBordure;

            fond.Controls.Add(tb);
            cadre.Controls.Add(fond);
            return cadre;
        }

        private Label Etiquette(string texte, int x, int y) => new()
        {
            Text = texte,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            ForeColor = COr,
            AutoSize = true,
            Location = new Point(x, y)
        };

        private void ConstruireInterface()
        {
            Text = "Éclat d'Or – Connexion";
            BarreSombre.Appliquer(this);
            ClientSize = new Size(820, 520);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = CFond;

            var gauche = new PanneauMarque { Dock = DockStyle.Left, Width = 300 };
            var droite = new Panel { Dock = DockStyle.Fill, BackColor = CFond };
            Controls.Add(droite);
            Controls.Add(gauche);

            int x = 60;

            droite.Controls.Add(new Label
            {
                Text = "Bon retour",
                Font = Theme.Titre,
                ForeColor = CTexte,
                AutoSize = true,
                Location = new Point(x, 48)
            });
            droite.Controls.Add(new Label
            {
                Text = "Connectez-vous pour accéder à votre espace SAV.",
                Font = Theme.Normal,
                ForeColor = CTexteSec,
                AutoSize = true,
                Location = new Point(x, 102)
            });

            droite.Controls.Add(Etiquette("ADRESSE EMAIL", x, 156));
            txtEmail.PlaceholderText = "vous@exemple.fr";
            droite.Controls.Add(Champ(txtEmail, x, 180));

            droite.Controls.Add(Etiquette("MOT DE PASSE", x, 240));
            txtMdp.UseSystemPasswordChar = true;
            txtMdp.PlaceholderText = "Votre mot de passe";
            droite.Controls.Add(Champ(txtMdp, x, 264));

            chkAfficher.Text = "Afficher le mot de passe";
            chkAfficher.Font = Theme.Normal;
            chkAfficher.ForeColor = CTexteSec;
            chkAfficher.AutoSize = true;
            chkAfficher.Location = new Point(x, 320);
            chkAfficher.CheckedChanged += (s, e) => txtMdp.UseSystemPasswordChar = !chkAfficher.Checked;

            lblErreur.Font = Theme.Normal;
            lblErreur.ForeColor = CErreur;
            lblErreur.AutoSize = true;
            lblErreur.MaximumSize = new Size(380, 0);   // retour à la ligne automatique
            lblErreur.Location = new Point(x, 352);

            btnConnexion.Text = "Se connecter";
            btnConnexion.SetBounds(x, 410, 380, 48);
            btnConnexion.FlatStyle = FlatStyle.Flat;
            btnConnexion.FlatAppearance.BorderSize = 0;
            btnConnexion.BackColor = COr;
            btnConnexion.ForeColor = CFond;
            btnConnexion.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
            btnConnexion.Cursor = Cursors.Hand;
            btnConnexion.Click += BtnConnexion_Click;
            AcceptButton = btnConnexion;

            droite.Controls.AddRange(new Control[] { chkAfficher, lblErreur, btnConnexion });
        }

        private void BtnConnexion_Click(object? sender, EventArgs e)
        {
            lblErreur.Text = "";
            var resultat = AuthService.Authentifier(txtEmail.Text, txtMdp.Text);

            if (!resultat.Succes || resultat.Utilisateur == null)
            {
                // Affiche le vrai message : identifiants incorrects, tentatives restantes, compte bloqué...
                lblErreur.Text = resultat.MessageErreur ?? "Email ou mot de passe incorrect.";
                return;
            }

            var user = resultat.Utilisateur;

            if (user.Role == "client")
            {
                lblErreur.Text = "Accès réservé aux agents et administrateurs.";
                return;
            }

            Session.Courant = user;
            DialogResult = DialogResult.OK;
        }
    }
}