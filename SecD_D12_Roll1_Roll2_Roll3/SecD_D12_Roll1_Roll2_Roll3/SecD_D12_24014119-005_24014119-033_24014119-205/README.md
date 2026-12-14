# D12 - Exam Hall Seating & Invigilator Planner (CS-303, Section D)

## How to run
1. Open **Database/ExamSeatDB.sql** in SQL Server Management Studio and press F5 (creates `ExamSeatDB` + sample data).
2. Open **ExamSeatPlanner.sln** in Visual Studio 2019/2022 (needs ".NET desktop development" workload and .NET Framework 4.7.2).
3. Edit the `Server=` part of the connection string in **ExamSeatPlanner/App.config**
   (`.\SQLEXPRESS`, `.`, or `(localdb)\MSSQLLocalDB`).
4. Press F5. Login: **admin / admin123**.

## Suggested demo flow (viva)
1. Masters > Rooms / Students / Invigilators / Exam Schedule (CRUD, Regex validation, search).
2. Planning > Exam Enrollment (try enrolling a student in two exams at the same time -> clash is blocked).
3. Planning > Seat Allocation: pick exam, tick rooms, Generate -> colour seat map + "risky pairs" comparison -> Save.
4. Planning > Duty Roster: Auto Assign, then try adding a busy invigilator manually (blocked).
5. Reports: on-screen report, Print Preview, export HTML report / student seat slips / invigilator duty slips.

## Requirement checklist
| Requirement | Where |
|---|---|
| MDI / multi-form, custom reusable controls, Anchor/Dock | MainForm (IsMdiContainer), CrudForm base class, Dock/Anchor everywhere |
| OOP | Person -> Student / Invigilator, Room, Exam, SeatAssignment, abstract CrudForm, static services |
| Collections / LINQ | SeatingEngine, RosterService, CrudForm search filter, RosterForm summary |
| Exception handling | ValidationException + ErrorHelper.Guard, SqlException error numbers, SQL transaction rollback |
| Regex | Helpers/Validator.cs (roll no, name, course, emp code, phone, email, ...) |
| SQL Server / ADO.NET | Data/Db.cs (SqlConnection, SqlDataAdapter, SqlCommand, DataGridView) |
| Parameterized queries | Every statement uses SqlParameter |
| Advanced feature | Automated report / slip generation (ReportService, ReportsForm) |
