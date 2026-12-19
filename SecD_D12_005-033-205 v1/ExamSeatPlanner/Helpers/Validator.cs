using System.Text.RegularExpressions;

namespace ExamSeatPlanner.Helpers
{
    /// <summary>All Regex based input validation lives here.</summary>
    public static class Validator
    {
        public static readonly Regex Roll     = new Regex(@"^[A-Z]{2,4}-\d{3,4}$");
        public static readonly Regex Name     = new Regex(@"^[A-Za-z][A-Za-z .'\-]{2,78}$");
        public static readonly Regex RoomName = new Regex(@"^[A-Za-z0-9][A-Za-z0-9 \-]{1,29}$");
        public static readonly Regex Course   = new Regex(@"^[A-Z]{2,4}-\d{3}$");
        public static readonly Regex EmpCode  = new Regex(@"^EMP-\d{3,5}$");
        public static readonly Regex Phone    = new Regex(@"^(\+92|0)3\d{2}-?\d{7}$");
        public static readonly Regex Email    = new Regex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$");
        public static readonly Regex Dept     = new Regex(@"^[A-Za-z]{2,10}$");
        public static readonly Regex Username = new Regex(@"^[A-Za-z0-9_]{3,30}$");

        public static string Check(Regex rx, string value, string fieldName, string example)
        {
            value = (value ?? "").Trim();
            if (value.Length == 0)
                throw new ValidationException(fieldName + " is required.");
            if (!rx.IsMatch(value))
                throw new ValidationException("Invalid " + fieldName + ". Example: " + example);
            return value;
        }

        public static string RollNumber(string v)  { return Check(Roll, v, "Roll Number", "CS-1001"); }
        public static string PersonName(string v)  { return Check(Name, v, "Full Name", "Ali Raza"); }
        public static string Room(string v)        { return Check(RoomName, v, "Room Name", "Hall-A"); }
        public static string CourseCode(string v)  { return Check(Course, v, "Course Code", "CS-303"); }
        public static string Employee(string v)    { return Check(EmpCode, v, "Employee Code", "EMP-001"); }
        public static string PhoneNo(string v)     { return Check(Phone, v, "Phone", "0300-1234567"); }
        public static string EmailAddr(string v)   { return Check(Email, v, "Email", "name@uni.edu"); }
        public static string Department(string v)  { return Check(Dept, v, "Department", "CS"); }

        public static string Required(string v, string fieldName)
        {
            v = (v ?? "").Trim();
            if (v.Length == 0) throw new ValidationException(fieldName + " is required.");
            return v;
        }
    }
}
