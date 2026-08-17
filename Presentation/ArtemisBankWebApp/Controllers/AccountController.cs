<<<<<<< HEAD
﻿using Application.DTOs.User;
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
=======
﻿using ArtemisBankLogic.ViewModels.AuthVM;
using Application.DTOs.User;
using Core.Application.Interfaces.Identity; // o Identiti según tu carpeta
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using Core.Application.Interfaces.Identiti;

namespace ArtemisBankWebApp.Controllers
>>>>>>> origin/modulo-cajero
{
    public class AccountController : Controller
    {
        private readonly IAuthenticationService _authService;
<<<<<<< HEAD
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
=======

        public AccountController(IAuthenticationService authService)
        {
            _authService = authService;
>>>>>>> origin/modulo-cajero
        }

        [AllowAnonymous]
        public IActionResult Login()
        {
            if (User.Identity != null && User.Identity.IsAuthenticated)
<<<<<<< HEAD
            {
                return RedirectToAction(nameof(LoginRedirect));
            }
=======
                return RedirectToRoleHome();

>>>>>>> origin/modulo-cajero
            return View(new LoginViewModel());
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel vm)
        {
<<<<<<< HEAD
            if (!ModelState.IsValid)
                return View(vm);

            var response = await _authService.AutenticateAsync(new LoginDto
            {
                UsernameOrEmail = vm.UsernameOrEmail,
=======
            if (!ModelState.IsValid) return View(vm);

            var response = await _authService.AutenticateAsync(new LoginDto
            {
                UsernameOrEmail = vm.UserName,
>>>>>>> origin/modulo-cajero
                Password = vm.Password
            });

            if (response.HasError)
            {
<<<<<<< HEAD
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
=======
                ModelState.AddModelError(string.Empty, response.Error);
                return View(vm);
            }

            return RedirectToRoleHome();
        }

        private IActionResult RedirectToRoleHome()
        {
            if (User.IsInRole("Administrador")) return RedirectToAction("Index", "Admin");
            if (User.IsInRole("Cajero")) return RedirectToAction("Index", "Cashier");
            if (User.IsInRole("Cliente")) return RedirectToAction("Index", "Client");

            return RedirectToAction("AccessDenied");
>>>>>>> origin/modulo-cajero
        }

        [Authorize]
        public async Task<IActionResult> Logout()
        {
            await _authService.SingOutAsync();
<<<<<<< HEAD
            return RedirectToAction("Login");
        }

        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }
=======
            return RedirectToAction("Login", "Account");
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult AccessDenied()
        {
            string returnUrl = "/Account/Login"; // Por defecto

            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                if (User.IsInRole("Administrador"))
                {
                    returnUrl = "/Admin/Index";
                }
                else if (User.IsInRole("Cajero"))
                {
                    returnUrl = "/Cashier/Index";
                }
                else if (User.IsInRole("Cliente"))
                {
                    returnUrl = "/Client/Index";
                }
            }

            ViewBag.ReturnUrl = returnUrl;
            return View();
        }
        //public IActionResult AccessDenied()
        //{
        //    return View();
        //}
>>>>>>> origin/modulo-cajero
    }
}