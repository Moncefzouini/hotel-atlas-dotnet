// ============================================================================================
//  Fichier      : Hotel.Core/Common/Paging.cs
//  Responsable  : Moncef Zouini
//  Rôle         : Pagination et tri des listes, faits directement en SQL.
//  À retenir    : ToPagedAsync(page, taille) = Count + Skip + Take ; OrderByPath("Client.LastName") trie par une colonne choisie à l'écran.
// ============================================================================================
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Core.Common;

public class PagedResult<T>
{
    public IReadOnlyList<T> Items { get; init; } = Array.Empty<T>();
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalCount { get; init; }
    public int TotalPages => PageSize <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;
}

public static class QueryableExtensions
{
    /// <summary>Pagination côté base de données.</summary>
    public static async Task<PagedResult<T>> ToPagedAsync<T>(this IQueryable<T> query, int page, int pageSize,
        CancellationToken ct = default)
    {
        if (pageSize <= 0) pageSize = 10;
        var total = await query.CountAsync(ct);
        var pages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Clamp(page, 1, pages);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new PagedResult<T> { Items = items, Page = page, PageSize = pageSize, TotalCount = total };
    }

    /// <summary>
    /// Tri dynamique à partir d'un chemin de propriété ("LastName", "Client.LastName", "RoomType.Name"...).
    /// Si la propriété n'existe pas, la requête est renvoyée telle quelle.
    /// </summary>
    public static IQueryable<T> OrderByPath<T>(this IQueryable<T> query, string? path, bool descending)
    {
        if (string.IsNullOrWhiteSpace(path)) return query;
        // On construit par programme l'équivalent de : query.OrderBy(x => x.Client.LastName)
        // (le nom de la colonne n'est connu qu'au clic de l'utilisateur sur l'en-tête de la grille).
        var param = Expression.Parameter(typeof(T), "x");
        Expression body = param;
        foreach (var member in path.Split('.'))
        {
            var prop = body.Type.GetProperty(member);
            if (prop == null) return query;
            if (prop.GetCustomAttributes(typeof(System.ComponentModel.DataAnnotations.Schema.NotMappedAttribute), true).Any())
                return query; // propriété calculée : non traduisible en SQL
            body = Expression.Property(body, prop);
        }
        var lambda = Expression.Lambda(body, param);
        var method = descending ? "OrderByDescending" : "OrderBy";
        var call = Expression.Call(typeof(Queryable), method, new[] { typeof(T), body.Type }, query.Expression,
            Expression.Quote(lambda));
        return query.Provider.CreateQuery<T>(call);
    }
}
