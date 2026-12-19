using System;
using System.Drawing;
using System.Windows.Forms;
using ExamSeatPlanner.Data;
using ExamSeatPlanner.Helpers;

namespace ExamSeatPlanner.Forms
{
    public class LoginForm : Form
    {
        private readonly TextBox txtUser = new TextBox();
        private readonly TextBox txtPass = new TextBox { UseSystemPasswordChar = true };
        private int attempts;
        public string LoggedInUser { get; private set; }

        public LoginForm()
        {
            Text = "Exam Seat Planner - Login";
            ClientSize = new Size(360, 230);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            Font = new Font("Segoe UI", 9.5F);

            var title = new Label { Text = "Exam Hall Seating &\nInvigilator Planner", Font = new Font("Segoe UI", 14F, FontStyle.Bold), ForeColor = Color.FromArgb(44, 82, 130), Location = new Point(20, 15), Size = new Size(320, 55), UseMnemonic = false };
            var lu = new Label { Text = "Username", Location = new Point(20, 88), AutoSize = true };
            var lp = new Label { Text = "Password", Location = new Point(20, 123), AutoSize = true };
            txtUser.Location = new Point(110, 85); txtUser.Width = 220;
            txtPass.Location = new Point(110, 120); txtPass.Width = 220;
            var btn = new Button { Text = "Login", Location = new Point(110, 165), Size = new Size(100, 32), BackColor = Color.SteelBlue, ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            var cancel = new Button { Text = "Exit", Location = new Point(230, 165), Size = new Size(100, 32), DialogResult = DialogResult.Cancel };
            btn.Click += (s, e) => DoLogin();
            AcceptButton = btn;
            CancelButton = cancel;
            Controls.AddRange(new Control[] { title, lu, lp, txtUser, txtPass, btn, cancel });
        }

        private void DoLogin()
        {
            ErrorHelper.Guard(() =>
            {
                string user = Validator.Check(Validator.Username, txtUser.Text, "Username", "admin");
                string pass = Validator.Required(txtPass.Text, "Password");
                object hit = Db.Scalar("SELECT COUNT(*) FROM Users WHERE Username=@u AND PasswordHash=@p",
                    Db.P("@u", user), Db.P("@p", Security.Sha256(pass)));
                if (Convert.ToInt32(hit) == 1)
                {
                    LoggedInUser = user;
                    DialogResult = DialogResult.OK;
                    return;
                }
                attempts++;
                if (attempts >= 3)
                {
                    MessageBox.Show("Too many failed attempts. The application will close.", "Login", MessageBoxButtons.OK, MessageBoxIcon.Stop);
                    DialogResult = DialogResult.Cancel;
                    return;
                }
                throw new ValidationException("Wrong username or password. Attempt " + attempts + " of 3.");
            });
        }
    }
}
