using CinemaTicketBooking.Application.Common.Pagination;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace CinemaTicketBooking.Infrastructure.Persistence.Extensions;

public static class QueryableExtensions
{
    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
        this IQueryable<T> query,
        int pageNumber,
        int pageSize,
        CancellationToken ct = default)
    {
        if (query is null) throw new ArgumentNullException(nameof(query));
        if (pageNumber <= 0) throw new ArgumentOutOfRangeException(nameof(pageNumber));
        if (pageSize <= 0) throw new ArgumentOutOfRangeException(nameof(pageSize));

        var totalItems = await query.CountAsync(ct);

        if (totalItems == 0)
        {
            return PagedResult<T>.Create(
                items: [],
                pageNumber: pageNumber,
                pageSize: pageSize,
                totalItems: 0);
        }

        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return PagedResult<T>.Create(
            items: items,
            pageNumber: pageNumber,
            pageSize: pageSize,
            totalItems: totalItems);
    }

    public static async Task<PagedResult<TResult>> ToPagedResultAsync<TSource, TResult>(
        this IQueryable<TSource> query,
        Expression<Func<TSource, TResult>> selector,
        int pageNumber,
        int pageSize,
        CancellationToken ct = default)
    {
        if (query is null) throw new ArgumentNullException(nameof(query));
        if (selector is null) throw new ArgumentNullException(nameof(selector));
        if (pageNumber <= 0) throw new ArgumentOutOfRangeException(nameof(pageNumber));
        if (pageSize <= 0) throw new ArgumentOutOfRangeException(nameof(pageSize));

        var totalItems = await query.CountAsync(ct);

        if (totalItems == 0)
        {
            return PagedResult<TResult>.Create(
                items: [],
                pageNumber: pageNumber,
                pageSize: pageSize,
                totalItems: 0);
        }

        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(selector)
            .ToListAsync(ct);

        return PagedResult<TResult>.Create(
            items: items,
            pageNumber: pageNumber,
            pageSize: pageSize,
            totalItems: totalItems);
    }

    public static IQueryable<T> ApplySorting<T>(
            this IQueryable<T> query,
            string? sortBy,
            bool ascending = true)
    {
        if (string.IsNullOrWhiteSpace(sortBy))
            return query;

        var parameter = Expression.Parameter(typeof(T), "x");

        Expression property = parameter;

        foreach (var member in sortBy.Split('.'))
        {
            property = Expression.PropertyOrField(property, member);
        }

        var lambda = Expression.Lambda(property, parameter);

        var methodName = ascending
            ? nameof(Queryable.OrderBy)
            : nameof(Queryable.OrderByDescending);

        var resultExpression = Expression.Call(
            typeof(Queryable),
            methodName,
            new[] { typeof(T), property.Type },
            query.Expression,
            Expression.Quote(lambda));

        return query.Provider.CreateQuery<T>(resultExpression);
    }
}