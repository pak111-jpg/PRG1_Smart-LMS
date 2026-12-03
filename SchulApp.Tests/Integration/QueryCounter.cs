using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace SchulApp.Tests.Integration;

/// <summary>
/// Counts the SQL queries that EF Core sends to the database. This makes the N+1
/// problem measurable in a test: a list with related data must come from one query.
/// </summary>
public class QueryCounter : DbCommandInterceptor
{
    public int Count { get; private set; }

    public void Reset()
    {
        Count = 0;
    }

    public override InterceptionResult<DbDataReader> ReaderExecuting(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
    {
        Count++;
        return base.ReaderExecuting(command, eventData, result);
    }
}
