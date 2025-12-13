namespace WebApplication4.Options
{
    public sealed class SmtpOptions
    {
        public string Host { get; init; } = "";
        public int Port { get; init; } = 587;
        public string User { get; init; } = "";
        public string Pass { get; init; } = "";

        public string FromEmail { get; init; } = "";
        public string FromName { get; init; } = "";
        public bool EnableSsl { get; set; } = true;
        public bool UseStartTls { get; init; } = true;
    }
}
