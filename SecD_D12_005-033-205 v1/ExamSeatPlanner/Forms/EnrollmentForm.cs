using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using ExamSeatPlanner.Data;
using ExamSeatPlanner.Helpers;
using ExamSeatPlanner.Models;
using ExamSeatPlanner.Services;

namespace ExamSeatPlanner.Forms
{
    /// <summary>Enroll students into an exam (with exam-time clash detection for students).</summary>
    public class EnrollmentForm : Form
    {
        private readonly ComboBox cmbExam = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 480 };
        private readonly ComboBox cmbDept = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 90 };
        private readonly DataGridView gridAvail = MakeGrid();
        private readonly DataGridView gridIn = MakeGrid();
        private readonly Label lblAvail = new Label { AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
        private readonly Label lblIn = new Label { AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
        private DataTable availTable;

        public EnrollmentForm()
        {
            Text = "Exam Enrollment";
            Size = new Size(1000, 600);
            Font = new Font("Segoe UI", 9F);

            var top = new Panel { Dock = DockStyle.Top, Height = 44 };
            top.Controls.Add(new Label { Text = "Exam:", Location = new Point(10, 14), AutoSize = true });
            cmbExam.Location = new Point(55, 10);
            top.Controls.Add(cmbExam);
            top.Controls.Add(new Label { Text = "Dept filter:", Location = new Point(560, 14), AutoSize = true });
            cmbDept.Location = new Point(635, 10);
            top.Controls.Add(cmbDept);

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 2 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var mid = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(8, 40, 8, 8) };
            mid.Controls.Add(MakeBtn("Enroll Selected >>", (s, e) => Enroll(false)));
            mid.Controls.Add(MakeBtn("Enroll All Shown >>", (s, e) => Enroll(true)));
            mid.Controls.Add(MakeBtn("<< Remove Selected", (s, e) => Remove()));

            layout.Controls.Add(lblAvail, 0, 0);
            layout.Controls.Add(lblIn, 2, 0);
            layout.Controls.Add(gridAvail, 0, 1);
            layout.Controls.Add(mid, 1, 1);
            layout.Controls.Add(gridIn, 2, 1);

            Controls.Add(layout);
            Controls.Add(top);

            cmbExam.SelectedIndexChanged += (s, e) => Reload();
            cmbDept.SelectedIndexChanged += (s, e) => ShowAvailable();
            Load += (s, e) => LoadExams();
            Activated += (s, e) => ErrorHelper.Guard(() => { UiHelper.RefreshExams(cmbExam); Reload(); });
        }

        private static DataGridView MakeGrid()
        {
            return new DataGridView
            {
                Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = true, BackgroundColor = Color.White,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };
        }

        private static Button MakeBtn(string text, EventHandler click)
        {
            var b = new Button { Text = text, Width = 130, Height = 32, Margin = new Padding(3, 6, 3, 6) };
            b.Click += click;
            return b;
        }

        private int ExamId { get { var ex = cmbExam.SelectedItem as Exam; return ex == null ? 0 : ex.ExamId; } }

        private void LoadExams()
        {
            ErrorHelper.Guard(() =>
            {
                cmbExam.DataSource = ExamRepository.GetExams();
            });
        }

        private void Reload()
        {
            if (ExamId == 0) return;
            ErrorHelper.Guard(() =>
            {
                availTable = Db.Query(@"SELECT StudentId, RollNumber, FullName, Department FROM Students s
                                        WHERE NOT EXISTS (SELECT 1 FROM Enrollments e WHERE e.StudentId = s.StudentId AND e.ExamId=@e)
                                        ORDER BY RollNumber", Db.P("@e", ExamId));
                DataTable enrolled = Db.Query(@"SELECT s.StudentId, s.RollNumber, s.FullName, s.Department
                                        FROM Students s JOIN Enrollments e ON e.StudentId = s.StudentId
                                        WHERE e.ExamId=@e ORDER BY s.RollNumber", Db.P("@e", ExamId));
                gridIn.DataSource = enrolled;
                HideId(gridIn);
                lblIn.Text = "Enrolled in this exam: " + enrolled.Rows.Count;

                var depts = new List<string> { "All" };
                depts.AddRange(availTable.AsEnumerable().Select(r => r.Field<string>("Department")).Distinct().OrderBy(d => d));
                string keep = cmbDept.SelectedItem as string;
                cmbDept.DataSource = depts;
                if (keep != null && depts.Contains(keep)) cmbDept.SelectedItem = keep;
                ShowAvailable();
            });
        }

        private void ShowAvailable()
        {
            if (availTable == null) return;
            string d = cmbDept.SelectedItem as string;
            DataTable shown = availTable;
            if (d != null && d != "All")
            {
                var rows = availTable.AsEnumerable().Where(r => r.Field<string>("Department") == d).ToList();
                shown = rows.Count > 0 ? rows.CopyToDataTable() : availTable.Clone();
            }
            gridAvail.DataSource = shown;
            HideId(gridAvail);
            lblAvail.Text = "Available students: " + shown.Rows.Count;
        }

        private static void HideId(DataGridView g)
        {
            if (g.Columns["StudentId"] != null) g.Columns["StudentId"].Visible = false;
        }

        private static List<int> SelectedIds(DataGridView g, bool all)
        {
            IEnumerable<DataGridViewRow> rows = all
                ? g.Rows.Cast<DataGridViewRow>()
                : g.SelectedRows.Cast<DataGridViewRow>();
            return rows.Select(r => Convert.ToInt32(r.Cells["StudentId"].Value)).ToList();
        }

        private void Enroll(bool all)
        {
            if (ExamId == 0) return;
            List<int> ids = SelectedIds(gridAvail, all);
            if (ids.Count == 0) { MessageBox.Show("Select at least one student.", "Enroll", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }

            var skipped = new List<string>();
            int done = 0;
            bool ok = ErrorHelper.Guard(() =>
            {
                foreach (int sid in ids)
                {
                    int clash = Convert.ToInt32(Db.Scalar(@"
                        SELECT COUNT(*) FROM Enrollments en
                        JOIN Exams o   ON o.ExamId = en.ExamId
                        JOIN Exams cur ON cur.ExamId = @ex
                        WHERE en.StudentId=@s AND o.ExamId <> @ex AND o.ExamDate = cur.ExamDate
                          AND o.StartTime < cur.EndTime AND o.EndTime > cur.StartTime",
                        Db.P("@ex", ExamId), Db.P("@s", sid)));
                    if (clash > 0)
                    {
                        DataRow r = availTable.AsEnumerable().First(x => (int)x["StudentId"] == sid);
                        skipped.Add((string)r["RollNumber"]);
                        continue;
                    }
                    Db.Execute("INSERT INTO Enrollments (ExamId, StudentId) VALUES (@e,@s)", Db.P("@e", ExamId), Db.P("@s", sid));
                    done++;
                }
            });
            Reload();
            string msg = done + " student(s) enrolled.";
            if (skipped.Count > 0)
                msg += "\n\nSkipped (already have another exam at the same time): " + string.Join(", ", skipped.ToArray());
            if (ok && done > 0)
            {
                int existing = 0;
                ErrorHelper.Guard(() => existing = Convert.ToInt32(Db.Scalar("SELECT COUNT(*) FROM SeatAllocations WHERE ExamId=@e", Db.P("@e", ExamId))));
                if (existing > 0)
                    msg += "\n\nNote: a seating plan already exists - regenerate it so new students get seats.";
            }
            MessageBox.Show(msg, "Enrollment", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void Remove()
        {
            if (ExamId == 0) return;
            List<int> ids = SelectedIds(gridIn, false);
            if (ids.Count == 0) { MessageBox.Show("Select at least one enrolled student.", "Remove", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            if (MessageBox.Show("Remove " + ids.Count + " student(s) from this exam (their seats are released too)?", "Confirm",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            ErrorHelper.Guard(() =>
            {
                foreach (int sid in ids)
                {
                    Db.Execute("DELETE FROM SeatAllocations WHERE ExamId=@e AND StudentId=@s", Db.P("@e", ExamId), Db.P("@s", sid));
                    Db.Execute("DELETE FROM Enrollments WHERE ExamId=@e AND StudentId=@s", Db.P("@e", ExamId), Db.P("@s", sid));
                }
            });
            Reload();
        }
    }
}
