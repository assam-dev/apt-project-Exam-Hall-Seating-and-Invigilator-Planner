using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using ExamSeatPlanner.Data;
using ExamSeatPlanner.Models;

namespace ExamSeatPlanner.Services
{
    /// <summary>Loads domain objects from SQL Server and persists seat allocations.</summary>
    public static class ExamRepository
    {
        public static List<Exam> GetExams()
        {
            return Db.Query("SELECT ExamId, CourseCode, CourseName, ExamDate, StartTime, EndTime FROM Exams ORDER BY ExamDate, StartTime")
                .AsEnumerable().Select(MapExam).ToList();
        }

        public static Exam GetExam(int examId)
        {
            return Db.Query("SELECT ExamId, CourseCode, CourseName, ExamDate, StartTime, EndTime FROM Exams WHERE ExamId=@id", Db.P("@id", examId))
                .AsEnumerable().Select(MapExam).FirstOrDefault();
        }

        private static Exam MapExam(DataRow r)
        {
            return new Exam
            {
                ExamId = (int)r["ExamId"],
                CourseCode = (string)r["CourseCode"],
                CourseName = (string)r["CourseName"],
                Date = (DateTime)r["ExamDate"],
                Start = (TimeSpan)r["StartTime"],
                End = (TimeSpan)r["EndTime"]
            };
        }

        public static List<Room> GetRooms()
        {
            return Db.Query("SELECT RoomId, RoomName, Building, TotalRows, TotalCols FROM Rooms ORDER BY RoomName")
                .AsEnumerable().Select(r => new Room
                {
                    RoomId = (int)r["RoomId"],
                    RoomName = (string)r["RoomName"],
                    Building = (string)r["Building"],
                    Rows = (int)r["TotalRows"],
                    Cols = (int)r["TotalCols"]
                }).ToList();
        }

        public static List<Student> GetEnrolledStudents(int examId)
        {
            return Db.Query(@"SELECT s.StudentId, s.RollNumber, s.FullName, s.Department, s.Semester
                              FROM Students s JOIN Enrollments en ON en.StudentId = s.StudentId
                              WHERE en.ExamId=@e ORDER BY s.RollNumber", Db.P("@e", examId))
                .AsEnumerable().Select(r => new Student
                {
                    Id = (int)r["StudentId"],
                    RollNumber = (string)r["RollNumber"],
                    FullName = (string)r["FullName"],
                    Department = (string)r["Department"],
                    Semester = Convert.ToInt32(r["Semester"])
                }).ToList();
        }

        public static List<Invigilator> GetInvigilators()
        {
            return Db.Query("SELECT InvigilatorId, EmpCode, FullName, Department, Phone, Email FROM Invigilators ORDER BY FullName")
                .AsEnumerable().Select(r => new Invigilator
                {
                    Id = (int)r["InvigilatorId"],
                    EmpCode = (string)r["EmpCode"],
                    FullName = (string)r["FullName"],
                    Department = (string)r["Department"],
                    Phone = (string)r["Phone"],
                    Email = (string)r["Email"]
                }).ToList();
        }

        /// <summary>Loads the saved seating plan of an exam (for display / reports).</summary>
        public static List<SeatAssignment> GetSavedSeating(int examId)
        {
            var rooms = GetRooms().ToDictionary(r => r.RoomId);
            var students = GetEnrolledStudents(examId).ToDictionary(s => s.Id);
            return Db.Query("SELECT RoomId, StudentId, RowNo, ColNo FROM SeatAllocations WHERE ExamId=@e", Db.P("@e", examId))
                .AsEnumerable()
                .Where(r => rooms.ContainsKey((int)r["RoomId"]) && students.ContainsKey((int)r["StudentId"]))
                .Select(r => new SeatAssignment
                {
                    Room = rooms[(int)r["RoomId"]],
                    Student = students[(int)r["StudentId"]],
                    Row = (int)r["RowNo"] - 1,
                    Col = (int)r["ColNo"] - 1
                })
                .OrderBy(s => s.Room.RoomName).ThenBy(s => s.Row).ThenBy(s => s.Col).ToList();
        }

        /// <summary>Returns the names of rooms that another exam, overlapping in time, already uses.</summary>
        public static List<string> GetRoomClashes(int examId, IEnumerable<int> roomIds)
        {
            var clashes = new List<string>();
            foreach (int roomId in roomIds)
            {
                DataTable dt = Db.Query(@"
                    SELECT DISTINCT r.RoomName, e.CourseCode
                    FROM SeatAllocations sa
                    JOIN Exams e   ON e.ExamId = sa.ExamId
                    JOIN Exams cur ON cur.ExamId = @ex
                    JOIN Rooms r   ON r.RoomId = sa.RoomId
                    WHERE sa.RoomId = @room AND e.ExamId <> @ex
                      AND e.ExamDate = cur.ExamDate AND e.StartTime < cur.EndTime AND e.EndTime > cur.StartTime",
                    Db.P("@ex", examId), Db.P("@room", roomId));
                foreach (DataRow row in dt.Rows)
                    clashes.Add(row["RoomName"] + " is already used by " + row["CourseCode"] + " at the same time");
            }
            return clashes;
        }

        /// <summary>Replaces the saved allocation of an exam inside one SQL transaction.</summary>
        public static void SaveSeating(int examId, IEnumerable<SeatAssignment> seats)
        {
            using (SqlConnection con = Db.CreateConnection())
            {
                con.Open();
                using (SqlTransaction tx = con.BeginTransaction())
                {
                    try
                    {
                        using (var del = new SqlCommand("DELETE FROM SeatAllocations WHERE ExamId=@e", con, tx))
                        {
                            del.Parameters.AddWithValue("@e", examId);
                            del.ExecuteNonQuery();
                        }
                        // clearing seats also invalidates the roster of rooms no longer used
                        using (var del2 = new SqlCommand("DELETE FROM DutyRoster WHERE ExamId=@e", con, tx))
                        {
                            del2.Parameters.AddWithValue("@e", examId);
                            del2.ExecuteNonQuery();
                        }
                        foreach (SeatAssignment s in seats)
                        {
                            using (var ins = new SqlCommand(
                                "INSERT INTO SeatAllocations (ExamId, RoomId, StudentId, RowNo, ColNo) VALUES (@e,@r,@s,@row,@col)", con, tx))
                            {
                                ins.Parameters.AddWithValue("@e", examId);
                                ins.Parameters.AddWithValue("@r", s.Room.RoomId);
                                ins.Parameters.AddWithValue("@s", s.Student.Id);
                                ins.Parameters.AddWithValue("@row", s.Row + 1);
                                ins.Parameters.AddWithValue("@col", s.Col + 1);
                                ins.ExecuteNonQuery();
                            }
                        }
                        tx.Commit();
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
        }

        public static void ClearSeating(int examId)
        {
            Db.Execute("DELETE FROM DutyRoster WHERE ExamId=@e", Db.P("@e", examId));
            Db.Execute("DELETE FROM SeatAllocations WHERE ExamId=@e", Db.P("@e", examId));
        }
    }
}
