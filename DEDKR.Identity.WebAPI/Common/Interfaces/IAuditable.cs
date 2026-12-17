namespace DEDKR.Identity.WebAPI.Common.Interfaces
{
    public interface IAuditable<TKey, TDate>
        where TKey : struct
        where TDate : struct
    {
        TKey? CreatedBy { get; set; }
        TDate CreatedAt { get; set; }

        TKey? LastModifiedBy { get; set; }
        TDate? LastModifiedAt { get; set; }
    }
}
