using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using WindowsFormsApp1.Models;
using WindowsFormsApp1.Repositories;

namespace WindowsFormsApp1.Services
{
    public sealed class CorrespondenceEngine
    {
        private readonly CorrespondenceRepository repository;

        public CorrespondenceEngine(CorrespondenceRepository repository)
        {
            this.repository = repository;
        }

        public void Initialize()
        {
            repository.InitializeDatabase();
        }

        public Task InitializeAsync()
        {
            return Task.Run(() => repository.InitializeDatabase());
        }

        public Task<IList<CorrespondenceStatus>> GetStatusesAsync()
        {
            return Task.Run(() => repository.GetStatuses());
        }

        public Task<DataTable> GetCorrespondencesAsync()
        {
            return Task.Run(() => repository.GetCorrespondences());
        }

        public Task<UserRecord> AuthenticateAsync(string email, string password)
        {
            return Task.Run(() => repository.Authenticate(email, password));
        }

        public Task<IList<Department>> GetDepartmentsAsync()
        {
            return Task.Run(() => repository.GetDepartments());
        }

        public Task<IList<UserRecord>> GetUsersAsync()
        {
            return Task.Run(() => repository.GetUsers());
        }

        public Task SaveUserAsync(UserRecord user)
        {
            return Task.Run(() => repository.SaveUser(user));
        }

        public Task<DashboardSummary> GetDashboardSummaryAsync()
        {
            return Task.Run(() => repository.GetDashboardSummary());
        }

        public Task<DataTable> SearchCorrespondencesAsync(string search, int statusId)
        {
            return Task.Run(() => repository.SearchCorrespondences(search, statusId));
        }

        public Task UpdateStatusAsync(int correspondenceId, int statusId)
        {
            return Task.Run(() => repository.UpdateStatus(correspondenceId, statusId));
        }

        public Task<IList<CorrespondenceLog>> GetLogsAsync(int correspondenceId)
        {
            return Task.Run(() => repository.GetLogs(correspondenceId));
        }

        public Task AddAttachmentAsync(int correspondenceId, string fileName, byte[] content)
        {
            return Task.Run(() => repository.AddAttachment(correspondenceId, fileName, content));
        }

        public Task<IList<AttachmentRecord>> GetAttachmentsAsync(int correspondenceId)
        {
            return Task.Run(() => repository.GetAttachments(correspondenceId));
        }

        public Task SaveAttachmentAsync(int attachmentId, string destination)
        {
            return Task.Run(() => repository.SaveAttachment(attachmentId, destination));
        }

        public Task<OperationResult> CreateAsync(CorrespondenceRecord record)
        {
            return Task.Run(() => Create(record));
        }

        public IList<CorrespondenceStatus> GetStatuses()
        {
            return repository.GetStatuses();
        }

        public DataTable GetCorrespondences()
        {
            return repository.GetCorrespondences();
        }

        public OperationResult Create(CorrespondenceRecord record)
        {
            string validationError = Validate(record);
            if (validationError != null)
            {
                return OperationResult.Failure(validationError);
            }

            try
            {
                Normalize(record);
                repository.Add(record);
                return OperationResult.Success("تم حفظ المراسلة بنجاح.");
            }
            catch (Exception exception)
            {
                return OperationResult.Failure("تعذر حفظ المراسلة: " + exception.Message);
            }
        }

        private static string Validate(CorrespondenceRecord record)
        {
            if (record == null)
            {
                return "بيانات المراسلة غير متوفرة.";
            }
            if (string.IsNullOrWhiteSpace(record.Number))
            {
                return "يرجى إدخال رقم المراسلة.";
            }
            if (string.IsNullOrWhiteSpace(record.Subject))
            {
                return "يرجى إدخال موضوع المراسلة.";
            }
            if (string.IsNullOrWhiteSpace(record.Sender))
            {
                return "يرجى إدخال المرسل.";
            }
            if (string.IsNullOrWhiteSpace(record.Recipient))
            {
                return "يرجى إدخال المستلم.";
            }
            if (record.StatusId <= 0)
            {
                return "يرجى اختيار حالة المراسلة.";
            }
            return null;
        }

        private static void Normalize(CorrespondenceRecord record)
        {
            record.Number = record.Number.Trim();
            record.Subject = record.Subject.Trim();
            record.Description = record.Description == null ? string.Empty : record.Description.Trim();
            record.Sender = record.Sender.Trim();
            record.Recipient = record.Recipient.Trim();
        }
    }
}
