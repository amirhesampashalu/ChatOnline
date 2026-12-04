using System.ComponentModel.DataAnnotations;

namespace WebSiteEndpoint.Models.ViewModel.Login
{
    public class PhoneNumberViewModel
    {

        [Required(ErrorMessage = "شماره موبایل را وارد کنید")]
        [Display(Name = "شماره موبایل")]
        [RegularExpression(@"^09\d{9}$",
            ErrorMessage = "شماره موبایل معتبر نیست")]
        public string PhoneNumber { get; set; } = string.Empty;
        public  string? returnUrl { get; set; }
    }
}
