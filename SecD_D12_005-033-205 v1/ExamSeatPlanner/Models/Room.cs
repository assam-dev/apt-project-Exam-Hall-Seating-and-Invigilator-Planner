namespace ExamSeatPlanner.Models
{
    public class Room
    {
        public int RoomId { get; set; }
        public string RoomName { get; set; }
        public string Building { get; set; }
        public int Rows { get; set; }
        public int Cols { get; set; }
        public int Capacity { get { return Rows * Cols; } }
        public override string ToString() { return RoomName + " (" + Capacity + " seats)"; }
    }
}
