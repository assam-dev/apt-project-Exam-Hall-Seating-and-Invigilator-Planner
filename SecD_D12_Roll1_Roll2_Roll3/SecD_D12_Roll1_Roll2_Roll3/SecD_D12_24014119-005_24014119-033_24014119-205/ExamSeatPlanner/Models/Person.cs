using System;
using System.Text.RegularExpressions;

namespace ExamSeatPlanner.Models
{
    /// <summary>Abstract base class (inheritance + polymorphism).</summary>
    public abstract class Person
    {
        public int Id { get; set; }
        public string FullName { get; set; }
        public string Department { get; set; }
        public abstract string Code { get; }
        public override string ToString() { return Code + " - " + FullName; }
    }

    public class Student : Person
    {
        public string RollNumber { get; set; }
        public int Semester { get; set; }
        public override string Code { get { return RollNumber; } }

        /// <summary>Numeric part of the roll number (CS-1005 -> 1005).</summary>
        public int RollSerial
        {
            get
            {
                Match m = Regex.Match(RollNumber ?? "", @"\d+$");
                return m.Success ? int.Parse(m.Value) : 0;
            }
        }
    }

    public class Invigilator : Person
    {
        public string EmpCode { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public override string Code { get { return EmpCode; } }
    }
}
