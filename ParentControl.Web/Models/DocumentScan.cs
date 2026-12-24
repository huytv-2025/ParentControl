using System;

namespace ParentControl.Web.Models
{
    public class DocumentScan
    {
        public long Id { get; set; }

        public string DocumentType { get; set; } = "";

        public string? DocumentNumber { get; set; }

        public string? FullName { get; set; }

        public DateTime? DateOfBirth { get; set; }

        public string? Gender { get; set; }

        public string? Nationality { get; set; }

        public string? Address { get; set; }

        public DateTime? IssueDate { get; set; }

        public DateTime? ExpiryDate { get; set; }

        public string? MRZ { get; set; }

        public string? QRData { get; set; }

        public string? ImagePath { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}