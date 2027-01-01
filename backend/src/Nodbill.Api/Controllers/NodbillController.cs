using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Nodbill.Api.Controllers;

/// <summary>
/// Base of every controller. Controllers only translate: read the request, call one service, shape the answer. Rules live in Application.
/// Sign-in is required unless an action says AllowAnonymous.
/// </summary>
[ApiController]
[Authorize]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
public abstract class NodbillController : ControllerBase;
