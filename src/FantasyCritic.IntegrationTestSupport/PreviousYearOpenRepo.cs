using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Threading.Tasks;
using FantasyCritic.Lib.Domain;
using FantasyCritic.Lib.Interfaces;

namespace FantasyCritic.IntegrationTests;

/// <summary>
/// The repo as it is, except that the year before the first year open for creation is open for creation too, so a test
/// can make a league there and start its next year. Nothing is written to the database to do it.
/// </summary>
public class PreviousYearOpenRepo : DispatchProxy
{
    private IFantasyCriticRepo _inner = null!;

    public static IFantasyCriticRepo Wrap(IFantasyCriticRepo inner)
    {
        var proxy = Create<IFantasyCriticRepo, PreviousYearOpenRepo>();
        ((PreviousYearOpenRepo)(object)proxy)._inner = inner;
        return proxy;
    }

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        ArgumentNullException.ThrowIfNull(targetMethod);
        return targetMethod.Name switch
        {
            nameof(IFantasyCriticRepo.GetSupportedYears) => GetSupportedYears(),
            nameof(IFantasyCriticRepo.GetSupportedYear) => GetSupportedYear((int)args![0]!),
            _ => InvokeInner(targetMethod, args)
        };
    }

    private object? InvokeInner(MethodInfo targetMethod, object?[]? args)
    {
        try
        {
            return targetMethod.Invoke(_inner, args);
        }
        catch (TargetInvocationException ex) when (ex.InnerException is not null)
        {
            ExceptionDispatchInfo.Throw(ex.InnerException);
            throw;
        }
    }

    private async Task<IReadOnlyList<SupportedYear>> GetSupportedYears()
    {
        var supportedYears = await _inner.GetSupportedYears();
        var previousYear = supportedYears.Where(x => x.OpenForCreation).Min(x => x.Year) - 1;
        return supportedYears.Select(x => x.Year == previousYear ? OpenForCreation(x) : x).ToList();
    }

    private async Task<SupportedYear> GetSupportedYear(int year)
    {
        var supportedYears = await GetSupportedYears();
        return supportedYears.Single(x => x.Year == year);
    }

    private static SupportedYear OpenForCreation(SupportedYear year) =>
        new(year.Year, true, year.OpenForPlay, year.OpenForBetaUsers, year.StartDate, year.Finished);
}
