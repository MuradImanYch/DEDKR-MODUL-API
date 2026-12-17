using DEDKR.Identity.WebAPI.Common.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DEDKR.Identity.WebAPI.Common.Entities
{
    public class BaseEntity<TKey, TDate>
        : IAuditable<TKey, TDate>,
        ISoftDeletable<TKey, TDate>
        where TKey : struct
        where TDate : struct
    {
        [Key]
        [Column(name: "uid", Order = 0, TypeName = "uniqueidentifier")]
        public TKey Uid { get; set; }


        [Column(name: "created_by", Order = 1, TypeName = "uniqueidentifier")]
        public TKey? CreatedBy { get; set; }
        [Column(name: "created_at", Order = 2, TypeName = "datetimeoffset")]
        public TDate CreatedAt { get; set; }
        [Column(name: "last_modified_by", Order = 3, TypeName = "uniqueidentifier")]
        public TKey? LastModifiedBy { get; set; }
        [Column(name: "last_modified_at", Order = 4, TypeName = "datetimeoffset")]
        public TDate? LastModifiedAt { get; set; }


        [Column(name: "deleted_by", Order = 5, TypeName = "uniqueidentifier")]
        public TKey? DeletedBy { get; set; }
        [Column(name: "deleted_at", Order = 6, TypeName = "datetimeoffset")]
        public TDate? DeletedAt { get; set; }
        [Column(name: "is_deleted", Order = 7, TypeName = "bit")]
        public bool IsDeleted { get; set; }
    }
}
