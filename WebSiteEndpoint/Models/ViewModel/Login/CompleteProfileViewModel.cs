using System.ComponentModel.DataAnnotations;

namespace WebSiteEndpoint.Models.ViewModel.Login
{
    public class CompleteProfileViewModel
    {
       
            [Required(ErrorMessage = "نام را وارد کنید")]
            [Display(Name = "نام")]
            [MaxLength(100)]
            public string Name { get; set; } = string.Empty;

           
            [Display(Name = "نام خانوادگی")]
            [MaxLength(100)]
            public string LastName { get; set; } = string.Empty;
        
    }
}
