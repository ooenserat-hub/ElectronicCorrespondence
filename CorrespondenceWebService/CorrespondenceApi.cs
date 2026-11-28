using Microsoft.Data.SqlClient;
using System.Security.Cryptography;
using System.Text;

namespace CorrespondenceWebService;

public sealed record StatusDto(int Id, string Name);
public sealed record CorrespondenceDto(int Id, string Number, string Subject, string? Description, string Sender, string Recipient, string Type, string Priority, int StatusId, string StatusName, DateTime CreatedAt);
public sealed record CreateCorrespondenceRequest(string Number, string Subject, string? Description, string Sender, string Recipient, string Type, string Priority, int StatusId);
public sealed record UpdateStatusRequest(int StatusId);
public sealed record LoginRequest(string Email, string Password);
public sealed record UserDto(int Id, string FullName, string Email, int DepartmentId, string DepartmentName, bool IsActive);

public sealed class CorrespondenceRepository
{
    private readonly string connectionString;

    public CorrespondenceRepository(IConfiguration configuration)
    {
        connectionString = configuration.GetConnectionString("CorrespondenceDatabase")
            ?? throw new InvalidOperationException("إعداد قاعدة البيانات غير متوفر.");
    }

    public async Task InitializeAsync()
    {
        var builder = new SqlConnectionStringBuilder(connectionString) { InitialCatalog = "master" };
        await using (var connection = new SqlConnection(builder.ConnectionString))
        {
            await connection.OpenAsync();
            await using var command = new SqlCommand(
                "IF DB_ID(N'ElectronicCorrespondence') IS NULL CREATE DATABASE ElectronicCorrespondence;", connection);
            await command.ExecuteNonQueryAsync();
        }

        await using var databaseConnection = new SqlConnection(connectionString);
        await databaseConnection.OpenAsync();

        string[] schemaStatements =
        {
            "IF OBJECT_ID(N'dbo.Departments',N'U') IS NULL CREATE TABLE dbo.Departments(DepartmentId INT IDENTITY PRIMARY KEY,DepartmentName NVARCHAR(100) NOT NULL UNIQUE);",
            "IF OBJECT_ID(N'dbo.Users',N'U') IS NULL CREATE TABLE dbo.Users(UserId INT IDENTITY PRIMARY KEY,FullName NVARCHAR(150) NOT NULL,Email NVARCHAR(200) NULL UNIQUE,DepartmentId INT NOT NULL,IsActive BIT NOT NULL DEFAULT(1),PasswordHash NVARCHAR(64) NULL,RoleName NVARCHAR(30) NOT NULL DEFAULT(N'موظف'),CONSTRAINT FK_Users_Departments FOREIGN KEY(DepartmentId) REFERENCES dbo.Departments(DepartmentId));",
            "IF OBJECT_ID(N'dbo.CorrespondenceStatuses',N'U') IS NULL CREATE TABLE dbo.CorrespondenceStatuses(StatusId INT IDENTITY PRIMARY KEY,StatusName NVARCHAR(50) NOT NULL UNIQUE,StatusOrder TINYINT NOT NULL);",
            "IF OBJECT_ID(N'dbo.Correspondences',N'U') IS NULL CREATE TABLE dbo.Correspondences(CorrespondenceId INT IDENTITY PRIMARY KEY,CorrespondenceNumber NVARCHAR(50) NOT NULL UNIQUE,Subject NVARCHAR(300) NOT NULL,[Description] NVARCHAR(MAX) NULL,Sender NVARCHAR(150) NOT NULL,Recipient NVARCHAR(150) NOT NULL,CorrespondenceType NVARCHAR(30) NOT NULL,Priority NVARCHAR(20) NOT NULL,StatusId INT NOT NULL,CreatedByUserId INT NULL,CreatedAt DATETIME2 NOT NULL DEFAULT(SYSUTCDATETIME()),CONSTRAINT FK_Correspondences_Statuses FOREIGN KEY(StatusId) REFERENCES dbo.CorrespondenceStatuses(StatusId),CONSTRAINT FK_Correspondences_Users FOREIGN KEY(CreatedByUserId) REFERENCES dbo.Users(UserId));",
            "IF OBJECT_ID(N'dbo.Attachments',N'U') IS NULL CREATE TABLE dbo.Attachments(AttachmentId INT IDENTITY PRIMARY KEY,CorrespondenceId INT NOT NULL,FileName NVARCHAR(260) NOT NULL,FileSizeBytes BIGINT NOT NULL,[Content] VARBINARY(MAX) NULL,UploadedAt DATETIME2 NOT NULL DEFAULT(SYSUTCDATETIME()),CONSTRAINT FK_Attachments_Correspondences FOREIGN KEY(CorrespondenceId) REFERENCES dbo.Correspondences(CorrespondenceId) ON DELETE CASCADE);",
            "IF OBJECT_ID(N'dbo.CorrespondenceLogs',N'U') IS NULL CREATE TABLE dbo.CorrespondenceLogs(LogId BIGINT IDENTITY PRIMARY KEY,CorrespondenceId INT NOT NULL,ActionName NVARCHAR(100) NOT NULL,Details NVARCHAR(MAX) NULL,PerformedByUserId INT NULL,PerformedAt DATETIME2 NOT NULL DEFAULT(SYSUTCDATETIME()),CONSTRAINT FK_Logs_Correspondences FOREIGN KEY(CorrespondenceId) REFERENCES dbo.Correspondences(CorrespondenceId) ON DELETE CASCADE,CONSTRAINT FK_Logs_Users FOREIGN KEY(PerformedByUserId) REFERENCES dbo.Users(UserId));"
        };

        foreach (string schemaStatement in schemaStatements)
            await ExecuteAsync(databaseConnection, schemaStatement);

        await ExecuteAsync(databaseConnection,
            "IF COL_LENGTH(N'dbo.Users', N'PasswordHash') IS NULL ALTER TABLE dbo.Users ADD PasswordHash NVARCHAR(64) NULL;");
        await ExecuteAsync(databaseConnection,
            "IF COL_LENGTH(N'dbo.Users', N'RoleName') IS NULL ALTER TABLE dbo.Users ADD RoleName NVARCHAR(30) NOT NULL DEFAULT(N'موظف');");
        await ExecuteAsync(databaseConnection,
            "IF NOT EXISTS (SELECT 1 FROM dbo.Departments) INSERT dbo.Departments(DepartmentName) VALUES(N'الإدارة العامة'),(N'الشؤون المالية'),(N'تقنية المعلومات');");
        await ExecuteAsync(databaseConnection,
            "IF NOT EXISTS (SELECT 1 FROM dbo.CorrespondenceStatuses) INSERT dbo.CorrespondenceStatuses(StatusName,StatusOrder) VALUES(N'جديد',1),(N'قيد الإجراء',2),(N'مكتمل',3),(N'مؤرشف',4);");
        await ExecuteAsync(databaseConnection,
            "IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Email=N'admin@local') INSERT dbo.Users(FullName,Email,DepartmentId,PasswordHash,RoleName) SELECT N'مدير النظام',N'admin@local',DepartmentId,@PasswordHash,N'مدير' FROM dbo.Departments WHERE DepartmentName=N'الإدارة العامة';",
            ("@PasswordHash", HashPassword("admin")));
    }

    public async Task<IReadOnlyList<StatusDto>> GetStatusesAsync()
    {
        var statuses = new List<StatusDto>();
        await using var connection = new SqlConnection(connectionString);
        await using var command = new SqlCommand(
            "SELECT StatusId,StatusName FROM dbo.CorrespondenceStatuses ORDER BY StatusOrder", connection);
        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            statuses.Add(new StatusDto(reader.GetInt32(0), reader.GetString(1)));
        return statuses;
    }

    public async Task<IReadOnlyList<CorrespondenceDto>> SearchAsync(string search, int statusId)
    {
        var items = new List<CorrespondenceDto>();
        await using var connection = new SqlConnection(connectionString);
        await using var command = new SqlCommand(
            "SELECT c.CorrespondenceId,c.CorrespondenceNumber,c.Subject,ISNULL(c.[Description],N''),c.Sender,c.Recipient,c.CorrespondenceType,c.Priority,c.StatusId,s.StatusName,c.CreatedAt FROM dbo.Correspondences c JOIN dbo.CorrespondenceStatuses s ON s.StatusId=c.StatusId WHERE (@StatusId=0 OR c.StatusId=@StatusId) AND (@Search=N'' OR c.CorrespondenceNumber LIKE N'%'+@Search+'%' OR c.Subject LIKE N'%'+@Search+'%' OR c.Sender LIKE N'%'+@Search+'%' OR c.Recipient LIKE N'%'+@Search+'%') ORDER BY c.CorrespondenceId DESC", connection);
        command.Parameters.AddWithValue("@StatusId", statusId);
        command.Parameters.AddWithValue("@Search", search ?? string.Empty);
        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            items.Add(new CorrespondenceDto(reader.GetInt32(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetString(4), reader.GetString(5), reader.GetString(6), reader.GetString(7), reader.GetInt32(8), reader.GetString(9), reader.GetDateTime(10)));
        }
        return items;
    }

    public async Task<int> CreateAsync(CreateCorrespondenceRequest request)
    {
        await using var connection = new SqlConnection(connectionString);
        await using var command = new SqlCommand(
            "INSERT dbo.Correspondences(CorrespondenceNumber,Subject,[Description],Sender,Recipient,CorrespondenceType,Priority,StatusId) VALUES(@Number,@Subject,@Description,@Sender,@Recipient,@Type,@Priority,@StatusId); SELECT CAST(SCOPE_IDENTITY() AS INT);", connection);
        command.Parameters.AddWithValue("@Number", request.Number.Trim());
        command.Parameters.AddWithValue("@Subject", request.Subject.Trim());
        command.Parameters.AddWithValue("@Description", (object)(request.Description?.Trim() ?? string.Empty));
        command.Parameters.AddWithValue("@Sender", request.Sender.Trim());
        command.Parameters.AddWithValue("@Recipient", request.Recipient.Trim());
        command.Parameters.AddWithValue("@Type", request.Type);
        command.Parameters.AddWithValue("@Priority", request.Priority);
        command.Parameters.AddWithValue("@StatusId", request.StatusId);
        await connection.OpenAsync();
        return (int)(await command.ExecuteScalarAsync())!;
    }

    public async Task<bool> UpdateStatusAsync(int correspondenceId, int statusId)
    {
        await using var connection = new SqlConnection(connectionString);
        await using var command = new SqlCommand(
            "UPDATE dbo.Correspondences SET StatusId=@StatusId WHERE CorrespondenceId=@Id; INSERT dbo.CorrespondenceLogs(CorrespondenceId,ActionName,Details) SELECT @Id,N'تغيير الحالة',N'تم تحديث حالة المراسلة' WHERE @@ROWCOUNT>0;", connection);
        command.Parameters.AddWithValue("@Id", correspondenceId);
        command.Parameters.AddWithValue("@StatusId", statusId);
        await connection.OpenAsync();
        return await command.ExecuteNonQueryAsync() > 0;
    }

    public async Task<UserDto?> AuthenticateAsync(LoginRequest request)
    {
        await using var connection = new SqlConnection(connectionString);
        await using var command = new SqlCommand(
            "SELECT u.UserId,u.FullName,u.Email,u.DepartmentId,d.DepartmentName,u.IsActive FROM dbo.Users u JOIN dbo.Departments d ON d.DepartmentId=u.DepartmentId WHERE u.IsActive=1 AND u.Email=@Email AND u.PasswordHash=@Password", connection);
        command.Parameters.AddWithValue("@Email", request.Email.Trim());
        command.Parameters.AddWithValue("@Password", HashPassword(request.Password));
        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync()) return null;
        return new UserDto(reader.GetInt32(0), reader.GetString(1), reader.GetString(2), reader.GetInt32(3), reader.GetString(4), reader.GetBoolean(5));
    }

    private static async Task ExecuteAsync(SqlConnection connection, string sql, params (string Name, object Value)[] parameters)
    {
        await using var command = new SqlCommand(sql, connection);
        foreach (var parameter in parameters)
            command.Parameters.AddWithValue(parameter.Name, parameter.Value);
        await command.ExecuteNonQueryAsync();
    }

    private static string HashPassword(string password)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(password ?? string.Empty));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
