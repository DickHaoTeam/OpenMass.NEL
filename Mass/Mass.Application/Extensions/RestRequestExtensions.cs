using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using RestSharp;

namespace Mass.Application.Extensions;

public static class RestRequestExtensions
{
    public static RestRequest AddBodyParameter(this RestRequest request, string? name, object value)
 => request.AddParameter(name, value, ParameterType.GetOrPost);

    public static string BuildFullUrl(this RestRequest request)
    {
        var resource = request.Resource;
        StringBuilder stringBuilder = new();
        if (!string.IsNullOrEmpty(resource))
        {
            stringBuilder.Append(resource);
        }
        var list = request.Parameters.Where((Parameter p) => p.Type == ParameterType.GetOrPost).ToList();
        if (list.Count != 0)
        {
            stringBuilder.Append('?');
            IEnumerable<string> values = list.Select((Parameter p) => Uri.EscapeDataString(p.Name ?? "") + "=" + Uri.EscapeDataString(p.Value?.ToString() ?? ""));
            stringBuilder.Append(string.Join("&", values));
        }
        return stringBuilder.ToString();
    }
}
