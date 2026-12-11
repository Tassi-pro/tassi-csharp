using System.Collections.Generic;
using System.Linq;

namespace Tassi.Exceptions;

/// <summary>Parameters rejected before the call. <see cref="Problems"/> lists all of them, in plain words.</summary>
public class InvalidParametersException : TassiException
{
    /// <summary>Creates the exception from every problem found.</summary>
    /// <param name="problems">The problems, one sentence each.</param>
    public InvalidParametersException(IEnumerable<string> problems)
        : this(problems.ToList())
    {
    }

    /// <summary>Creates the exception from a single problem.</summary>
    /// <param name="problem">The problem, as one sentence.</param>
    public InvalidParametersException(string problem)
        : this(new List<string> { problem })
    {
    }

    private InvalidParametersException(List<string> problems)
        : base(string.Join(" ", problems))
    {
        Problems = problems;
    }

    /// <summary>Every problem found, one sentence each.</summary>
    public IReadOnlyList<string> Problems { get; }
}
