using System;
using System.Windows.Forms;
using ExamSeatPlanner.Data;
using ExamSeatPlanner.Helpers;

namespace ExamSeatPlanner.Forms
{
    public class StudentsForm : CrudForm
    {
        private readonly TextBox txtRoll = new TextBox();
        private readonly TextBox txtName = new TextBox();
        private readonly ComboBox cmbDept = new ComboBox { DropDownStyle = ComboBoxStyle.DropDown };
        private readonly NumericUpDown numSem = new NumericUpDown { Minimum = 1, Maximum = 8, Value = 1 };

        protected override string FormTitle { get { return "Students"; } }
        protected override string IdColumn { get { return "StudentId"; } }
        protected override string SelectSql
        {
            get { return "SELECT StudentId, RollNumber, FullName, Department, Semester FROM Students ORDER BY RollNumber"; }
        }

        protected override void BuildFields()
        {
            cmbDept.Items.AddRange(new object[] { "CS", "SE", "EE", "ME", "CE", "BBA" });
            AddField("Roll Number", txtRoll);
            AddField("Full Name", txtName);
            AddField("Department", cmbDept);
            AddField("Semester", numSem);
        }

        protected override void FillFields(DataGridViewRow row)
        {
            txtRoll.Text = Str(row, "RollNumber");
            txtName.Text = Str(row, "FullName");
            cmbDept.Text = Str(row, "Department");
            int s;
            if (int.TryParse(Str(row, "Semester"), out s)) numSem.Value = s;
        }

        protected override void ClearFields()
        {
            txtRoll.Clear(); txtName.Clear(); cmbDept.Text = ""; numSem.Value = 1;
        }

        protected override void InsertRecord()
        {
            string roll = Validator.RollNumber(txtRoll.Text.ToUpper());
            string name = Validator.PersonName(txtName.Text);
            string dept = Validator.Department(cmbDept.Text).ToUpper();
            Db.Execute("INSERT INTO Students (RollNumber, FullName, Department, Semester) VALUES (@r,@n,@d,@s)",
                Db.P("@r", roll), Db.P("@n", name), Db.P("@d", dept), Db.P("@s", (byte)numSem.Value));
        }

        protected override void UpdateRecord(int id)
        {
            string roll = Validator.RollNumber(txtRoll.Text.ToUpper());
            string name = Validator.PersonName(txtName.Text);
            string dept = Validator.Department(cmbDept.Text).ToUpper();
            Db.Execute("UPDATE Students SET RollNumber=@r, FullName=@n, Department=@d, Semester=@s WHERE StudentId=@id",
                Db.P("@r", roll), Db.P("@n", name), Db.P("@d", dept), Db.P("@s", (byte)numSem.Value), Db.P("@id", id));
        }

        protected override void DeleteRecord(int id)
        {
            int enrolled = Convert.ToInt32(Db.Scalar("SELECT COUNT(*) FROM Enrollments WHERE StudentId=@id", Db.P("@id", id)));
            if (enrolled > 0)
                throw new ValidationException("This student is enrolled in " + enrolled + " exam(s). Remove the enrollment first (Planning > Exam Enrollment).");
            Db.Execute("DELETE FROM Students WHERE StudentId=@id", Db.P("@id", id));
        }
    }
}
