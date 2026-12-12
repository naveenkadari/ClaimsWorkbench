using ClaimsWorkbench.Api.Contracts;
using ClaimsWorkbench.Core.Domain;
using ClaimsWorkbench.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClaimsWorkbench.Api.Controllers;

[ApiController]
[Route("api/claims")]
public class ClaimsController : ControllerBase
{
    private readonly ClaimService _service;

    public ClaimsController(ClaimService service) => _service = service;

    /// <summary>The adjuster's caseload. Open claims first, biggest exposure first.</summary>
    [HttpGet]
    public ActionResult<IEnumerable<ClaimSummaryDto>> List(
        [FromQuery] ClaimStatus? status, [FromQuery] string? adjuster) =>
        Ok(_service.List(status, adjuster).Select(Mapper.ToSummary));

    [HttpGet("{claimNumber}")]
    public ActionResult<ClaimDetailDto> Get(string claimNumber) =>
        Ok(Mapper.ToDetail(_service.Get(claimNumber)));

    [HttpPost]
    public ActionResult<ClaimDetailDto> Create(CreateClaimRequest request)
    {
        var claim = _service.Create(
            request.PolicyNumber, request.ClaimantName, request.ClaimantPhone ?? "",
            request.Type, request.Description, request.EstimatedAmount, request.Adjuster ?? "");

        return CreatedAtAction(nameof(Get), new { claimNumber = claim.ClaimNumber }, Mapper.ToDetail(claim));
    }

    [HttpPost("{claimNumber}/status")]
    public ActionResult<ClaimDetailDto> ChangeStatus(string claimNumber, ChangeStatusRequest request) =>
        Ok(Mapper.ToDetail(_service.ChangeStatus(claimNumber, request.NewStatus)));

    [HttpPost("{claimNumber}/documents")]
    public ActionResult<ClaimDetailDto> AddDocument(string claimNumber, AddDocumentRequest request) =>
        Ok(Mapper.ToDetail(_service.AddDocument(claimNumber, request.FileName, request.Description ?? "")));

    [HttpPost("{claimNumber}/payments")]
    public ActionResult<ClaimDetailDto> RecordPayment(string claimNumber, RecordPaymentRequest request) =>
        Ok(Mapper.ToDetail(_service.RecordPayment(claimNumber, request.Amount)));

    /// <summary>
    /// Returns 200 even if the repairer could not be reached: the claim was updated correctly
    /// and the message is stored with Delivery = Failed. The UI shows that state.
    /// </summary>
    [HttpPost("{claimNumber}/messages")]
    public async Task<ActionResult<RepairerMessage>> SendMessage(
        string claimNumber, SendMessageRequest request, CancellationToken ct) =>
        Ok(await _service.SendRepairerMessageAsync(claimNumber, request.Repairer, request.Text, ct));
}