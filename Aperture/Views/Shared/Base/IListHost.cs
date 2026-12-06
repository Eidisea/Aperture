
namespace Aperture_CRM.Views.Shared.Base
{
    /// <summary>Implemented by ViewBase: the search box, pager and filter chips report to it.</summary>
    public interface IListHost
    {
        /// <summary>The current search text; grids highlight it in their rows.</summary>
        string Query { get; }
        void OnSearch(string query);
        void OnPage(int page);
        void OnPageSize(int size);
        void OnRemoveFilter(string key);
        void OnClearFilters();
    }
}
