# Testing notes - D12 Exam Hall Seating & Invigilator Planner

## Automated checks done (all passed)
- Full solution compiles (C#, .NET Framework API surface), T-SQL script syntax-checked.
- Regex rules tested with valid + invalid inputs (roll, name, course, phone, e-mail, emp code); SHA-256 of the admin password matches the SQL seed value.
- Exam overlap rule (back-to-back allowed, same-day overlap blocked).
- Seating engine stress test: 600 random room/student combinations - never a duplicate student, never a duplicate seat, always inside the room, anti-cheating mode gives 0 risky neighbours whenever there is room to spread.
- All forms construct without errors; seat map renders the right number of seat cells.

## Bugs found and fixed in this round
1. Build error: System.Xml reference missing (csproj).
2. Seed students had digits in names ("Student 1") which the Name regex rejects when editing -> realistic names, all unique.
3. After add/refresh the grid kept its first row selected, so Update/Delete could hit a record the user never clicked -> grid is deselected after every load.
4. Duplicate data: unique constraints are now named, and also cover invigilator phone and e-mail; friendly message per field.
5. Auto-assign roster was not transactional and printed "short of invigilators" for rooms that were fully staffed -> single transaction + correct per-room message.
6. Deleting students / rooms / invigilators that are in use is blocked with a clear message (no silent cascade).
7. Changing an exam's date/time is blocked if it would create room, invigilator or student clashes.
8. Saving a seating preview re-checks enrollment, room clashes and room size (data may have changed since Generate).
9. Manual duty add checks "already assigned in this exam" explicitly.
10. Seating algorithm: with few students in a wide room, vertical neighbours could have near roll numbers -> improvement pass.
11. MDI windows now refresh exam/room/invigilator lists when you come back to them (new data was invisible before).
12. Exam times are stored as HH:mm (no stray seconds); login title "&" no longer disappears.

## Manual test checklist (run once on your PC)
Run Database/ExamSeatDB.sql again first (it drops and recreates all tables), then:
1. Login wrong x3 -> closes; admin/admin123 -> dashboard shows 4 rooms, 60 students, 3 exams, 8 invigilators.
2. Rooms: add "Hall-A" again -> "room with this name already exists".
3. Students: add roll "cs-1001" (duplicate) -> roll number already exists; add "abc" -> Regex message.
4. Invigilators: reuse an existing phone or e-mail -> blocked.
5. Exams: end time before start time -> blocked; same course twice on the same date -> blocked.
6. Enrollment: enroll a student of CS-303 into MT-201 (same date, overlapping time) -> skipped with message.
7. Seating: CS-303 + Hall-A + Hall-B -> Generate, risky pairs 0 (plain: many) -> Save. Then generate MT-201 using Hall-A -> room clash message.
8. Roster: Auto Assign for CS-303 -> every room has a Head; then add the same invigilator manually to MT-201 -> blocked (busy).
9. Try deleting Hall-A / a student / an invigilator that is in use -> blocked with message.
10. Reports: preview, print preview, export HTML, seat slips, duty slips.
