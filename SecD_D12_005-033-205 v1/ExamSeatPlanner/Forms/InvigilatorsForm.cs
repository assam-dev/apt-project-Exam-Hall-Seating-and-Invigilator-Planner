using System;
using System.Windows.Forms;
using ExamSeatPlanner.Data;
using ExamSeatPlanner.Helpers;

namespace ExamSeatPlanner.Forms
{
    public class InvigilatorsForm : CrudForm
    {
        private readonly TextBox txtCode = new TextBox();
        private readonly TextBox txtName = new TextBox();
        private readonly ComboBox cmbDept = new ComboBox { DropDownStyle = ComboBoxStyle.DropDown };
        private readonly TextBox txtPhone = new TextBox();
        private readonly TextBox txtEmail = new TextBox();

        protected override string FormTitle { get { return "Invigilators / Faculty"; } }
        protected override string IdColumn { get { return "InvigilatorId"; } }
        protected override string SelectSql
        {
            get { return "SELECT InvigilatorId, EmpCode, FullName, Department, Phone, Email FROM Invigilators ORDER BY FullName"; }
        }

        protected override void BuildFields()
        {
            cmbDept.Items.AddRange(new object[] { "CS", "SE", "EE", "ME", "CE", "BBA" });
            AddField("Employee Code", txtCode);
            AddField("Full Name", txtName);
            AddField("Department", cmbDept);
            AddField("Phone", txtPhone);
            AddField("Email", txtEmail);
        }

        protected override void FillFields(DataGridViewRow row)
        {
            txtCode.Text = Str(row, "EmpCode");
            txtName.Text = Str(row, "FullName");
            cmbDept.Text = Str(row, "Department");
            txtPhone.Text = Str(row, "Phone");
            txtEmail.Text = Str(row, "Email");
        }

        protected override void ClearFields()
        {
            txtCode.Clear(); txtName.Clear(); cmbDept.Text = ""; txtPhone.Clear(); txtEmail.Clear();
        }

        private object[] ReadInputs()
        {
            return new object[]
            {
                Validator.Employee(txtCode.Text.ToUpper()),
                Validator.PersonName(txtName.Text),
                Validator.Department(cmbDept.Text).ToUpper(),
                Validator.PhoneNo(txtPhone.Text),
                Validator.EmailAddr(txtEmail.Text)
            };
        }

        protected override void InsertRecord()
        {
            object[] v = ReadInputs();
            Db.Execute("INSERT INTO Invigilators (EmpCode, FullName, Department, Phone, Email) VALUES (@c,@n,@d,@p,@e)",
                Db.P("@c", v[0]), Db.P("@n", v[1]), Db.P("@d", v[2]), Db.P("@p", v[3]), Db.P("@e", v[4]));
        }

        protected override void UpdateRecord(int id)
        {
            object[] v = ReadInputs();
            Db.Execute("UPDATE Invigilators SET EmpCode=@c, FullName=@n, Department=@d, Phone=@p, Email=@e WHERE InvigilatorId=@id",
                Db.P("@c", v[0]), Db.P("@n", v[1]), Db.P("@d", v[2]), Db.P("@p", v[3]), Db.P("@e", v[4]), Db.P("@id", id));
        }

        protected override void DeleteRecord(int id)
        {
            int duties = Convert.ToInt32(Db.Scalar("SELECT COUNT(*) FROM DutyRoster WHERE InvigilatorId=@id", Db.P("@id", id)));
            if (duties > 0)
                throw new ValidationException("This invigilator has " + duties + " duty assignment(s). Remove them first (Planning > Duty Roster).");
            Db.Execute("DELETE FROM Invigilators WHERE InvigilatorId=@id", Db.P("@id", id));
        }
    }
}
