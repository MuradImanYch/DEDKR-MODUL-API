namespace DEDKR.Identity.WebAPI.Common.Interfaces
{
    public interface ISoftDeletable<TKey, TDate>
        where TKey : struct
        where TDate : struct
    {
        TKey? DeletedBy { get; set; }
        TDate? DeletedAt { get; set; }

        bool IsDeleted { get; set; }
    }
}
