using System.Drawing.Drawing2D;
using System.ComponentModel;
using System.IO;

namespace SAV_client
{
    public static class Theme
    {
        public static readonly Color Or = Color.FromArgb(212, 175, 106);  // or clair
        public static readonly Color OrClair = Color.FromArgb(230, 200, 140);
        public static readonly Color Noir = Color.FromArgb(61, 43, 31);     // marron chocolat
        public static readonly Color BrunSatine = Color.FromArgb(90, 70, 50);     // brun satiné
        public static readonly Color Ivoire = Color.FromArgb(240, 230, 214);
        public static readonly Color Texte = Color.FromArgb(61, 43, 31);
        public static readonly Color TexteSecondaire = Color.FromArgb(130, 110, 90);
        public static readonly Color Erreur = Color.FromArgb(180, 60, 50);

        public static readonly Font Titre = new("Georgia", 26f, FontStyle.Regular);
        public static readonly Font Normal = new("Segoe UI", 10f);
        public static readonly Font Gras = new("Segoe UI", 10f, FontStyle.Bold);
    }

    /// <summary>Panneau de gauche : dégradé sombre, cercles dorés, nom de la marque.</summary>
    public class PanneauMarque : Panel
    {
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string NomMarque { get; set; } = "ÉCLAT D'OR";

        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string SousTitre { get; set; } = "SERVICE APRÈS-VENTE";

        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Slogan { get; set; } = "Le raffinement d'un bijou mérite un service irréprochable.";

        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string PiedDePage { get; set; } = "Connexion sécurisée\nVos données sont protégées.";

        public PanneauMarque()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (Width <= 0 || Height <= 0) return;

            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            string cheminImage = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "images", "bijou.jpg");

            if (File.Exists(cheminImage))
            {
                using var photo = Image.FromFile(cheminImage);
                float ratio = Math.Max((float)Width / photo.Width, (float)Height / photo.Height);
                int w = (int)(photo.Width * ratio), h = (int)(photo.Height * ratio);
                g.DrawImage(photo, (Width - w) / 2, (Height - h) / 2, w, h);

                using var voile = new SolidBrush(Color.FromArgb(140, Theme.Noir));
                g.FillRectangle(voile, ClientRectangle);
            }
            else
            {
                using var degrade = new LinearGradientBrush(
                    ClientRectangle, Theme.Noir, Theme.BrunSatine, 60f);
                g.FillRectangle(degrade, ClientRectangle);
            }

            using (var trait = new Pen(Color.FromArgb(40, Theme.Or), 1.2f))
            {
                int cx = Width * 3 / 4, cy = Height * 3 / 4;
                for (int r = 60; r <= 300; r += 48)
                    g.DrawEllipse(trait, cx - r, cy - r, r * 2, r * 2);
            }

            using var fMarque = new Font("Georgia", 20f);
            using var fSous = new Font("Segoe UI", 8f, FontStyle.Bold);
            using var fSlogan = new Font("Georgia", 15f, FontStyle.Italic);
            using var fPied = new Font("Segoe UI", 9f);
            using var bOr = new SolidBrush(Theme.OrClair);
            using var bBlanc = new SolidBrush(Color.White);
            using var bGris = new SolidBrush(Color.FromArgb(200, 200, 200));

            g.DrawString(NomMarque, fMarque, bBlanc, 32, 48);
            g.DrawString(SousTitre, fSous, bOr, 34, 92);
            g.DrawString(Slogan, fSlogan, bBlanc, new RectangleF(32, Height / 2f - 40, Width - 64, 160));
            g.DrawString(PiedDePage, fPied, bGris, new RectangleF(32, Height - 70, Width - 64, 50));
        }
    }
}