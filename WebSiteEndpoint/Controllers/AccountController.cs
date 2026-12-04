using Application.Interfaces;
using Application.Interfaces.Application.Services.Sms;
using Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WebSiteEndpoint.Models.ViewModel.Login;

namespace WebSiteEndpoint.Controllers
{
    public class AccountController : Controller
    {
        private const string PendingPhoneKey = "PendingPhone";
        private const string VerifiedPhoneKey = "VerifiedPhone";
        private const string ReturnUrlKey = "ReturnUrl";

        private readonly UserManager<User> _userManager;
        private readonly SignInManager<User> _signInManager;
        private readonly ISmsService _smsService;

        public AccountController(
            UserManager<User> userManager,
            SignInManager<User> signInManager,
            ISmsService smsService)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _smsService = smsService;
        }

        // ---------- مرحله ۱: شماره موبایل ----------
        [HttpGet, AllowAnonymous]
        public IActionResult Login(string returnUrl = "/")
        {
            if (User.Identity?.IsAuthenticated == true)
                return Redirect("/");

            return View(new PhoneNumberViewModel { returnUrl = returnUrl });
        }

        [HttpPost, AllowAnonymous, ValidateAntiForgeryToken, EnableRateLimiting("otp")]
        public async Task<IActionResult> Login(PhoneNumberViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var phone = model.PhoneNumber.Trim();

            var result = await _smsService.SendCodeAsync(phone, HttpContext.RequestAborted);
            if (!result.IsSuccess)
            {
                ModelState.AddModelError("", result.Message!);
                return View(model);
            }

            HttpContext.Session.SetString(PendingPhoneKey, phone);
            HttpContext.Session.SetString(ReturnUrlKey,
                Url.IsLocalUrl(model.returnUrl) ? model.returnUrl : "/");

            return RedirectToAction(nameof(VerifyOtp));
        }

        // ---------- مرحله ۲: تایید کد ----------
        [HttpGet, AllowAnonymous]
        public IActionResult VerifyOtp()
        {
            if (HttpContext.Session.GetString(PendingPhoneKey) == null)
                return RedirectToAction(nameof(Login));

            return View(new VerifyOtpViewModel());
        }

        [HttpPost, AllowAnonymous, ValidateAntiForgeryToken, EnableRateLimiting("otp")]
        public async Task<IActionResult> VerifyOtp(VerifyOtpViewModel model)
        {
            var phone = HttpContext.Session.GetString(PendingPhoneKey);
            if (phone == null)
                return RedirectToAction(nameof(Login));

            if (!ModelState.IsValid)
                return View(model);

            var result = _smsService.VerifyCode(phone, model.Code);
            if (!result.IsSuccess)
            {
                ModelState.AddModelError("", result.Message!);
                return View(model);
            }

            HttpContext.Session.Remove(PendingPhoneKey);

            var user = await _userManager.FindByNameAsync(phone);
            if (user != null)
            {
                if (!user.IsActive)
                {
                    ModelState.AddModelError("", "حساب کاربری شما غیرفعال است.");
                    return View(model);
                }

                user.LastLoginAt = DateTime.UtcNow;
                await _userManager.UpdateAsync(user);
                await _signInManager.SignInAsync(user, isPersistent: true);
                return RedirectToLocal();
            }

            // کاربر جدید → تکمیل پروفایل
            HttpContext.Session.SetString(VerifiedPhoneKey, phone);
            return RedirectToAction(nameof(CompleteProfile));
        }

        // ---------- مرحله ۳: تکمیل پروفایل ----------
        [HttpGet, AllowAnonymous]
        public IActionResult CompleteProfile()
        {
            if (HttpContext.Session.GetString(VerifiedPhoneKey) == null)
                return RedirectToAction(nameof(Login));

            return View(new CompleteProfileViewModel());
        }

        [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
        public async Task<IActionResult> CompleteProfile(CompleteProfileViewModel model, string? action)
        {
            var phone = HttpContext.Session.GetString(VerifiedPhoneKey);
            if (phone == null)
                return RedirectToAction(nameof(Login));

            var skip = action == "skip";

            // فقط وقتی Skip نیست اعتبارسنجی می‌شود (Name اجباری است)
            if (!skip && !ModelState.IsValid)
                return View(model);

            var user = new User
            {
                UserName = phone,
                PhoneNumber = phone,
                PhoneNumberConfirmed = true,
                FirstName = skip ? null : model.Name.Trim(),
                LastName = skip || string.IsNullOrWhiteSpace(model.LastName)
                            ? null
                            : model.LastName.Trim(),
                LastLoginAt = DateTime.UtcNow
            };

            var result = await _userManager.CreateAsync(user);
            if (!result.Succeeded)
            {
                foreach (var e in result.Errors)
                    ModelState.AddModelError("", e.Description);
                return View(model);
            }

            HttpContext.Session.Remove(VerifiedPhoneKey);
            await _signInManager.SignInAsync(user, isPersistent: true);
            return RedirectToLocal();
        }
        // ---------- خروج ----------
        [HttpPost, Authorize, ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction(nameof(Login));
        }

        private IActionResult RedirectToLocal()
        {
            var url = HttpContext.Session.GetString(ReturnUrlKey);
            HttpContext.Session.Remove(ReturnUrlKey);

            return !string.IsNullOrEmpty(url) && Url.IsLocalUrl(url)
                ? Redirect(url)
                : Redirect("/");
        }
    }
}