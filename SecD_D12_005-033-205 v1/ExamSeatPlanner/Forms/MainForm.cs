using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using ExamSeatPlanner.Data;

namespace ExamSeatPlanner.Forms
{
    /// <summary>MDI parent window: menu, dashboard counters, status bar.</summary>
    public class MainForm : Form
    {
        private readonly Label lblStats = new Label();
        private readonly ToolStripStatusLabel lblUser = new ToolStripStatusLabel();
        private readonly ToolStripStatusLabel lblClock = new ToolStripStatusLabel { Spring = true, TextAlign = ContentAlignment.MiddleRight };
        private readonly Timer timer = new Timer { Interval = 1000 };
        private int tick;
        public bool LogoutRequested { get; private set; }

        public MainForm(string user)
        {
            Text = "Exam Hall Seating & Invigilator Planner  |  CS-303 Project D12";
            IsMdiContainer = true;
            WindowState = FormWindowState.Maximized;
            Font = new Font("Segoe UI", 9F);

            var menu = new MenuStrip();
            var masters = new ToolStripMenuItem("&Masters");
            masters.DropDownItems.Add("Exam &Rooms", null, (s, e) => Open<RoomsForm>());
            masters.DropDownItems.Add("&Students", null, (s, e) => Open<StudentsForm>());
            masters.DropDownItems.Add("&Invigilators", null, (s, e) => Open<InvigilatorsForm>());
            masters.DropDownItems.Add("Exam &Schedule", null, (s, e) => Open<ExamsForm>());

            var planning = new ToolStripMenuItem("&Planning");
            planning.DropDownItems.Add("Exam &Enrollment", null, (s, e) => Open<EnrollmentForm>());
            planning.DropDownItems.Add("Seat &Allocation", null, (s, e) => Open<SeatingForm>());
            planning.DropDownItems.Add("&Duty Roster", null, (s, e) => Open<RosterForm>());

            var reports = new ToolStripMenuItem("&Reports");
            reports.DropDownItems.Add("Seating && Roster Reports", null, (s, e) => Open<ReportsForm>());

            var window = new ToolStripMenuItem("&Window");
            window.DropDownItems.Add("Cascade", null, (s, e) => LayoutMdi(MdiLayout.Cascade));
            window.DropDownItems.Add("Tile Horizontal", null, (s, e) => LayoutMdi(MdiLayout.TileHorizontal));
            window.DropDownItems.Add("Tile Vertical", null, (s, e) => LayoutMdi(MdiLayout.TileVertical));
            window.DropDownItems.Add("Close All", null, (s, e) => { foreach (Form f in MdiChildren) f.Close(); });

            var account = new ToolStripMenuItem("&Account");
            account.DropDownItems.Add("Log&out", null, (s, e) => { LogoutRequested = true; Close(); });
            account.DropDownItems.Add("E&xit", null, (s, e) => Close());

            var help = new ToolStripMenuItem("&Help");
            help.DropDownItems.Add("About", null, (s, e) => MessageBox.Show(
                "Exam Hall Seating & Invigilator Planner\nCS-303 Advance Programming Techniques - Project D12\n\nC# Windows Forms (.NET Framework) + SQL Server (ADO.NET)",
                "About", MessageBoxButtons.OK, MessageBoxIcon.Information));

            menu.Items.AddRange(new ToolStripItem[] { masters, planning, reports, window, account, help });
            MainMenuStrip = menu;

            lblStats.Dock = DockStyle.Fill;
            lblStats.TextAlign = ContentAlignment.MiddleCenter;
            lblStats.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            var dash = new Panel { Dock = DockStyle.Top, Height = 46, BackColor = Color.FromArgb(226, 232, 240) };
            dash.Controls.Add(lblStats);

            var status = new StatusStrip();
            lblUser.Text = "User: " + user;
            status.Items.Add(lblUser);
            status.Items.Add(lblClock);

            Controls.Add(dash);
            Controls.Add(status);
            Controls.Add(menu);

            timer.Tick += (s, e) =>
            {
                lblClock.Text = DateTime.Now.ToString("dddd, dd MMM yyyy  HH:mm:ss");
                if (tick++ % 5 == 0) RefreshStats();
            };
            Load += (s, e) => { RefreshStats(); timer.Start(); };
            FormClosed += (s, e) => timer.Stop();
        }

        private void Open<T>() where T : Form, new()
        {
            foreach (Form f in MdiChildren)
                if (f is T) { f.Activate(); return; }
            var child = new T();
            child.MdiParent = this;
            child.Show();
        }

        private void RefreshStats()
        {
            try
            {
                DataRow r = Db.Query(@"SELECT (SELECT COUNT(*) FROM Rooms) AS Rooms, (SELECT ISNULL(SUM(Capacity),0) FROM Rooms) AS Seats,
                                       (SELECT COUNT(*) FROM Students) AS Students, (SELECT COUNT(*) FROM Exams) AS Exams,
                                       (SELECT COUNT(*) FROM Invigilators) AS Invs").Rows[0];
                lblStats.Text = "Rooms: " + r["Rooms"] + " (" + r["Seats"] + " seats)     Students: " + r["Students"] +
                                "     Exams: " + r["Exams"] + "     Invigilators: " + r["Invs"];
            }
            catch (Exception)
            {
                lblStats.Text = "Database not reachable - run ExamSeatDB.sql and check App.config";
            }
        }
    }
}
