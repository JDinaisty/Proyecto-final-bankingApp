using ArtemisBankLogic.Interfaces.Services.Admin;
using ArtemisBankLogic.ViewModels.UserVM;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ArtemisBankWebApp.Controllers.Admin
{
    [Authorize(Roles = "Administrador")]
    public class UserController : Controller
    {
        private readonly IUserService _userService;

        public UserController(IUserService userService)
        {
            _userService = userService;
        }

        public async Task<IActionResult> Index(string role = "Todos", int page = 1)
        {
            var response = await _userService.GetAllUsersAsync(role);

            if (response.HasError)
            {
                TempData["ErrorMessage"] = response.Error;
                return View(new List<UserViewModel>());
            }

            ViewBag.CurrentRoleFilter = role;
            return View(response.Data);
        }

        public IActionResult Create()
        {
            return View(new UserSaveViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(UserSaveViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            // Generar el Origin a partir de la petición actual de la WebApp
            // Esto es útil para que el backend construya enlaces en los correos (Ej. Activación de cuenta)
            var origin = $"{Request.Scheme}://{Request.Host.Value}";

            var response = await _userService.CreateUserAsync(model, origin);

            if (response.HasError)
            {
                ModelState.AddModelError(string.Empty, response.Error ?? "Error al crear usuario.");
                return View(model);
            }

            TempData["SuccessMessage"] = "Usuario creado exitosamente.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(string id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == id)
            {
                TempData["ErrorMessage"] = "No puede editar su propia cuenta desde este módulo.";
                return RedirectToAction(nameof(Index));
            }

            var response = await _userService.GetUserByIdAsync(id);

            if (response.HasError || response.Data == null)
            {
                TempData["ErrorMessage"] = response.Error ?? "Usuario no encontrado.";
                return RedirectToAction(nameof(Index));
            }

            return View(response.Data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, UserSaveViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            model.Id = Guid.Parse(id);
            var response = await _userService.UpdateUserAsync(id, model);

            if (response.HasError)
            {
                ModelState.AddModelError(string.Empty, response.Error ?? "Error al actualizar usuario.");
                return View(model);
            }

            TempData["SuccessMessage"] = "Usuario actualizado exitosamente.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(string id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == id)
            {
                TempData["ErrorMessage"] = "No puede modificar el estado de su propia cuenta.";
                return RedirectToAction(nameof(Index));
            }

            var response = await _userService.ToggleUserStatusAsync(id);
            if (response.HasError)
            {
                TempData["ErrorMessage"] = response.Error;
            }
            else
            {
                TempData["SuccessMessage"] = "Estado modificado exitosamente.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}