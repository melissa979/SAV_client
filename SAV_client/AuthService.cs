using System.Linq;
namespace SAV_client
{
    public class Utilisateur
    {
        public int IdUtilisateur { get; set; }
        public string Nom { get; set; } = "";
        public string Prenom { get; set; } = "";
        public string Email { get; set; } = "";
        public string Role { get; set; } = "";
        public string NomComplet => $"{Prenom} {Nom}";
    }

    /// <summary>Garde l'utilisateur connecté pendant toute l'exécution.</summary>
    public static class Session
    {
        public static Utilisateur? Courant { get; set; }
    }

    /// <summary>Résultat détaillé d'une tentative de connexion.</summary>
    public class ResultatConnexion
    {
        public bool Succes { get; set; }
        public Utilisateur? Utilisateur { get; set; }
        public string? MessageErreur { get; set; }
    }

    public static class AuthService
    {
        private const int MaxTentatives = 5;
        private static readonly TimeSpan DureeBlocage = TimeSpan.FromMinutes(15);

        /// <summary>Vérifie l'email et le mot de passe, en tenant compte du blocage après échecs répétés.</summary>
        public static ResultatConnexion Authentifier(string email, string motDePasse)
        {
            using var cn = DatabaseHelper.OuvrirConnexion();
            using var cmd = cn.CreateCommand();
            cmd.CommandText = @"SELECT idUtilisateur, nom, prenom, email, role, motDePasseHash,
                                        tentativesEchouees, verrouilleJusqua
                                FROM utilisateur
                                WHERE email = @email COLLATE NOCASE";
            cmd.Parameters.AddWithValue("@email", email.Trim());

            using var r = cmd.ExecuteReader();
            if (!r.Read())
            {
                return new ResultatConnexion { Succes = false, MessageErreur = "Email ou mot de passe incorrect." };
            }

            int idUtilisateur = r.GetInt32(0);
            string nom = r.GetString(1);
            string prenom = r.GetString(2);
            string emailBdd = r.GetString(3);
            string role = r.GetString(4);
            string hashBdd = r.GetString(5);
            int tentatives = r.GetInt32(6);
            string? verrouilleJusquaTexte = r.IsDBNull(7) ? null : r.GetString(7);
            r.Close();

            // Le compte est-il actuellement verrouillé ?
            if (verrouilleJusquaTexte != null &&
                DateTime.TryParse(verrouilleJusquaTexte, out var verrouilleJusqua))
            {
                if (verrouilleJusqua > DateTime.Now)
                {
                    var restant = verrouilleJusqua - DateTime.Now;
                    return new ResultatConnexion
                    {
                        Succes = false,
                        MessageErreur = $"Compte temporairement bloqué. Réessayez dans {Math.Ceiling(restant.TotalMinutes)} min."
                    };
                }

                // Le blocage est terminé : on repart de zéro
                ReinitialiserTentatives(idUtilisateur);
                tentatives = 0;
            }

            bool motDePasseCorrect = string.Equals(hashBdd, DatabaseHelper.Hasher(motDePasse),
                                                    StringComparison.OrdinalIgnoreCase);

            if (!motDePasseCorrect)
            {
                EnregistrerEchec(idUtilisateur, tentatives + 1);

                if (tentatives + 1 >= MaxTentatives)
                {
                    return new ResultatConnexion
                    {
                        Succes = false,
                        MessageErreur = $"Trop de tentatives échouées. Compte bloqué {DureeBlocage.Minutes} minutes."
                    };
                }

                int restantes = MaxTentatives - (tentatives + 1);
                return new ResultatConnexion
                {
                    Succes = false,
                    MessageErreur = $"Email ou mot de passe incorrect. {restantes} tentative(s) restante(s)."
                };
            }

            // Seuls les agents et les administrateurs peuvent utiliser l'application
            if (role != "agent" && role != "admin")
            {
                return new ResultatConnexion
                {
                    Succes = false,
                    MessageErreur = "Accès réservé au personnel SAV."
                };
            }

            // Connexion réussie : on remet le compteur à zéro
            ReinitialiserTentatives(idUtilisateur);

            return new ResultatConnexion
            {
                Succes = true,
                Utilisateur = new Utilisateur
                {
                    IdUtilisateur = idUtilisateur,
                    Nom = nom,
                    Prenom = prenom,
                    Email = emailBdd,
                    Role = role
                }
            };
        }

        private static void EnregistrerEchec(int idUtilisateur, int nouveauNombre)
        {
            using var cn = DatabaseHelper.OuvrirConnexion();
            using var cmd = cn.CreateCommand();

            if (nouveauNombre >= MaxTentatives)
            {
                cmd.CommandText = @"UPDATE utilisateur
                                    SET tentativesEchouees = @n, verrouilleJusqua = @jusqua
                                    WHERE idUtilisateur = @id";
                cmd.Parameters.AddWithValue("@jusqua", DateTime.Now.Add(DureeBlocage).ToString("s"));
            }
            else
            {
                cmd.CommandText = @"UPDATE utilisateur SET tentativesEchouees = @n WHERE idUtilisateur = @id";
            }

            cmd.Parameters.AddWithValue("@n", nouveauNombre);
            cmd.Parameters.AddWithValue("@id", idUtilisateur);
            cmd.ExecuteNonQuery();
        }

        private static void ReinitialiserTentatives(int idUtilisateur)
        {
            using var cn = DatabaseHelper.OuvrirConnexion();
            using var cmd = cn.CreateCommand();
            cmd.CommandText = @"UPDATE utilisateur
                                SET tentativesEchouees = 0, verrouilleJusqua = NULL
                                WHERE idUtilisateur = @id";
            cmd.Parameters.AddWithValue("@id", idUtilisateur);
            cmd.ExecuteNonQuery();
        }

        /// <summary>Vérifie qu'un mot de passe respecte la politique de sécurité minimale.</summary>
        public static bool MotDePasseEstFort(string motDePasse, out string messageErreur)
        {
            if (motDePasse.Length < 8)
            {
                messageErreur = "Le mot de passe doit contenir au moins 8 caractères.";
                return false;
            }
            if (!motDePasse.Any(char.IsUpper))
            {
                messageErreur = "Le mot de passe doit contenir au moins une majuscule.";
                return false;
            }
            if (!motDePasse.Any(char.IsDigit))
            {
                messageErreur = "Le mot de passe doit contenir au moins un chiffre.";
                return false;
            }
            messageErreur = "";
            return true;
        }
    }
}