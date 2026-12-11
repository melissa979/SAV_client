using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SAV_client
{
    /// <summary>Palette centralisée de l'application Lumoura. Les alias historiques évitent les régressions.</summary>
    public static class Theme
    {
        public static readonly Color Ivoire = ColorTranslator.FromHtml("#FAF7F2");
        public static readonly Color Anthracite = ColorTranslator.FromHtml("#1A1830");
        public static readonly Color OrChampagne = ColorTranslator.FromHtml("#C9A961");
        public static readonly Color GrisChaud = ColorTranslator.FromHtml("#6F6A78");
        public static readonly Color BordureSable = ColorTranslator.FromHtml("#E6DFD2");
        public static readonly Color BlancCasse = ColorTranslator.FromHtml("#FFFDF9");
        public static readonly Color BeigeSable = ColorTranslator.FromHtml("#E9DFD0");
        public static readonly Color OrClair = ColorTranslator.FromHtml("#E8D39B");
        public static readonly Color Succes = ColorTranslator.FromHtml("#5A9271");
        public static readonly Color Alerte = ColorTranslator.FromHtml("#C58A3A");
        public static readonly Color Danger = ColorTranslator.FromHtml("#B95C5C");

        // Surfaces sombres conservées pour les écrans existants, afin d'assurer une migration progressive.
        public static readonly Color FondSombre = ColorTranslator.FromHtml("#0F0D0B");
        public static readonly Color SurfaceSombre = ColorTranslator.FromHtml("#1A1714");
        public static readonly Color CarteSombre = ColorTranslator.FromHtml("#221E1A");
        public static readonly Color BordureSombre = ColorTranslator.FromHtml("#3A332B");
        public static readonly Color TexteClair = ColorTranslator.FromHtml("#F5EFE6");

        // Compatibilité avec les contrôles déjà présents dans le projet.
        public static readonly Color Or = OrChampagne;
        public static readonly Color Noir = Anthracite;
        public static readonly Color BrunSatine = BeigeSable;
        public static readonly Color Texte = TexteClair;
        public static readonly Color TexteSecondaire = GrisChaud;
        public static readonly Font Titre = new("Georgia", 18f, FontStyle.Bold);
        public static readonly Font Normal = new("Segoe UI", 10f, FontStyle.Regular);
        public static readonly Font Gras = new("Segoe UI", 10f, FontStyle.Bold);
        public static readonly Font Corps = Normal;
        public static readonly Font Petit = new("Segoe UI", 9f, FontStyle.Regular);
        public static readonly Color Erreur = Danger;

        public static Color Interpoler(Color debut, Color fin, float progression)
        {
            progression = Math.Clamp(progression, 0f, 1f);
            int r = debut.R + (int)((fin.R - debut.R) * progression);
            int g = debut.G + (int)((fin.G - debut.G) * progression);
            int b = debut.B + (int)((fin.B - debut.B) * progression);
            return Color.FromArgb(r, g, b);
        }
    }

    public class PanneauMarque : Panel
    {
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string NomMarque { get; set; } = "LUMOURA";

        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string SousTitre { get; set; } = "SERVICE APRÈS-VENTE";

        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Slogan { get; set; } = "Le raffinement d'un parfum mérite un service irréprochable.";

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

            string cheminImage = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "images", "parfum.jpg");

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