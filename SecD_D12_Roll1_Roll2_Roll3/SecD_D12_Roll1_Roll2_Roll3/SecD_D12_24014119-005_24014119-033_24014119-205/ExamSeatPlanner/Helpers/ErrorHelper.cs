using System;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace ExamSeatPlanner.Helpers
{
    /// <summary>Centralised exception handling: converts exceptions into friendly message boxes.</summary>
    public static class ErrorHelper
    {
        public static string FriendlySql(SqlException ex)
        {
            switch (ex.Number)
            {
                case 2627:
                case 2601: return "A record with the same unique value (roll number / code / name / seat) already exists.";
                case 547:  return "This record is linked with other data (seating, enrollment or duty) so the operation was blocked. Remove the linked records first.";
                case 2:
                case 53:
                case 4060:
                case -1:   return "Cannot connect to SQL Server / database 'ExamSeatDB'. Run Database\\ExamSeatDB.sql and check the connection string in App.config.";
                default:   return "Database error (" + ex.Number + "): " + ex.Message;
            }
        }

        /// <summary>Runs an action and shows a suitable message on failure. Returns true on success.</summary>
        public static bool Guard(Action action)
        {
            try
            {
                action();
                return true;
            }
            catch (ValidationException ex)
            {
                MessageBox.Show(ex.Message, "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show(ex.Message, "Cannot continue", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (SqlException ex)
            {
                MessageBox.Show(FriendlySql(ex), "Database", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Unexpected error: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            return false;
        }
    }
}
