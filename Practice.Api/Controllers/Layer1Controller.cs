using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Practice.Api.Services;

namespace Practice.Api.Controllers;

[ApiController]
[Route("api/layer1")]
public sealed class Layer1Controller(IsolationDemoService isolationDemoService) : ControllerBase
{
    [HttpGet("isolation")]
    [AllowAnonymous]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public Task<IsolationDemoResult> GetIsolation(CancellationToken cancellationToken) =>
        isolationDemoService.RunAsync(cancellationToken);
}
