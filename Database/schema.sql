-- CampusCare database schema (SQL Server)
-- The app creates the same tables automatically through EF Core on first run.
-- This script is here so the design can be read and reviewed without running the app.

CREATE DATABASE CampusCareDb;
GO
USE CampusCareDb;
GO

CREATE TABLE Users (
    Id            INT IDENTITY(1,1) PRIMARY KEY,
    FullName      NVARCHAR(100) NOT NULL,
    Email         NVARCHAR(150) NOT NULL,
    PasswordHash  NVARCHAR(200) NOT NULL,           -- BCrypt hash, never the plain password
    Role          NVARCHAR(20)  NOT NULL,
    RoomNumber    NVARCHAR(50)  NULL,
    CreatedAt     DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT UQ_Users_Email UNIQUE (Email),
    CONSTRAINT CK_Users_Role CHECK (Role IN ('Student', 'Staff', 'Admin'))
);

CREATE TABLE Categories (
    Id    INT IDENTITY(1,1) PRIMARY KEY,
    Name  NVARCHAR(50) NOT NULL,
    CONSTRAINT UQ_Categories_Name UNIQUE (Name)
);

CREATE TABLE Complaints (
    Id            INT IDENTITY(1,1) PRIMARY KEY,
    Title         NVARCHAR(120)  NOT NULL,
    Description   NVARCHAR(1000) NOT NULL,
    CategoryId    INT            NOT NULL,
    Priority      NVARCHAR(20)   NOT NULL,
    Status        NVARCHAR(20)   NOT NULL DEFAULT 'Raised',
    Location      NVARCHAR(100)  NULL,
    PhotoPath     NVARCHAR(100)  NULL,
    CreatedById   INT            NOT NULL,
    AssignedToId  INT            NULL,
    CreatedAt     DATETIME2      NOT NULL DEFAULT SYSUTCDATETIME(),
    AssignedAt    DATETIME2      NULL,
    ResolvedAt    DATETIME2      NULL,
    ClosedAt      DATETIME2      NULL,
    CONSTRAINT FK_Complaints_Categories FOREIGN KEY (CategoryId)   REFERENCES Categories(Id),
    CONSTRAINT FK_Complaints_CreatedBy  FOREIGN KEY (CreatedById)  REFERENCES Users(Id),
    CONSTRAINT FK_Complaints_AssignedTo FOREIGN KEY (AssignedToId) REFERENCES Users(Id),
    CONSTRAINT CK_Complaints_Priority CHECK (Priority IN ('Low', 'Medium', 'High', 'Urgent')),
    CONSTRAINT CK_Complaints_Status   CHECK (Status IN ('Raised', 'Assigned', 'InProgress', 'Resolved', 'Closed'))
);

CREATE INDEX IX_Complaints_Status    ON Complaints (Status);
CREATE INDEX IX_Complaints_CreatedAt ON Complaints (CreatedAt);
CREATE INDEX IX_Complaints_CreatedBy ON Complaints (CreatedById);
CREATE INDEX IX_Complaints_AssignedTo ON Complaints (AssignedToId);

-- audit trail: one row for every status change
CREATE TABLE StatusHistories (
    Id           INT IDENTITY(1,1) PRIMARY KEY,
    ComplaintId  INT           NOT NULL,
    FromStatus   NVARCHAR(20)  NULL,                -- NULL for the first entry (when raised)
    ToStatus     NVARCHAR(20)  NOT NULL,
    ChangedById  INT           NOT NULL,
    ChangedAt    DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME(),
    Remarks      NVARCHAR(300) NULL,
    CONSTRAINT FK_History_Complaint FOREIGN KEY (ComplaintId) REFERENCES Complaints(Id) ON DELETE CASCADE,
    CONSTRAINT FK_History_ChangedBy FOREIGN KEY (ChangedById) REFERENCES Users(Id)
);

CREATE INDEX IX_History_Complaint ON StatusHistories (ComplaintId);
GO

INSERT INTO Categories (Name) VALUES ('Electricity'), ('Wi-Fi'), ('Plumbing'), ('Cleanliness'), ('Laboratory');
GO

-- CampusCare 2.0 additions (SQL Server)
ALTER TABLE Users ADD Department NVARCHAR(100) NULL, Designation NVARCHAR(100) NULL, EmployeeId NVARCHAR(50) NULL, IsApproved BIT NOT NULL DEFAULT 1;
GO
CREATE TABLE Feedback (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    ComplaintId INT NOT NULL UNIQUE,
    SubmittedById INT NOT NULL,
    Rating INT NOT NULL CHECK (Rating BETWEEN 1 AND 5),
    Comment NVARCHAR(500) NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_Feedback_Complaint FOREIGN KEY (ComplaintId) REFERENCES Complaints(Id) ON DELETE CASCADE,
    CONSTRAINT FK_Feedback_Submitter FOREIGN KEY (SubmittedById) REFERENCES Users(Id)
);
GO
