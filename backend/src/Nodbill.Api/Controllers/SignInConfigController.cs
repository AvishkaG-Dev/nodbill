using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nodbill.Contracts.Users;

namespace Nodbill.Api.Controllers;

[Route("api/v1/sign-in-config")]
[Tags("Sign-in")]
public sealed class SignInConfigController(SignInConfigResponse config) : NodbillController
{
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType<SignInConfigResponse>(StatusCodes.Status200OK)]
    [EndpointSummary("How the website signs people in")]
    public ActionResult<SignInConfigResponse> Get() => config;
}
