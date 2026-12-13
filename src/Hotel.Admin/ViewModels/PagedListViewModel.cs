// ============================================================================================
//  Fichier      : Hotel.Admin/ViewModels/PagedListViewModel.cs
//  Responsable  : Houssam
//  Rôle         : Classe de base MVVM de toutes les listes : recherche, filtres, tri et pagination.
//  À retenir    : Chaque liste hérite de cette classe et ne redéfinit que BuildQuery() (quelles lignes) et DefaultSort() (quel ordre).
// ============================================================================================
using System.Collections.ObjectModel;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Hotel.Core.Common;
using Hotel.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Admin.ViewModels;

public interface IPagedList
{
    void SortBy(string path, bool descending);
}

/// <summary>
/// Liste paginée générique : recherche (avec délai de frappe), filtres, tri côté serveur et pagination.
/// Chaque écran fournit sa requête via <see cref="BuildQuery"/>.
/// </summary>
public abstract partial class PagedListViewModel<T> : ObservableObject, IPagedList where T : class
{
    private readonly DispatcherTimer _debounce;
    private string? _sortPath;
    private bool _sortDescending;

    [ObservableProperty] private string? search;
    [ObservableProperty] private int page = 1;
    [ObservableProperty] private int pageSize = 15;
    [ObservableProperty] private int totalCount;
    [ObservableProperty] private int totalPages = 1;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private T? selected;

    public ObservableCollection<T> Items { get; } = new();
    public int[] PageSizes { get; } = { 10, 15, 25, 50, 100 };
    public string PageInfo => $"Page {Page} / {TotalPages} — {TotalCount} élément(s)";

    protected PagedListViewModel()
    {
        _debounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) };
        _debounce.Tick += async (_, _) => { _debounce.Stop(); Page = 1; await LoadAsync(); };
    }

    /// <summary>Requête filtrée (sans tri ni pagination).</summary>
    protected abstract IQueryable<T> BuildQuery(HotelDbContext db);

    /// <summary>Tri appliqué quand l'utilisateur n'a pas cliqué sur une colonne.</summary>
    protected virtual IQueryable<T> DefaultSort(IQueryable<T> q) => q;

    private IQueryable<T> Sorted(HotelDbContext db)
    {
        var q = BuildQuery(db).AsNoTracking();
        if (string.IsNullOrEmpty(_sortPath)) return DefaultSort(q);
        var sorted = q.OrderByPath(_sortPath, _sortDescending);
        return ReferenceEquals(sorted, q) ? DefaultSort(q) : sorted;
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            await using var db = AppServices.CreateDb();
            var result = await Sorted(db).ToPagedAsync(Page, PageSize);
            var selectedId = GetId(Selected);
            Items.Clear();
            foreach (var item in result.Items) Items.Add(item);
            TotalCount = result.TotalCount;
            TotalPages = result.TotalPages;
            if (Page != result.Page) Page = result.Page;
            Selected = Items.FirstOrDefault(i => GetId(i) == selectedId && selectedId != null);
            OnPropertyChanged(nameof(PageInfo));
            await OnLoadedAsync(db);
        }
        finally { IsBusy = false; }
    }

    protected virtual Task OnLoadedAsync(HotelDbContext db) => Task.CompletedTask;

    /// <summary>Toutes les lignes correspondant aux filtres actuels (pour l'export).</summary>
    public async Task<List<T>> GetAllFilteredAsync()
    {
        await using var db = AppServices.CreateDb();
        return await Sorted(db).ToListAsync();
    }

    private static object? GetId(T? item) => item?.GetType().GetProperty("Id")?.GetValue(item);

    public void SortBy(string path, bool descending)
    {
        _sortPath = path;
        _sortDescending = descending;
        _ = LoadAsync();
    }

    /// <summary>À appeler par les filtres : recharge la première page après un court délai.</summary>
    protected void FilterChanged()
    {
        _debounce.Stop();
        _debounce.Start();
    }

    partial void OnSearchChanged(string? value) => FilterChanged();
    partial void OnPageSizeChanged(int value) { Page = 1; _ = LoadAsync(); }

    [RelayCommand] private async Task FirstPage() { Page = 1; await LoadAsync(); }
    [RelayCommand] private async Task PreviousPage() { if (Page > 1) { Page--; await LoadAsync(); } }
    [RelayCommand] private async Task NextPage() { if (Page < TotalPages) { Page++; await LoadAsync(); } }
    [RelayCommand] private async Task LastPage() { Page = TotalPages; await LoadAsync(); }
}
