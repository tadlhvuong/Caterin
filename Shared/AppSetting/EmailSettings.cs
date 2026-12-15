using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.AppSetting
{
    public class EmailSettings
    {
        public string SenderName { get; set; } = "Caterin";

        public string SenderEmail { get; set; } = "support@caterin.vn";

        public string SupportEmail { get; set; } = "support@caterin.vn";

        public string SmtpHost { get; set; } = string.Empty;

        public int SmtpPort { get; set; } = 587;

        public bool EnableSsl { get; set; } = true;
    }
}
