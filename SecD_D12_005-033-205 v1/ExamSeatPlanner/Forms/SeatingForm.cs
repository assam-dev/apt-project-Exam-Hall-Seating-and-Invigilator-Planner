using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using ExamSeatPlanner.Helpers;
using ExamSeatPlanner.Models;
using ExamSeatPlanner.Services;

namespace ExamSeatPlanner.Forms
{
    /// <summary>Generates, previews (colour-coded seat map per room) and saves the anti-cheating seating plan.</summary>
    public class SeatingForm : Form
    {
        private readonly ComboBox cmbExam = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 420 };
        private readonly CheckedListBox clbRooms = new CheckedListBox { CheckOnClick = true, Height = 90, Width = 260 };
        private readonly CheckBox chkAnti = new CheckBox { Text = "Anti-cheating (checkerboard) mode", Checked = true, AutoSize = true };
        private readonly Button btnGen = new Button { Text = "Generate Preview", Width = 130, Height = 30 };
        private readonly Button btnSave = new Button { Text = "Save Allocation", Width = 130, Height = 30, Enabled = false };
        private readonly Button btnClear = new Button { Text = "Delete Saved Plan", Width = 130, Height = 30 };
        private readonly Label lblInfo = new Label { AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold), ForeColor = Color.DarkSlateBlue };
        private readonly TabControl tabs = new TabControl { Dock = DockStyle.Fill };
        private readonly FlowLayoutPanel legend = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 32 };
        private readonly ToolTip tip = new ToolTip();
        private List<SeatAssignment> current = new List<SeatAssignment>();
        private List<Room> allRooms = new List<Room>();

        private static readonly Color[] Palette =
        {
            Color.FromArgb(198, 224, 255), Color.FromArgb(255, 226, 190), Color.FromArgb(205, 240, 205),
            Color.FromArgb(240, 205, 240), Color.FromArgb(255, 250, 180), Color.FromArgb(210, 235, 235)
        };

        public SeatingForm()
        {
            Text = "Seat Allocation";
            Size = new Size(1100, 680);
            Font = new Font("Segoe UI", 9F);

            var top = new Panel { Dock = DockStyle.Top, Height = 128 };
            top.Controls.Add(new Label { Text = "Exam:", Location = new Point(10, 12), AutoSize = true });
            cmbExam.Location = new Point(55, 8);
            top.Controls.Add(cmbExam);
            top.Controls.Add(new Label { Text = "Rooms to use (tick):", Location = new Point(10, 40), AutoSize = true });
            clbRooms.Location = new Point(135, 38);
            top.Controls.Add(clbRooms);
            chkAnti.Location = new Point(420, 40);
            btnGen.Location = new Point(420, 65);
            btnSave.Location = new Point(560, 65);
            btnClear.Location = new Point(700, 65);
            lblInfo.Location = new Point(420, 102);
            top.Controls.AddRange(new Control[] { chkAnti, btnGen, btnSave, btnClear, lblInfo });

            Controls.Add(tabs);
            Controls.Add(legend);
            Controls.Add(top);

            btnGen.Click += (s, e) => Generate();
            btnSave.Click += (s, e) => Save();
            btnClear.Click += (s, e) => DeleteSaved();
            cmbExam.SelectedIndexChanged += (s, e) => LoadSaved();
            Load += (s, e) => Init();
            Activated += (s, e) => ErrorHelper.Guard(() => { RefreshRooms(); UiHelper.RefreshExams(cmbExam); });
        }

        private Exam SelectedExam { get { return cmbExam.SelectedItem as Exam; } }

        private void Init()
        {
            ErrorHelper.Guard(() =>
            {
                allRooms = ExamRepository.GetRooms();
                foreach (Room r in allRooms) clbRooms.Items.Add(r, false);
                cmbExam.DataSource = ExamRepository.GetExams();
            });
        }

        /// <summary>Picks up rooms that were added/edited in the Rooms screen while this window was open.</summary>
        private void RefreshRooms()
        {
            List<Room> fresh = ExamRepository.GetRooms();
            if (fresh.Select(r => r.RoomId + r.ToString()).SequenceEqual(allRooms.Select(r => r.RoomId + r.ToString()))) return;
            var checkedIds = new HashSet<int>(clbRooms.CheckedItems.Cast<Room>().Select(r => r.RoomId));
            allRooms = fresh;
            clbRooms.Items.Clear();
            foreach (Room r in fresh) clbRooms.Items.Add(r, checkedIds.Contains(r.RoomId));
        }

        private void LoadSaved()
        {
            if (SelectedExam == null) return;
            ErrorHelper.Guard(() =>
            {
                current = ExamRepository.GetSavedSeating(SelectedExam.ExamId);
                var usedIds = new HashSet<int>(current.Select(c => c.Room.RoomId));
                for (int i = 0; i < clbRooms.Items.Count; i++)
                    clbRooms.SetItemChecked(i, usedIds.Contains(((Room)clbRooms.Items[i]).RoomId));
                btnSave.Enabled = false;
                Render();
                lblInfo.Text = current.Count > 0 ? "Saved plan loaded: " + current.Count + " students seated. Risky adjacent pairs: " + SeatingEngine.CountRiskyPairs(current)
                                                 : "No saved plan for this exam yet.";
            });
        }

        private void Generate()
        {
            if (SelectedExam == null) return;
            ErrorHelper.Guard(() =>
            {
                List<Room> rooms = clbRooms.CheckedItems.Cast<Room>().ToList();
                if (rooms.Count == 0) throw new ValidationException("Tick at least one room.");
                List<Student> students = ExamRepository.GetEnrolledStudents(SelectedExam.ExamId);

                List<string> clashes = ExamRepository.GetRoomClashes(SelectedExam.ExamId, rooms.Select(r => r.RoomId));
                if (clashes.Count > 0)
                    throw new ValidationException("Room clash detected:\n- " + string.Join("\n- ", clashes.ToArray()));

                current = SeatingEngine.Generate(students, rooms, chkAnti.Checked);
                int risky = SeatingEngine.CountRiskyPairs(current);
                int plain = SeatingEngine.CountRiskyPairs(SeatingEngine.Generate(students, rooms, false));
                lblInfo.Text = "Students: " + students.Count + "   Seated: " + current.Count + "   Risky adjacent pairs: " + risky +
                               "   (plain sequential seating would give " + plain + ")";
                Render();
                btnSave.Enabled = true;
            });
        }

        private void Save()
        {
            if (SelectedExam == null || current.Count == 0) return;
            if (MessageBox.Show("Saving replaces the previous seating plan AND duty roster of this exam. Continue?", "Save allocation",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            if (ErrorHelper.Guard(() =>
            {
                int examId = SelectedExam.ExamId;
                // the preview must still match the database (enrollment / rooms may have changed meanwhile)
                var enrolledIds = ExamRepository.GetEnrolledStudents(examId).Select(s => s.Id).OrderBy(i => i).ToList();
                var previewIds = current.Select(c => c.Student.Id).OrderBy(i => i).ToList();
                if (!enrolledIds.SequenceEqual(previewIds))
                    throw new ValidationException("The enrolled students changed after this preview was generated. Click Generate Preview again.");
                List<string> clashes = ExamRepository.GetRoomClashes(examId, current.Select(c => c.Room.RoomId).Distinct());
                if (clashes.Count > 0)
                    throw new ValidationException("Room clash detected:\n- " + string.Join("\n- ", clashes.ToArray()));
                var liveRooms = ExamRepository.GetRooms().ToDictionary(r => r.RoomId);
                foreach (SeatAssignment s in current)
                {
                    Room live;
                    if (!liveRooms.TryGetValue(s.Room.RoomId, out live) || s.Row >= live.Rows || s.Col >= live.Cols)
                        throw new ValidationException("Room " + s.Room.RoomName + " was changed or deleted after the preview. Click Generate Preview again.");
                }
                ExamRepository.SaveSeating(examId, current);
            }))
            {
                btnSave.Enabled = false;
                MessageBox.Show("Seating plan saved. Now assign invigilators from Planning > Duty Roster.", "Saved", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void DeleteSaved()
        {
            if (SelectedExam == null) return;
            if (MessageBox.Show("Delete the saved seating plan and duty roster of this exam?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            if (ErrorHelper.Guard(() => ExamRepository.ClearSeating(SelectedExam.ExamId)))
                LoadSaved();
        }

        /// <summary>Builds one tab per room containing a coloured grid of seat labels.</summary>
        private void Render()
        {
            tabs.TabPages.Clear();
            legend.Controls.Clear();
            if (current.Count == 0) return;

            var depts = current.Select(c => c.Student.Department).Distinct().OrderBy(d => d).ToList();
            Func<string, Color> colorOf = d => Palette[depts.IndexOf(d) % Palette.Length];
            legend.Controls.Add(new Label { Text = "Departments:", AutoSize = true, Margin = new Padding(6, 8, 3, 0) });
            foreach (string d in depts)
                legend.Controls.Add(new Label { Text = " " + d + " ", BackColor = colorOf(d), BorderStyle = BorderStyle.FixedSingle, AutoSize = true, Margin = new Padding(4, 6, 4, 0) });

            foreach (var group in current.GroupBy(c => c.Room.RoomId).OrderBy(g => g.First().Room.RoomName))
            {
                Room room = group.First().Room;
                var page = new TabPage(room.RoomName + " (" + group.Count() + "/" + room.Capacity + ")");
                var panel = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
                panel.Controls.Add(new Label
                {
                    Text = "FRONT OF ROOM / BOARD", TextAlign = ContentAlignment.MiddleCenter, BackColor = Color.DimGray, ForeColor = Color.White,
                    Location = new Point(6, 4), Size = new Size(room.Cols * 68 - 4, 22)
                });
                var map = group.ToDictionary(g => Tuple.Create(g.Row, g.Col));
                for (int r = 0; r < room.Rows; r++)
                {
                    for (int c = 0; c < room.Cols; c++)
                    {
                        var lbl = new Label
                        {
                            Location = new Point(6 + c * 68, 32 + r * 40), Size = new Size(64, 36),
                            TextAlign = ContentAlignment.MiddleCenter, BorderStyle = BorderStyle.FixedSingle, Font = new Font("Segoe UI", 7F)
                        };
                        SeatAssignment s;
                        if (map.TryGetValue(Tuple.Create(r, c), out s))
                        {
                            lbl.Text = s.SeatLabel + "\n" + s.Student.RollNumber;
                            lbl.BackColor = colorOf(s.Student.Department);
                            tip.SetToolTip(lbl, s.Student.FullName + " | " + s.Student.Department + " | Seat " + s.SeatLabel);
                        }
                        else
                        {
                            lbl.Text = (char)('A' + r) + (c + 1).ToString() + "\n-";
                            lbl.BackColor = Color.Gainsboro;
                            lbl.ForeColor = Color.Gray;
                        }
                        panel.Controls.Add(lbl);
                    }
                }
                page.Controls.Add(panel);
                tabs.TabPages.Add(page);
            }
        }
    }
}
