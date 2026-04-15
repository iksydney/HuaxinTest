using System.ComponentModel;

namespace Lafarge.TemplateService.Data.Enums
{
    public enum UserType
    {
        [Description("User")]
        User = 1,
        [Description("admin")]
        Admin,
        [Description("SuperAdmin")]
        SuperAdmin
    }
    
    public enum TransactionType
    {
        [Description("Credit")]
        Credit = 1,
        [Description("Debit")]
        Debit
    }
    public enum HttpAction
    {
        Post, Put, Delete, Patch
    }
}
