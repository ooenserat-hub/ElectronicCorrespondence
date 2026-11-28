using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Security.Cryptography;
using System.Text;
using WindowsFormsApp1.Models;

namespace WindowsFormsApp1.Repositories
{
    public sealed class CorrespondenceRepository
    {
        private readonly string connectionString;

        public CorrespondenceRepository(string connectionString)
        {
            this.connectionString = connectionString;
        }

        public void InitializeDatabase()
        {
            var master = new SqlConnectionStringBuilder(connectionString)
            {
                InitialCatalog = "master"
            }.ConnectionString;

            using (var connection = new SqlConnection(master))
            {
                connection.Open();
                using (var command = new SqlCommand(
                    "IF DB_ID(N'ElectronicCorrespondence') IS NULL CREATE DATABASE ElectronicCorrespondence;", connection))
                {
                    command.ExecuteNonQuery();
                }
            }

            string[] statements =
            {
                @"IF OBJECT_ID(N'dbo.Departments', N'U') IS NULL
                  CREATE TABLE dbo.Departments (DepartmentId INT IDENTITY PRIMARY KEY, DepartmentName NVARCHAR(100) NOT NULL UNIQUE)",
                @"IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
                  CREATE TABLE dbo.Users (UserId INT IDENTITY PRIMARY KEY, FullName NVARCHAR(150) NOT NULL,
                   Email NVARCHAR(200) NULL UNIQUE, DepartmentId INT NOT NULL, IsActive BIT NOT NULL DEFAULT(1),
                   CONSTRAINT FK_Users_Departments FOREIGN KEY (DepartmentId) REFERENCES dbo.Departments(DepartmentId))",
                @"IF OBJECT_ID(N'dbo.CorrespondenceStatuses', N'U') IS NULL
                  CREATE TABLE dbo.CorrespondenceStatuses (StatusId INT IDENTITY PRIMARY KEY,
                   StatusName NVARCHAR(50) NOT NULL UNIQUE, StatusOrder TINYINT NOT NULL)",
                @"IF OBJECT_ID(N'dbo.Correspondences', N'U') IS NULL
                  CREATE TABLE dbo.Correspondences (CorrespondenceId INT IDENTITY PRIMARY KEY,
                   CorrespondenceNumber NVARCHAR(50) NOT NULL UNIQUE, Subject NVARCHAR(300) NOT NULL,
                   [Description] NVARCHAR(MAX) NULL, Sender NVARCHAR(150) NOT NULL,
                   Recipient NVARCHAR(150) NOT NULL, CorrespondenceType NVARCHAR(30) NOT NULL,
                   Priority NVARCHAR(20) NOT NULL, StatusId INT NOT NULL,
                   CreatedByUserId INT NULL, CreatedAt DATETIME2 NOT NULL DEFAULT(SYSUTCDATETIME()),
                   CONSTRAINT FK_Correspondences_Statuses FOREIGN KEY (StatusId) REFERENCES dbo.CorrespondenceStatuses(StatusId),
                   CONSTRAINT FK_Correspondences_Users FOREIGN KEY (CreatedByUserId) REFERENCES dbo.Users(UserId))",
                @"IF OBJECT_ID(N'dbo.Attachments', N'U') IS NULL
                  CREATE TABLE dbo.Attachments (AttachmentId INT IDENTITY PRIMARY KEY,
                   CorrespondenceId INT NOT NULL, FileName NVARCHAR(260) NOT NULL,
                   FileSizeBytes BIGINT NOT NULL, [Content] VARBINARY(MAX) NULL,
                   UploadedAt DATETIME2 NOT NULL DEFAULT(SYSUTCDATETIME()),
                   CONSTRAINT FK_Attachments_Correspondences FOREIGN KEY (CorrespondenceId)
                   REFERENCES dbo.Correspondences(CorrespondenceId) ON DELETE CASCADE)",
                @"IF OBJECT_ID(N'dbo.CorrespondenceLogs', N'U') IS NULL
                  CREATE TABLE dbo.CorrespondenceLogs (LogId BIGINT IDENTITY PRIMARY KEY,
                   CorrespondenceId INT NOT NULL, ActionName NVARCHAR(100) NOT NULL,
                   Details NVARCHAR(MAX) NULL, PerformedByUserId INT NULL,
                   PerformedAt DATETIME2 NOT NULL DEFAULT(SYSUTCDATETIME()),
                   CONSTRAINT FK_Logs_Correspondences FOREIGN KEY (CorrespondenceId)
                   REFERENCES dbo.Correspondences(CorrespondenceId) ON DELETE CASCADE,
                   CONSTRAINT FK_Logs_Users FOREIGN KEY (PerformedByUserId) REFERENCES dbo.Users(UserId))"
            };

            using (var connection = new SqlConnection(connectionString))
            {
                connection.Open();
                foreach (string statement in statements)
                {
                    Execute(connection, statement);
                }

                Execute(connection, "IF NOT EXISTS (SELECT 1 FROM dbo.Departments) INSERT dbo.Departments (DepartmentName) VALUES (N'الإدارة العامة'), (N'الشؤون المالية'), (N'تقنية المعلومات')");
                Execute(connection, "IF NOT EXISTS (SELECT 1 FROM dbo.CorrespondenceStatuses) INSERT dbo.CorrespondenceStatuses (StatusName, StatusOrder) VALUES (N'جديد',1), (N'قيد الإجراء',2), (N'مكتمل',3), (N'مؤرشف',4)");
                Execute(connection, "IF COL_LENGTH(N'dbo.Users', N'PasswordHash') IS NULL ALTER TABLE dbo.Users ADD PasswordHash NVARCHAR(64) NULL;");
                Execute(connection, "IF COL_LENGTH(N'dbo.Users', N'RoleName') IS NULL ALTER TABLE dbo.Users ADD RoleName NVARCHAR(30) NOT NULL DEFAULT(N'موظف');");

                string adminHash = ComputeHash("admin");
                using (var seedCommand = new SqlCommand(
                    "IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Email=N'admin@local') INSERT dbo.Users (FullName,Email,DepartmentId,PasswordHash,RoleName) SELECT N'مدير النظام',N'admin@local',DepartmentId,@PasswordHash,N'مدير' FROM dbo.Departments WHERE DepartmentName=N'الإدارة العامة'; UPDATE dbo.Users SET PasswordHash=@PasswordHash WHERE Email=N'admin@local' AND (PasswordHash IS NULL OR PasswordHash=N'admin');", connection))
                {
                    seedCommand.Parameters.AddWithValue("@PasswordHash", adminHash);
                    seedCommand.ExecuteNonQuery();
                }
            }
        }

        public IList<CorrespondenceStatus> GetStatuses()
        {
            var statuses = new List<CorrespondenceStatus>();
            using (var connection = new SqlConnection(connectionString))
            using (var command = new SqlCommand(
                "SELECT StatusId, StatusName FROM dbo.CorrespondenceStatuses ORDER BY StatusOrder", connection))
            {
                connection.Open();
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        statuses.Add(new CorrespondenceStatus((int)reader["StatusId"], reader["StatusName"].ToString()));
                    }
                }
            }
            return statuses;
        }

        public DataTable GetCorrespondences()
        {
            using (var connection = new SqlConnection(connectionString))
            using (var command = new SqlCommand(
                @"SELECT c.CorrespondenceNumber AS [الرقم], c.Subject AS [الموضوع], c.Sender AS [المرسل],
                         c.Recipient AS [المستلم], c.CorrespondenceType AS [النوع], c.Priority AS [الأولوية],
                         s.StatusName AS [الحالة], c.CreatedAt AS [التاريخ]
                  FROM dbo.Correspondences c
                  JOIN dbo.CorrespondenceStatuses s ON s.StatusId=c.StatusId
                  ORDER BY c.CorrespondenceId DESC", connection))
            {
                var table = new DataTable();
                connection.Open();
                table.Load(command.ExecuteReader());
                return table;
            }
        }

        public void Add(CorrespondenceRecord record)
        {
            using (var connection = new SqlConnection(connectionString))
            using (var command = new SqlCommand(
                @"INSERT dbo.Correspondences
                  (CorrespondenceNumber, Subject, [Description], Sender, Recipient,
                   CorrespondenceType, Priority, StatusId)
                  VALUES (@Number, @Subject, @Description, @Sender, @Recipient,
                          @Type, @Priority, @StatusId);
                  DECLARE @Id INT = SCOPE_IDENTITY();
                  INSERT dbo.CorrespondenceLogs (CorrespondenceId, ActionName, Details)
                  VALUES (@Id, N'إنشاء', N'تم إنشاء المراسلة');", connection))
            {
                command.Parameters.AddWithValue("@Number", record.Number);
                command.Parameters.AddWithValue("@Subject", record.Subject);
                command.Parameters.AddWithValue("@Description", record.Description ?? string.Empty);
                command.Parameters.AddWithValue("@Sender", record.Sender);
                command.Parameters.AddWithValue("@Recipient", record.Recipient);
                command.Parameters.AddWithValue("@Type", record.Type.ToString());
                command.Parameters.AddWithValue("@Priority", record.Priority.ToString());
                command.Parameters.AddWithValue("@StatusId", record.StatusId);
                connection.Open();
                command.ExecuteNonQuery();
            }
        }

        public UserRecord Authenticate(string email, string password)
        {
            using (var connection = new SqlConnection(connectionString))
            using (var command = new SqlCommand("SELECT u.UserId,u.FullName,u.Email,u.DepartmentId,d.DepartmentName,u.IsActive FROM dbo.Users u JOIN dbo.Departments d ON d.DepartmentId=u.DepartmentId WHERE u.IsActive=1 AND u.Email=@Email AND u.PasswordHash=@Password", connection))
            {
                command.Parameters.AddWithValue("@Email", email.Trim());
                command.Parameters.AddWithValue("@Password", ComputeHash(password));
                connection.Open();
                using (var reader = command.ExecuteReader())
                {
                    if (!reader.Read()) return null;
                    return new UserRecord
                    {
                        Id=(int)reader[0], FullName=reader[1].ToString(), Email=reader[2].ToString(),
                        DepartmentId=(int)reader[3], DepartmentName=reader[4].ToString(), IsActive=(bool)reader[5]
                    };
                }
            }
        }

        public IList<Department> GetDepartments()
        {
            var departments = new List<Department>();
            using (var connection = new SqlConnection(connectionString))
            using (var command = new SqlCommand("SELECT DepartmentId, DepartmentName FROM dbo.Departments ORDER BY DepartmentName", connection))
            {
                connection.Open();
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                        departments.Add(new Department { Id = (int)reader[0], Name = reader[1].ToString() });
                }
            }
            return departments;
        }

        public IList<UserRecord> GetUsers()
        {
            var users = new List<UserRecord>();
            using (var connection = new SqlConnection(connectionString))
            using (var command = new SqlCommand("SELECT u.UserId,u.FullName,u.Email,u.DepartmentId,d.DepartmentName,u.IsActive FROM dbo.Users u JOIN dbo.Departments d ON d.DepartmentId=u.DepartmentId ORDER BY u.FullName", connection))
            {
                connection.Open();
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        users.Add(new UserRecord
                        {
                            Id = (int)reader[0], FullName = reader[1].ToString(), Email = reader[2] == DBNull.Value ? null : reader[2].ToString(),
                            DepartmentId = (int)reader[3], DepartmentName = reader[4].ToString(), IsActive = (bool)reader[5]
                        });
                    }
                }
            }
            return users;
        }

        public void SaveUser(UserRecord user)
        {
            using (var connection = new SqlConnection(connectionString))
            {
                connection.Open();

                if (user.Id == 0)
                {
                    using (var command = new SqlCommand(
                        "INSERT dbo.Users(FullName,Email,DepartmentId,IsActive,PasswordHash,RoleName) VALUES(@Name,@Email,@Department,@Active,@PasswordHash,N'موظف');", connection))
                    {
                        command.Parameters.AddWithValue("@Name", user.FullName);
                        command.Parameters.AddWithValue("@Email", (object)user.Email ?? DBNull.Value);
                        command.Parameters.AddWithValue("@Department", user.DepartmentId);
                        command.Parameters.AddWithValue("@Active", user.IsActive);
                        command.Parameters.AddWithValue("@PasswordHash", ComputeHash("admin"));
                        command.ExecuteNonQuery();
                    }
                }
                else
                {
                    using (var command = new SqlCommand(
                        "UPDATE dbo.Users SET FullName=@Name,Email=@Email,DepartmentId=@Department,IsActive=@Active WHERE UserId=@Id;", connection))
                    {
                        command.Parameters.AddWithValue("@Id", user.Id);
                        command.Parameters.AddWithValue("@Name", user.FullName);
                        command.Parameters.AddWithValue("@Email", (object)user.Email ?? DBNull.Value);
                        command.Parameters.AddWithValue("@Department", user.DepartmentId);
                        command.Parameters.AddWithValue("@Active", user.IsActive);
                        command.ExecuteNonQuery();
                    }
                }
            }
        }

        public DashboardSummary GetDashboardSummary()
        {
            var summary = new DashboardSummary();
            using (var connection = new SqlConnection(connectionString))
            using (var command = new SqlCommand(
                "SELECT COUNT(*),SUM(CASE WHEN s.StatusName=N'جديد' THEN 1 ELSE 0 END),SUM(CASE WHEN s.StatusName=N'قيد الإجراء' THEN 1 ELSE 0 END),SUM(CASE WHEN s.StatusName=N'مكتمل' THEN 1 ELSE 0 END) FROM dbo.Correspondences c JOIN dbo.CorrespondenceStatuses s ON s.StatusId=c.StatusId", connection))
            {
                connection.Open();
                using (var reader = command.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        summary.Total = reader[0] == DBNull.Value ? 0 : Convert.ToInt32(reader[0]);
                        summary.NewCount = reader[1] == DBNull.Value ? 0 : Convert.ToInt32(reader[1]);
                        summary.InProgressCount = reader[2] == DBNull.Value ? 0 : Convert.ToInt32(reader[2]);
                        summary.CompletedCount = reader[3] == DBNull.Value ? 0 : Convert.ToInt32(reader[3]);
                    }
                }
            }
            return summary;
        }

        public DataTable SearchCorrespondences(string search, int statusId)
        {
            using (var connection = new SqlConnection(connectionString))
            using (var command = new SqlCommand(
                "SELECT c.CorrespondenceId,c.CorrespondenceNumber AS [الرقم],c.Subject AS [الموضوع],c.Sender AS [المرسل],c.Recipient AS [المستلم],c.CorrespondenceType AS [النوع],c.Priority AS [الأولوية],s.StatusName AS [الحالة],c.CreatedAt AS [التاريخ] FROM dbo.Correspondences c JOIN dbo.CorrespondenceStatuses s ON s.StatusId=c.StatusId WHERE (@StatusId=0 OR c.StatusId=@StatusId) AND (@Search=N'' OR c.CorrespondenceNumber LIKE N'%'+@Search+'%' OR c.Subject LIKE N'%'+@Search+'%' OR c.Sender LIKE N'%'+@Search+'%' OR c.Recipient LIKE N'%'+@Search+'%') ORDER BY c.CorrespondenceId DESC", connection))
            {
                command.Parameters.AddWithValue("@StatusId", statusId);
                command.Parameters.AddWithValue("@Search", search ?? string.Empty);
                var table = new DataTable();
                connection.Open();
                table.Load(command.ExecuteReader());
                return table;
            }
        }

        public void UpdateStatus(int correspondenceId, int statusId)
        {
            using (var connection = new SqlConnection(connectionString))
            using (var command = new SqlCommand("UPDATE dbo.Correspondences SET StatusId=@StatusId WHERE CorrespondenceId=@Id; INSERT dbo.CorrespondenceLogs(CorrespondenceId,ActionName,Details) VALUES(@Id,N'تغيير الحالة',N'تم تحديث حالة المراسلة');", connection))
            {
                command.Parameters.AddWithValue("@Id", correspondenceId);
                command.Parameters.AddWithValue("@StatusId", statusId);
                connection.Open();
                command.ExecuteNonQuery();
            }
        }

        public IList<CorrespondenceLog> GetLogs(int correspondenceId)
        {
            var logs = new List<CorrespondenceLog>();
            using (var connection = new SqlConnection(connectionString))
            using (var command = new SqlCommand("SELECT LogId,ActionName,ISNULL(Details,N''),PerformedAt FROM dbo.CorrespondenceLogs WHERE CorrespondenceId=@Id ORDER BY PerformedAt DESC", connection))
            {
                command.Parameters.AddWithValue("@Id", correspondenceId);
                connection.Open();
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                        logs.Add(new CorrespondenceLog { Id = (int)reader[0], ActionName = reader[1].ToString(), Details = reader[2].ToString(), PerformedAt = (DateTime)reader[3] });
                }
            }
            return logs;
        }

        public void AddAttachment(int correspondenceId, string fileName, byte[] content)
        {
            using (var connection = new SqlConnection(connectionString))
            using (var command = new SqlCommand("INSERT dbo.Attachments(CorrespondenceId,FileName,FileSizeBytes,[Content]) VALUES(@Id,@Name,@Size,@Content)", connection))
            {
                command.Parameters.AddWithValue("@Id", correspondenceId);
                command.Parameters.AddWithValue("@Name", fileName);
                command.Parameters.AddWithValue("@Size", content == null ? 0 : (long)content.Length);
                command.Parameters.Add("@Content", SqlDbType.VarBinary, -1).Value = content == null ? (object)DBNull.Value : content;
                connection.Open();
                command.ExecuteNonQuery();
            }

            using (var connection = new SqlConnection(connectionString))
            using (var command = new SqlCommand("INSERT dbo.CorrespondenceLogs(CorrespondenceId,ActionName,Details) VALUES(@Id,N'إضافة مرفق',@Details)", connection))
            {
                command.Parameters.AddWithValue("@Id", correspondenceId);
                command.Parameters.AddWithValue("@Details", "تم إضافة المرفق: " + fileName);
                connection.Open();
                command.ExecuteNonQuery();
            }
        }

        public IList<AttachmentRecord> GetAttachments(int correspondenceId)
        {
            var attachments = new List<AttachmentRecord>();
            using (var connection = new SqlConnection(connectionString))
            using (var command = new SqlCommand("SELECT AttachmentId,FileName,FileSizeBytes,UploadedAt FROM dbo.Attachments WHERE CorrespondenceId=@Id ORDER BY UploadedAt DESC", connection))
            {
                command.Parameters.AddWithValue("@Id", correspondenceId);
                connection.Open();
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                        attachments.Add(new AttachmentRecord { Id=(int)reader[0], FileName=reader[1].ToString(), FileSizeBytes=(long)reader[2], UploadedAt=(DateTime)reader[3] });
                }
            }
            return attachments;
        }

        public void SaveAttachment(int attachmentId, string destination)
        {
            using (var connection = new SqlConnection(connectionString))
            using (var command = new SqlCommand("SELECT [Content] FROM dbo.Attachments WHERE AttachmentId=@Id", connection))
            {
                command.Parameters.AddWithValue("@Id", attachmentId);
                connection.Open();
                using (var reader = command.ExecuteReader())
                {
                    if (!reader.Read()) throw new InvalidOperationException("المرفق غير موجود.");
                    if (reader[0] == DBNull.Value) throw new InvalidOperationException("لا يحتوي المرفق على بيانات قابلة للتنزيل.");
                    System.IO.File.WriteAllBytes(destination, (byte[])reader[0]);
                }
            }
        }

        private static string ComputeHash(string value)
        {
            if (value == null) value = string.Empty;
            using (var sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(value));
                var result = new StringBuilder(bytes.Length * 2);
                foreach (byte valueByte in bytes) result.Append(valueByte.ToString("x2"));
                return result.ToString();
            }
        }

        private static void Execute(SqlConnection connection, string sql)
        {
            using (var command = new SqlCommand(sql, connection))
            {
                command.ExecuteNonQuery();
            }
        }
    }
}
