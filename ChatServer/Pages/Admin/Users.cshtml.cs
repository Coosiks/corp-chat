// Pages/Admin/Users.cshtml.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using ChatServer.Models;
using System.Collections.Generic;

namespace ChatServer.Pages.Admin;

[Authorize(Roles = "Admin")]
public class UsersModel : PageModel
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    public UsersModel(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager)
    {
        _userManager = userManager;
        _roleManager = roleManager;
    }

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

            var result = await _userManager.DeleteAsync(user);
            if (!result.Succeeded)
            {
                TempData["Error"] = "Ошибка при удалении пользователя.";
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
        }
        return RedirectToPage();
    }

 
    [BindProperty] public string NewFullName { get; set; } = string.Empty;
    [BindProperty] public string NewPhone { get; set; } = string.Empty;
}