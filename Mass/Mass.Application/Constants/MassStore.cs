using System.Collections.Generic;

namespace Mass.Application.Constants;

public static class MassStore
{
    public static readonly Dictionary<string, string> MassServers = new()
    {
        { "http://he8uurrp.svipdun.com", "http://www.pconline.com.cn" },
        { "http://bdk5gnhr.svipcdn.cn", "http://yz.chsi.com.cn" },
        { "http://p6htgxfn.cnmnmsl.top", "http://yz.chsi.com.cn" },
        { "http://quag32wn.svipcdn.cn", "http://www.cnblogs.com" },
        { "http://gz78vb5f.cnmnmsl.top", "http://www.cnblogs.com" },
        { "", "https://api.mass.plus" }
    };

    public const string SignatureName = "X-Mass-Signature";

    public const string VersionName = "X-Mass-Version";

    public const string TimestampName = "X-Mass-Timestamp";

    public const string KeyName = "X-Mass-Key";

    public const string IvName = "X-Mass-Iv";

    public static string MassServer { get; set; } = string.Empty;

    public static string MassHost { get; set; } = string.Empty;
}
