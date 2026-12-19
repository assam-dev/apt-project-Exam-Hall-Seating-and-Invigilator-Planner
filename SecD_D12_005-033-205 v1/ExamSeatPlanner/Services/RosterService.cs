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

            var busy = GetBusyInvigilators(examId);
            // duty counts of OTHER exams only (this exam's old roster is about to be replaced)
            var dutyCounts = Db.Query("SELECT InvigilatorId, COUNT(*) AS Cnt FROM DutyRoster WHERE ExamId <> @e GROUP BY InvigilatorId", Db.P("@e", examId))
                .AsEnumerable().ToDictionary(r => (int)r["InvigilatorId"], r => Convert.ToInt32(r["Cnt"]));

            var pool = ExamRepository.GetInvigilators()
                .Where(i => !busy.Contains(i.Id))
                .OrderBy(i => dutyCounts.ContainsKey(i.Id) ? dutyCounts[i.Id] : 0)
                .ThenBy(i => i.FullName)
                .ToList();
            var queue = new Queue<Models.Invigilator>(pool);
            var roomNames = ExamRepository.GetRooms().ToDictionary(r => r.RoomId, r => r.RoomName);

            // build the whole plan first, then write it in ONE transaction (no half-written roster)
            var statements = new List<KeyValuePair<string, System.Data.SqlClient.SqlParameter[]>>();
            statements.Add(new KeyValuePair<string, System.Data.SqlClient.SqlParameter[]>(
                "DELETE FROM DutyRoster WHERE ExamId=@e", new[] { Db.P("@e", examId) }));

            foreach (var kv in loads.OrderBy(k => roomNames[k.Key]))
            {
                int needed = Math.Max(1, (int)Math.Ceiling(kv.Value / (double)studentsPerInvigilator));
                int given = 0;
                for (int n = 0; n < needed && queue.Count > 0; n++)
                {
                    var inv = queue.Dequeue();
                    statements.Add(new KeyValuePair<string, System.Data.SqlClient.SqlParameter[]>(
                        "INSERT INTO DutyRoster (ExamId, RoomId, InvigilatorId, DutyRole) VALUES (@e,@r,@i,@role)",
                        new[] { Db.P("@e", examId), Db.P("@r", kv.Key), Db.P("@i", inv.Id), Db.P("@role", n == 0 ? "Head" : "Assistant") }));
                    given++;
                    result.Assigned++;
                }
                if (given < needed)
                {
                    result.Shortage += needed - given;
                    result.Messages.Add(roomNames[kv.Key] + ": needs " + needed + ", only " + given + " available.");
                }
            }
            Db.ExecuteBatch(statements);
            return result;
        }
    }
}
