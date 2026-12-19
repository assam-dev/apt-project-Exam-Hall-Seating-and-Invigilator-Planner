using System;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using ExamSeatPlanner.Data;
using ExamSeatPlanner.Helpers;

namespace ExamSeatPlanner.Forms
{
    /// <summary>
    /// Reusable CRUD screen: search box + DataGridView on the left, input fields + buttons on the right.
    /// Child forms (Rooms, Students, Exams, Invigilators) only supply SQL + fields (OOP: abstract class / polymorphism).
    /// </summary>
    public abstract class CrudForm : Form
    {
        protected readonly DataGridView grid = new DataGridView();
        protected readonly TextBox txtSearch = new TextBox();
        protected readonly TableLayoutPanel fields = new TableLayoutPanel();
        protected readonly Label lblStatus = new Label();
        protected DataTable table;

        protected abstract string FormTitle { get; }
        protected abstract string SelectSql { get; }
        protected abstract string IdColumn { get; }
        protected abstract void BuildFields();
        protected abstract void FillFields(DataGridViewRow row);
        protected abstract void ClearFields();
        protected abstract void InsertRecord();
        protected abstract void UpdateRecord(int id);
        protected abstract void DeleteRecord(int id);

        protected CrudForm()
        {
            Size = new Size(1050, 600);
            MinimumSize = new Size(800, 450);
            Font = new Font("Segoe UI", 9F);

            // grid (added first so that Dock=Fill gets the space left over by the other docked panels)
            grid.Dock = DockStyle.Fill;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.BackgroundColor = Color.White;
            grid.RowHeadersVisible = false;
            grid.SelectionChanged += (s, e) => { if (grid.CurrentRow != null) FillFields(grid.CurrentRow); };

            var right = new Panel { Dock = DockStyle.Right, Width = 340, Padding = new Padding(8), BackColor = Color.WhiteSmoke };
            var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 90, FlowDirection = FlowDirection.LeftToRight, WrapContents = true };
            buttons.Controls.Add(MakeButton("Add", Color.SeaGreen, (s, e) => OnAdd()));
            buttons.Controls.Add(MakeButton("Update", Color.SteelBlue, (s, e) => OnUpdate()));
            buttons.Controls.Add(MakeButton("Delete", Color.Firebrick, (s, e) => OnDelete()));
            buttons.Controls.Add(MakeButton("Clear", Color.Gray, (s, e) => { grid.ClearSelection(); ClearFields(); }));

            fields.Dock = DockStyle.Top;
            fields.AutoSize = true;
            fields.ColumnCount = 2;
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 95));
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            right.Controls.Add(fields);
            right.Controls.Add(buttons);

            var top = new Panel { Dock = DockStyle.Top, Height = 40, Padding = new Padding(8, 8, 8, 4) };
            var lblSearch = new Label { Text = "Search:", AutoSize = true, Location = new Point(10, 12) };
            txtSearch.Location = new Point(65, 8);
            txtSearch.Width = 300;
            txtSearch.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            txtSearch.TextChanged += (s, e) => ApplyFilter();
            lblStatus.AutoSize = true;
            lblStatus.Location = new Point(380, 12);
            lblStatus.ForeColor = Color.DimGray;
            top.Controls.Add(lblSearch);
            top.Controls.Add(txtSearch);
            top.Controls.Add(lblStatus);

            Controls.Add(grid);
            Controls.Add(right);
            Controls.Add(top);
        }

        private static Button MakeButton(string text, Color color, EventHandler click)
        {
            var b = new Button { Text = text, Width = 75, Height = 32, BackColor = color, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Margin = new Padding(3, 8, 3, 3) };
            b.Click += click;
            return b;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Text = FormTitle;
            BuildFields();
            RefreshGrid();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            DeselectAll();   // the grid selects its first row when first displayed - undo that
        }

        /// <summary>Adds a "Label : control" row to the right-hand input panel.</summary>
        protected void AddField(string label, Control input)
        {
            int row = fields.RowCount++;
            fields.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var lbl = new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 8, 3, 8) };
            input.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            input.Margin = new Padding(3, 5, 3, 5);
            fields.Controls.Add(lbl, 0, row);
            fields.Controls.Add(input, 1, row);
        }

        protected void RefreshGrid()
        {
            ErrorHelper.Guard(() =>
            {
                table = Db.Query(SelectSql);
                ApplyFilter();
            });
        }

        /// <summary>LINQ search: keeps rows where any column contains the typed text.</summary>
        private void ApplyFilter()
        {
            if (table == null) return;
            string t = txtSearch.Text.Trim();
            DataTable shown = table;
            if (t.Length > 0)
            {
                var rows = table.AsEnumerable()
                    .Where(r => r.ItemArray.Any(v => v != null && v.ToString().IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0))
                    .ToList();
                shown = rows.Count > 0 ? rows.CopyToDataTable() : table.Clone();
            }
            grid.DataSource = shown;
            if (grid.Columns[IdColumn] != null) grid.Columns[IdColumn].Visible = false;
            DeselectAll();
            lblStatus.Text = shown.Rows.Count + " record(s)";
        }

        /// <summary>After every (re)bind nothing is selected, so Update/Delete can never hit a row the user did not click.</summary>
        private void DeselectAll()
        {
            grid.ClearSelection();
            grid.CurrentCell = null;
            ClearFields();
        }

        private int? SelectedId()
        {
            if (grid.CurrentRow == null || !grid.CurrentRow.Selected || grid.SelectedRows.Count != 1) return null;
            object v = grid.CurrentRow.Cells[IdColumn].Value;
            return (v == null || v == DBNull.Value) ? (int?)null : Convert.ToInt32(v);
        }

        private void OnAdd()
        {
            if (ErrorHelper.Guard(InsertRecord))
            {
                RefreshGrid();
                ClearFields();
                lblStatus.Text = "Record added.";
            }
        }

        private void OnUpdate()
        {
            int? id = SelectedId();
            if (id == null) { MessageBox.Show("Select a record from the grid first.", "Update", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            if (ErrorHelper.Guard(() => UpdateRecord(id.Value)))
            {
                RefreshGrid();
                lblStatus.Text = "Record updated.";
            }
        }

        private void OnDelete()
        {
            int? id = SelectedId();
            if (id == null) { MessageBox.Show("Select a record from the grid first.", "Delete", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            if (MessageBox.Show("Delete the selected record permanently?", "Confirm delete", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            if (ErrorHelper.Guard(() => DeleteRecord(id.Value)))
            {
                RefreshGrid();
                ClearFields();
                lblStatus.Text = "Record deleted.";
            }
        }

        protected static string Str(DataGridViewRow row, string col)
        {
            object v = row.Cells[col].Value;
            return v == null || v == DBNull.Value ? "" : v.ToString();
        }
    }
}
