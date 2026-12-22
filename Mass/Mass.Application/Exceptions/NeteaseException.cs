using System;
using Mass.Domain.Entities.Netease;

namespace Mass.Application.Exceptions;

public class NeteaseException(EntityResponse response) : Exception(response.Message)
{
    public EntityResponse Response { get; } = response;

    public bool NeedRetry
    {
        get
        {
            return Message switch
            {
                "参数长度不在范围内" or "包含敏感词" or "游戏角色已存在" or "昵称已存在" => true,
                _ => false,
            };
        }
    }
}
