using System;
using System.Windows.Forms;

namespace SAV_client
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();

            DatabaseHelper.InitialiserBaseDeDonnees();
            DatabaseHelper.InsererDonneesDeTest();

            // Boucle : après une déconnexion, l'écran de connexion réapparaît
            while (true)
            {
                using (var connexion = new FormConnexion())
                {
                    if (connexion.ShowDialog() != DialogResult.OK)
                    {
                        return;
                    }
                }

                using var principal = new Form1();
                Application.Run(principal);

                // Fermeture simple de la fenêtre = on quitte ; bouton « Se déconnecter » = on recommence
                if (!principal.DeconnexionDemandee)
                {
                    return;
                }

                Session.Courant = null;
            }
        }
    }
}