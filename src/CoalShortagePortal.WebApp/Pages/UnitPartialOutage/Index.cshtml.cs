using CoalShortagePortal.Application.Features.GenMUs.Helpers;
using CoalShortagePortal.Application.Features.GenMUs.Interfaces;
using CoalShortagePortal.Application.Features.GenMUs.Models;
using CoalShortagePortal.Core.Entities;
using CoalShortagePortal.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CoalShortagePortal.WebApp.Pages.UnitPartialOutage
{
    public class IndexModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly ICurrentUserService _currentUserService;
        private readonly IReportingOracleService _reportingOracleService;

        [BindProperty(SupportsGet = true)]
        public DateTime ReportingDate { get; set; }

        [BindProperty]
        public IList<OutageRowInput> Rows { get; set; } = new List<OutageRowInput>();

        public bool IsIndividualStation { get; private set; }
        public string Message { get; private set; }

        public IndexModel(
            ApplicationDbContext context,
            ICurrentUserService currentUserService,
            IReportingOracleService reportingOracleService)
        {
            _context = context;
            _currentUserService = currentUserService;
            _reportingOracleService = reportingOracleService;
        }

        public async Task OnGetAsync()
        {
            if (ReportingDate == default)
            {
                ReportingDate = DateTime.Today.AddDays(-1);
            }

            await LoadRowsAsync();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            ReportingDate = ReportingDate.Date;
            if (ReportingDate == default)
            {
                ReportingDate = DateTime.Today.AddDays(-1);
            }

            var allowedRows = await GetAllowedRowsAsync();
            var allowedKeys = allowedRows.Select(x => (x.GeneratingStationId, x.UnitNumber)).ToHashSet();
            var submittedKeys = new HashSet<(int, int)>();

            foreach (var row in Rows ?? new List<OutageRowInput>())
            {
                if (!allowedKeys.Contains((row.GeneratingStationId, row.UnitNumber))
                    || !submittedKeys.Add((row.GeneratingStationId, row.UnitNumber)))
                {
                    ModelState.AddModelError(string.Empty, "One or more submitted units are not available for your account.");
                    break;
                }

                row.UnitStatus = row.UnitStatus?.ToUpperInvariant() == "OFFBAR" ? "OFFBAR" : "ONBAR";
                if (row.UnitStatus == "OFFBAR")
                {
                    row.PeakGenerationMw = 0;
                    row.DcAtPeakGenerationMw = 0;
                    row.PeakGenerationTime = null;
                }

                if (row.PeakGenerationMw < 0 || row.DcAtPeakGenerationMw < 0)
                {
                    ModelState.AddModelError(string.Empty, "MW values cannot be negative.");
                }
            }

            if (!ModelState.IsValid)
            {
                IsIndividualStation = allowedRows.Select(x => x.GeneratingStationId).Distinct().Count() == 1;
                return Page();
            }

            var date = DateTime.SpecifyKind(ReportingDate, DateTimeKind.Utc);
            var existing = await _context.UnitPartialOutageData
                .Where(x => x.ReportingDate == date)
                .ToDictionaryAsync(x => (x.GeneratingStationId, x.UnitNumber));
            var masterByKey = allowedRows.ToDictionary(x => (x.GeneratingStationId, x.UnitNumber));

            foreach (var row in Rows)
            {
                var master = masterByKey[(row.GeneratingStationId, row.UnitNumber)];
                var entity = existing.TryGetValue((row.GeneratingStationId, row.UnitNumber), out var saved)
                    ? saved
                    : new UnitPartialOutageData
                    {
                        ReportingDate = date,
                        GeneratingStationId = row.GeneratingStationId,
                        UnitNumber = row.UnitNumber
                    };

                entity.UnitStatus = row.UnitStatus;
                entity.PeakGenerationMw = row.PeakGenerationMw;
                entity.PeakGenerationTime = row.PeakGenerationTime;
                entity.DcAtPeakGenerationMw = row.DcAtPeakGenerationMw;
                entity.NormativeCapacityMw = master.NormativeCapacityMw;
                entity.PartialOutageMw = Math.Max(0, row.DcAtPeakGenerationMw - master.NormativeCapacityMw);
                entity.Reason = row.Reason?.Trim();
                entity.Remarks = row.Remarks?.Trim();

                if (saved == null)
                {
                    _context.UnitPartialOutageData.Add(entity);
                }
            }

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Unit-wise partial outage data saved for {ReportingDate:dd-MMM-yyyy}.";
            return RedirectToPage(new { ReportingDate = ReportingDate.ToString("yyyy-MM-dd") });
        }

        private async Task LoadRowsAsync(IReadOnlyCollection<UnitRow> allowedRows = null)
        {
            allowedRows ??= await GetAllowedRowsAsync();
            IsIndividualStation = allowedRows.Select(x => x.GeneratingStationId).Distinct().Count() == 1;
            var date = DateTime.SpecifyKind(ReportingDate.Date, DateTimeKind.Utc);
            var saved = await _context.UnitPartialOutageData.AsNoTracking()
                .Where(x => x.ReportingDate == date)
                .ToDictionaryAsync(x => (x.GeneratingStationId, x.UnitNumber));

            Rows = allowedRows.Select(x =>
            {
                saved.TryGetValue((x.GeneratingStationId, x.UnitNumber), out var value);
                return new OutageRowInput
                {
                    GeneratingStationId = x.GeneratingStationId,
                    StationName = x.StationName,
                    UnitNumber = x.UnitNumber,
                    NormativeCapacityMw = x.NormativeCapacityMw,
                    UnitStatus = value?.UnitStatus ?? "ONBAR",
                    PeakGenerationMw = value?.PeakGenerationMw ?? 0,
                    PeakGenerationTime = value?.PeakGenerationTime,
                    DcAtPeakGenerationMw = value?.DcAtPeakGenerationMw ?? 0,
                    Reason = value?.Reason,
                    Remarks = value?.Remarks
                };
            }).ToList();
        }

        private async Task<List<UnitRow>> GetAllowedRowsAsync()
        {
            var currentUser = await _currentUserService.GetCurrentUserInfoAsync(User);
            var stations = await _reportingOracleService.GetGeneratingStationsAsync();
            var stationNames = stations.ToDictionary(x => x.Id, x => x.Name);
            HashSet<int> allowedStationIds;

            if (currentUser.IsAdmin && !currentUser.IsSldc)
            {
                allowedStationIds = stationNames.Keys.ToHashSet();
            }
            else if (currentUser.IsSldc)
            {
                if (string.IsNullOrWhiteSpace(currentUser.State))
                {
                    Message = "No state is assigned to your SLDC account.";
                    return new List<UnitRow>();
                }

                var stateNames = (await _reportingOracleService.GetStateOwnedStationsAsync(currentUser.State))
                    .Select(x => StationNameHelper.NormalizeStationName(x.StationName))
                    .ToHashSet();
                allowedStationIds = stations
                    .Where(x => stateNames.Contains(StationNameHelper.NormalizeStationName(x.Name)))
                    .Select(x => x.Id)
                    .ToHashSet();
            }
            else if (currentUser.GeneratingStationId.HasValue)
            {
                allowedStationIds = new HashSet<int> { currentUser.GeneratingStationId.Value };
            }
            else
            {
                Message = "No generating station is assigned to your account.";
                return new List<UnitRow>();
            }

            var masters = await _context.UnitAuxiliaryConsumptions.AsNoTracking()
                .Where(x => allowedStationIds.Contains(x.GeneratingStationId))
                .OrderBy(x => x.GeneratingStationId)
                .ThenBy(x => x.UnitNumber)
                .ThenByDescending(x => x.Created)
                .ThenByDescending(x => x.Id)
                .ToListAsync();

            return masters
                .GroupBy(x => new { x.GeneratingStationId, x.UnitNumber })
                .Select(x => x.First())
                .Select(x => new UnitRow
                {
                    GeneratingStationId = x.GeneratingStationId,
                    StationName = stationNames.TryGetValue(x.GeneratingStationId, out var name) ? name : $"Station {x.GeneratingStationId}",
                    UnitNumber = x.UnitNumber,
                    NormativeCapacityMw = x.NormativeCapacityMw
                }).ToList();
        }

        public class OutageRowInput
        {
            public int GeneratingStationId { get; set; }
            public string StationName { get; set; }
            public int UnitNumber { get; set; }
            public decimal NormativeCapacityMw { get; set; }
            public string UnitStatus { get; set; }
            public decimal PeakGenerationMw { get; set; }
            public TimeSpan? PeakGenerationTime { get; set; }
            public decimal DcAtPeakGenerationMw { get; set; }
            public string Reason { get; set; }
            public string Remarks { get; set; }
        }

        private class UnitRow
        {
            public int GeneratingStationId { get; set; }
            public string StationName { get; set; }
            public int UnitNumber { get; set; }
            public decimal NormativeCapacityMw { get; set; }
        }
    }
}
