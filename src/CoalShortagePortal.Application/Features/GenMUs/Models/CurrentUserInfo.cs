namespace CoalShortagePortal.Application.Features.GenMUs.Models
{
    public class CurrentUserInfo
    {
        public bool IsAdmin { get; set; }
        public bool IsSldc { get; set; }
        public int? GeneratingStationId { get; set; }
        public string State { get; set; }
    }
}
