using System;
using MySqlConnector;

namespace LibraryMS.Database
{
    /// <summary>
    /// Public singleton-style MySQL connection helper.
    /// All forms and data-access classes reference this one class.
    /// Change Server / Database / Uid / Pwd here to point at your MySQL instance.
    /// </summary>
    public class DatabaseConnection
    {
        // ── Connection string ──────────────────────────────────────────────────
        private const string ConnectionString =
            "Server=127.0.0.1;" +
            "Port=3306;" +
            "Database=library_system2;" +
            "Uid=root;" +
            "Pwd=;" +                  // ← change to your MySQL root password
            "CharSet=utf8mb4;" +
            "AllowPublicKeyRetrieval=true;" +
            "SslMode=None;";

        // ── Singleton instance ────────────────────────────────────────────────
        private static DatabaseConnection? _instance;
        public  static DatabaseConnection  Instance
            => _instance ??= new DatabaseConnection();

        private DatabaseConnection() { }

        // ── Factory: open a new connection ────────────────────────────────────
        /// <summary>
        /// Opens and returns a fresh <see cref="MySqlConnection"/>.
        /// Caller is responsible for disposing it (use <c>using</c>).
        /// </summary>
        public MySqlConnection GetConnection()
        {
            var conn = new MySqlConnection(ConnectionString);
            conn.Open();
            return conn;
        }

        /// <summary>
        /// Returns <c>true</c> when the database is reachable.
        /// Use on startup to give a friendly error instead of a crash.
        /// </summary>
        public bool TestConnection(out string errorMessage)
        {
            errorMessage = string.Empty;
            try
            {
                using var conn = GetConnection();
                return conn.State == System.Data.ConnectionState.Open;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
                return false;
            }
        }
    }
}
