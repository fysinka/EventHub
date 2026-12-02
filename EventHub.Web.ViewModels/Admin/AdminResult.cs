
namespace EventHub.Web.ViewModels.Admin
{
    public enum AdminResult
    {
        Success = 0,
        EventNotFound = 1,
        EventAlreadyApproved = 2,
        EventAlreadyCancelled = 3,
        EventAlreadyStarted = 4,
        UserNotFound = 5,
        AlreadyOrganizer = 6,
        NotOrganizer = 7,
        CannotModifyAdministrator = 8,
        RoleOperationFailed = 9,
        ReviewNotFound = 10,
        CategoryNotFound = 11,
        VenueNotFound = 12,
        AlreadyExists = 13,
        InvalidData = 14,
        EntityInUse = 15,
        ConcurrencyConflict = 16,
        Unauthorized = 17,
        OrganizerHasUpcomingEvents = 18,
        CannotModifyOwnAccount = 19,
        InvalidRole = 20
    }
}
