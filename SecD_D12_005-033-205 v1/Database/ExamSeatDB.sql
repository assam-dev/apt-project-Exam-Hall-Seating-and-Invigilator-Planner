/* ============================================================
   CS-303 Semester Project  |  D12 - Exam Hall Seating & Invigilator Planner
   SQL Server script: creates database, tables, constraints and sample data
   Run in SSMS (Execute the whole script once).
   Default login of the app:  admin / admin123
   ============================================================ */
IF DB_ID('ExamSeatDB') IS NULL
    CREATE DATABASE ExamSeatDB;
GO
USE ExamSeatDB;
GO

/* ---------- Drop in dependency order (re-runnable) ---------- */
IF OBJECT_ID('dbo.DutyRoster')       IS NOT NULL DROP TABLE dbo.DutyRoster;
IF OBJECT_ID('dbo.SeatAllocations')  IS NOT NULL DROP TABLE dbo.SeatAllocations;
IF OBJECT_ID('dbo.Enrollments')      IS NOT NULL DROP TABLE dbo.Enrollments;
IF OBJECT_ID('dbo.Invigilators')     IS NOT NULL DROP TABLE dbo.Invigilators;
IF OBJECT_ID('dbo.Exams')            IS NOT NULL DROP TABLE dbo.Exams;
IF OBJECT_ID('dbo.Students')         IS NOT NULL DROP TABLE dbo.Students;
IF OBJECT_ID('dbo.Rooms')            IS NOT NULL DROP TABLE dbo.Rooms;
IF OBJECT_ID('dbo.Users')            IS NOT NULL DROP TABLE dbo.Users;
GO

/* ---------- Tables ---------- */
CREATE TABLE dbo.Users (
    UserId       INT IDENTITY(1,1) PRIMARY KEY,
    Username     NVARCHAR(30) NOT NULL CONSTRAINT UQ_Users_Username UNIQUE,
    PasswordHash CHAR(64)     NOT NULL,              -- SHA-256 hex
    Role         NVARCHAR(20) NOT NULL DEFAULT 'Admin'
);

CREATE TABLE dbo.Rooms (
    RoomId    INT IDENTITY(1,1) PRIMARY KEY,
    RoomName  NVARCHAR(30) NOT NULL CONSTRAINT UQ_Rooms_Name UNIQUE,
    Building  NVARCHAR(50) NOT NULL,
    TotalRows INT NOT NULL CHECK (TotalRows BETWEEN 1 AND 30),
    TotalCols INT NOT NULL CHECK (TotalCols BETWEEN 1 AND 30),
    Capacity  AS (TotalRows * TotalCols) PERSISTED
);

CREATE TABLE dbo.Students (
    StudentId  INT IDENTITY(1,1) PRIMARY KEY,
    RollNumber NVARCHAR(20) NOT NULL CONSTRAINT UQ_Students_Roll UNIQUE,
    FullName   NVARCHAR(80) NOT NULL,
    Department NVARCHAR(30) NOT NULL,
    Semester   TINYINT NOT NULL CHECK (Semester BETWEEN 1 AND 8)
);

CREATE TABLE dbo.Exams (
    ExamId     INT IDENTITY(1,1) PRIMARY KEY,
    CourseCode NVARCHAR(10) NOT NULL,
    CourseName NVARCHAR(80) NOT NULL,
    ExamDate   DATE NOT NULL,
    StartTime  TIME(0) NOT NULL,
    EndTime    TIME(0) NOT NULL,
    CONSTRAINT CK_Exams_Time CHECK (EndTime > StartTime),
    CONSTRAINT UQ_Exams_Slot UNIQUE (CourseCode, ExamDate)
);

CREATE TABLE dbo.Invigilators (
    InvigilatorId INT IDENTITY(1,1) PRIMARY KEY,
    EmpCode       NVARCHAR(12) NOT NULL CONSTRAINT UQ_Inv_EmpCode UNIQUE,
    FullName      NVARCHAR(80) NOT NULL,
    Department    NVARCHAR(30) NOT NULL,
    Phone         NVARCHAR(20) NOT NULL CONSTRAINT UQ_Inv_Phone UNIQUE,
    Email         NVARCHAR(80) NOT NULL CONSTRAINT UQ_Inv_Email UNIQUE
);

CREATE TABLE dbo.Enrollments (
    ExamId    INT NOT NULL REFERENCES dbo.Exams(ExamId)       ON DELETE CASCADE,
    StudentId INT NOT NULL REFERENCES dbo.Students(StudentId) ON DELETE CASCADE,
    PRIMARY KEY (ExamId, StudentId)
);

CREATE TABLE dbo.SeatAllocations (
    AllocationId INT IDENTITY(1,1) PRIMARY KEY,
    ExamId    INT NOT NULL REFERENCES dbo.Exams(ExamId)       ON DELETE CASCADE,
    RoomId    INT NOT NULL REFERENCES dbo.Rooms(RoomId),
    StudentId INT NOT NULL REFERENCES dbo.Students(StudentId) ON DELETE CASCADE,
    RowNo     INT NOT NULL,
    ColNo     INT NOT NULL,
    CONSTRAINT UQ_Seat_Student UNIQUE (ExamId, StudentId),            -- one seat per student
    CONSTRAINT UQ_Seat_Position UNIQUE (ExamId, RoomId, RowNo, ColNo) -- one student per seat
);

CREATE TABLE dbo.DutyRoster (
    DutyId        INT IDENTITY(1,1) PRIMARY KEY,
    ExamId        INT NOT NULL REFERENCES dbo.Exams(ExamId)               ON DELETE CASCADE,
    RoomId        INT NOT NULL REFERENCES dbo.Rooms(RoomId),
    InvigilatorId INT NOT NULL REFERENCES dbo.Invigilators(InvigilatorId),
    DutyRole      NVARCHAR(10) NOT NULL CHECK (DutyRole IN ('Head','Assistant')),
    CONSTRAINT UQ_Duty UNIQUE (ExamId, InvigilatorId)       -- one duty per exam per invigilator
);
GO

/* ---------- Seed data ---------- */
INSERT INTO dbo.Users (Username, PasswordHash, Role)
VALUES ('admin', CONVERT(CHAR(64), HASHBYTES('SHA2_256', 'admin123'), 2), 'Admin');

INSERT INTO dbo.Rooms (RoomName, Building, TotalRows, TotalCols) VALUES
 ('Hall-A', 'Main Block',    6, 8),
 ('Hall-B', 'Main Block',    5, 8),
 ('Room-101','Science Block',5, 6),
 ('Room-102','Science Block',4, 6);

-- 60 students: CS (1-24), SE (25-44), EE (45-60)
DECLARE @i INT = 1;
WHILE @i <= 60
BEGIN
    INSERT INTO dbo.Students (RollNumber, FullName, Department, Semester)
    VALUES (
        CASE WHEN @i <= 24 THEN 'CS-' WHEN @i <= 44 THEN 'SE-' ELSE 'EE-' END
            + CAST(1000 + @i AS VARCHAR(4)),
        CHOOSE((@i - 1) % 12 + 1, 'Ali','Ahmed','Hassan','Bilal','Usman','Hamza','Zain','Saad','Omar','Fahad','Talha','Daniyal')
          + ' ' + CHOOSE((@i - 1) / 12 + 1, 'Khan','Raza','Malik','Shah','Butt'),
        CASE WHEN @i <= 24 THEN 'CS' WHEN @i <= 44 THEN 'SE' ELSE 'EE' END,
        5);
    SET @i = @i + 1;
END

INSERT INTO dbo.Exams (CourseCode, CourseName, ExamDate, StartTime, EndTime) VALUES
 ('CS-303', 'Advance Programming Techniques', '2026-12-22', '09:00', '12:00'),
 ('MT-201', 'Linear Algebra',                 '2026-12-22', '10:00', '13:00'),
 ('CS-305', 'Database Systems',               '2026-12-24', '09:00', '12:00');

INSERT INTO dbo.Invigilators (EmpCode, FullName, Department, Phone, Email) VALUES
 ('EMP-001','Dr. Ayesha Khan',  'CS','0300-1234567','ayesha.khan@uni.edu'),
 ('EMP-002','Mr. Bilal Ahmed',  'SE','0301-2345678','bilal.ahmed@uni.edu'),
 ('EMP-003','Ms. Sana Iqbal',   'CS','0302-3456789','sana.iqbal@uni.edu'),
 ('EMP-004','Mr. Hamza Malik',  'EE','0303-4567890','hamza.malik@uni.edu'),
 ('EMP-005','Dr. Farhan Ali',   'SE','0304-5678901','farhan.ali@uni.edu'),
 ('EMP-006','Ms. Nida Raza',    'EE','0305-6789012','nida.raza@uni.edu'),
 ('EMP-007','Mr. Usman Tariq',  'CS','0306-7890123','usman.tariq@uni.edu'),
 ('EMP-008','Ms. Maryam Shah',  'SE','0307-8901234','maryam.shah@uni.edu');

-- Exam 1 (CS-303): all 60 students; Exam 2 (MT-201): 36 students; Exam 3: CS+SE only
INSERT INTO dbo.Enrollments (ExamId, StudentId) SELECT 1, StudentId FROM dbo.Students;
INSERT INTO dbo.Enrollments (ExamId, StudentId) SELECT 2, StudentId FROM dbo.Students WHERE StudentId > 24;
INSERT INTO dbo.Enrollments (ExamId, StudentId) SELECT 3, StudentId FROM dbo.Students WHERE StudentId <= 44;
GO

/* ---------- Helpful view for reports ---------- */
IF OBJECT_ID('dbo.vSeatingPlan') IS NOT NULL DROP VIEW dbo.vSeatingPlan;
GO
CREATE VIEW dbo.vSeatingPlan AS
SELECT sa.ExamId, e.CourseCode, e.ExamDate, r.RoomName, sa.RowNo, sa.ColNo,
       s.RollNumber, s.FullName, s.Department
FROM dbo.SeatAllocations sa
JOIN dbo.Exams e    ON e.ExamId = sa.ExamId
JOIN dbo.Rooms r    ON r.RoomId = sa.RoomId
JOIN dbo.Students s ON s.StudentId = sa.StudentId;
GO
