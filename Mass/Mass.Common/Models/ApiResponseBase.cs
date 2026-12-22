using System.Threading.Tasks;
using Mass.Common.Helpers;

namespace Mass.Common.Models;

public abstract class ApiResponseBase<TSelf> where TSelf : ApiResponseBase<TSelf>
{
    public int Code { get; set; }

    public string Msg { get; set; } = string.Empty;

    public TSelf Success(string msg = "正常返回")
    {
        Code = 200;
        Msg = msg;
        return (TSelf)this;
    }

    public TSelf Error(string msg = "发生错误", int code = 100)
    {
        Code = code;
        Msg = msg;
        return (TSelf)this;
    }

    public async Task<TSelf> Then(Task task)
    {
        await task;
        return (TSelf)this;
    }

    public override string ToString()
        => JsonHelper.SerializeSnakeCase(this);
}
