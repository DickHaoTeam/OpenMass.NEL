using System.Collections.Generic;
using System.Linq;

namespace Mass.Common.Models;

public class ErrorResponse
{
    public ErrorResponse()
    {
    }

    public ErrorResponse(string error)
    {
        Type = "";
        Title = "One or more validation errors occurred.";
        Status = 400;
        Errors = new Dictionary<string, List<string>> { [""] = [error] };
        TraceId = "";
    }

    public string Type { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public int Status { get; set; }

    public Dictionary<string, List<string>> Errors { get; set; } = [];

    public string TraceId { get; set; } = string.Empty;

    public override string ToString() => Title + (Errors.Count > 0 ? "\n" : "") +
                                         string.Join('\n', Errors.Select(kvp => string.Join(' ', kvp.Value)));
}
