using System;
using System.IO;
using System.Linq;

namespace SAV_client
{
    /// <summary>Services transverses de la version premium : sauvegarde et audit.</summary>
    public static class PremiumServices
    {
        public static string DossierSauvegardes => Path.Combine(AppContext.BaseDirectory, "backups");
        public static string DossierLogs => Path.Combine(AppContext.BaseDirectory, "logs");

        public static string? CreerSauvegardeAutomatique()
        {
            try
            {
                if (!File.Exists(DatabaseHelper.CheminBase)) return null;
                Directory.CreateDirectory(DossierSauvegardes);
                string destination = Path.Combine(DossierSauvegardes, $"sav_{DateTime.Now:yyyyMMdd_HHmmss}.db");
                File.Copy(DatabaseHelper.CheminBase, destination, overwrite: false);
                foreach (var fichier in new DirectoryInfo(DossierSauvegardes).GetFiles("sav_*.db").OrderByDescending(x => x.CreationTimeUtc).Skip(10))
                    fichier.Delete();
                return destination;
            }
            catch (IOException) { return null; }
        }

        /// <summary>Sauvegarde à chaud via l'API de sauvegarde SQLite (cohérente même si l'application écrit).</summary>
        public static string? SauvegarderMaintenant(string suffixe = "manuelle")
        {
            try
            {
                Directory.CreateDirectory(DossierSauvegardes);
                string destination = Path.Combine(DossierSauvegardes, $"sav_{DateTime.Now:yyyyMMdd_HHmmss}_{suffixe}.db");
                using var source = DatabaseHelper.OuvrirConnexion();
                using var cible = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={destination};Pooling=False");
                cible.Open();
                source.BackupDatabase(cible);
                return destination;
            }
            catch (Exception) { return null; }
        }

        public static void Journaliser(string action, string? details = null, long? idUtilisateur = null)
        {
            try
            {
                Directory.CreateDirectory(DossierLogs);
                File.AppendAllText(Path.Combine(DossierLogs, $"sav_{DateTime.Now:yyyyMMdd}.log"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} | {action} | {details}{Environment.NewLine}");
                using var cn = DatabaseHelper.OuvrirConnexion();
                using var cmd = cn.CreateCommand();
                cmd.CommandText = "INSERT INTO sav_audit (idUtilisateur, action, details) VALUES (@u, @a, @d)";
                cmd.Parameters.AddWithValue("@u", idUtilisateur is null ? DBNull.Value : idUtilisateur);
                cmd.Parameters.AddWithValue("@a", action);
                cmd.Parameters.AddWithValue("@d", details ?? (object)DBNull.Value);
                cmd.ExecuteNonQuery();
            }
            catch { /* Le journal ne doit jamais bloquer l'application. */ }
        }
    }
}