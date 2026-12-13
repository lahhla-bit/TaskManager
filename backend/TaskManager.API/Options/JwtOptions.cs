using System.Text;

namespace TaskManager.API.Options
{
    public class JwtOptions
    {
        public const string Section = "Jwt";

        public string Key { get; set; } = string.Empty;
        public string Issuer { get; set; } = string.Empty;
        public string Audience { get; set; } = string.Empty;

        public bool HasValidKey() => Encoding.UTF8.GetByteCount(Key ?? string.Empty) >= 32;
    }
}
