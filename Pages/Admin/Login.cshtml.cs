using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Portofolio.Auth;

namespace Portofolio.Pages.Admin;

public sealed class LoginModel(AdminCredentials credentials, ILogger<LoginModel> logger) : PageModel
{
    public sealed class InputModel
    {
        [Required(ErrorMessage = "Username wajib diisi.")]
        [Display(Name = "Username")]
        public string Username { get; set; } = "";

        [Required(ErrorMessage = "Password wajib diisi.")]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; } = "";
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public string? Error { get; private set; }

    public bool Configured => credentials.IsConfigured;

    public IActionResult OnGet()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return LocalRedirect(SafeReturnUrl());
        }
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!Configured)
        {
            Error = "Login admin belum dikonfigurasi.";
            return Page();
        }
        if (!ModelState.IsValid)
        {
            return Page();
        }

        if (!credentials.Verify(Input.Username, Input.Password))
        {
            logger.LogWarning("Login admin gagal dari {Ip}.", HttpContext.Connection.RemoteIpAddress);
            Error = "Username atau password salah.";
            Input.Password = "";
            return Page();
        }

        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.Name, credentials.Username!), new Claim(ClaimTypes.Role, "admin")],
            CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = true });

        logger.LogInformation("Login admin berhasil dari {Ip}.", HttpContext.Connection.RemoteIpAddress);
        return LocalRedirect(SafeReturnUrl());
    }

    /// <summary>Hanya kembali ke halaman admin di situs ini; selain itu ke dasbor (mencegah open redirect).</summary>
    private string SafeReturnUrl() =>
        !string.IsNullOrEmpty(ReturnUrl) && Url.IsLocalUrl(ReturnUrl)
            && ReturnUrl.StartsWith("/admin", StringComparison.OrdinalIgnoreCase)
            && !ReturnUrl.StartsWith("/admin/login", StringComparison.OrdinalIgnoreCase)
            ? ReturnUrl
            : "/admin";
}
