using System;
using System.Windows.Forms;
using ExamSeatPlanner.Data;
using ExamSeatPlanner.Helpers;

namespace ExamSeatPlanner.Forms
{
    public class RoomsForm : CrudForm
    {
        private readonly TextBox txtName = new TextBox();
        private readonly TextBox txtBuilding = new TextBox();
        private readonly NumericUpDown numRows = new NumericUpDown { Minimum = 1, Maximum = 30, Value = 5 };
        private readonly NumericUpDown numCols = new NumericUpDown { Minimum = 1, Maximum = 30, Value = 8 };
        private readonly Label lblCap = new Label { AutoSize = true, Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold) };

        protected override string FormTitle { get { return "Exam Rooms / Halls"; } }
        protected override string IdColumn { get { return "RoomId"; } }
        protected override string SelectSql
        {
            get { return "SELECT RoomId, RoomName, Building, TotalRows, TotalCols, Capacity FROM Rooms ORDER BY RoomName"; }
        }

        protected override void BuildFields()
        {
            AddField("Room Name", txtName);
            AddField("Building", txtBuilding);
            AddField("Rows", numRows);
            AddField("Columns", numCols);
            AddField("Capacity", lblCap);
            numRows.ValueChanged += (s, e) => ShowCapacity();
            numCols.ValueChanged += (s, e) => ShowCapacity();
            ShowCapacity();
        }

        private void ShowCapacity() { lblCap.Text = (numRows.Value * numCols.Value) + " seats"; }

        protected override void FillFields(DataGridViewRow row)
        {
            txtName.Text = Str(row, "RoomName");
            txtBuilding.Text = Str(row, "Building");
            int r, c;
            if (int.TryParse(Str(row, "TotalRows"), out r)) numRows.Value = r;
            if (int.TryParse(Str(row, "TotalCols"), out c)) numCols.Value = c;
        }

        protected override void ClearFields()
        {
            txtName.Clear(); txtBuilding.Clear(); numRows.Value = 5; numCols.Value = 8;
        }

        protected override void InsertRecord()
        {
            string name = Validator.Room(txtName.Text);
            string building = Validator.Required(txtBuilding.Text, "Building");
            Db.Execute("INSERT INTO Rooms (RoomName, Building, TotalRows, TotalCols) VALUES (@n,@b,@r,@c)",
                Db.P("@n", name), Db.P("@b", building), Db.P("@r", (int)numRows.Value), Db.P("@c", (int)numCols.Value));
        }

        protected override void UpdateRecord(int id)
        {
            string name = Validator.Room(txtName.Text);
            string building = Validator.Required(txtBuilding.Text, "Building");
            int outside = Convert.ToInt32(Db.Scalar(
                "SELECT COUNT(*) FROM SeatAllocations WHERE RoomId=@id AND (RowNo>@r OR ColNo>@c)",
                Db.P("@id", id), Db.P("@r", (int)numRows.Value), Db.P("@c", (int)numCols.Value)));
            if (outside > 0)
                throw new ValidationException("Cannot shrink the room: " + outside + " allocated seat(s) lie outside the new size. Clear those seating plans first.");
            Db.Execute("UPDATE Rooms SET RoomName=@n, Building=@b, TotalRows=@r, TotalCols=@c WHERE RoomId=@id",
                Db.P("@n", name), Db.P("@b", building), Db.P("@r", (int)numRows.Value), Db.P("@c", (int)numCols.Value), Db.P("@id", id));
        }

        protected override void DeleteRecord(int id)
        {
            int used = Convert.ToInt32(Db.Scalar(
                "SELECT (SELECT COUNT(*) FROM SeatAllocations WHERE RoomId=@id) + (SELECT COUNT(*) FROM DutyRoster WHERE RoomId=@id)", Db.P("@id", id)));
            if (used > 0)
                throw new ValidationException("This room is used in saved seating plans / duty rosters. Delete those plans first (Seat Allocation > Delete Saved Plan).");
            Db.Execute("DELETE FROM Rooms WHERE RoomId=@id", Db.P("@id", id));
        }
    }
}
