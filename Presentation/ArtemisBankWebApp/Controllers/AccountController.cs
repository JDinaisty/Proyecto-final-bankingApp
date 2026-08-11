using Application.DTOs.User;
using Application.Interfaces.Services;
using ApplicationLogic.ViewModels.WriteVM;
using AutoMapper;
using Core.Application.Interfaces.Identiti;
using Core.Application.Interfaces.Identity;
using Core.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebApp.ViewModels.WriteVM;

namespace WebApp.Controllers
{
    public class AccountController : Controller
    {
        private readonly IAuthenticationService _authService;
        private readonly IUserManagementService _userManagementService;
        private readonly IMapper _mapper;
        private readonly IAlmacenamientoService _almacenamientoService;
        private readonly IUserStatusService _userStatusService;

        public AccountController(
            IAuthenticationService authService,
            IUserManagementService userManagementService,
            IMapper mapper,
            IAlmacenamientoService almacenamientoService,
            IUserStatusService userStatusService) 
        {
            _authService = authService;
            _userManagementService = userManagementService;
            _mapper = mapper;
            _almacenamientoService = almacenamientoService;
            _userStatusService = userStatusService;
        }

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
            if (!ModelState.IsValid)
                return View(vm);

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

        [Authorize]
        public IActionResult LoginRedirect()
        {
            if (User.IsInRole(Roles.Administrador.ToString()))
                return RedirectToAction("Dashboard", "Admin");

            if (User.IsInRole(Roles.Agente.ToString()))
                return RedirectToAction("Index", "Agent");

            return RedirectToAction("Index", "Home");
        }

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

            var userWriteDto = _mapper.Map<UserWriteDto>(vm);

            if (vm.ProfilePictureFile != null)
            {
                userWriteDto.ProfilePictureUrl = await _almacenamientoService.GuardarArchivoLocalAsync(vm.ProfilePictureFile, vm.Username);
            }

            var response = await _userManagementService.RegisterUserAsync(userWriteDto, origin);

            if (response.HasError)
            {
                ModelState.AddModelError(string.Empty, response.Error!);
                return View(vm);
            }

            return RedirectToAction(nameof(VerificationSend));
        }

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

        [Authorize]
        public async Task<IActionResult> Logout()
        {
            await _authService.SingOutAsync();
            return RedirectToAction("Login");
        }

        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}