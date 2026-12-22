using System.Text.Json.Serialization;
using Mass.Common.Helpers;
using Mass.Domain.Entities.Mass;
using Mass.Domain.ValueObjects;

namespace Mass.Application.Models;

public class MassResponse
{
    [JsonPropertyName("code")] public EnumMassStatus ResultCode { get; set; }

    [JsonPropertyName("msg")] public string ResultMessage { get; set; } = string.Empty;

    [JsonPropertyName("user")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public EntityMassUser? ResultUser { get; set; }

    [JsonPropertyName("content")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public EntityMassContent[]? ResultContent { get; set; }

    public virtual MassResponse Success(string message = "正常返回")
    {
        ResultCode = EnumMassStatus.Success;
        ResultMessage = message;
        return this;
    }

    public virtual MassResponse Fatal(string message = "内部错误")
    {
        ResultCode = EnumMassStatus.Fatal;
        ResultMessage = message;
        return this;
    }

    public virtual MassResponse Failed(string message = "发生错误")
    {
        ResultCode = EnumMassStatus.Failed;
        ResultMessage = message;
        return this;
    }

    public virtual MassResponse Invalid(string message = "参数错误")
    {
        ResultCode = EnumMassStatus.Invalid;
        ResultMessage = message;
        return this;
    }

    public virtual MassResponse VersionExpired(string message = "需要更新")
    {
        ResultCode = EnumMassStatus.VersionExpired;
        ResultMessage = message;
        return this;
    }

    public virtual MassResponse User(EntityMassUser user)
    {
        ResultUser = user;
        return this;
    }

    public override string ToString()
        => JsonHelper.SerializeSnakeCase(this);

    public static MassResponse<T> Create<T>()
        => new();

    public static MassResponse Create()
        => new();
}

public class MassResponse<T> : MassResponse
{
    [JsonPropertyName("data")] public T? ResultData { get; set; }

    public override MassResponse<T> Success(string message = "正常返回")
    {
        ResultCode = EnumMassStatus.Success;
        ResultMessage = message;
        return this;
    }

    public override MassResponse<T> Fatal(string message = "内部错误")
    {
        ResultCode = EnumMassStatus.Fatal;
        ResultMessage = message;
        return this;
    }

    public override MassResponse<T> Invalid(string message = "参数错误")
    {
        ResultCode = EnumMassStatus.Invalid;
        ResultMessage = message;
        return this;
    }

    public override MassResponse<T> Failed(string message = "发生错误")
    {
        ResultCode = EnumMassStatus.Failed;
        ResultMessage = message;
        return this;
    }

    public override MassResponse<T> User(EntityMassUser user)
    {
        ResultUser = user;
        return this;
    }

    public MassResponse<T> SetData(T data)
    {
        ResultData = data;
        return this;
    }

    public override MassResponse<T> VersionExpired(string message = "需要更新")
    {
        ResultCode = EnumMassStatus.VersionExpired;
        ResultMessage = message;
        return this;
    }
}
