using System;

namespace ExamSeatPlanner.Models
{
    public class Exam
    {
        public int ExamId { get; set; }
        public string CourseCode { get; set; }
        public string CourseName { get; set; }
        public DateTime Date { get; set; }
        public TimeSpan Start { get; set; }
        public TimeSpan End { get; set; }

        public bool OverlapsWith(Exam other)
        {
            return other != null && Date.Date == other.Date.Date && Start < other.End && End > other.Start;
        }

        public override string ToString()
        {
            return CourseCode + " - " + CourseName + "  [" + Date.ToString("dd-MMM-yyyy") + " "
                   + Start.ToString(@"hh\:mm") + "-" + End.ToString(@"hh\:mm") + "]";
        }
    }
}
