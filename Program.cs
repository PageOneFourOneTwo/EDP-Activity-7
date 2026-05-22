using System;
using System.Windows.Forms;
using LibraryMS.Database;
using LibraryMS.Forms;
    /// Commented for Activity 7.
namespace LibraryMS
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();

            // Verify DB connectivity before showing any form
            if (!DatabaseConnection.Instance.TestConnection(out string err))
            {
                MessageBox.Show(
                    $"Cannot connect to the database.\n\n{err}\n\n" +
                    "Please check DatabaseConnection.cs and ensure MySQL is running.",
                    "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            Application.Run(new LoginForm());
        }
    }
}
