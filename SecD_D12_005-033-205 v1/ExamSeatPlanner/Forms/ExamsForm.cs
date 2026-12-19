using System;
using System.Windows.Forms;
using ExamSeatPlanner.Data;
using ExamSeatPlanner.Helpers;

namespace ExamSeatPlanner.Forms
{
    public class ExamsForm : CrudForm
    {
        private readonly TextBox txtCode = new TextBox();
        private readonly TextBox txtName = new TextBox();
        private readonly DateTimePicker dtpDate = new DateTimePicker { Format = DateTimePickerFormat.Short };
        private readonly DateTimePicker dtpStart = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "hh:mm tt", ShowUpDown = true };
        private readonly DateTimePicker dtpEnd = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "hh:mm tt", ShowUpDown = true };

        protected override string FormTitle { get { return "Exam Schedule (Date Sheet)"; } }
        protected override string IdColumn { get { return "ExamId"; } }
        protected override string SelectSql
        {
            get { return "SELECT ExamId, CourseCode, CourseName, ExamDate, StartTime, EndTime FROM Exams ORDER BY ExamDate, StartTime"; }
        }

        protected override void BuildFields()
        {
            dtpStart.Value = DateTime.Today.AddHours(9);
            dtpEnd.Value = DateTime.Today.AddHours(12);
            dtpDate.MinDate = new DateTime(2000, 1, 1);
            AddField("Course Code", txtCode);
            AddField("Course Name", txtName);
            AddField("Exam Date", dtpDate);
            AddField("Start Time", dtpStart);
            AddField("End Time", dtpEnd);
            grid.DataBindingComplete += (s, e) =>
            {
                if (grid.Columns["ExamDate"] != null) grid.Columns["ExamDate"].DefaultCellStyle.Format = "dd-MMM-yyyy";
            };
        }

        protected override void FillFields(DataGridViewRow row)
        {
            txtCode.Text = Str(row, "CourseCode");
            txtName.Text = Str(row, "CourseName");
            object d = row.Cells["ExamDate"].Value;
            if (d is DateTime) { var dv = (DateTime)d; dtpDate.Value = dv < dtpDate.MinDate ? dtpDate.MinDate : (dv > dtpDate.MaxDate ? dtpDate.MaxDate : dv); }
            object s = row.Cells["StartTime"].Value, e = row.Cells["EndTime"].Value;
            if (s is TimeSpan) dtpStart.Value = DateTime.Today.Add((TimeSpan)s);
            if (e is TimeSpan) dtpEnd.Value = DateTime.Today.Add((TimeSpan)e);
        }

        protected override void ClearFields()
        {
            txtCode.Clear(); txtName.Clear();
            dtpDate.Value = DateTime.Today.AddDays(1);
            dtpStart.Value = DateTime.Today.AddHours(9);
            dtpEnd.Value = DateTime.Today.AddHours(12);
        }

        private TimeSpan StartT { get { return new TimeSpan(dtpStart.Value.Hour, dtpStart.Value.Minute, 0); } }
        private TimeSpan EndT { get { return new TimeSpan(dtpEnd.Value.Hour, dtpEnd.Value.Minute, 0); } }

        private void ReadInputs(out string code, out string name)
        {
            code = Validator.CourseCode(txtCode.Text.ToUpper());
            name = Validator.Required(txtName.Text, "Course Name");
            if (EndT <= StartT)
                throw new ValidationException("End time must be after the start time.");
        }

        protected override void InsertRecord()
        {
            string code, name;
            ReadInputs(out code, out name);
            Db.Execute("INSERT INTO Exams (CourseCode, CourseName, ExamDate, StartTime, EndTime) VALUES (@c,@n,@d,@s,@e)",
                Db.P("@c", code), Db.P("@n", name), Db.P("@d", dtpDate.Value.Date),
                Db.P("@s", StartT), Db.P("@e", EndT));
        }

        protected override void UpdateRecord(int id)
        {
            string code, name;
            ReadInputs(out code, out name);
            // moving an exam that already has seating / duties / enrollments must not create new clashes
            int clashes = Convert.ToInt32(Db.Scalar(@"
                SELECT COUNT(*) FROM Exams o
                WHERE o.ExamId <> @id AND o.ExamDate = @d AND o.StartTime < @e AND o.EndTime > @s AND (
                      EXISTS (SELECT 1 FROM SeatAllocations a JOIN SeatAllocations b ON a.RoomId = b.RoomId WHERE a.ExamId = @id AND b.ExamId = o.ExamId)
                   OR EXISTS (SELECT 1 FROM DutyRoster a JOIN DutyRoster b ON a.InvigilatorId = b.InvigilatorId WHERE a.ExamId = @id AND b.ExamId = o.ExamId)
                   OR EXISTS (SELECT 1 FROM Enrollments a JOIN Enrollments b ON a.StudentId = b.StudentId WHERE a.ExamId = @id AND b.ExamId = o.ExamId))",
                Db.P("@id", id), Db.P("@d", dtpDate.Value.Date), Db.P("@s", StartT), Db.P("@e", EndT)));
            if (clashes > 0)
                throw new ValidationException("The new date/time overlaps another exam that shares rooms, invigilators or students with this one (" + clashes + " clash).");
            Db.Execute("UPDATE Exams SET CourseCode=@c, CourseName=@n, ExamDate=@d, StartTime=@s, EndTime=@e WHERE ExamId=@id",
                Db.P("@c", code), Db.P("@n", name), Db.P("@d", dtpDate.Value.Date),
                Db.P("@s", StartT), Db.P("@e", EndT), Db.P("@id", id));
        }

        protected override void DeleteRecord(int id)
        {
            // enrollments, seating and duty rows are removed by ON DELETE CASCADE
            Db.Execute("DELETE FROM Exams WHERE ExamId=@id", Db.P("@id", id));
        }
    }
}
