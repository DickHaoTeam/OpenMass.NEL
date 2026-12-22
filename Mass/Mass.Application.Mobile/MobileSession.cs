using System;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Mass.Application.Desktop;
using Mass.Application.Desktop.Extensions;
using Mass.Application.Desktop.Models;
using Mass.Application.Mobile.Exceptions;
using Mass.Common.Helpers;
using Mass.Domain.Desktop.Entities.NetGame;
using Mass.Domain.Desktop.Entities.RentalGame;
using Mass.Domain.Desktop.Entities.Skin;
using Mass.Domain.Entities.Netease;
using Mass.Domain.Mobile.Entities.Game;
using Mass.Domain.Mobile.Entities.NetGame;
using Mass.Domain.Mobile.Entities.RentalGame;
using RestSharp;

namespace Mass.Application.Mobile;

public class MobileSession : DesktopSession
{
    public MobileAuthentication Authentication;

    private Mass.Domain.Mobile.Entities.NetGame.EntityNetGameItem[]? _netGames;

    public required EntityPatchInfo PatchInfo { get; init; }

    public MobileSession(string userId, string token, bool startHeartbeat = true)
        : base(userId, token, startHeartbeat)
    {
        Authentication = new MobileAuthentication(this);
    }

    public override void Dispose()
    {
        _netGames = null;
        base.Dispose();
    }

    private async Task EntityRequestAsync(string url, object body, bool checkCode = true)
    {
        await EntityRequestAsync<object>(url, body, checkCode);
    }

    private async Task<T> EntityRequestAsync<T>(string url, object body, bool checkCode = true)
 => (await RequestAsync<Entity<T>>(url, body, checkCode)).Data!;

    private async Task<T[]> EntitiesRequestAsync<T>(string url, object body, bool checkCode = true)
 => (await RequestAsync<Entities<T>>(url, body, checkCode)).Data;

    private async Task<T> RequestAsync<T>(string url, object body, bool checkCode = true) where T : EntityResponse
 => await RequestAsync<T>(url, JsonHelper.Serialize(body), checkCode);

    private async Task<T> RequestAsync<T>(string url, string body, bool checkCode) where T : EntityResponse
    {
        RestRequest request = new RestRequest(url, Method.Post).AddJsonBody(body, forceSerialize: false).AddNeteaseHeaders(UserId, Token, body);
        RestResponse<T> restResponse = await NeteaseMobile.Instance.Client.ExecuteAsync<T>(request);
        if (!restResponse.IsSuccessful || restResponse.Data == null)
        {
            throw new HttpRequestException($"未能执行请求 {url}{((restResponse.Data == null) ? "，返回数据为null" : "")}{((restResponse.ResponseStatus != ResponseStatus.Completed) ? $"，请求状态码为 {restResponse.ResponseStatus}" : "")}{((!restResponse.IsSuccessStatusCode) ? $"，返回状态码为{restResponse.StatusCode}" : "")}", restResponse.ErrorException);
        }
        if (checkCode && restResponse.Data.Code != 0)
        {
            throw new MobileException(restResponse.Data);
        }
        return restResponse.Data;
    }

    public override Task InterLoginStartAsync()
 => Task.CompletedTask;

    public override Task InterStartAsync(string gameId)
 => Task.CompletedTask;

    public override Task<EntitySkinSetting[]> SetSkinAsync(string itemId)
    {
        throw new NotSupportedException("移动端账号暂不支持设置桌面端皮肤");
    }

    public new async Task<Mass.Domain.Mobile.Entities.NetGame.EntityNetGameItem[]> GetNetGamesAsync()
    {
        if (_netGames != null)
        {
            return _netGames;
        }
        _netGames = (await EntityRequestAsync<EntityNetGames>("/pe-game/query/get-list-v4", new Mass.Domain.Mobile.Entities.NetGame.EntityGetNetGamesDto())).Resources;
        _netGames = [.. _netGames.OrderBy((Mass.Domain.Mobile.Entities.NetGame.EntityNetGameItem x) => x.CreateTime)];
        return _netGames;
    }

    public async Task<Mass.Domain.Mobile.Entities.RentalGame.EntityRentalGameItem[]> SearchRentalGamesAsync(string keyword, int offset = 0)
    {
        return await EntitiesRequestAsync<Mass.Domain.Mobile.Entities.RentalGame.EntityRentalGameItem>("/rental-server/query/search-by-name", new EntitySearchRentalGamesDto
        {
            Offset = offset,
            ServerName = keyword
        });
    }

    public async Task<Mass.Domain.Mobile.Entities.RentalGame.EntityRentalGameItem[]> GetRentalGamesAsync(int offset = 0)
    {
        return await EntitiesRequestAsync<Mass.Domain.Mobile.Entities.RentalGame.EntityRentalGameItem>("/rental-server/query/available-by-sort-type", new Mass.Domain.Mobile.Entities.RentalGame.EntityGetRentalGamesDto
        {
            Offset = offset,
            SortType = 0
        });
    }

    public new async Task<EntityRentalGameAddress> GetRentalGameAddressAsync(string gameId, string? password = null)
    {
        return await EntityRequestAsync<EntityRentalGameAddress>("/rental-server-world-enter/get", new EntityGetRentalGameAddressDto
        {
            ServerId = gameId,
            Password = (password ?? string.Empty)
        });
    }

    public new SessionContext<MobileSession, Mass.Domain.Mobile.Entities.NetGame.EntityNetGameItem> GetNetGame(string gameId)
    {
        if (_netGames == null)
        {
            throw new InvalidOperationException("请先获取网络游戏列表");
        }
        var entityNetGameItem = _netGames.FirstOrDefault((Mass.Domain.Mobile.Entities.NetGame.EntityNetGameItem n) => n.EntityId == gameId);
        if (entityNetGameItem == null)
        {
            throw new InvalidOperationException("没有找到该网络游戏");
        }
        return new SessionContext<MobileSession, Mass.Domain.Mobile.Entities.NetGame.EntityNetGameItem>(this, entityNetGameItem);
    }

    public new async Task<Mass.Domain.Mobile.Entities.NetGame.EntityNetGameDetails> GetNetGameDetailsAsync(string gameId)
    {
        return await EntityRequestAsync<Mass.Domain.Mobile.Entities.NetGame.EntityNetGameDetails>("/pe-game/query/get-server-detail", new Mass.Domain.Mobile.Entities.NetGame.EntityGetNetGameDetailsDto
        {
            GameId = gameId
        });
    }

    public new async Task<EntityNetGameAddress> GetNetGameAddressAsync(string gameId)
    {
        return await EntityRequestAsync<EntityNetGameAddress>("/pe-game/query/get-server-address", new EntityGetNetGameAddressDto
        {
            GameId = gameId
        });
    }

    public async Task<EntityGameResourceInfo[]> GetGameResourceInfos(string gameId)
    {
        return await EntitiesRequestAsync<EntityGameResourceInfo>("/pe-game/load-pe-mcgame-res-infos", new EntityGetGameResourceInfosDto
        {
            GameId = gameId
        });
    }
}
