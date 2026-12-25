namespace VinLookup.MVC.Models;

public class HomeViewModel
{
    public string? Vin { get; set; }
    public List<VinSearch> RecentSearches { get; set; } = [];
    public string? RecentSearchesError { get; set; }
}

public class CompareViewModel
{
    /// <summary>Always three entries, one per input.</summary>
    public string?[] Vins { get; set; } = new string?[3];
    public CompareResult? Result { get; set; }
    public string? Error { get; set; }
}

public class HistoryViewModel
{
    public List<VinSearch> Searches { get; set; } = [];
    public string? Error { get; set; }
}

public class PhotosViewModel
{
    public List<CarPhoto> Photos { get; set; } = [];

    /// <summary>For example "2003 HONDA Accord".</summary>
    public string Alt { get; set; } = string.Empty;
}
