namespace ExamSeatPlanner.Models
{
    /// <summary>One student placed on one seat. Row/Col are 0-based in memory, 1-based in the DB.</summary>
    public class SeatAssignment
    {
        public Room Room { get; set; }
        public Student Student { get; set; }
        public int Row { get; set; }
        public int Col { get; set; }

        public string SeatLabel
        {
            get { return (char)('A' + Row) + (Col + 1).ToString(); }   // A1, A2 ... B1 ...
        }
    }
}
