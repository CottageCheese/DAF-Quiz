using Microsoft.AspNetCore.Mvc;
using TrainingProject.Web.Admin.Services;
using TrainingProject.Web.Common.Controllers;
using TrainingProject.Web.Common.Services;

namespace TrainingProject.Web.Admin.Controllers;

/// <summary>Admin site login/logout — no self-registration (admins are seeded).</summary>
public class AccountController(IAdminApiClient apiClient, ITokenStorageService tokenStorage)
    : AccountControllerBase(apiClient, tokenStorage)
{
    protected override string DefaultController => "Admin";
    protected override string DefaultAction => "Index";
}
