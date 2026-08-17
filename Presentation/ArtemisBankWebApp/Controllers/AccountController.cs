using ArtemisBankLogic.ViewModels.AuthVM;
using Application.DTOs.User;
using Core.Application.Interfaces.Identity; // o Identiti según tu carpeta
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using Core.Application.Interfaces.Identiti;

namespace ArtemisBankWebApp.Controllers
{
    public class AccountController : Controller
    {
        private readonly IAuthenticationService _authService;

        public AccountController(IAuthenticationService authService)
        {
            _authService = authService;
        }

        [AllowAnonymous]
        public IActionResult Login()
        {
            if (User.Identity != null && User.Identity.IsAuthenticated)
                return RedirectToRoleHome();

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
                UsernameOrEmail = vm.UserName,
                Password = vm.Password
            });

            if (response.HasError)
            {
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
        }

        [Authorize]
        public async Task<IActionResult> Logout()
        {
            await _authService.SingOutAsync();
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
    }
}