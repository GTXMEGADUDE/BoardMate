namespace BoardMate.ViewModels
{
    // Page links under a list. The current search and filters are kept in RouteValues.
    public class PaginationViewModel
    {
        public int CurrentPage { get; set; }
        public int TotalPages { get; set; }
        public Dictionary<string, string> RouteValues { get; set; } = new();
    }
}
