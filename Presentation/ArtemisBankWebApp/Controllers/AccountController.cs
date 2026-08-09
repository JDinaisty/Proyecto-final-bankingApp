using Identity.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;

namespace ArtemisBankWebApp.Controllers
{
    public class AccountController : Controller
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;

        public AccountController(
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager)
        {
            _signInManager = signInManager;
            _userManager = userManager;
        }

        // Muestra el formulario de Login
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        // Procesa el formulario de Login
        [HttpPost]
        public async Task<IActionResult> Login(string userName, string password)
        {
            // Validaciones básicas
            if (string.IsNullOrEmpty(userName) || string.IsNullOrEmpty(password))
            {
                ViewBag.Error = "Los datos de acceso son inválidos.";
                return View();
            }

            // Intentamos hacer el login con Identity validando la contraseña
            var result = await _signInManager.PasswordSignInAsync(userName, password, false, false);

            if (result.Succeeded)
            {
                var user = await _userManager.FindByNameAsync(userName);
                var roles = await _userManager.GetRolesAsync(user);

                // Redirección según el rol del usuario autenticado[cite: 1]
                if (roles.Contains("Administrador"))
                {
                    return RedirectToAction("Index", "Admin");
                }
                else if (roles.Contains("Cajero"))
                {
                    return RedirectToAction("Index", "Cashier");
                }
                else if (roles.Contains("Cliente"))
                {
                    return RedirectToAction("Index", "Client");
                }

                return RedirectToAction("Index", "Home");
            }

            // Si la contraseña es incorrecta o no existe, mostramos el mensaje exigido[cite: 1]
            ViewBag.Error = "Los datos de acceso son inválidos.";
            return View();
        }

        // Pantalla a la que el sistema te patea si intentas entrar a una URL no permitida[cite: 1]
        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        // Para poder cerrar sesión y probar con otro usuario[cite: 1]
        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Login", "Account");
        }
    }
}