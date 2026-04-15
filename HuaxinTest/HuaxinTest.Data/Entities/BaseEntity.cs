namespace Lafarge.TemplateService.Data.Entities
{
    public class BaseEntity<T>
    {
        public T Id { get; set; }
        public string? CreatedBy { get; set; }
        public string? LastUpdatedBy { get; set; }
        public DateTime? LastUpdatedOn { get; set; }
        public DateTime DateCreated { get; set; } = DateTime.Now;
    }
}
