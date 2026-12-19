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
                case 2601: return DuplicateMessage(ex.Message);
                case 547:  return "This record is linked with other data (seating, enrollment or duty) so the operation was blocked. Remove the linked records first.";
                case 2:
                case 53:
                case 4060:
                case -1:   return "Cannot connect to SQL Server / database 'ExamSeatDB'. Run Database\\ExamSeatDB.sql and check the connection string in App.config.";
                default:   return "Database error (" + ex.Number + "): " + ex.Message;
            }
        }

        private static string DuplicateMessage(string m)
        {
            if (m.Contains("UQ_Students_Roll")) return "A student with this Roll Number already exists.";
            if (m.Contains("UQ_Rooms_Name"))    return "A room with this name already exists.";
            if (m.Contains("UQ_Inv_EmpCode"))   return "An invigilator with this Employee Code already exists.";
            if (m.Contains("UQ_Inv_Phone"))     return "Another invigilator already uses this phone number.";
            if (m.Contains("UQ_Inv_Email"))     return "Another invigilator already uses this e-mail address.";
            if (m.Contains("UQ_Exams_Slot"))    return "This course already has an exam on the same date.";
            if (m.Contains("UQ_Duty"))          return "This invigilator is already assigned to this exam.";
            if (m.Contains("UQ_Seat_Student"))  return "This student already has a seat in this exam.";
            if (m.Contains("UQ_Seat_Position")) return "That seat is already taken in this exam.";
            if (m.Contains("UQ_Users_Username"))return "This username already exists.";
            if (m.Contains("PK_") || m.Contains("PRIMARY KEY")) return "This record already exists (duplicate entry).";
            return "A record with the same unique value already exists.";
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
