using CoalShortagePortal.Application.Features.GenMUs.Interfaces;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CoalShortagePortal.WebApp.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UnitsApiController : ControllerBase
    {
        private readonly IReportingOracleService _reportingOracleService;

        public UnitsApiController(IReportingOracleService reportingOracleService)
        {
            _reportingOracleService = reportingOracleService;
        }

        /// <summary>
        /// Get all generating units for a given station from Oracle DB
        /// </summary>
        [HttpGet("by-station/{stationId}")]
        public async Task<ActionResult> GetUnitsByStation(int stationId)
        {
            try
            {
                if (stationId <= 0)
                {
                    return BadRequest(new { message = "Invalid station ID" });
                }

                var units = await _reportingOracleService.GetGeneratingUnitsByStationAsync(stationId);

                return Ok(units);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error fetching units", error = ex.Message });
            }
        }

        /// <summary>
        /// Get installed capacity for a specific unit
        /// </summary>
        [HttpGet("capacity/{stationId}/{unitNumber}")]
        public async Task<ActionResult> GetUnitCapacity(int stationId, int unitNumber)
        {
            try
            {
                if (stationId <= 0 || unitNumber <= 0)
                {
                    return BadRequest(new { message = "Invalid station ID or unit number" });
                }

                var unit = await _reportingOracleService.GetGeneratingUnitDetailsAsync(stationId, unitNumber);

                if (unit == null)
                {
                    return NotFound(new { message = "Unit not found" });
                }

                return Ok(new
                {
                    installedCapacityMw = unit.InstalledCapacity,
                    unitName = unit.UnitName
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error fetching capacity", error = ex.Message });
            }
        }
    }
}