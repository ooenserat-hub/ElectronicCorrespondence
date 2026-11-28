using System;

namespace WindowsFormsApp1.Models
{
    public enum CorrespondenceType
    {
        صادر,
        وارد
    }

    public enum CorrespondencePriority
    {
        عادي,
        مهم,
        عاجل
    }

    public sealed class CorrespondenceStatus
    {
        public CorrespondenceStatus(int id, string name)
        {
            Id = id;
            Name = name;
        }

        public int Id { get; private set; }
        public string Name { get; private set; }
        public override string ToString() => Name;
    }

    public sealed class CorrespondenceRecord
    {
        public int Id { get; set; }
        public string Number { get; set; }
        public string Subject { get; set; }
        public string Description { get; set; }
        public string Sender { get; set; }
        public string Recipient { get; set; }
        public CorrespondenceType Type { get; set; }
        public CorrespondencePriority Priority { get; set; }
        public int StatusId { get; set; }
        public string StatusName { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public sealed class Department
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public override string ToString() => Name;
    }

    public sealed class UserRecord
    {
        public int Id { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public int DepartmentId { get; set; }
        public string DepartmentName { get; set; }
        public bool IsActive { get; set; }
    }

    public sealed class AttachmentRecord
    {
        public int Id { get; set; }
        public string FileName { get; set; }
        public long FileSizeBytes { get; set; }
        public DateTime UploadedAt { get; set; }
    }

    public sealed class CorrespondenceLog
    {
        public int Id { get; set; }
        public string ActionName { get; set; }
        public string Details { get; set; }
        public DateTime PerformedAt { get; set; }
        public string PerformedBy { get; set; }
    }

    public sealed class DashboardSummary
    {
        public int Total { get; set; }
        public int NewCount { get; set; }
        public int InProgressCount { get; set; }
        public int CompletedCount { get; set; }
    }

    public sealed class OperationResult
    {
        private OperationResult(bool succeeded, string message)
        {
            Succeeded = succeeded;
            Message = message;
        }

        public bool Succeeded { get; private set; }
        public string Message { get; private set; }

        public static OperationResult Success(string message = null)
        {
            return new OperationResult(true, message);
        }

        public static OperationResult Failure(string message)
        {
            return new OperationResult(false, message);
        }
    }
}
