using DEDKR.Identity.WebAPI.Common.Entities;
using DEDKR.Identity.WebAPI.Enums;
using System.ComponentModel.DataAnnotations.Schema;

namespace DEDKR.Identity.WebAPI.Entities
{
    [Table(name: "outbox_messages", Schema = "dbo")]
    public class OutboxMessage : BaseEntity<Guid, DateTimeOffset>
    {
        [Column(name: "application_id", Order = 8, TypeName = "uniqueidentifier")]
        public Guid ApplicationId { get; set; }

        [Column(name: "operation", Order = 9, TypeName = "int")]
        public ApplicationOperation Operation { get; set; }

        [Column(name: "application_version", Order = 10, TypeName = "bigint")]
        public long ApplicationVersion { get; set; }

        [Column(name: "processed_at", Order = 11, TypeName = "datetimeoffset")]
        public DateTimeOffset? ProcessedAt { get; set; }

        [Column(name: "next_retry_at", Order = 12, TypeName = "datetimeoffset")]
        public DateTimeOffset NextRetryAt { get; set; }

        [Column(name: "retry_count", Order = 13, TypeName = "int")]
        public int RetryCount { get; set; }

        [Column(name: "error", Order = 14, TypeName = "nvarchar(max)")]
        public string? Error { get; set; }
    }
}
