using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Net;
using System.Text;
using ExamSeatPlanner.Data;
using ExamSeatPlanner.Models;

namespace ExamSeatPlanner.Services
{
    /// <summary>Advanced feature: automated report / slip generation (plain text for print preview, HTML for export).</summary>
    public static class ReportService
    {
        private class DutyLine
        {
            public string RoomName, EmpCode, FullName, Phone, Role;
        }

        private static List<DutyLine> LoadDuties(int examId)
        {
            return Db.Query(@"SELECT r.RoomName, i.EmpCode, i.FullName, i.Phone, d.DutyRole
                              FROM DutyRoster d
                              JOIN Rooms r ON r.RoomId = d.RoomId
                              JOIN Invigilators i ON i.InvigilatorId = d.InvigilatorId
                              WHERE d.ExamId=@e", Db.P("@e", examId))
                .AsEnumerable()
                .Select(x => new DutyLine
                {
                    RoomName = (string)x["RoomName"], EmpCode = (string)x["EmpCode"], FullName = (string)x["FullName"],
                    Phone = (string)x["Phone"], Role = (string)x["DutyRole"]
                })
                .OrderBy(d => d.RoomName).ThenBy(d => d.Role == "Head" ? 0 : 1).ThenBy(d => d.FullName).ToList();
        }

        private static string Time(Exam e)
        {
            return e.Start.ToString(@"hh\:mm") + " - " + e.End.ToString(@"hh\:mm");
        }

        // ------------------------------------------------------------------ TEXT REPORT
        public static string BuildTextReport(int examId)
        {
            Exam exam = ExamRepository.GetExam(examId);
            var seats = ExamRepository.GetSavedSeating(examId);
            var duties = LoadDuties(examId);
            int enrolled = ExamRepository.GetEnrolledStudents(examId).Count;
            var sb = new StringBuilder();

            sb.AppendLine("==================================================================");
            sb.AppendLine("        EXAMINATION SEATING PLAN & INVIGILATION ROSTER");
            sb.AppendLine("==================================================================");
            sb.AppendLine("Course   : " + exam.CourseCode + " - " + exam.CourseName);
            sb.AppendLine("Date     : " + exam.Date.ToString("dddd, dd MMMM yyyy"));
            sb.AppendLine("Time     : " + Time(exam));
            sb.AppendLine("Enrolled : " + enrolled + "    Seated: " + seats.Count);
            sb.AppendLine();

            if (seats.Count == 0)
            {
                sb.AppendLine("(No seating plan has been saved for this exam yet.)");
                return sb.ToString();
            }

            foreach (var group in seats.GroupBy(s => s.Room.RoomId).OrderBy(g => g.First().Room.RoomName))
            {
                Room room = group.First().Room;
                sb.AppendLine("------------------------------------------------------------------");
                sb.AppendLine("ROOM: " + room.RoomName + " (" + room.Building + ")   Seated " + group.Count() + " / " + room.Capacity);
                sb.AppendLine("------------------------------------------------------------------");
                sb.AppendLine("Seat".PadRight(7) + "Roll No".PadRight(12) + "Name".PadRight(32) + "Dept");
                foreach (SeatAssignment s in group.OrderBy(x => x.Row).ThenBy(x => x.Col))
                    sb.AppendLine(s.SeatLabel.PadRight(7) + s.Student.RollNumber.PadRight(12) + s.Student.FullName.PadRight(32) + s.Student.Department);
                sb.AppendLine();
                sb.AppendLine("Invigilators:");
                var roomDuties = duties.Where(d => d.RoomName == room.RoomName).ToList();
                if (roomDuties.Count == 0) sb.AppendLine("   (not assigned yet)");
                foreach (DutyLine d in roomDuties)
                    sb.AppendLine("   " + d.Role.PadRight(10) + d.FullName + " (" + d.EmpCode + ", " + d.Phone + ")");
                sb.AppendLine();
            }
            sb.AppendLine("Generated: " + DateTime.Now.ToString("dd-MMM-yyyy HH:mm"));
            return sb.ToString();
        }

        // ------------------------------------------------------------------ HTML FULL REPORT
        private const string Css =
            "<style>body{font-family:Segoe UI,Arial,sans-serif;margin:24px;color:#222}h1{text-align:center;margin-bottom:0}" +
            "h2{background:#2c5282;color:#fff;padding:6px 10px;page-break-before:always}h2.first{page-break-before:avoid}" +
            "table{border-collapse:collapse;margin:8px 0}td,th{border:1px solid #888;padding:4px 8px;font-size:12px}th{background:#e2e8f0}" +
            ".map td{width:70px;height:34px;text-align:center;font-size:10px}.empty{background:#f1f1f1;color:#aaa}" +
            ".slip{border:2px dashed #444;padding:10px 16px;margin:10px 0;width:520px;display:inline-block;page-break-inside:avoid}" +
            ".meta{text-align:center;color:#555}@media print{h2{page-break-before:always}}</style>";

        private static string H(object o) { return WebUtility.HtmlEncode(Convert.ToString(o)); }

        public static string BuildHtmlReport(int examId)
        {
            Exam exam = ExamRepository.GetExam(examId);
            var seats = ExamRepository.GetSavedSeating(examId);
            var duties = LoadDuties(examId);
            var sb = new StringBuilder();
            sb.Append("<html><head><meta charset='utf-8'><title>Seating Plan</title>" + Css + "</head><body>");
            sb.Append("<h1>Examination Seating Plan &amp; Invigilation Roster</h1>");
            sb.Append("<p class='meta'><b>" + H(exam.CourseCode) + " - " + H(exam.CourseName) + "</b><br/>" +
                      exam.Date.ToString("dddd, dd MMMM yyyy") + " | " + Time(exam) + "</p>");

            bool first = true;
            foreach (var group in seats.GroupBy(s => s.Room.RoomId).OrderBy(g => g.First().Room.RoomName))
            {
                Room room = group.First().Room;
                sb.Append("<h2" + (first ? " class='first'" : "") + ">Room " + H(room.RoomName) + " - " + H(room.Building) +
                          " (" + group.Count() + " / " + room.Capacity + " seated)</h2>");
                first = false;

                // visual seat map
                var map = group.ToDictionary(s => Tuple.Create(s.Row, s.Col));
                sb.Append("<p><b>Seat map</b> (front of room / board at top)</p><table class='map'>");
                for (int r = 0; r < room.Rows; r++)
                {
                    sb.Append("<tr>");
                    for (int c = 0; c < room.Cols; c++)
                    {
                        SeatAssignment s;
                        if (map.TryGetValue(Tuple.Create(r, c), out s))
                            sb.Append("<td>" + H(s.Student.RollNumber) + "</td>");
                        else
                            sb.Append("<td class='empty'>-</td>");
                    }
                    sb.Append("</tr>");
                }
                sb.Append("</table>");

                // list
                sb.Append("<table><tr><th>Seat</th><th>Roll No</th><th>Name</th><th>Dept</th></tr>");
                foreach (SeatAssignment s in group.OrderBy(x => x.Row).ThenBy(x => x.Col))
                    sb.Append("<tr><td>" + s.SeatLabel + "</td><td>" + H(s.Student.RollNumber) + "</td><td>" + H(s.Student.FullName) + "</td><td>" + H(s.Student.Department) + "</td></tr>");
                sb.Append("</table>");

                sb.Append("<p><b>Invigilators</b></p><table><tr><th>Role</th><th>Name</th><th>Emp Code</th><th>Phone</th><th>Signature</th></tr>");
                foreach (DutyLine d in duties.Where(x => x.RoomName == room.RoomName))
                    sb.Append("<tr><td>" + H(d.Role) + "</td><td>" + H(d.FullName) + "</td><td>" + H(d.EmpCode) + "</td><td>" + H(d.Phone) + "</td><td style='width:140px'></td></tr>");
                sb.Append("</table>");
            }
            if (seats.Count == 0) sb.Append("<p>No seating plan saved for this exam.</p>");
            sb.Append("<p class='meta'>Generated " + DateTime.Now.ToString("dd-MMM-yyyy HH:mm") + "</p></body></html>");
            return sb.ToString();
        }

        // ------------------------------------------------------------------ STUDENT SEAT SLIPS
        public static string BuildStudentSlipsHtml(int examId)
        {
            Exam exam = ExamRepository.GetExam(examId);
            var seats = ExamRepository.GetSavedSeating(examId).OrderBy(s => s.Student.RollNumber).ToList();
            var sb = new StringBuilder("<html><head><meta charset='utf-8'><title>Seat Slips</title>" + Css + "</head><body><h1>Student Seat Slips</h1>");
            foreach (SeatAssignment s in seats)
            {
                sb.Append("<div class='slip'><b>" + H(exam.CourseCode) + " - " + H(exam.CourseName) + "</b><br/>" +
                          exam.Date.ToString("dd-MMM-yyyy") + " | " + Time(exam) + "<hr/>" +
                          "Roll No: <b>" + H(s.Student.RollNumber) + "</b><br/>Name: " + H(s.Student.FullName) +
                          "<br/>Department: " + H(s.Student.Department) +
                          "<br/><span style='font-size:18px'>Room: <b>" + H(s.Room.RoomName) + "</b> &nbsp; Seat: <b>" + s.SeatLabel + "</b></span>" +
                          "</div> ");
            }
            sb.Append("</body></html>");
            return sb.ToString();
        }

        // ------------------------------------------------------------------ INVIGILATOR DUTY SLIPS
        public static string BuildInvigilatorSlipsHtml(int examId)
        {
            Exam exam = ExamRepository.GetExam(examId);
            var sb = new StringBuilder("<html><head><meta charset='utf-8'><title>Duty Slips</title>" + Css + "</head><body><h1>Invigilator Duty Slips</h1>");
            foreach (DutyLine d in LoadDuties(examId))
            {
                sb.Append("<div class='slip'><b>DUTY ORDER</b><br/>To: <b>" + H(d.FullName) + "</b> (" + H(d.EmpCode) + ")<br/>" +
                          "You are assigned as <b>" + H(d.Role) + " Invigilator</b> in room <b>" + H(d.RoomName) + "</b><br/>" +
                          "Exam: " + H(exam.CourseCode) + " - " + H(exam.CourseName) + "<br/>" +
                          exam.Date.ToString("dddd, dd MMM yyyy") + " | " + Time(exam) +
                          "<br/><br/>Controller of Examinations: ____________</div> ");
            }
            sb.Append("</body></html>");
            return sb.ToString();
        }
    }
}
