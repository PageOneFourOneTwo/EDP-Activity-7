using System;
using System.Data;
using MySqlConnector;

namespace LibraryMS.Database
{
    public class ReportRepository
    {
        public DataTable GetBorrowingReport(DateTime from, DateTime to)
        {
            var dt = new DataTable();
            using var conn = DatabaseConnection.Instance.GetConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText =
                "SELECT l.loan_id AS 'Loan ID', " +
                "CONCAT(m.first_name,' ',m.last_name) AS 'Member Name', " +
                "b.title AS 'Book Title', a.author_name AS 'Author', " +
                "l.loan_date AS 'Loan Date', l.due_date AS 'Due Date', " +
                "IFNULL(CAST(l.return_date AS CHAR),'Not Yet Returned') AS 'Return Date', " +
                "CASE WHEN l.return_date IS NULL AND l.due_date < CURDATE() THEN 'Overdue' " +
                "     WHEN l.return_date IS NULL THEN 'Active' ELSE 'Returned' END AS 'Status' " +
                "FROM loans l " +
                "JOIN members m ON l.member_id=m.member_id " +
                "JOIN book_copies bc ON l.copy_id=bc.copy_id " +
                "JOIN books b ON bc.book_id=b.book_id " +
                "JOIN authors a ON b.author_id=a.author_id " +
                "WHERE l.loan_date BETWEEN @from AND @to ORDER BY l.loan_date DESC";
            cmd.Parameters.AddWithValue("@from", from.ToString("yyyy-MM-dd"));
            cmd.Parameters.AddWithValue("@to",   to.ToString("yyyy-MM-dd"));
            using var adapter = new MySqlDataAdapter(cmd);
            adapter.Fill(dt);
            return dt;
        }

        public DataTable GetOverdueFinesReport(DateTime from, DateTime to)
        {
            var dt = new DataTable();
            using var conn = DatabaseConnection.Instance.GetConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText =
                "SELECT l.loan_id AS 'Loan ID', " +
                "CONCAT(m.first_name,' ',m.last_name) AS 'Member Name', " +
                "b.title AS 'Book Title', l.due_date AS 'Due Date', " +
                "DATEDIFF(IFNULL(l.return_date,CURDATE()),l.due_date) AS 'Days Overdue', " +
                "IFNULL(f.amount,0.00) AS 'Fine Amount (P)', " +
                "CASE WHEN f.is_paid=1 THEN 'Paid' WHEN f.fine_id IS NOT NULL THEN 'Unpaid' " +
                "     ELSE 'No Fine' END AS 'Fine Status' " +
                "FROM loans l " +
                "JOIN members m ON l.member_id=m.member_id " +
                "JOIN book_copies bc ON l.copy_id=bc.copy_id " +
                "JOIN books b ON bc.book_id=b.book_id " +
                "LEFT JOIN fines f ON f.loan_id=l.loan_id " +
                "WHERE (l.due_date < CURDATE() OR f.fine_id IS NOT NULL) " +
                "AND l.loan_date BETWEEN @from AND @to ORDER BY l.due_date ASC";
            cmd.Parameters.AddWithValue("@from", from.ToString("yyyy-MM-dd"));
            cmd.Parameters.AddWithValue("@to",   to.ToString("yyyy-MM-dd"));
            using var adapter = new MySqlDataAdapter(cmd);
            adapter.Fill(dt);
            return dt;
        }

        public DataTable GetMemberActivityReport(DateTime from, DateTime to)
        {
            var dt = new DataTable();
            using var conn = DatabaseConnection.Instance.GetConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText =
                "SELECT m.member_id AS 'Member ID', " +
                "CONCAT(m.first_name,' ',m.last_name) AS 'Member Name', " +
                "m.email AS 'Email', m.membership_date AS 'Joined Date', " +
                "COUNT(l.loan_id) AS 'Total Borrowed', " +
                "SUM(CASE WHEN l.return_date IS NULL THEN 1 ELSE 0 END) AS 'Active Loans', " +
                "SUM(CASE WHEN l.return_date IS NULL AND l.due_date < CURDATE() THEN 1 ELSE 0 END) AS 'Overdue', " +
                "IFNULL(SUM(f.amount),0.00) AS 'Total Fines (P)' " +
                "FROM members m " +
                "LEFT JOIN loans l ON m.member_id=l.member_id AND l.loan_date BETWEEN @from AND @to " +
                "LEFT JOIN fines f ON f.member_id=m.member_id " +
                "GROUP BY m.member_id,m.first_name,m.last_name,m.email,m.membership_date " +
                "ORDER BY COUNT(l.loan_id) DESC";
            cmd.Parameters.AddWithValue("@from", from.ToString("yyyy-MM-dd"));
            cmd.Parameters.AddWithValue("@to",   to.ToString("yyyy-MM-dd"));
            using var adapter = new MySqlDataAdapter(cmd);
            adapter.Fill(dt);
            return dt;
        }
    }
}
