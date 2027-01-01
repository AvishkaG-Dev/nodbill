using Microsoft.AspNetCore.Mvc;
using Nodbill.Api.ErrorHandling;
using Nodbill.Application.Features.Requests;
using Nodbill.Contracts.Common;
using Nodbill.Contracts.Requests;
using Nodbill.Domain.Requests;

namespace Nodbill.Api.Controllers;

/// <summary>Extra work that customers ask for, with private files.</summary>
[Route("api/v1/orgs/{orgId:guid}/requests")]
[Tags("Requests")]
public sealed class RequestsController(IRequestService requests) : NodbillController
{
    [HttpGet]
    [EndpointSummary("Requests of the projects the person may open, newest first")]
    [ProducesResponseType<List<RequestResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<RequestResponse>>> List(Guid? projectId, CancellationToken ct)
    {
        var result = await requests.ListAsync(projectId, ct);
        return result.ToContract();
    }

    [HttpGet("{requestId:guid}")]
    [EndpointSummary("One request and its files")]
    [ProducesResponseType<RequestDetailsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RequestDetailsResponse>> Get(Guid requestId, CancellationToken ct)
    {
        var result = await requests.GetAsync(requestId, ct);
        return result.ToOk(r => r.ToContract());
    }

    [HttpPost]
    [EndpointSummary("Ask for extra work. Customers, and managers who write down what a customer asked")]
    [ProducesResponseType<CreatedResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CreatedResponse>> Submit(SubmitRequestRequest body, CancellationToken ct)
    {
        var result = await requests.SubmitAsync(body.ToCommand(), ct);
        return result.ToCreated(id => new CreatedResponse(id));
    }

    [HttpPost("{requestId:guid}/files")]
    [EndpointSummary("Add one file, up to 10 MB")]
    [RequestSizeLimit(FileRules.MaxBytes + 64 * 1024)] // The file, and a little for the form around it.
    [Consumes("multipart/form-data")]
    [ProducesResponseType<CreatedResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<CreatedResponse>> AddFile(Guid requestId, IFormFile file, CancellationToken ct)
    {
        await using var content = file.OpenReadStream();
        var result = await requests.AddFileAsync(new AddFileCommand(requestId, file.FileName, file.Length, content), ct);
        return result.ToCreated(id => new CreatedResponse(id));
    }

    [HttpGet("{requestId:guid}/files/{fileId:guid}")]
    [EndpointSummary("Download a file")]
    [ProducesResponseType<FileStreamResult>(StatusCodes.Status200OK, "application/octet-stream")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Download(Guid requestId, Guid fileId, CancellationToken ct)
    {
        var result = await requests.OpenFileAsync(requestId, fileId, ct);
        if (result.Error is { } error) return error.ToProblem();
        // Giving the name makes the browser save it. It never opens as a page of ours.
        return File(result.Value!.Content, result.Value.ContentType, result.Value.Name);
    }
}
