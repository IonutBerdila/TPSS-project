using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using MedicalRecords.Application.Pharmacy;
using MedicalRecords.Domain.Entities;
using MedicalRecords.Application.ShareToken;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using MedicalRecords.Infrastructure.Pharmacy;
using MedicalRecords.Infrastructure.ShareToken;

namespace MedicalRecords.Api.Controllers;

[ApiController]
[Route("api/pharmacy")]
[Authorize(Roles = "Pharmacy")]
public class PharmacyController : ControllerBase
{
    private readonly PharmacyFacade _pharmacy;

    public PharmacyController(PharmacyFacade pharmacy)
    {
        _pharmacy = pharmacy;
    }

    private Guid? GetCurrentUserId()
    {
        var sub = User.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(sub, out var id) ? id : null;
    }

    /// <summary>Verifică tokenul de partajare și returnează prescripțiile permise (one-time use).</summary>
    [HttpPost("verify")]
    [EnableRateLimiting("PharmacyVerifyPolicy")]
    [ProducesResponseType(typeof(IReadOnlyList<PharmacyPrescriptionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> VerifyShareToken([FromBody] VerifyShareTokenRequest request)
    {
        var pharmacyUserId = GetCurrentUserId();
        if (pharmacyUserId == null) return Unauthorized();

        try
        {
            var result = await _pharmacy.VerifyAsync(pharmacyUserId.Value, request?.Token);
            return Ok(result);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (ShareTokenInvalidException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Verifică tokenul de partajare și creează o sesiune temporară de verificare, returnând verificationId + prescripțiile permise.
    /// </summary>
    [HttpPost("verify-v2")]
    [EnableRateLimiting("PharmacyVerifyPolicy")]
    [ProducesResponseType(typeof(PharmacyVerifyResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> VerifyShareTokenV2([FromBody] VerifyShareTokenRequest request)
    {
        var pharmacyUserId = GetCurrentUserId();
        if (pharmacyUserId == null) return Unauthorized();

        try
        {
            var result = await _pharmacy.OpenSessionAsync(pharmacyUserId.Value, request?.Token);
            return Ok(result);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (ShareTokenInvalidException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    public class DispenseRequest
    {
        public Guid VerificationId { get; set; }
        public List<Guid> PrescriptionItemIds { get; set; } = new();
    }

    /// <summary>Marchează itemurile selectate ca eliberate. Returnează lista actualizată de prescripții.</summary>
    [HttpPost("dispense")]
    [ProducesResponseType(typeof(IReadOnlyList<PharmacyPrescriptionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Dispense([FromBody] DispenseRequest request)
    {
        var pharmacyUserId = GetCurrentUserId();
        if (pharmacyUserId == null) return Unauthorized();

        try
        {
            var result = await _pharmacy.DispenseAsync(pharmacyUserId.Value, request?.VerificationId ?? Guid.Empty, request?.PrescriptionItemIds);
            return Ok(result);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (PharmacySessionInvalidException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex) when (ex is PrescriptionItemAlreadyDispensedException or PrescriptionLifecycleException)
        {
            return StatusCode(StatusCodes.Status409Conflict, new { message = ex.Message });
        }
    }
}
