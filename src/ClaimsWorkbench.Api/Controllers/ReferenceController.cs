using ClaimsWorkbench.Api.Contracts;
using ClaimsWorkbench.Core.Domain;
using ClaimsWorkbench.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClaimsWorkbench.Api.Controllers;

[ApiController]
[Route("api")]
public class ReferenceController : ControllerBase
{
    private readonly ClaimService _service;

    public ReferenceController(ClaimService service) => _service = service;

    /// <summary>Outstanding liability: how much money we still expect to pay.</summary>
    [HttpGet("exposure")]
    public ActionResult<ExposureDto> Exposure() => Ok(Mapper.ToDto(_service.GetExposure()));

    /// <summary>Policies, used to fill the "new claim" dropdown.</summary>
    [HttpGet("policies")]
    public ActionResult<IEnumerable<Policy>> Policies() => Ok(_service.ListPolicies());
}