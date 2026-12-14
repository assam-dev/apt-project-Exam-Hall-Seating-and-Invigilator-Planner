using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using ExamSeatPlanner.Data;

namespace ExamSeatPlanner.Services
{
    public class RosterResult
    {
        public int Assigned { get; set; }
        public int Shortage { get; set; }
        public List<string> Messages { get; set; }
        public RosterResult() { Messages = new List<string>(); }
    }

    /// <summary>Invigilator duty roster logic (clash detection + fair auto-assignment).</summary>
    public static class RosterService
    {
        /// <summary>Invigilators already on duty in another exam that overlaps this exam in time.</summary>
        public static HashSet<int> GetBusyInvigilators(int examId)
        {
            DataTable dt = Db.Query(@"
                SELECT DISTINCT d.InvigilatorId
                FROM DutyRoster d
                JOIN Exams e   ON e.ExamId = d.ExamId
                JOIN Exams cur ON cur.ExamId = @ex
                WHERE d.ExamId <> @ex AND e.ExamDate = cur.ExamDate
                  AND e.StartTime < cur.EndTime AND e.EndTime > cur.StartTime", Db.P("@ex", examId));
            return new HashSet<int>(dt.AsEnumerable().Select(r => (int)r["InvigilatorId"]));
        }

        public static bool IsBusy(int examId, int invigilatorId)
        {
            return GetBusyInvigilators(examId).Contains(invigilatorId);
        }

        /// <summary>Students seated per room for an exam (RoomId -> count), from saved seating.</summary>
        public static Dictionary<int, int> GetRoomLoads(int examId)
        {
            return Db.Query("SELECT RoomId, COUNT(*) AS Cnt FROM SeatAllocations WHERE ExamId=@e GROUP BY RoomId", Db.P("@e", examId))
                .AsEnumerable().ToDictionary(r => (int)r["RoomId"], r => Convert.ToInt32(r["Cnt"]));
        }

        /// <summary>
        /// Auto assigns invigilators: each used room needs ceil(students / studentsPerInvigilator) people (min 1).
        /// Candidates exclude people busy in overlapping exams; the least-loaded invigilators are picked first.
        /// The first one in each room becomes 'Head', the rest 'Assistant'.
        /// </summary>
        public static RosterResult AutoAssign(int examId, int studentsPerInvigilator)
        {
            var result = new RosterResult();
            var loads = GetRoomLoads(examId);
            if (loads.Count == 0)
                throw new InvalidOperationException("Generate and save the seating plan first - no rooms are in use for this exam.");

            Db.Execute("DELETE FROM DutyRoster WHERE ExamId=@e", Db.P("@e", examId));

            var busy = GetBusyInvigilators(examId);
            var dutyCounts = Db.Query("SELECT InvigilatorId, COUNT(*) AS Cnt FROM DutyRoster GROUP BY InvigilatorId")
                .AsEnumerable().ToDictionary(r => (int)r["InvigilatorId"], r => Convert.ToInt32(r["Cnt"]));

            var pool = ExamRepository.GetInvigilators()
                .Where(i => !busy.Contains(i.Id))
                .OrderBy(i => dutyCounts.ContainsKey(i.Id) ? dutyCounts[i.Id] : 0)
                .ThenBy(i => i.FullName)
                .ToList();
            var queue = new Queue<Models.Invigilator>(pool);
            var roomNames = ExamRepository.GetRooms().ToDictionary(r => r.RoomId, r => r.RoomName);

            foreach (var kv in loads.OrderBy(k => roomNames[k.Key]))
            {
                int needed = Math.Max(1, (int)Math.Ceiling(kv.Value / (double)studentsPerInvigilator));
                for (int n = 0; n < needed; n++)
                {
                    if (queue.Count == 0) { result.Shortage += needed - n; break; }
                    var inv = queue.Dequeue();
                    Db.Execute("INSERT INTO DutyRoster (ExamId, RoomId, InvigilatorId, DutyRole) VALUES (@e,@r,@i,@role)",
                        Db.P("@e", examId), Db.P("@r", kv.Key), Db.P("@i", inv.Id), Db.P("@role", n == 0 ? "Head" : "Assistant"));
                    result.Assigned++;
                }
                if (result.Shortage > 0)
                    result.Messages.Add(roomNames[kv.Key] + ": short of invigilators.");
            }
            return result;
        }
    }
}
