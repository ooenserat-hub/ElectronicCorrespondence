USE master;
GO

IF DB_ID(N'ElectronicCorrespondence') IS NULL
BEGIN
	CREATE DATABASE ElectronicCorrespondence;
END
GO

USE ElectronicCorrespondence;
GO

IF OBJECT_ID(N'dbo.Departments', N'U') IS NULL
BEGIN
	CREATE TABLE dbo.Departments
	(
		DepartmentId INT IDENTITY(1,1) PRIMARY KEY,
		DepartmentName NVARCHAR(100) NOT NULL UNIQUE
	);
END

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
	CREATE TABLE dbo.Users
	(
		UserId INT IDENTITY(1,1) PRIMARY KEY,
		FullName NVARCHAR(150) NOT NULL,
		Email NVARCHAR(200) NULL UNIQUE,
		DepartmentId INT NOT NULL,
		IsActive BIT NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT(1),
		PasswordHash NVARCHAR(64) NULL,
		RoleName NVARCHAR(30) NOT NULL CONSTRAINT DF_Users_RoleName DEFAULT(N'موظف'),
		CONSTRAINT FK_Users_Departments FOREIGN KEY (DepartmentId)
			REFERENCES dbo.Departments(DepartmentId)
	);
END

IF OBJECT_ID(N'dbo.CorrespondenceStatuses', N'U') IS NULL
BEGIN
	CREATE TABLE dbo.CorrespondenceStatuses
	(
		StatusId INT IDENTITY(1,1) PRIMARY KEY,
		StatusName NVARCHAR(50) NOT NULL UNIQUE,
		StatusOrder TINYINT NOT NULL
	);
END

IF OBJECT_ID(N'dbo.Correspondences', N'U') IS NULL
BEGIN
	CREATE TABLE dbo.Correspondences
	(
		CorrespondenceId INT IDENTITY(1,1) PRIMARY KEY,
		CorrespondenceNumber NVARCHAR(50) NOT NULL UNIQUE,
		Subject NVARCHAR(300) NOT NULL,
		[Description] NVARCHAR(MAX) NULL,
		Sender NVARCHAR(150) NOT NULL,
		Recipient NVARCHAR(150) NOT NULL,
		CorrespondenceType NVARCHAR(30) NOT NULL
			CONSTRAINT CK_Correspondences_Type CHECK (CorrespondenceType IN (N'صادر', N'وارد')),
		Priority NVARCHAR(20) NOT NULL
			CONSTRAINT CK_Correspondences_Priority CHECK (Priority IN (N'عادي', N'مهم', N'عاجل')),
		StatusId INT NOT NULL,
		CreatedByUserId INT NULL,
		CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Correspondences_CreatedAt DEFAULT(SYSUTCDATETIME()),
		CONSTRAINT FK_Correspondences_Statuses FOREIGN KEY (StatusId)
			REFERENCES dbo.CorrespondenceStatuses(StatusId),
		CONSTRAINT FK_Correspondences_Users FOREIGN KEY (CreatedByUserId)
			REFERENCES dbo.Users(UserId)
	);
END

IF OBJECT_ID(N'dbo.Attachments', N'U') IS NULL
BEGIN
	CREATE TABLE dbo.Attachments
	(
		AttachmentId INT IDENTITY(1,1) PRIMARY KEY,
		CorrespondenceId INT NOT NULL,
		FileName NVARCHAR(260) NOT NULL,
		FileSizeBytes BIGINT NOT NULL,
		[Content] VARBINARY(MAX) NULL,
		UploadedAt DATETIME2 NOT NULL CONSTRAINT DF_Attachments_UploadedAt DEFAULT(SYSUTCDATETIME()),
		CONSTRAINT FK_Attachments_Correspondences FOREIGN KEY (CorrespondenceId)
			REFERENCES dbo.Correspondences(CorrespondenceId)
			ON DELETE CASCADE
	);
END

IF OBJECT_ID(N'dbo.CorrespondenceLogs', N'U') IS NULL
BEGIN
	CREATE TABLE dbo.CorrespondenceLogs
	(
		LogId BIGINT IDENTITY(1,1) PRIMARY KEY,
			CorrespondenceId INT NOT NULL,
			ActionName NVARCHAR(100) NOT NULL,
			Details NVARCHAR(MAX) NULL,
		PerformedByUserId INT NULL,
		PerformedAt DATETIME2 NOT NULL CONSTRAINT DF_CorrespondenceLogs_PerformedAt DEFAULT(SYSUTCDATETIME()),
		CONSTRAINT FK_Logs_Correspondences FOREIGN KEY (CorrespondenceId)
			REFERENCES dbo.Correspondences(CorrespondenceId)
			ON DELETE CASCADE,
		CONSTRAINT FK_Logs_Users FOREIGN KEY (PerformedByUserId)
			REFERENCES dbo.Users(UserId)
	);
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Departments)
BEGIN
	INSERT dbo.Departments (DepartmentName) VALUES
		(N'الإدارة العامة'),
		(N'الشؤون المالية'),
		(N'تقنية المعلومات');
END

IF NOT EXISTS (SELECT 1 FROM dbo.CorrespondenceStatuses)
BEGIN
	INSERT dbo.CorrespondenceStatuses (StatusName, StatusOrder) VALUES
		(N'جديد', 1),
		(N'قيد الإجراء', 2),
		(N'مكتمل', 3),
		(N'مؤرشف', 4);
END

IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Email=N'admin@local')
BEGIN
	INSERT dbo.Users (FullName, Email, DepartmentId, PasswordHash, RoleName)
	SELECT N'مدير النظام', N'admin@local', DepartmentId,
		CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', CONVERT(VARBINARY(MAX), N'admin')), 2),
		N'مدير'
	FROM dbo.Departments
	WHERE DepartmentName = N'الإدارة العامة';
END
GO
