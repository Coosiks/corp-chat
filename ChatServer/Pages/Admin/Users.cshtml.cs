// Pages/Admin/Users.cshtml.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using ChatServer.Models;
using ChatServer.Services;
using System.Collections.Generic;
using System.Security.Claims;

namespace ChatServer.Pages.Admin;

[Authorize(Roles = "Admin")]
public class UsersModel : PageModel
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly AuditService _audit;

    public UsersModel(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        AuditService audit)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _audit = audit;
    }

    private string GetCurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "Unknown";

    public List<ApplicationUser> Users { get; set; } = new();
    public List<IdentityRole> Roles { get; set; } = new();

    [BindProperty] public string UserId { get; set; } = string.Empty;
    [BindProperty] public string SelectedRole { get; set; } = string.Empty;

    public async Task OnGetAsync()
    {
        Users = await _userManager.Users.ToListAsync();
        Roles = await _roleManager.Roles.ToListAsync();
    }

    public async Task<IActionResult> OnPostAssignRoleAsync()
    {
        var user = await _userManager.FindByIdAsync(UserId);
        if (user != null && !string.IsNullOrEmpty(SelectedRole))
        {
            var currentRoles = await _userManager.GetRolesAsync(user);
            await _userManager.RemoveFromRolesAsync(user, currentRoles);
            await _userManager.AddToRoleAsync(user, SelectedRole);
            await _audit.LogAsync(GetCurrentUserId(), "AssignRole",
                $"Назначил роль '{SelectedRole}' пользователю {user.UserName} (ID: {user.Id})");
        }
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync()
    {
        var user = await _userManager.FindByIdAsync(UserId);

        if (user != null)
        {
            if (User.Identity?.Name == user.UserName)
            {
                TempData["Error"] = "Нельзя удалить собственный профиль.";
                return RedirectToPage();
            }

            var targetName = user.UserName;
            var targetId = user.Id;
            var result = await _userManager.DeleteAsync(user);
            if (!result.Succeeded)
            {
                TempData["Error"] = "Ошибка при удалении пользователя.";
            }
            else
            {
                await _audit.LogAsync(GetCurrentUserId(), "DeleteUser",
                    $"Удалил пользователя: {targetName} (ID: {targetId})");
            }
        }
        return RedirectToPage();
    }
    public async Task<IActionResult> OnPostUpdateProfileAsync()
    {
        var user = await _userManager.FindByIdAsync(UserId);

        if (user != null)
        {
            if (!string.IsNullOrWhiteSpace(NewFullName))
            {
                user.FullName = NewFullName.Trim();
            }

            if (!string.IsNullOrWhiteSpace(NewPhone))
            {
                user.PhoneNumber = NewPhone.Trim();
                await _userManager.UpdateNormalizedUserNameAsync(user);
            }

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                TempData["Error"] = "Ошибка при сохранении изменений.";
            }
            else
            {
                await _audit.LogAsync(GetCurrentUserId(), "EditUserProfile",
                    $"Обновил профиль пользователя: {user.UserName} (ID: {user.Id})");
            }
        }
        return RedirectToPage();
    }

 
    [BindProperty] public string NewFullName { get; set; } = string.Empty;
    [BindProperty] public string NewPhone { get; set; } = string.Empty;
}