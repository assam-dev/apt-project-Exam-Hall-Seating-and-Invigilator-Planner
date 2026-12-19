using System;
using System.Collections.Generic;
using System.Linq;
using ExamSeatPlanner.Models;

namespace ExamSeatPlanner.Services
{
    /// <summary>
    /// Core algorithm: anti-cheating seat allocation.
    /// 1. Students are sorted by Department then Roll Number.
    /// 2. The sorted list is cut into two halves (A and B).
    /// 3. Seats are filled in a CHECKERBOARD pattern: even cells (row+col even) take students of
    ///    half A, odd cells take half B. Left/right/front/back neighbours therefore always come
    ///    from opposite halves of the roll-number order (i.e. far apart in roll number / department).
    /// </summary>
    public static class SeatingEngine
    {
        public const int RiskyRollGap = 3;   // neighbours with same dept and |roll difference| <= 3 are "risky"

        public static List<SeatAssignment> Generate(List<Student> students, List<Room> rooms, bool antiCheat)
        {
            if (students == null || students.Count == 0)
                throw new InvalidOperationException("No students are enrolled in the selected exam.");
            if (rooms == null || rooms.Count == 0)
                throw new InvalidOperationException("Select at least one room.");

            int capacity = rooms.Sum(r => r.Capacity);
            if (students.Count > capacity)
                throw new InvalidOperationException("Not enough seats: " + students.Count + " students but only " + capacity + " seats in the selected rooms.");

            var ordered = students.OrderBy(s => s.Department).ThenBy(s => s.RollNumber).ToList();
            var result = new List<SeatAssignment>();

            if (!antiCheat)
            {
                var q = new Queue<Student>(ordered);
                foreach (Room room in rooms)
                    for (int r = 0; r < room.Rows && q.Count > 0; r++)
                        for (int c = 0; c < room.Cols && q.Count > 0; c++)
                            result.Add(new SeatAssignment { Room = room, Student = q.Dequeue(), Row = r, Col = c });
                return result;
            }

            int half = (ordered.Count + 1) / 2;
            var qa = new Queue<Student>(ordered.Take(half));
            var qb = new Queue<Student>(ordered.Skip(half));

            int evenCells = rooms.Sum(r => (r.Capacity + 1) / 2);
            int oddCells = rooms.Sum(r => r.Capacity / 2);
            if (qa.Count > evenCells || qb.Count > oddCells)
                throw new InvalidOperationException("The selected rooms cannot hold these students in anti-cheating (checkerboard) mode. Add another room or untick the anti-cheating option.");

            foreach (Room room in rooms)
            {
                for (int r = 0; r < room.Rows; r++)
                {
                    for (int c = 0; c < room.Cols; c++)
                    {
                        Queue<Student> q = ((r + c) % 2 == 0) ? qa : qb;
                        if (q.Count == 0) continue;
                        result.Add(new SeatAssignment { Room = room, Student = q.Dequeue(), Row = r, Col = c });
                    }
                }
                if (qa.Count == 0 && qb.Count == 0) break;
            }
            Improve(result, rooms);
            return result.OrderBy(x => x.Room.RoomName).ThenBy(x => x.Row).ThenBy(x => x.Col).ToList();
        }

        /// <summary>
        /// Local-search pass: whenever a student still has a "risky" neighbour (this happens with few students in a wide room),
        /// try swapping/moving that student to another seat of the SAME checkerboard colour. A change is kept only if it
        /// lowers the number of risky neighbours, so the result can never get worse.
        /// </summary>
        private static void Improve(List<SeatAssignment> seats, List<Room> rooms)
        {
            var usedRooms = rooms.Where(r => seats.Any(s => s.Room.RoomId == r.RoomId)).ToList();
            var maps = usedRooms.ToDictionary(r => r.RoomId, r => new Dictionary<Tuple<int, int>, SeatAssignment>());
            foreach (SeatAssignment s in seats) maps[s.Room.RoomId][Tuple.Create(s.Row, s.Col)] = s;

            for (int pass = 0; pass < 12; pass++)
            {
                bool improved = false;
                foreach (SeatAssignment s in seats.ToList())
                {
                    if (LocalRisk(maps[s.Room.RoomId], s.Row, s.Col, s.Student) == 0) continue;
                    int parity = (s.Row + s.Col) % 2;
                    bool moved = false;
                    foreach (Room room in usedRooms)
                    {
                        var map = maps[room.RoomId];
                        for (int r = 0; r < room.Rows && !moved; r++)
                        {
                            for (int c = 0; c < room.Cols && !moved; c++)
                            {
                                if ((r + c) % 2 != parity) continue;
                                if (room.RoomId == s.Room.RoomId && r == s.Row && c == s.Col) continue;
                                SeatAssignment other;
                                bool occupied = map.TryGetValue(Tuple.Create(r, c), out other);
                                var oldMap = maps[s.Room.RoomId];
                                int before = LocalRisk(oldMap, s.Row, s.Col, s.Student) + (occupied ? LocalRisk(map, r, c, other.Student) : 0);
                                int after = LocalRisk(map, r, c, s.Student) + (occupied ? LocalRisk(oldMap, s.Row, s.Col, other.Student) : 0);
                                if (after >= before) continue;

                                if (occupied)
                                {
                                    Student t = other.Student; other.Student = s.Student; s.Student = t;   // swap students, seats stay
                                }
                                else
                                {
                                    oldMap.Remove(Tuple.Create(s.Row, s.Col));
                                    s.Room = room; s.Row = r; s.Col = c;
                                    map[Tuple.Create(r, c)] = s;
                                }
                                moved = improved = true;
                            }
                        }
                        if (moved) break;
                    }
                }
                if (!improved) break;
            }
        }

        private static int LocalRisk(Dictionary<Tuple<int, int>, SeatAssignment> map, int row, int col, Student who)
        {
            int n = 0;
            SeatAssignment x;
            if (map.TryGetValue(Tuple.Create(row, col + 1), out x) && IsRisky(who, x.Student)) n++;
            if (map.TryGetValue(Tuple.Create(row, col - 1), out x) && IsRisky(who, x.Student)) n++;
            if (map.TryGetValue(Tuple.Create(row + 1, col), out x) && IsRisky(who, x.Student)) n++;
            if (map.TryGetValue(Tuple.Create(row - 1, col), out x) && IsRisky(who, x.Student)) n++;
            return n;
        }

        /// <summary>Counts side-by-side / front-back neighbour pairs with the same department and close roll numbers.</summary>
        public static int CountRiskyPairs(IEnumerable<SeatAssignment> seats)
        {
            int risky = 0;
            foreach (var roomGroup in seats.GroupBy(s => s.Room.RoomId))
            {
                var map = roomGroup.ToDictionary(s => Tuple.Create(s.Row, s.Col));
                foreach (SeatAssignment s in roomGroup)
                {
                    SeatAssignment right, down;
                    if (map.TryGetValue(Tuple.Create(s.Row, s.Col + 1), out right) && IsRisky(s.Student, right.Student)) risky++;
                    if (map.TryGetValue(Tuple.Create(s.Row + 1, s.Col), out down) && IsRisky(s.Student, down.Student)) risky++;
                }
            }
            return risky;
        }

        private static bool IsRisky(Student a, Student b)
        {
            return a.Department == b.Department && Math.Abs(a.RollSerial - b.RollSerial) <= RiskyRollGap;
        }
    }
}
