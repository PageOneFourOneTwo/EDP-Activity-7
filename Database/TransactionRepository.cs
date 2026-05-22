using System;
using System.Collections.Generic;
using System.Data;
using MySqlConnector;

namespace LibraryMS.Database
{
    /// <summary>
    /// All database operations for the 3 primary transactions:
    /// 1. Borrow Book
    /// 2. Return Book
    /// 3. Member Registration
    /// </summary>
    public class TransactionRepository
    {
        // ── BORROW BOOK ───────────────────────────────────────────────────────

        /// <summary>Returns all members, optionally filtered by search term.</summary>
        public DataTable GetMembers(string search = "")
        {
            var dt = new DataTable();
            using var conn = DatabaseConnection.Instance.GetConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText =
                "SELECT m.member_id, m.first_name, m.last_name, m.email, " +
                "m.membership_date, COUNT(l.loan_id) AS active_loans " +
                "FROM members m " +
                "LEFT JOIN loans l ON m.member_id = l.member_id AND l.return_date IS NULL " +
                "WHERE (@s = '' OR m.first_name  LIKE @like " +
                "             OR m.last_name   LIKE @like " +
                "             OR m.email       LIKE @like) " +
                "GROUP BY m.member_id ORDER BY m.last_name";
            cmd.Parameters.AddWithValue("@s",    search);
            cmd.Parameters.AddWithValue("@like", $"%{search}%");
            using var adapter = new MySqlDataAdapter(cmd);
            adapter.Fill(dt);
            return dt;
        }

        /// <summary>Returns all available book copies, optionally filtered.</summary>
        public DataTable GetAvailableBooks(string search = "")
        {
            var dt = new DataTable();
            using var conn = DatabaseConnection.Instance.GetConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText =
                "SELECT bc.copy_id, b.title, a.author_name, b.genre, " +
                "bc.copy_number, bc.status_ " +
                "FROM book_copies bc " +
                "JOIN books   b ON bc.book_id   = b.book_id " +
                "JOIN authors a ON b.author_id  = a.author_id " +
                "WHERE bc.status_ = 'Available' " +
                "AND (@s = '' OR b.title LIKE @like OR a.author_name LIKE @like " +
                "             OR b.genre LIKE @like) " +
                "ORDER BY b.title";
            cmd.Parameters.AddWithValue("@s",    search);
            cmd.Parameters.AddWithValue("@like", $"%{search}%");
            using var adapter = new MySqlDataAdapter(cmd);
            adapter.Fill(dt);
            return dt;
        }

        /// <summary>
        /// Inserts a new loan record.
        /// The existing DB trigger sets book_copies.status_ = 'Borrowed' automatically.
        /// Returns the new loan_id or -1 on failure.
        /// </summary>
        public int BorrowBook(int memberId, int copyId, DateTime loanDate, DateTime dueDate)
        {
            using var conn = DatabaseConnection.Instance.GetConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText =
                "INSERT INTO loans (member_id, copy_id, loan_date, due_date) " +
                "VALUES (@mid, @cid, @ld, @dd); " +
                "SELECT LAST_INSERT_ID();";
            cmd.Parameters.AddWithValue("@mid", memberId);
            cmd.Parameters.AddWithValue("@cid", copyId);
            cmd.Parameters.AddWithValue("@ld",  loanDate.ToString("yyyy-MM-dd"));
            cmd.Parameters.AddWithValue("@dd",  dueDate.ToString("yyyy-MM-dd"));
            try { return Convert.ToInt32(cmd.ExecuteScalar()); }
            catch { return -1; }
        }

        // ── RETURN BOOK ───────────────────────────────────────────────────────

        /// <summary>Returns all active (unreturned) loans, optionally filtered.</summary>
        public DataTable GetActiveLoans(string search = "")
        {
            var dt = new DataTable();
            using var conn = DatabaseConnection.Instance.GetConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText =
                "SELECT l.loan_id, " +
                "CONCAT(m.first_name, ' ', m.last_name) AS member_name, " +
                "b.title AS book_title, a.author_name, " +
                "l.loan_date, l.due_date, " +
                "DATEDIFF(CURDATE(), l.due_date) AS days_overdue, " +
                "l.member_id, l.copy_id " +
                "FROM loans l " +
                "JOIN members     m  ON l.member_id = m.member_id " +
                "JOIN book_copies bc ON l.copy_id   = bc.copy_id " +
                "JOIN books       b  ON bc.book_id  = b.book_id " +
                "JOIN authors     a  ON b.author_id = a.author_id " +
                "WHERE l.return_date IS NULL " +
                "AND (@s = '' OR m.first_name LIKE @like " +
                "             OR m.last_name  LIKE @like " +
                "             OR b.title      LIKE @like) " +
                "ORDER BY l.due_date ASC";
            cmd.Parameters.AddWithValue("@s",    search);
            cmd.Parameters.AddWithValue("@like", $"%{search}%");
            using var adapter = new MySqlDataAdapter(cmd);
            adapter.Fill(dt);
            return dt;
        }

        /// <summary>
        /// Processes a book return.
        /// The existing trigger sets book_copies.status_ = 'Available' automatically.
        /// If overdue, inserts a fine record.
        /// Returns true on success.
        /// </summary>
        public bool ReturnBook(int loanId, int memberId, DateTime returnDate,
                               int daysOverdue, decimal fineAmount)
        {
            using var conn = DatabaseConnection.Instance.GetConnection();
            using var tran = conn.BeginTransaction();
            try
            {
                // Mark loan as returned
                using var cmd1 = conn.CreateCommand();
                cmd1.Transaction  = tran;
                cmd1.CommandText  = "UPDATE loans SET return_date = @rd WHERE loan_id = @lid";
                cmd1.Parameters.AddWithValue("@rd",  returnDate.ToString("yyyy-MM-dd"));
                cmd1.Parameters.AddWithValue("@lid", loanId);
                cmd1.ExecuteNonQuery();

                // Insert fine if overdue
                if (daysOverdue > 0 && fineAmount > 0)
                {
                    using var cmd2 = conn.CreateCommand();
                    cmd2.Transaction = tran;
                    cmd2.CommandText =
                        "INSERT INTO fines (loan_id, member_id, amount, reason) " +
                        "VALUES (@lid, @mid, @amt, 'Overdue Return')";
                    cmd2.Parameters.AddWithValue("@lid", loanId);
                    cmd2.Parameters.AddWithValue("@mid", memberId);
                    cmd2.Parameters.AddWithValue("@amt", fineAmount);
                    cmd2.ExecuteNonQuery();
                }

                tran.Commit();
                return true;
            }
            catch
            {
                tran.Rollback();
                return false;
            }
        }

        // ── MEMBER REGISTRATION ───────────────────────────────────────────────

        /// <summary>
        /// Checks if an email already exists in the members table.
        /// </summary>
        public bool EmailExists(string email)
        {
            using var conn = DatabaseConnection.Instance.GetConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM members WHERE email = @e";
            cmd.Parameters.AddWithValue("@e", email);
            return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        }

        /// <summary>
        /// Registers a new member. Returns the new member_id or -1 on failure.
        /// </summary>
        public int RegisterMember(string firstName, string lastName,
                                  string email, DateTime membershipDate)
        {
            using var conn = DatabaseConnection.Instance.GetConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText =
                "INSERT INTO members (first_name, last_name, email, membership_date) " +
                "VALUES (@fn, @ln, @email, @md); " +
                "SELECT LAST_INSERT_ID();";
            cmd.Parameters.AddWithValue("@fn",    firstName);
            cmd.Parameters.AddWithValue("@ln",    lastName);
            cmd.Parameters.AddWithValue("@email", email);
            cmd.Parameters.AddWithValue("@md",    membershipDate.ToString("yyyy-MM-dd"));
            try { return Convert.ToInt32(cmd.ExecuteScalar()); }
            catch { return -1; }
        }

        /// <summary>Returns all members for the registration form list.</summary>
        public DataTable GetAllMembers(string search = "")
        {
            var dt = new DataTable();
            using var conn = DatabaseConnection.Instance.GetConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText =
                "SELECT member_id, first_name, last_name, email, membership_date " +
                "FROM members " +
                "WHERE (@s = '' OR first_name LIKE @like " +
                "              OR last_name  LIKE @like " +
                "              OR email      LIKE @like) " +
                "ORDER BY member_id DESC";
            cmd.Parameters.AddWithValue("@s",    search);
            cmd.Parameters.AddWithValue("@like", $"%{search}%");
            using var adapter = new MySqlDataAdapter(cmd);
            adapter.Fill(dt);
            return dt;
        }
    }
}
