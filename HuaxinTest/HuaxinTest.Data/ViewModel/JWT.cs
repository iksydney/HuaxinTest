namespace Lafarge.TemplateService.Data.ViewModel
{
    public class JWT
    {
        public string ValidAudience { get; set; }
        public string ValidIssuer { get; set; }
        public string Secret { get; set; }
        public double AccessTokenExpirationMinutes { get; set; }
        public double AdminAccessTokenExpirationMinutes { get; set; }

    }
}
