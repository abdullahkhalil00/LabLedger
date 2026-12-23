
#nullable disable

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Threading;
using System.Threading.Tasks;
using System.Security.Claims;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging;
using LabLedger.Hubs;

namespace LabLedger.Areas.Identity.Pages.Account
{
    public class RegisterModel : PageModel
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IUserStore<ApplicationUser> _userStore;
        private readonly IUserEmailStore<ApplicationUser> _emailStore;
        private readonly ILogger<RegisterModel> _logger;
        private readonly IHubContext<AdminNotificationHub> _adminNotificationHub;
        // private readonly IEmailSender _emailSender;

        public RegisterModel(
    UserManager<ApplicationUser> userManager,
    IUserStore<ApplicationUser> userStore,
    SignInManager<ApplicationUser> signInManager,
    ILogger<RegisterModel> logger,
    IHubContext<AdminNotificationHub> adminNotificationHub
    )
        {
            _userManager = userManager;
            _userStore = userStore;
            _emailStore = GetEmailStore();
            _signInManager = signInManager;
            _logger = logger;
            _adminNotificationHub = adminNotificationHub;
            // _emailSender = emailSender;
        }

        [BindProperty]
        public InputModel Input { get; set; }

        public string ReturnUrl { get; set; }

        public IList<AuthenticationScheme> ExternalLogins { get; set; }

        public class InputModel
        {
            [Required]
            [StringLength(100)]
            [Display(Name = "Full Name")]
            public string Name { get; set; }

            [Required]
            [StringLength(30)]
            [Display(Name = "Roll Number")]
            public string RollNo { get; set; }

            [Required]
            [StringLength(100)]
            [Display(Name = "Department")]
            public string Department { get; set; }

            [Required]
            [StringLength(100)]
            [Display(Name = "Program")]
            public string Program { get; set; }

            [Required]
            [EmailAddress]
            [Display(Name = "Email")]
            public string Email { get; set; }

            [Required]
            [StringLength(100, ErrorMessage = "The {0} must be at least {2} and at max {1} characters long.", MinimumLength = 6)]
            [DataType(DataType.Password)]
            [Display(Name = "Password")]
            public string Password { get; set; }

            [DataType(DataType.Password)]
            [Display(Name = "Confirm password")]
            [Compare("Password", ErrorMessage = "The password and confirmation password do not match.")]
            public string ConfirmPassword { get; set; }

            [Display(Name = "Apply for Lab Assistant")]
            public bool ApplyForLabAssistant { get; set; }
        }

        public async Task OnGetAsync(string returnUrl = null)
        {
            ReturnUrl = returnUrl;

            ExternalLogins = (
                await _signInManager.GetExternalAuthenticationSchemesAsync()
            ).ToList();
        }

        public async Task<IActionResult> OnPostAsync(string returnUrl = null)
        {
            returnUrl ??= Url.Content("~/");

            ExternalLogins = (
                await _signInManager.GetExternalAuthenticationSchemesAsync()
            ).ToList();

            if (ModelState.IsValid)
            {
                var user = CreateUser();

                // Save additional registration information
                user.Name = Input.Name;
                user.RollNo = Input.RollNo;
                user.Department = Input.Department;
                user.Program = Input.Program;
                user.AppliedForLabAssistant = Input.ApplyForLabAssistant;
                

                await _userStore.SetUserNameAsync(
                    user, Input.Email, CancellationToken.None);

                await _emailStore.SetEmailAsync(
                    user, Input.Email, CancellationToken.None);

                var result = await _userManager.CreateAsync(
                    user, Input.Password);

                if (result.Succeeded)
                {
                    _logger.LogInformation(
                        "User created a new account with password.");
                    var defaultRoleResult = await _userManager.AddToRoleAsync(user, "User");
                    if (!defaultRoleResult.Succeeded)
                    {
                        foreach (var error in defaultRoleResult.Errors)
                        {
                            ModelState.AddModelError(string.Empty, error.Description);
                        }

                        await _userManager.DeleteAsync(user);
                        return Page();
                    }

                    // Add Lab Assistant application claim only if user selected checkbox
                    if (Input.ApplyForLabAssistant)
                    {
                        var claims = new List<Claim>
    {
        new Claim("ApplyForLabAssistant", "true"),
        new Claim("ApplicantEmail", Input.Email)
    };

                        var claimResult = await _userManager.AddClaimsAsync(user, claims);

                        if (!claimResult.Succeeded)
                        {
                            foreach (var error in claimResult.Errors)
                            {
                                ModelState.AddModelError(string.Empty, error.Description);
                            }

                            await _userManager.DeleteAsync(user);
                            return Page();
                        }
                    }

                    try
                    {
                        await _adminNotificationHub.Clients.All.SendAsync(
                            "NewUserRegistered",
                            new
                            {
                                name = user.Name,
                                registeredAtUtc = DateTime.UtcNow
                            });
                    }
                    catch (Exception exception)
                    {
                        _logger.LogWarning(exception, "Could not send the new-user registration notification.");
                    }

                    var userId = await _userManager.GetUserIdAsync(user);

                    var code = await _userManager
                        .GenerateEmailConfirmationTokenAsync(user);

                    code = WebEncoders.Base64UrlEncode(
                        Encoding.UTF8.GetBytes(code));

                    var callbackUrl = Url.Page(
                        "/Account/ConfirmEmail",
                        pageHandler: null,
                        values: new
                        {
                            area = "Identity",
                            userId = userId,
                            code = code,
                            returnUrl = returnUrl
                        },
                        protocol: Request.Scheme);

                    // await _emailSender.SendEmailAsync(
                    //     Input.Email,
                    //     "Confirm your email",
                    //     $"Please confirm your account by <a href='{HtmlEncoder.Default.Encode(callbackUrl)}'>clicking here</a>.");

                    if (_userManager.Options.SignIn.RequireConfirmedAccount)
                    {
                        return RedirectToPage(
                            "RegisterConfirmation",
                            new
                            {
                                email = Input.Email,
                                returnUrl = returnUrl
                            });
                    }
                    else
                    {
                        await _signInManager.SignInAsync(
                            user, isPersistent: false);

                        return LocalRedirect(returnUrl);
                    }
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty, error.Description);
                }
            }

            return Page();
        }
        private ApplicationUser CreateUser()
        {
            try
            {
                return Activator.CreateInstance<ApplicationUser>();
            }
            catch
            {
                throw new InvalidOperationException(
                    $"Can't create an instance of '{nameof(ApplicationUser)}'. " +
                    $"Ensure that '{nameof(ApplicationUser)}' is not an abstract class and has a parameterless constructor.");
            }
        }

        private IUserEmailStore<ApplicationUser> GetEmailStore()
        {
            if (!_userManager.SupportsUserEmail)
            {
                throw new NotSupportedException(
                    "The default UI requires a user store with email support.");
            }

            return (IUserEmailStore<ApplicationUser>)_userStore;
        }
    }
}
