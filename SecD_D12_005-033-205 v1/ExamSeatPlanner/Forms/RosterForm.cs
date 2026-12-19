using System;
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
    /// <summary>Invigilator duty roster: automatic fair assignment + manual add/remove with clash checks.</summary>
    public class RosterForm : Form
    {
        private readonly ComboBox cmbExam = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 480 };
        private readonly NumericUpDown numRatio = new NumericUpDown { Minimum = 5, Maximum = 100, Value = 30, Width = 60 };
        private readonly ComboBox cmbRoom = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
        private readonly ComboBox cmbInv = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 230 };
        private readonly ComboBox cmbRole = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 100 };
        private readonly DataGridView grid = new DataGridView();
        private readonly Label lblSummary = new Label { Dock = DockStyle.Bottom, Height = 70, Padding = new Padding(8), BackColor = Color.WhiteSmoke };

        public RosterForm()
        {
            Text = "Invigilator Duty Roster";
            Size = new Size(1000, 600);
            Font = new Font("Segoe UI", 9F);

            grid.Dock = DockStyle.Fill;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.RowHeadersVisible = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = false;
            grid.BackgroundColor = Color.White;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            var top = new Panel { Dock = DockStyle.Top, Height = 112 };
            top.Controls.Add(new Label { Text = "Exam:", Location = new Point(10, 14), AutoSize = true });
            cmbExam.Location = new Point(55, 10);
            top.Controls.Add(cmbExam);

            top.Controls.Add(new Label { Text = "Students per invigilator:", Location = new Point(560, 14), AutoSize = true });
            numRatio.Location = new Point(710, 10);
            top.Controls.Add(numRatio);
            var btnAuto = new Button { Text = "Auto Assign", Location = new Point(780, 8), Size = new Size(110, 28), BackColor = Color.SeaGreen, ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            top.Controls.Add(btnAuto);

            top.Controls.Add(new Label { Text = "Manual duty:  Room", Location = new Point(10, 60), AutoSize = true });
            cmbRoom.Location = new Point(120, 56);
            top.Controls.Add(cmbRoom);
            top.Controls.Add(new Label { Text = "Invigilator", Location = new Point(285, 60), AutoSize = true });
            cmbInv.Location = new Point(350, 56);
            top.Controls.Add(cmbInv);
            top.Controls.Add(new Label { Text = "Role", Location = new Point(590, 60), AutoSize = true });
            cmbRole.Location = new Point(625, 56);
            cmbRole.Items.AddRange(new object[] { "Head", "Assistant" });
            cmbRole.SelectedIndex = 1;
            top.Controls.Add(cmbRole);
            var btnAdd = new Button { Text = "Add Duty", Location = new Point(740, 54), Size = new Size(90, 28) };
            var btnDel = new Button { Text = "Remove Selected", Location = new Point(840, 54), Size = new Size(120, 28), BackColor = Color.Firebrick, ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            top.Controls.Add(btnAdd);
            top.Controls.Add(btnDel);

            Controls.Add(grid);
            Controls.Add(lblSummary);
            Controls.Add(top);

            btnAuto.Click += (s, e) => AutoAssign();
            btnAdd.Click += (s, e) => AddManual();
            btnDel.Click += (s, e) => RemoveSelected();
            cmbExam.SelectedIndexChanged += (s, e) => Reload();
            Activated += (s, e) => ErrorHelper.Guard(() =>
            {
                var fresh = ExamRepository.GetInvigilators();
                var cur = cmbInv.DataSource as System.Collections.Generic.List<Invigilator>;
                if (cur == null || !cur.Select(i => i.Id + i.ToString()).SequenceEqual(fresh.Select(i => i.Id + i.ToString())))
                    cmbInv.DataSource = fresh;
                UiHelper.RefreshExams(cmbExam);
                Reload();
            });
            Load += (s, e) => ErrorHelper.Guard(() =>
            {
                cmbInv.DataSource = ExamRepository.GetInvigilators();
                cmbExam.DataSource = ExamRepository.GetExams();
            });
        }

        private int ExamId { get { var ex = cmbExam.SelectedItem as Exam; return ex == null ? 0 : ex.ExamId; } }

        private void Reload()
        {
            if (ExamId == 0) return;
            ErrorHelper.Guard(() =>
            {
                var rooms = ExamRepository.GetRooms();
                var loads = RosterService.GetRoomLoads(ExamId);
                cmbRoom.DataSource = rooms.Where(r => loads.ContainsKey(r.RoomId)).ToList();

                DataTable dt = Db.Query(@"SELECT d.DutyId, r.RoomName AS Room, i.EmpCode, i.FullName AS Invigilator, d.DutyRole AS Role
                                          FROM DutyRoster d
                                          JOIN Rooms r ON r.RoomId = d.RoomId
                                          JOIN Invigilators i ON i.InvigilatorId = d.InvigilatorId
                                          WHERE d.ExamId=@e ORDER BY r.RoomName, d.DutyRole, i.FullName", Db.P("@e", ExamId));
                grid.DataSource = dt;
                if (grid.Columns["DutyId"] != null) grid.Columns["DutyId"].Visible = false;

                // LINQ summary: required vs assigned per room
                var assigned = dt.AsEnumerable().GroupBy(r => r.Field<string>("Room")).ToDictionary(g => g.Key, g => g.Count());
                int ratio = (int)numRatio.Value;
                var lines = rooms.Where(r => loads.ContainsKey(r.RoomId)).OrderBy(r => r.RoomName).Select(r =>
                {
                    int need = Math.Max(1, (int)Math.Ceiling(loads[r.RoomId] / (double)ratio));
                    int have = assigned.ContainsKey(r.RoomName) ? assigned[r.RoomName] : 0;
                    return r.RoomName + ": " + loads[r.RoomId] + " students, needs " + need + ", assigned " + have + (have < need ? "  (SHORT)" : "");
                }).ToList();
                lblSummary.Text = lines.Count == 0 ? "No seating plan saved for this exam - allocate seats first."
                                                   : string.Join("\n", lines.ToArray());
            });
        }

        private void AutoAssign()
        {
            if (ExamId == 0) return;
            if (grid.Rows.Count > 0 &&
                MessageBox.Show("This replaces the existing roster of this exam. Continue?", "Auto assign", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            RosterResult res = null;
            if (ErrorHelper.Guard(() => res = RosterService.AutoAssign(ExamId, (int)numRatio.Value)))
            {
                Reload();
                string msg = res.Assigned + " duty(ies) assigned.";
                if (res.Shortage > 0) msg += "\n" + res.Shortage + " position(s) could not be filled - not enough free invigilators. Add invigilators or increase students per invigilator.";
                MessageBox.Show(msg, "Auto assign", MessageBoxButtons.OK, res.Shortage > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
            }
        }

        private void AddManual()
        {
            if (ErrorHelper.Guard(() =>
            {
                var room = cmbRoom.SelectedItem as Room;
                var inv = cmbInv.SelectedItem as Invigilator;
                if (room == null) throw new ValidationException("Select a room (the exam needs a saved seating plan).");
                if (inv == null) throw new ValidationException("Select an invigilator.");
                string role = cmbRole.SelectedItem.ToString();

                if (Convert.ToInt32(Db.Scalar("SELECT COUNT(*) FROM DutyRoster WHERE ExamId=@e AND InvigilatorId=@i", Db.P("@e", ExamId), Db.P("@i", inv.Id))) > 0)
                    throw new ValidationException(inv.FullName + " is already assigned to this exam.");
                if (RosterService.IsBusy(ExamId, inv.Id))
                    throw new ValidationException(inv.FullName + " is already on duty in another exam at the same time.");
                if (role == "Head" && Convert.ToInt32(Db.Scalar("SELECT COUNT(*) FROM DutyRoster WHERE ExamId=@e AND RoomId=@r AND DutyRole='Head'",
                        Db.P("@e", ExamId), Db.P("@r", room.RoomId))) > 0)
                    throw new ValidationException(room.RoomName + " already has a Head invigilator.");

                Db.Execute("INSERT INTO DutyRoster (ExamId, RoomId, InvigilatorId, DutyRole) VALUES (@e,@r,@i,@role)",
                    Db.P("@e", ExamId), Db.P("@r", room.RoomId), Db.P("@i", inv.Id), Db.P("@role", role));
            })) Reload();
        }

        private void RemoveSelected()
        {
            if (grid.CurrentRow == null) return;
            int id = Convert.ToInt32(grid.CurrentRow.Cells["DutyId"].Value);
            if (MessageBox.Show("Remove the selected duty?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            if (ErrorHelper.Guard(() => Db.Execute("DELETE FROM DutyRoster WHERE DutyId=@id", Db.P("@id", id)))) Reload();
        }
    }
}
