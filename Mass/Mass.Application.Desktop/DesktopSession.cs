using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Mass.Application.Desktop.Constants;
using Mass.Application.Desktop.Exceptions;
using Mass.Application.Desktop.Extensions;
using Mass.Application.Desktop.Helpers;
using Mass.Application.Desktop.Models;
using Mass.Application.Netease;
using Mass.Common.Helpers;
using Mass.Domain.Desktop.Entities;
using Mass.Domain.Desktop.Entities.Game;
using Mass.Domain.Desktop.Entities.InterConn;
using Mass.Domain.Desktop.Entities.Item;
using Mass.Domain.Desktop.Entities.Mods;
using Mass.Domain.Desktop.Entities.NetGame;
using Mass.Domain.Desktop.Entities.RentalGame;
using Mass.Domain.Desktop.Entities.Skin;
using Mass.Domain.Desktop.Interfaces;
using Mass.Domain.Desktop.Models;
using Mass.Domain.Desktop.ValueObjects;
using Mass.Domain.Entities.Netease;
using RestSharp;
using Serilog;

namespace Mass.Application.Desktop;

public class DesktopSession(string userId, string token, bool startHeartbeat = true) : NeteaseSession(userId, token, startHeartbeat)
{
    private EntityNetGameItem[]? _netGames;

    private readonly Dictionary<int, IDesktopSkin[]> _skins = [];

    private int _skinTotal;

    public override ILogger Logger => NeteaseDesktop.Logger;

    public string EncryptToken => TokenHelper.GetEncryptToken(Token);

    public string Md5Token => TokenHelper.GetMd5Token(Token);

    public EntityUserDetail? UserDetail { get; set; }

    protected override async Task HeartbeatAsync()
    {
        Token = (await NeteaseDesktop.Instance.AuthenticationUpdateAsync(UserId, Token)).Token;
    }

    public override void Dispose()
    {
        _netGames = null;
        _skins.Clear();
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
        RestResponse<T> restResponse = await NeteaseDesktop.Instance.Client.ExecuteAsync<T>(request);
        if (!restResponse.IsSuccessful || restResponse.Data == null)
        {
            throw new HttpRequestException($"未能执行请求 {url}{((restResponse.Data == null) ? "，返回数据为null" : "")}{((restResponse.ResponseStatus != ResponseStatus.Completed) ? $"，请求状态码为 {restResponse.ResponseStatus}" : "")}{((!restResponse.IsSuccessStatusCode) ? $"，返回状态码为{restResponse.StatusCode}" : "")}", restResponse.ErrorException);
        }
        if (checkCode && restResponse.Data.Code != 0)
        {
            throw new DesktopException(restResponse.Data);
        }
        return restResponse.Data;
    }

    public async Task<EntityNetGameItem[]> GetNetGamesAsync()
    {
        if (_netGames == null)
        {
            Entities<EntityNetGameItem> entities = await GetNetGamesAsync(0u);
            List<EntityNetGameItem> netGames = [.. entities.Data];
            var num = (int)Math.Ceiling(entities.Total / 50.0);
            Task<Entities<EntityNetGameItem>>[] tasks = [.. Enumerable.Range(1, num - 1).Select((int i) => GetNetGamesAsync((uint)(i * 50)))];
            await Task.WhenAll(tasks);
            foreach (Task<Entities<EntityNetGameItem>> task in tasks)
            {
                netGames.AddRange((await task).Data);
            }
            EntityItemChannel[] array = await GetItemChannelAsync([.. netGames.Select((EntityNetGameItem n) => n.EntityId)], 24);
            Dictionary<string, string> dictionary = [];
            EntityItemChannel[] array2 = array;
            foreach (EntityItemChannel entityItemChannel in array2)
            {
                dictionary[entityItemChannel.ItemId] = entityItemChannel.TitleImageUrl;
            }
            foreach (EntityNetGameItem item in netGames)
            {
                item.ImageUrl = dictionary.GetValueOrDefault(item.EntityId, string.Empty);
            }
            _netGames = [.. netGames];
            return _netGames;
        }
        return _netGames;
        async Task<Entities<EntityNetGameItem>> GetNetGamesAsync(uint offset = 0)
        {
            Entities<EntityNetGameItem> netGames2 = await RequestAsync<Entities<EntityNetGameItem>>("/item/query/available", new EntityGetNetGamesDto
            {
                AvailableMcVersions = [],
                ItemType = 1,
                Length = 50,
                Offset = (int)offset,
                MasterTypeId = "2",
                SecondaryTypeId = ""
            });
            Dictionary<string, EnumGameVersion> versionDictionary = [];
            EntityNetGameVersion[] array3 = await EntitiesRequestAsync<EntityNetGameVersion>("/item-mc-version/query/search-by-items", new EntityGetNetGameVersionDto
            {
                ItemIds = [.. netGames2.Data.Select((EntityNetGameItem n) => n.EntityId)]
            });
            foreach (EntityNetGameVersion entityNetGameVersion in array3)
            {
                versionDictionary[entityNetGameVersion.ItemId] = entityNetGameVersion.GameVersion;
            }
            EntityNetGameItem[] data = netGames2.Data;
            foreach (EntityNetGameItem entityNetGameItem in data)
            {
                entityNetGameItem.GameVersion = versionDictionary.GetValueOrDefault(entityNetGameItem.EntityId);
            }
            return netGames2;
        }
    }

    public SessionContext<DesktopSession, EntityNetGameItem> GetNetGame(string gameId)
    {
        if (_netGames == null)
        {
            throw new InvalidOperationException("请先获取网络游戏列表");
        }
        var entityNetGameItem = _netGames.FirstOrDefault((EntityNetGameItem n) => n.EntityId == gameId);
        if (entityNetGameItem == null)
        {
            throw new InvalidOperationException("没有找到该网络游戏");
        }
        return new SessionContext<DesktopSession, EntityNetGameItem>(this, entityNetGameItem);
    }

    public async Task<PageModel<IDesktopSkin>> GetSkinsAsync(int page)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(page, 1, "page");
        if (!_skins.TryGetValue(page, out var skins))
        {
            Entities<EntitySkinItem> entities = await RequestAsync<Entities<EntitySkinItem>>("/item/query/available", new EntityGetSkinsDto
            {
                Offset = (page - 1) * 20,
                Length = 20
            });
            _skinTotal = (int)Math.Ceiling(entities.Total / 20.0);
            skins = [.. entities.Data.Cast<IDesktopSkin>()];
            await GetSkinImagesAsync(skins);
        }
        _skins[page] = skins;
        return new PageModel<IDesktopSkin>
        {
            Items = skins,
            TotalPage = _skinTotal
        };
    }

    public async Task<EntitySkinItem?> GetSkinByIdAsync(string skinId)
 => (await GetSkinsByIdAsync([skinId])).FirstOrDefault();

    public async Task<EntitySkinItem[]> GetSkinsByIdAsync(string[] skinIds)
    {
        return await EntitiesRequestAsync<EntitySkinItem>("/item/query/search-by-id", new EntitySearchItemIdsDto
        {
            ChannelId = "11",
            EntityIds = skinIds
        });
    }

    public async Task<PageModel<IDesktopSkin>> GetOwnedSkinsAsync(int page)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(page, 1, "page");
        Entities<EntityOwnedSkinItem> entities = await RequestAsync<Entities<EntityOwnedSkinItem>>("/item-buy-list/query/search-buy-item-list-v2", new EntityGetOwnedSkinsDto
        {
            Offset = (page - 1) * 20,
            Length = 20
        });
        var total = (int)Math.Ceiling(entities.Total / 20.0);
        IDesktopSkin[] skins = [.. entities.Data.Cast<IDesktopSkin>()];
        await GetSkinImagesAsync(skins);
        return new PageModel<IDesktopSkin>
        {
            Items = skins,
            TotalPage = total
        };
    }

    public async Task<PageModel<IDesktopSkin>> SearchSkinAsync(string keyword, int page = 0)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(page, 1, "page");
        Entities<EntitySkinItem> entities = await RequestAsync<Entities<EntitySkinItem>>("/item/query/search-by-keyword", new EntitySearchSkinItemDto
        {
            Keyword = keyword,
            Offset = (page - 1) * 20,
            Length = 20
        });
        IDesktopSkin[] skins = [.. entities.Data.Cast<IDesktopSkin>()];
        var totalPage = (int)Math.Ceiling(entities.Total / 20.0);
        await GetSkinImagesAsync(skins);
        return new PageModel<IDesktopSkin>
        {
            Items = skins,
            TotalPage = totalPage
        };
    }

    private async Task GetSkinImagesAsync(IDesktopSkin[] skins)
    {
        if (skins.Length == 0)
        {
            return;
        }
        EntityItemChannel[] result = await GetItemChannelAsync([.. skins.Select((IDesktopSkin n) => n.EntityId)], 11);
        Dictionary<string, string> dictionary = [];
        foreach (EntityItemChannel entityItemChannel in result)
        {
            dictionary[entityItemChannel.ItemId] = entityItemChannel.TitleImageUrl;
        }
        foreach (IDesktopSkin desktopSkin in skins)
        {
            desktopSkin.ImageUrl = dictionary.GetValueOrDefault(desktopSkin.EntityId, string.Empty);
        }
    }

    public async Task<EntityGameModsHash> GetModHashListAsync(EnumGameType masterType, EnumGameVersion gameVersion)
 => GetModHashList(await GetItemDownloadAsync((await GetAuthItemsAsync(masterType, gameVersion)).ItemIdList));

    public EntityGameModsHash GetModHashList(EntityItemDownload[] itemDownloads)
    {
        List<EntityGameModHash> list = [];
        foreach (EntityItemDownload entityItemDownload in itemDownloads)
        {
            if (entityItemDownload.MasterType == EnumItemMasterType.Functional)
            {
                EntitySubItemDownload[] subEntities = entityItemDownload.SubEntities;
                foreach (EntitySubItemDownload entitySubItemDownload in subEntities)
                {
                    var fileNameWithoutExtension = Path.GetFileNameWithoutExtension(entitySubItemDownload.ResourceName);
                    list.Add(new EntityGameModHash
                    {
                        ModPath = entityItemDownload.ResourceName,
                        ModId = entityItemDownload.ResourceName,
                        ItemId = fileNameWithoutExtension,
                        ModMd5 = entitySubItemDownload.JarMd5.ToUpper()
                    });
                }
            }
        }
        return new EntityGameModsHash
        {
            Mods = [.. list]
        };
    }

    public async Task<bool> GetBuyItemResultAsync(string orderId)
    {
        try
        {
            await EntityRequestAsync("/buy-item-result", new
            {
                orderid = orderId,
                buy_type = 6
            });
            return true;
        }
        catch (DesktopException ex)
        {
            if (ex.Response.Code == 40)
            {
                return false;
            }
            throw;
        }
    }

    public virtual async Task<EntitySkinSetting[]> SetSkinAsync(string itemId)
    {
        var skinId = long.Parse(itemId);
        try
        {
            EntityItemPurchase purchaseItemResult = await PurchaseItemAsync(itemId);
            var bought = false;
            for (var i = 0; i < 5; i++)
            {
                if (await GetBuyItemResultAsync(purchaseItemResult.EntityId))
                {
                    bought = true;
                    break;
                }
                await Task.Delay(500);
            }
            if (!bought)
            {
                throw new TimeoutException("购买皮肤超时");
            }
        }
        catch (DesktopException ex)
        {
            if (ex.Response.Code != 502)
            {
                throw;
            }
        }
        return await EntitiesRequestAsync<EntitySkinSetting>("/user-game-skin-multi", new EntitySkinSettings
        {
            SkinSettings =
            [
                new() {
                    GameType = EnumGameType.LanGame,
                    SkinId = skinId
                },
                new() {
                    GameType = EnumGameType.ServerGame,
                    SkinId = skinId
                },
                new() {
                    GameType = EnumGameType.NetGame,
                    SkinId = skinId
                },
                new() {
                    GameType = EnumGameType.OnlineLobbyGame,
                    SkinId = skinId
                },
                new() {
                    GameType = EnumGameType.McGame,
                    SkinId = skinId
                }
            ]
        });
    }

    public virtual async Task InterLoginStartAsync()
    {
        await RequestAsync<EntityResponse>(DesktopUrlStore.CoreServerUrl + "/interconn/web/game-play-v2/login-start", new EntityInterLoginDto(), checkCode: false);
    }

    public virtual async Task InterLoginStopAsync()
    {
        await RequestAsync<EntityResponse>(DesktopUrlStore.ApiGatewayUrl + "/interconn/web/game-play-v2/login-stop", new EntityInterLoginDto(), checkCode: false);
    }

    public virtual async Task LogoutAsync()
    {
        await InterLoginStopAsync();
        await RequestAsync<EntityResponse>(DesktopUrlStore.CoreServerUrl + "/authentication/delete", new EntityAuthenticationDelete
        {
            UserId = UserId
        });
        StopHeartbeat();
        Mass.Application.Netease.Netease.RemoveSession(UserId);
        Dispose();
    }

    public virtual async Task InterStartAsync(string gameId)
    {
        await RequestAsync<EntityResponse>(DesktopUrlStore.CoreServerUrl + "/interconn/web/game-play-v2/start", new EntityInterStartDto
        {
            GameId = gameId,
            GameType = "2",
            ItemList = ["10001"]
        }, checkCode: false);
    }

    public async Task<EntityUserDetail> GetUserDetailAsync()
    {
        var entityUserDetail = UserDetail;
        if (entityUserDetail == null)
        {
            EntityUserDetail entityUserDetail2 = (UserDetail = await EntityRequestAsync<EntityUserDetail>("/user-detail", string.Empty));
            entityUserDetail = entityUserDetail2;
        }
        return entityUserDetail;
    }

    public async Task SetNicknameAsync(string nickname)
    {
        await EntityRequestAsync("/nickname-setting", new EntitySetNicknameDto
        {
            Nickname = nickname,
            UserId = UserId
        });
        if (UserDetail == null)
        {
            UserDetail = new EntityUserDetail();
        }
        UserDetail.Name = nickname;
    }

    public async Task<EntityGameCharacter[]> GetGameCharactersAsync(EnumGameType type, string gameId = "")
    {
        return await EntitiesRequestAsync<EntityGameCharacter>("/game-character/query/user-game-characters", new EntityGetGameCharactersDto
        {
            GameType = type,
            UserId = UserId,
            GameId = gameId
        });
    }

    public async Task<EntityItemChannel[]> GetItemChannelAsync(List<string> itemIdList, int channelId)
    {
        return await EntitiesRequestAsync<EntityItemChannel>("/item-channel/query/search-item-channel-list-by-id", new EntityGetItemChannelListDto
        {
            ItemIdList = itemIdList,
            ChannelId = channelId
        });
    }

    public async Task<EntityRentalGameCharacter[]> GetRentalGameCharactersAsync(string gameId = "")
    {
        return await EntitiesRequestAsync<EntityRentalGameCharacter>("/rental-server-player/query/search-by-user-server", new EntityGetRentalGameCharactersDto
        {
            ServerId = gameId,
            Offset = 0,
            Length = 10
        });
    }

    public async Task<EntityGameCharacter> AddGameCharacterAsync(EnumGameType type, string name, string gameId = "")
    {
        return await EntityRequestAsync<EntityGameCharacter>("/game-character", new EntityGameCharacter
        {
            GameType = type,
            UserId = UserId,
            GameId = gameId,
            Name = name
        });
    }

    public async Task AddRentalGameCharacterAsync(string gameId, string name)
    {
        await EntityRequestAsync("/rental-server-player", new EntityAddRentalGameCharacterDto
        {
            ServerId = gameId,
            UserId = UserId,
            Name = name
        });
    }

    public async Task<EntityNetGameAddress> GetNetGameAddressAsync(string gameId)
    {
        EntityNetGameAddress entityNetGameAddress = await EntityRequestAsync<EntityNetGameAddress>("/item-address/get", new EntityGetNetGameAddressDto
        {
            GameId = gameId
        });
        if (entityNetGameAddress.GameStatus != 0)
        {
            throw new Exception(entityNetGameAddress.Announcement);
        }
        return entityNetGameAddress;
    }

    public async Task<EntityRentalGameAddress> GetRentalGameAddressAsync(string gameId, string? password = null)
    {
        return await EntityRequestAsync<EntityRentalGameAddress>("/rental-server-world-enter/get", new EntityGetRentalGameAddressDto
        {
            ServerId = gameId,
            Password = (password ?? "none")
        });
    }

    public async Task<EntityAuthItem> GetAuthItemsAsync(EnumGameType masterType, EnumGameVersion gameVersion)
    {
        return await EntityRequestAsync<EntityAuthItem>("/game-auth-item-list/query/search-by-game", new EntityGetAuthItemsDto
        {
            GameType = masterType,
            GameVersion = gameVersion
        });
    }

    public async Task<EntityItemDownload> GetItemDownloadAsync(ulong itemId)
    {
        return await EntityRequestAsync<EntityItemDownload>("/user-item-download-v2", new EntityGetItemDownloadDto
        {
            ItemId = itemId
        });
    }

    public async Task<EntityItemDownload[]> GetItemDownloadAsync(ulong[] itemIdList)
    {
        return await EntitiesRequestAsync<EntityItemDownload>("/user-item-download-v2/get-list", new EntityGetItemDownloadListDto
        {
            ItemIdList = itemIdList
        });
    }

    public async Task<EntityRentalGameItem[]> GetRentalGamesAsync(string? keyword = null)
    {
        return await EntitiesRequestAsync<EntityRentalGameItem>("/rental-server/query/available-public-server", new EntityGetRentalGamesDto
        {
            Offset = 0,
            SortType = 0,
            Keyword = keyword
        });
    }

    public async Task<EntityItemPurchase> PurchaseItemAsync(string itemId)
    {
        return await EntityRequestAsync<EntityItemPurchase>("/user-item-purchase", new EntityPurchaseItemDto
        {
            ItemId = itemId,
            UserId = UserId
        });
    }

    public async Task<EntityNetGameDetails> GetNetGameDetailsAsync(string gameId)
    {
        return await EntityRequestAsync<EntityNetGameDetails>("/item-details/get_v2", new EntityGetNetGameDetailsDto
        {
            GameId = gameId
        });
    }

    public async Task<EntityGameClientPatch> GetGamePatchInfoAsync(EnumGameVersion gameVersion)
    {
        return await EntityRequestAsync<EntityGameClientPatch>("/game-patch-info", new EntityGetGamePatchInfoDto
        {
            McVersion = gameVersion
        });
    }

    public async Task<EntityUserSkin[]> GetUserSkinAsync(string userId)
    {
        return await EntitiesRequestAsync<EntityUserSkin>("/user-game-skin/query/search-by-type", new EntityGetUserSkinDto
        {
            UserId = userId
        });
    }

    public async Task<EntityUserSkin?> GetUserSkinAsync(string userId, EnumGameType gameType)
 => (await GetUserSkinAsync(userId)).FirstOrDefault((EntityUserSkin s) => s.GameType == gameType);

    public async Task<EntityCppGameClientInfo> GetCppGameClientInfo()
    {
        return await EntityRequestAsync<EntityCppGameClientInfo>("/cpp-game-client-info", new EntityGetCppGameClientInfoDto());
    }

    public async Task<EntityServerTime> GetServerTimeAsync()
 => await EntityRequestAsync<EntityServerTime>("/server-time", "");
}
