using System.ComponentModel.DataAnnotations;

namespace WebSiteEndpoint.Models.ViewModel.Login
{
    public class VerifyOtpViewModel
    {
        [Required(ErrorMessage = "کد تأیید را وارد کنید")]
        [Display(Name = "کد تأیید")]
        [RegularExpression(@"^\d{5}$", ErrorMessage = "کد تأیید باید ۵ رقم عددی باشد")]
        public string Code { get; set; } = string.Empty;
    }
}
    