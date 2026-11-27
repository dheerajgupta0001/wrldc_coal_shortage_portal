using CoalShortagePortal.Application.Features.GenMUs.Interfaces;
using CoalShortagePortal.Core;
using CoalShortagePortal.Core.Entities;
using CoalShortagePortal.Data;
using CoalShortagePortal.WebApp.Extensions;
using CoalShortagePortal.WebApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CoalShortagePortal.WebApp.Controllers
{
    [Authorize(Roles = SecurityConstants.AdminRoleString)]
    public class UnitAuxiliaryConsumptionController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IReportingOracleService _reportingOracleService;
        private readonly UserManager<IdentityUser> _userManager;

        public UnitAuxiliaryConsumptionController(
            ApplicationDbContext context,
            IReportingOracleService reportingOracleService,
            UserManager<IdentityUser> userManager)
        {
            _context = context;
            _reportingOracleService = reportingOracleService;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index(UnitDataPageVM filter)
        {
            var pageModel = filter ?? new UnitDataPageVM();
            var stations = await _reportingOracleService.GetGeneratingStationsAsync();
            var stationNames = stations.ToDictionary(x => x.Id, x => x.Name);
            var records = await _context.UnitAuxiliaryConsumptions
                .AsNoTracking()
                .OrderBy(x => x.GeneratingStationId)
                .ThenBy(x => x.UnitNumber)
                .ThenByDescending(x => x.Created)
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
                items = items.Where(x => x.StationName.Contains(pageModel.SearchTerm, StringComparison.OrdinalIgnoreCase));
            }

            if (pageModel.UnitNumber.HasValue)
            {
                items = items.Where(x => x.UnitNumber == pageModel.UnitNumber.Value);
            }

            pageModel.Items = ApplySort(items, pageModel).ToList();
            return View(pageModel);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var model = new UnitAuxiliaryConsumptionCreateVM();
            await PopulateStationsAsync(model);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(UnitAuxiliaryConsumptionCreateVM model)
        {
            var stations = await _reportingOracleService.GetGeneratingStationsAsync();
            if (!model.GeneratingStationId.HasValue
                || !stations.Any(x => x.Id == model.GeneratingStationId.Value))
            {
                ModelState.AddModelError(nameof(model.GeneratingStationId), "Select a valid generating station.");
            }

            if (!ModelState.IsValid)
            {
                await PopulateStationsAsync(model, stations);
                return View(model);
            }

            var currentUser = await _userManager.GetUserAsync(User);
            var now = DateTime.UtcNow;
            _context.UnitAuxiliaryConsumptions.Add(new UnitAuxiliaryConsumption
            {
                GeneratingStationId = model.GeneratingStationId.Value,
                UnitNumber = model.UnitNumber,
                InstalledCapacityMw = model.InstalledCapacityMw,
                AuxiliaryConsumptionPercent = model.AuxiliaryConsumptionPercent,
                CreatedById = currentUser?.Id ?? "system",
                Created = now,
                LastModifiedById = currentUser?.Id ?? "system",
                LastModified = now
            });

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index)).WithSuccess("Unit auxiliary-consumption data saved.");
        }

        private async Task PopulateStationsAsync(
            UnitAuxiliaryConsumptionCreateVM model,
            IReadOnlyCollection<CoalShortagePortal.Application.Features.GenMUs.Models.GeneratingStationOptionModel> stations = null)
        {
            stations ??= await _reportingOracleService.GetGeneratingStationsAsync();
            model.GeneratingStations = stations
                .Select(x => new SelectListItem
                {
                    Value = x.Id.ToString(),
                    Text = x.Name,
                    Selected = x.Id == model.GeneratingStationId
                })
                .ToList();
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
