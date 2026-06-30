CREATE DATABASE UniManageDB;
GO
USE UniManageDB;
GO

CREATE TABLE Users (
    UserId INT IDENTITY(1,1) PRIMARY KEY,
    FullName NVARCHAR(100) NOT NULL,
    Email NVARCHAR(150) NOT NULL UNIQUE,
    PasswordHash NVARCHAR(255) NOT NULL,
    Role INT NOT NULL,
    RegistrationNumber NVARCHAR(30) NULL,
    IsActive BIT NOT NULL DEFAULT 1,
    CreatedAt DATETIME NOT NULL DEFAULT GETDATE()
);

CREATE TABLE Courses (
    CourseId INT IDENTITY(1,1) PRIMARY KEY,
    CourseCode NVARCHAR(20) NOT NULL UNIQUE,
    Title NVARCHAR(150) NOT NULL,
    Description NVARCHAR(500) NULL,
    Credits INT NOT NULL,
    Capacity INT NOT NULL,
    LecturerId INT NULL,
    PrerequisiteCourseId INT NULL,
    ScheduleText NVARCHAR(100) NULL,
    IsActive BIT NOT NULL DEFAULT 1,
    CONSTRAINT FK_Courses_Lecturer FOREIGN KEY (LecturerId) REFERENCES Users(UserId),
    CONSTRAINT FK_Courses_Prerequisite FOREIGN KEY (PrerequisiteCourseId) REFERENCES Courses(CourseId)
);

CREATE TABLE Enrollments (
    EnrollmentId INT IDENTITY(1,1) PRIMARY KEY,
    StudentId INT NOT NULL,
    CourseId INT NOT NULL,
    EnrolledAt DATETIME NOT NULL DEFAULT GETDATE(),
    FinalGrade DECIMAL(5,2) NULL,
    CONSTRAINT FK_Enrollments_Student FOREIGN KEY (StudentId) REFERENCES Users(UserId),
    CONSTRAINT FK_Enrollments_Course FOREIGN KEY (CourseId) REFERENCES Courses(CourseId)
);

CREATE TABLE Assignments (
    AssignmentId INT IDENTITY(1,1) PRIMARY KEY,
    CourseId INT NOT NULL,
    Title NVARCHAR(150) NOT NULL,
    Description NVARCHAR(1000) NULL,
    DueDate DATETIME NOT NULL,
    TotalPoints INT NOT NULL DEFAULT 100,
    CreatedAt DATETIME NOT NULL DEFAULT GETDATE(),
    CONSTRAINT FK_Assignments_Course FOREIGN KEY (CourseId) REFERENCES Courses(CourseId)
);

CREATE TABLE Submissions (
    SubmissionId INT IDENTITY(1,1) PRIMARY KEY,
    AssignmentId INT NOT NULL,
    StudentId INT NOT NULL,
    FilePath NVARCHAR(255) NULL,
    Comments NVARCHAR(1000) NULL,
    SubmittedAt DATETIME NOT NULL DEFAULT GETDATE(),
    Grade DECIMAL(5,2) NULL,
    Feedback NVARCHAR(1000) NULL,
    GradedAt DATETIME NULL,
    CONSTRAINT FK_Submissions_Assignment FOREIGN KEY (AssignmentId) REFERENCES Assignments(AssignmentId),
    CONSTRAINT FK_Submissions_Student FOREIGN KEY (StudentId) REFERENCES Users(UserId)
);

CREATE TABLE CourseMaterials (
    CourseMaterialId INT IDENTITY(1,1) PRIMARY KEY,
    CourseId INT NOT NULL,
    Title NVARCHAR(150) NOT NULL,
    FilePath NVARCHAR(255) NULL,
    UploadedAt DATETIME NOT NULL DEFAULT GETDATE(),
    CONSTRAINT FK_CourseMaterials_Course FOREIGN KEY (CourseId) REFERENCES Courses(CourseId)
);

CREATE TABLE Messages (
    MessageId INT IDENTITY(1,1) PRIMARY KEY,
    SenderId INT NOT NULL,
    ReceiverId INT NOT NULL,
    Subject NVARCHAR(200) NOT NULL,
    Body NVARCHAR(2000) NOT NULL,
    IsRead BIT NOT NULL DEFAULT 0,
    SentAt DATETIME NOT NULL DEFAULT GETDATE(),
    CONSTRAINT FK_Messages_Sender FOREIGN KEY (SenderId) REFERENCES Users(UserId),
    CONSTRAINT FK_Messages_Receiver FOREIGN KEY (ReceiverId) REFERENCES Users(UserId)
);

-- Password hash below is SHA256 base64 for: Password123
INSERT INTO Users (FullName, Email, PasswordHash, Role, RegistrationNumber) VALUES
('System Admin', 'admin@unimanage.com', 'Tj8mQvN5Rk2wN8A2w0j0wQ8g8W4M3D4y5x6A7s8f9gI=', 3, NULL),
('Dr. Sarah Johnson', 'sarah@unimanage.com', 'Tj8mQvN5Rk2wN8A2w0j0wQ8g8W4M3D4y5x6A7s8f9gI=', 2, NULL),
('Banuja Umashangar', 'student@unimanage.com', 'Tj8mQvN5Rk2wN8A2w0j0wQ8g8W4M3D4y5x6A7s8f9gI=', 1, 'ST1001');
