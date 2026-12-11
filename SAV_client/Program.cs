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
            PremiumServices.CreerSauvegardeAutomatique();
            PremiumServices.Journaliser("Démarrage de l'application", "Lumoura SAV");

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

                if (Session.Courant?.Role == "client")
                {
                    using var espaceClient = new FormClient();
                    Application.Run(espaceClient);
                    if (!espaceClient.DeconnexionDemandee) return;
                }
                else
                {
                    using var principal = new Form1();
                    Application.Run(principal);
                    if (!principal.DeconnexionDemandee) return;
                }

                Session.Courant = null;
            }
        }
    }
}