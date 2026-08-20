using Application.DTOs;
using Application.DTOs.User;
using ArtemisBankLogic.DTOs.General;
using ArtemisBankLogic.ViewModels.AuthVM;
using AutoMapper;
using Azure;
using Core.Application.Interfaces.Identiti;
using Core.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;

namespace ArtemisBankWebApp.Controllers
{
    [Authorize]
    public class AccountController : Controller
    {
        private readonly IAuthenticationService _authService;
        private readonly IUserManagementService _userManagementService;
        private readonly IMapper _mapper;
        private readonly IUserStatusService _userStatusService;
        private readonly ICredentialRecoveryService _credentialRecoveryService;

        // Inyectamos el ICredentialRecoveryService
        public AccountController(
            IAuthenticationService authService,
            IUserManagementService userManagementService,
            IMapper mapper,
            IUserStatusService userStatusService,
            ICredentialRecoveryService credentialRecoveryService)
        {
            _authService = authService;
            _userManagementService = userManagementService;
            _mapper = mapper;
            _userStatusService = userStatusService;
            _credentialRecoveryService = credentialRecoveryService;
        }

        #region Login
        [AllowAnonymous]
        public IActionResult Login()
        {
            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                return RedirectToAction(nameof(LoginRedirect));
            }
            return View(new LoginViewModel());
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel vm)
        {
            if (!ModelState.IsValid) return View(vm);

            var response = await _authService.AutenticateAsync(new LoginDto
            {
                UsernameOrEmail = vm.UsernameOrEmail,
                Password = vm.Password
            });

            if (response.HasError)
            {
                ModelState.AddModelError(string.Empty, response.Error!);
                return View(vm);
            }

            return RedirectToAction(nameof(LoginRedirect));
        }

        public IActionResult LoginRedirect()
        {
            if (User.IsInRole(Roles.Administrador.ToString()))
                return RedirectToAction("Index", "Admin");

            if (User.IsInRole(Roles.Cajero.ToString()) || User.IsInRole("Cajero"))
                return RedirectToAction("Index", "Cashier");

            if (User.IsInRole(Roles.Cliente.ToString()) || User.IsInRole("Cliente"))
                return RedirectToAction("Index", "Client");

            return RedirectToAction("Index", "Home");
        }
        #endregion

        #region Register
        [AllowAnonymous]
        public IActionResult Register()
        {
            if (User.Identity != null && User.Identity.IsAuthenticated)
                return RedirectToAction(nameof(LoginRedirect));

            return View(new RegisterViewModel());
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel vm)
        {
            if (!ModelState.IsValid)
                return View(vm);

            var origin = Request.Headers["origin"].ToString();
            if (string.IsNullOrEmpty(origin))
            {
                origin = $"{Request.Scheme}://{Request.Host.Value}";
            }

            var userWriteDto = _mapper.Map<UserWriteDto>(vm);

            var response = await _userManagementService.RegisterUserAsync(userWriteDto, origin);

            if (response.HasError)
            {
                ModelState.AddModelError(string.Empty, response.Error!);
                return View(vm);
            }

            return RedirectToAction(nameof(VerificationSend));
        }
        #endregion

        #region Activación y Reenvío
        [AllowAnonymous]
        public IActionResult VerificationSend()
        {
            return View();
        }

        [AllowAnonymous]
        public async Task<IActionResult> ActivateAccount(string userId, string token)
        {
            if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(token))
                return RedirectToAction(nameof(Login));

            var response = await _userStatusService.ConfrimAccountAsync(userId, token);

            ViewBag.HasError = response.HasError;
            ViewBag.Message = response.HasError ? response.Error : "Tu cuenta ha sido activada exitosamente. Ya puedes iniciar sesión en la plataforma.";

            return View();
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult ResendActivation()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResendActivation(string userName)
        {
            if (string.IsNullOrEmpty(userName))
            {
                ModelState.AddModelError(string.Empty, "Debe ingresar su nombre de usuario.");
                return View();
            }

            var origin = Request.Headers["origin"].ToString();
            if (string.IsNullOrEmpty(origin))
            {
                origin = $"{Request.Scheme}://{Request.Host.Value}";
            }

            await _userStatusService.ResendActivationEmailAsync(userName, origin);

            ViewBag.Message = "Si la cuenta existe y todavía no ha sido activada, recibirá un nuevo enlace de activación en su correo electrónico.";
            return View("MessageTemplate");
        }
        #endregion

        #region Recuperación de Contraseña
        [HttpGet]
        [AllowAnonymous]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(string userName)
        {
            if (string.IsNullOrEmpty(userName))
            {
                ModelState.AddModelError(string.Empty, "Debe ingresar su nombre de usuario.");
                return View();
            }

            var origin = Request.Headers["origin"].ToString();
            if (string.IsNullOrEmpty(origin))
            {
                origin = $"{Request.Scheme}://{Request.Host.Value}";
            }

            var dto = new ForgotPasswordRequestDto
            {
                UserName = userName,
                origin = origin
            };

            await _credentialRecoveryService.ForgotPasswordAsync(dto);

            ViewBag.Message = "Si el nombre de usuario corresponde a una cuenta registrada, recibirá un enlace para restablecer su contraseña.";
            return View("MessageTemplate");
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult ResetPassword(string userId, string token)
        {
            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(token))
            {
                ViewBag.ErrorMessage = "El enlace para restablecer la contraseña no es válido o está incompleto.";
                ViewBag.Error = true;
                return View("MessageTemplate");
            }

            var vm = new ResetPasswordViewModel
            {
                UserId = userId,
                Token = token
            };

            return View(vm);
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel vm)
        {
            if (!ModelState.IsValid)
            {
                return View(vm);
            }

            if(vm.Password == vm.ConfirmPassword)
            {
                var dto = new ResetPasswordRequestDto
                {
                    UserId = vm.UserId,
                    token = vm.Token,
                    NewPassword = vm.Password
                };

                var response = await _credentialRecoveryService.ResetPasswordAsync(dto);

                if (response.HasError)
                {
                    ViewBag.ErrorMessage = response.Error ?? "El enlace no es válido, ya fue utilizado o ha expirado.";
                    ViewBag.Error = true;
                    return View("MessageTemplate");
                }

                ViewBag.Message = "Su contraseña ha sido restablecida correctamente. Ya puede iniciar sesión.";
                ViewBag.Error = false;
                return View("MessageTemplate");
            }
            else
            {
                ViewBag.ErrorMessage = "Asegurese que la contraseña es igual en la confirmacion";
                ViewBag.Error = true;
                return View("MessageTemplate");
            }


        }
        #endregion

        #region Logout & Acceso Denegado
        public async Task<IActionResult> Logout()
        {
            await _authService.SingOutAsync();
            return RedirectToAction("Login", "Account");
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult AccessDenied()
        {
            string returnUrl = "/Account/Login";

            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                if (User.IsInRole("Administrador") || User.IsInRole(Roles.Administrador.ToString()))
                {
                    returnUrl = "/Admin/Dashboard";
                }
                else if (User.IsInRole("Cajero") || User.IsInRole(Roles.Cajero.ToString()))
                {
                    returnUrl = "/Cashier/Index";
                }
                else if (User.IsInRole("Cliente") || User.IsInRole(Roles.Cliente.ToString()))
                {
                    returnUrl = "/Client/Index";
                }
            }

            ViewBag.ReturnUrl = returnUrl;
            return View();
        }
        #endregion
    }
}