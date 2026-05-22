using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using LibraryMS.Models;
using MySqlConnector;

namespace LibraryMS.Database
{
    /// <summary>
    /// All database operations related to user accounts, authentication,
    /// and password recovery.  Every method opens its own connection via
    /// <see cref="DatabaseConnection.Instance"/>.
    /// </summary>
    public class UserRepository
    {
        // ── Hashing helper ────────────────────────────────────────────────────
        /// <summary>Returns the SHA-256 hex string of <paramref name="input"/>.</summary>
        public static string HashSha256(string input)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
            return Convert.ToHexString(bytes).ToLower();
        }

        // ── Authentication ────────────────────────────────────────────────────
        /// <summary>
        /// Verifies credentials.  Returns the logged-in <see cref="UserModel"/>
        /// or <c>null</c> if credentials are wrong or account is inactive.
        /// </summary>
        public UserModel? Authenticate(string employeeId, string plainPassword)
        {
            string hash = HashSha256(plainPassword);
            using var conn = DatabaseConnection.Instance.GetConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText = "CALL AuthenticateUser(@eid, @hash)";
            cmd.Parameters.AddWithValue("@eid",  employeeId);
            cmd.Parameters.AddWithValue("@hash", hash);

            using var rdr = cmd.ExecuteReader();
            if (!rdr.Read()) return null;

            return new UserModel
            {
                UserId     = rdr.GetInt32("user_id"),
                EmployeeId = rdr.GetString("employee_id"),
                Username   = rdr.GetString("username"),
                FirstName  = rdr.GetString("first_name"),
                LastName   = rdr.GetString("last_name"),
                Email      = rdr.GetString("email"),
                RoleName   = rdr.GetString("role_name"),
                IsActive   = rdr.GetBoolean("is_active")
            };
        }

        // ── Password recovery ─────────────────────────────────────────────────
        /// <summary>Checks whether the employee ID + security answer matches.</summary>
        public bool VerifySecurityAnswer(string employeeId, int questionId, string plainAnswer)
        {
            string hash = HashSha256(plainAnswer.Trim().ToLower());
            using var conn = DatabaseConnection.Instance.GetConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText =
                "SELECT COUNT(*) FROM users " +
                "WHERE employee_id=@eid AND security_answer=@ans AND is_active=1";
            cmd.Parameters.AddWithValue("@eid", employeeId);
            cmd.Parameters.AddWithValue("@ans", hash);
            return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        }

        /// <summary>Stores a reset OTP (plain 6-digit string) against the account.</summary>
        public bool SetResetToken(string employeeId, string token)
        {
            using var conn = DatabaseConnection.Instance.GetConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText = "CALL SetResetToken(@eid, @tok, @exp)";
            cmd.Parameters.AddWithValue("@eid", employeeId);
            cmd.Parameters.AddWithValue("@tok", token);
            cmd.Parameters.AddWithValue("@exp", DateTime.Now.AddMinutes(10));
            cmd.ExecuteNonQuery();
            return true;
        }

        /// <summary>Returns true if the OTP matches and has not expired.</summary>
        public bool ValidateToken(string employeeId, string token)
        {
            using var conn = DatabaseConnection.Instance.GetConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText = "CALL ValidateResetToken(@eid, @tok)";
            cmd.Parameters.AddWithValue("@eid", employeeId);
            cmd.Parameters.AddWithValue("@tok", token);
            using var rdr = cmd.ExecuteReader();
            return rdr.Read();
        }

        /// <summary>Sets a new password for the account.</summary>
        public bool ResetPassword(string employeeId, string newPlainPassword)
        {
            string hash = HashSha256(newPlainPassword);
            using var conn = DatabaseConnection.Instance.GetConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText = "CALL ResetPassword(@eid, @hash)";
            cmd.Parameters.AddWithValue("@eid",  employeeId);
            cmd.Parameters.AddWithValue("@hash", hash);
            cmd.ExecuteNonQuery();
            return true;
        }

        /// <summary>Returns the security question for the given employee ID.</summary>
        public (int QuestionId, string QuestionText) GetSecurityQuestion(string employeeId)
        {
            using var conn = DatabaseConnection.Instance.GetConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText =
                "SELECT u.question_id, sq.question " +
                "FROM users u JOIN security_questions sq ON u.question_id=sq.question_id " +
                "WHERE u.employee_id=@eid LIMIT 1";
            cmd.Parameters.AddWithValue("@eid", employeeId);
            using var rdr = cmd.ExecuteReader();
            if (rdr.Read())
                return (rdr.GetInt32(0), rdr.GetString(1));
            return (0, "");
        }

        // ── User management ───────────────────────────────────────────────────
        /// <summary>Returns every account matching an optional search term.</summary>
        public List<UserModel> GetAllUsers(string search = "")
        {
            var list = new List<UserModel>();
            using var conn = DatabaseConnection.Instance.GetConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText =
                "SELECT user_id,employee_id,username,first_name,last_name,email,role_name,is_active " +
                "FROM view_user_accounts " +
                "WHERE (@s='' OR first_name LIKE @like OR last_name LIKE @like " +
                "       OR employee_id LIKE @like OR username LIKE @like OR email LIKE @like) " +
                "ORDER BY user_id";
            cmd.Parameters.AddWithValue("@s",    search);
            cmd.Parameters.AddWithValue("@like", $"%{search}%");
            using var rdr = cmd.ExecuteReader();
            while (rdr.Read())
                list.Add(MapUser(rdr));
            return list;
        }

        /// <summary>Fetches one user by ID.</summary>
        public UserModel? GetUserById(int userId)
        {
            using var conn = DatabaseConnection.Instance.GetConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText =
                "SELECT user_id,employee_id,username,first_name,last_name,email,role_name,is_active " +
                "FROM view_user_accounts WHERE user_id=@id LIMIT 1";
            cmd.Parameters.AddWithValue("@id", userId);
            using var rdr = cmd.ExecuteReader();
            return rdr.Read() ? MapUser(rdr) : null;
        }

        /// <summary>
        /// Creates a new user account.
        /// Returns the new user_id, or -1 on failure.
        /// </summary>
        public int CreateUser(string employeeId, string username, string plainPassword,
                              string firstName,  string lastName,  string email,
                              int roleId,        int questionId,   string plainAnswer)
        {
            using var conn = DatabaseConnection.Instance.GetConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText =
                "INSERT INTO users (employee_id,username,password_hash,first_name,last_name," +
                "email,role_id,question_id,security_answer,is_active) " +
                "VALUES (@eid,@uname,@pwd,@fn,@ln,@email,@rid,@qid,@ans,1);" +
                "SELECT LAST_INSERT_ID();";
            cmd.Parameters.AddWithValue("@eid",   employeeId);
            cmd.Parameters.AddWithValue("@uname", username);
            cmd.Parameters.AddWithValue("@pwd",   HashSha256(plainPassword));
            cmd.Parameters.AddWithValue("@fn",    firstName);
            cmd.Parameters.AddWithValue("@ln",    lastName);
            cmd.Parameters.AddWithValue("@email", email);
            cmd.Parameters.AddWithValue("@rid",   roleId);
            cmd.Parameters.AddWithValue("@qid",   questionId);
            cmd.Parameters.AddWithValue("@ans",   HashSha256(plainAnswer.Trim().ToLower()));
            try { return Convert.ToInt32(cmd.ExecuteScalar()); }
            catch { return -1; }
        }

        /// <summary>Updates profile fields (name, email, role). Password excluded.</summary>
        public bool UpdateUser(int userId, string firstName, string lastName,
                               string email, int roleId)
        {
            using var conn = DatabaseConnection.Instance.GetConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText =
                "UPDATE users SET first_name=@fn,last_name=@ln,email=@email,role_id=@rid " +
                "WHERE user_id=@id";
            cmd.Parameters.AddWithValue("@fn",    firstName);
            cmd.Parameters.AddWithValue("@ln",    lastName);
            cmd.Parameters.AddWithValue("@email", email);
            cmd.Parameters.AddWithValue("@rid",   roleId);
            cmd.Parameters.AddWithValue("@id",    userId);
            return cmd.ExecuteNonQuery() > 0;
        }

        /// <summary>Sets is_active = 1 (Active).</summary>
        public bool ActivateUser(int userId)   => SetActiveStatus(userId, 1);

        /// <summary>Sets is_active = 0 (Inactive).</summary>
        public bool DeactivateUser(int userId) => SetActiveStatus(userId, 0);

        private bool SetActiveStatus(int userId, int status)
        {
            using var conn = DatabaseConnection.Instance.GetConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText = "UPDATE users SET is_active=@s WHERE user_id=@id";
            cmd.Parameters.AddWithValue("@s",  status);
            cmd.Parameters.AddWithValue("@id", userId);
            return cmd.ExecuteNonQuery() > 0;
        }

        /// <summary>Returns all roles for combo boxes.</summary>
        public List<(int Id, string Name)> GetRoles()
        {
            var list = new List<(int, string)>();
            using var conn = DatabaseConnection.Instance.GetConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText = "SELECT role_id,role_name FROM user_roles ORDER BY role_id";
            using var rdr = cmd.ExecuteReader();
            while (rdr.Read()) list.Add((rdr.GetInt32(0), rdr.GetString(1)));
            return list;
        }

        /// <summary>Returns all security questions.</summary>
        public List<(int Id, string Text)> GetSecurityQuestions()
        {
            var list = new List<(int, string)>();
            using var conn = DatabaseConnection.Instance.GetConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText = "SELECT question_id,question FROM security_questions ORDER BY question_id";
            using var rdr = cmd.ExecuteReader();
            while (rdr.Read()) list.Add((rdr.GetInt32(0), rdr.GetString(1)));
            return list;
        }

        private static UserModel MapUser(MySqlDataReader r) => new()
        {
            UserId     = r.GetInt32("user_id"),
            EmployeeId = r.GetString("employee_id"),
            Username   = r.GetString("username"),
            FirstName  = r.GetString("first_name"),
            LastName   = r.GetString("last_name"),
            Email      = r.GetString("email"),
            RoleName   = r.GetString("role_name"),
            IsActive   = r.GetBoolean("is_active")
        };
    }
}
