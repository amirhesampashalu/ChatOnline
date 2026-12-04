using Application.Dto;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace Application.Interfaces
{
    namespace Application.Services.Sms
    {

        public interface ISmsService
        {
            /// تولید کد رندوم، ذخیره (هش‌شده) در کش و ارسال پیامک
            Task<ResultDto> SendCodeAsync(string phoneNumber, CancellationToken ct = default);

            /// بررسی کد واردشده
            ResultDto VerifyCode(string phoneNumber, string code);
        }

        public class SmsService : ISmsService
        {
            private readonly IMemoryCache _cache;
            private readonly SmsOptions _options;
            private readonly ILogger<SmsService> _logger;

            public SmsService(IMemoryCache cache, IOptions<SmsOptions> options, ILogger<SmsService> logger)
            {
                _cache = cache;
                _options = options.Value;
                _logger = logger;
            }

            public async Task<ResultDto> SendCodeAsync(string phoneNumber, CancellationToken ct = default)
            {
                var cooldownKey = $"otp_cooldown_{phoneNumber}";

                if (_cache.TryGetValue(cooldownKey, out DateTime sentAt))
                {
                    var remaining = _options.CooldownSeconds - (DateTime.UtcNow - sentAt).TotalSeconds;
                    return ResultDto.Fail($"لطفاً {Math.Max(1, (int)Math.Ceiling(remaining))} ثانیه دیگر صبر کنید.");
                }

                var code = RandomNumberGenerator.GetInt32(10000, 100000).ToString();

                try
                {
                    // TODO: فراخوانی API پنل پیامکی (با HttpClient)
                    // await _httpClient.PostAsync(..., ct);
                    _logger.LogInformation("OTP for {Phone}: {Code}", phoneNumber, code); // فقط برای توسعه! در پروداکشن حذف شود
                    await Task.CompletedTask;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "SMS sending failed for {Phone}", phoneNumber);
                    return ResultDto.Fail("ارسال پیامک با خطا مواجه شد. دوباره تلاش کنید.");
                }

                _cache.Set($"otp_{phoneNumber}",
                    new OtpData { Hash = Hash(phoneNumber, code) },
                    TimeSpan.FromMinutes(_options.ExpireMinutes));

                _cache.Set(cooldownKey, DateTime.UtcNow, TimeSpan.FromSeconds(_options.CooldownSeconds));

                return ResultDto.Success();
            }

            public ResultDto VerifyCode(string phoneNumber, string code)
            {
                var key = $"otp_{phoneNumber}";

                if (!_cache.TryGetValue(key, out OtpData? otp) || otp == null)
                    return ResultDto.Fail("کد منقضی شده است. دوباره کد بگیرید.");

                lock (otp)
                {
                    if (otp.Attempts >= _options.MaxAttempts)
                    {
                        _cache.Remove(key);
                        return ResultDto.Fail("تعداد تلاش بیش از حد مجاز است. دوباره کد بگیرید.");
                    }

                    var expected = Convert.FromHexString(otp.Hash);
                    var actual = Convert.FromHexString(Hash(phoneNumber, code));

                    if (!CryptographicOperations.FixedTimeEquals(expected, actual))
                    {
                        otp.Attempts++;
                        if (otp.Attempts >= _options.MaxAttempts)
                            _cache.Remove(key);
                        return ResultDto.Fail("کد وارد شده صحیح نیست.");
                    }

                    _cache.Remove(key); // کد فقط یک بار قابل استفاده است
                    return ResultDto.Success();
                }
            }

            private static string Hash(string phone, string code)
                => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{phone}:{code}")));

            private class OtpData
            {
                public string Hash { get; set; } = "";
                public int Attempts { get; set; }
            }
        }
        public class SmsOptions
        {
            public int CooldownSeconds { get; set; } = 60;
            public int ExpireMinutes { get; set; } = 2;
            public int MaxAttempts { get; set; } = 5;
        }


    }
}
