using System;
using System.Windows.Forms;
using ExamSeatPlanner.Forms;

namespace ExamSeatPlanner
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) =>
                MessageBox.Show("Unexpected error: " + e.Exception.Message, "Exam Seat Planner",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);

            while (true)
            {
                string user;
                using (var login = new LoginForm())
                {
                    if (login.ShowDialog() != DialogResult.OK) return;
                    user = login.LoggedInUser;
                }
                var main = new MainForm(user);
                Application.Run(main);
                if (!main.LogoutRequested) return;   // closed normally -> exit; logout -> show login again
            }
        }
    }
}
