using ArtemisBankLogic.ViewModels.UserVM;
using Core.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Presentation.WebApp.Controllers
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
            var users = await _userService.GetAllUsersAsync(role);
            ViewBag.CurrentRoleFilter = role;
            // La paginación de 20 registros por página se manejaría desde la UI con X.PagedList o similar
            return View(users);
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

            try
            {
                await _userService.CreateUserAsync(model);
                TempData["SuccessMessage"] = "Usuario creado y enlace de activación enviado correctamente.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(model);
            }
        }

        public async Task<IActionResult> Edit(string id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == id)
            {
                TempData["ErrorMessage"] = "No puede editar su propia cuenta desde este módulo.";
                return RedirectToAction(nameof(Index));
            }

            var user = await _userService.GetUserByIdAsync(id);
            if (user == null) return NotFound();

            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, UserSaveViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            try
            {
                await _userService.UpdateUserAsync(id, model);
                TempData["SuccessMessage"] = "Usuario actualizado correctamente.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(model);
            }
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

            try
            {
                await _userService.ToggleUserStatusAsync(id);
                TempData["SuccessMessage"] = "Estado del usuario actualizado correctamente.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction(nameof(Index));
        }
    }
}