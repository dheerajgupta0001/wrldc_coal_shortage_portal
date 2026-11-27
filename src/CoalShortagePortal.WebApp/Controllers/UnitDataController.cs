using CoalShortagePortal.Application.Features.GenMUs.Interfaces;
using CoalShortagePortal.Application.Features.GenMUs.Helpers;
using CoalShortagePortal.Data;
using CoalShortagePortal.WebApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CoalShortagePortal.WebApp.Controllers
{
    [Authorize]
    public class UnitDataController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IReportingOracleService _reportingOracleService;
        private readonly ICurrentUserService _currentUserService;

        public UnitDataController(
            ApplicationDbContext context,
            IReportingOracleService reportingOracleService,
            ICurrentUserService currentUserService)
        {
            _context = context;
            _reportingOracleService = reportingOracleService;
            _currentUserService = currentUserService;
        }

        public async Task<IActionResult> Index(UnitDataPageVM filter)
        {
            var pageModel = filter ?? new UnitDataPageVM();
            var currentUser = await _currentUserService.GetCurrentUserInfoAsync(User);
            var canViewAll = currentUser.IsAdmin && !currentUser.IsSldc;
            pageModel.CanViewAll = canViewAll;

            if (!canViewAll && !currentUser.IsSldc)
            {
                pageModel.Message = "You are not authorized to view unit auxiliary-consumption data.";
                pageModel.Items = new List<UnitAuxiliaryConsumptionListItemVM>();
                return View(pageModel);
            }

            var stations = await _reportingOracleService.GetGeneratingStationsAsync();
            var stationNames = stations.ToDictionary(x => x.Id, x => x.Name);
            var allowedStationIds = new HashSet<int>();

            if (!canViewAll)
            {
                if (string.IsNullOrWhiteSpace(currentUser.State))
                {
                    pageModel.Message = "No state is assigned to your SLDC account.";
                    pageModel.Items = new List<UnitAuxiliaryConsumptionListItemVM>();
                    return View(pageModel);
                }

                var stateOwnedStations = await _reportingOracleService
                    .GetStateOwnedStationsAsync(currentUser.State);

                var stateStationNames = stateOwnedStations
                    .Select(x => StationNameHelper.NormalizeStationName(x.StationName))
                    .ToHashSet();

                allowedStationIds = stations
                    .Where(x => stateStationNames.Contains(
                        StationNameHelper.NormalizeStationName(x.Name)))
                    .Select(x => x.Id)
                    .ToHashSet();

                if (allowedStationIds.Count == 0)
                {
                    pageModel.Message = "No state-owned generating stations were found for your state.";
                    pageModel.Items = new List<UnitAuxiliaryConsumptionListItemVM>();
                    return View(pageModel);
                }
            }

            var records = await _context.UnitAuxiliaryConsumptions
                .AsNoTracking()
                .Where(x => canViewAll || allowedStationIds.Contains(x.GeneratingStationId))
                .OrderBy(x => x.GeneratingStationId)
                .ThenBy(x => x.UnitNumber)
                .ThenByDescending(x => x.Created)
                .ThenByDescending(x => x.Id)
                .ToListAsync();

            var latestIds = records
                .GroupBy(x => new { x.GeneratingStationId, x.UnitNumber })
                .Select(x => x.First().Id)
                .ToHashSet();

            var items = records.Select(x => new UnitAuxiliaryConsumptionListItemVM
            {
                GeneratingStationId = x.GeneratingStationId,
                StationName = stationNames.TryGetValue(x.GeneratingStationId, out var name)
                    ? name
                    : $"Station {x.GeneratingStationId}",
                UnitNumber = x.UnitNumber,
                InstalledCapacityMw = x.InstalledCapacityMw,
                AuxiliaryConsumptionPercent = x.AuxiliaryConsumptionPercent,
                NormativeCapacityMw = x.NormativeCapacityMw,
                UpdatedOn = x.Created,
                IsLatest = latestIds.Contains(x.Id)
            }).AsEnumerable();

            if (!string.IsNullOrWhiteSpace(pageModel.SearchTerm))
            {
                items = items.Where(x => x.StationName.Contains(pageModel.SearchTerm, System.StringComparison.OrdinalIgnoreCase));
            }

            if (pageModel.UnitNumber.HasValue)
            {
                items = items.Where(x => x.UnitNumber == pageModel.UnitNumber.Value);
            }

            pageModel.Items = ApplySort(items, pageModel).ToList();

            return View(pageModel);
        }

        private static IEnumerable<UnitAuxiliaryConsumptionListItemVM> ApplySort(
            IEnumerable<UnitAuxiliaryConsumptionListItemVM> items,
            UnitDataPageVM filter)
        {
            return filter.SortBy?.ToLowerInvariant() switch
            {
                "unit" => filter.Descending ? items.OrderByDescending(x => x.UnitNumber) : items.OrderBy(x => x.UnitNumber),
                "capacity" => filter.Descending ? items.OrderByDescending(x => x.InstalledCapacityMw) : items.OrderBy(x => x.InstalledCapacityMw),
                "auxiliary" => filter.Descending ? items.OrderByDescending(x => x.AuxiliaryConsumptionPercent) : items.OrderBy(x => x.AuxiliaryConsumptionPercent),
                "normative" => filter.Descending ? items.OrderByDescending(x => x.NormativeCapacityMw) : items.OrderBy(x => x.NormativeCapacityMw),
                "updated" => filter.Descending ? items.OrderByDescending(x => x.UpdatedOn) : items.OrderBy(x => x.UpdatedOn),
                _ => filter.Descending ? items.OrderByDescending(x => x.StationName) : items.OrderBy(x => x.StationName)
            };
        }
    }
}
