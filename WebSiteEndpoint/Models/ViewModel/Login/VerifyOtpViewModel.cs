using System.ComponentModel.DataAnnotations;

namespace WebSiteEndpoint.Models.ViewModel.Login
{
    public class VerifyOtpViewModel
    {
        [Required(ErrorMessage = "کد تأیید را وارد کنید")]
        [Display(Name = "کد تأیید")]
        [StringLength(6, MinimumLength = 5,
           ErrorMessage = "کد تأیید باید 5 رقم باشد")]
        [RegularExpression(@"^\d{6}$",
           ErrorMessage = "کد تأیید باید عددی باشد")]
        public string Code { get; set; } = string.Empty;
    }
}
    