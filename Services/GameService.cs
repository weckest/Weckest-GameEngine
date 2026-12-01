using Weckest.Game;
using Grpc.Core;
using Microsoft.EntityFrameworkCore;
using Action = Weckest.Game.Action;
using GameEngine.Data;

public class GameGrpcService(RoomEngineService.RoomEngineServiceClient roomEngineClient, ProtoManager manager) : GameService.GameServiceBase
{
    public override async Task<GameSystems> GetSystems(Empty emtpty, ServerCallContext context)
    {
        Console.WriteLine($"Getting systems");

        var response = new GameSystems();

        var dbSystems = await manager.GetAllAsync<Weckest.Game.System>(context.CancellationToken);

        response.Systems.AddRange(dbSystems);
        var remoteSystems = new GameSystems();
        try
        {
            remoteSystems = roomEngineClient.GetSystems(new Empty());
        }
        catch (Exception e)
        {
            Console.WriteLine("Room Engine Not Conntected");
        }

        foreach (var system in remoteSystems.Systems)
        {
            if (response.Systems.Any(s => s.Name == system.Name))
                continue;

            await manager.CreateAsync(
                system,
                context.CancellationToken);

            response.Systems.Add(system);
        }

        foreach (var system in response.Systems)
        {
            Console.WriteLine(system.Name);
        }

        Console.WriteLine(response.Systems.Count());

        return response;
    }

    public override async Task<Actions> GetActions(Empty request, ServerCallContext context)
    {
        Console.WriteLine("Getting Actions");
        var actions = await manager.GetAllAsync<Action>();
        var actionList = new Actions();

        actionList.Actions_.AddRange(actions);

        return actionList;
    }

    public override async Task<Empty> CreateAction(Action request, ServerCallContext context)
    {
        await manager.CreateAsync(request);
        return new Empty();
    }

    public override async Task<Empty> DeleteAction(Action request, ServerCallContext context)
    {
        await manager.DeleteAsync<Action>(request.Id);
        return new Empty(); ;
    }

    public override async Task<RoomEvents> GetRoomEvents(Empty empty, ServerCallContext context)
    {
        Console.WriteLine($"Getting room events");

        var response = new RoomEvents();

        var dbRoomEvents = await manager.GetAllAsync<RoomEvent>();

        response.Events.AddRange(dbRoomEvents);


        // var roomEvents = roomEngineClient.GetRoomEvents(
        //     new Empty()
        // );

        // foreach(var e in roomEvents.Events)
        // {
        //     Console.WriteLine(e.Name);
        //     if (!response.Events.Any(s => s.Name == e.Name))
        //     {
        //         response.Events.Add(e);
        //         context_.RoomEvents.Add(e);
        //     }
        // }

        // _ = context_.SaveChangesAsync();

        foreach (var e in response.Events)
        {
            Console.WriteLine(e.Name + " " + e.Operations.Count);
        }

        Console.WriteLine($"Room events received: {response.Events.Count}");

        return response;
    }

    public override async Task<RoomEvent> GetRoomEvent(Id request, ServerCallContext context)
    {
        var dbRoomEvent = await manager.GetByIdAsync<RoomEvent>(request.Id_);
        return dbRoomEvent;
    }

    public override async Task<Empty> UpdateRoomEvent(RoomEvent request, ServerCallContext context)
    {
        Console.WriteLine($"Updating room event: {request.Name}");

        // var action = await manager.GetByIdAsync<Action>(1);
        // request.Requirements.Add(action);
        if (await manager.GetByIdAsync<RoomEvent>(request.Id) == null)
        {
            await manager.CreateAsync(request);
        }
        else
        {
            await manager.UpdateAsync(request);
        }


        try
        {
            roomEngineClient.UpdateRoomEvent(request);
        }
        catch (Exception e)
        {
            Console.WriteLine("Room Engine Not Conntected");
        }

        return new Empty();
    }

    public override async Task<Empty> DeleteRoomEvent(RoomEvent request, ServerCallContext context)
    {
        await manager.DeleteAsync<RoomEvent>(request.Id);
        try
        {
            return roomEngineClient.RemoveRoomEvent(new Name { Name_ = request.Name });
        }
        catch (Exception e)
        {
            Console.WriteLine("Room Engine Not Conntected");
            return new Empty();
        }

    }

    public override async Task<Modules> GetModules(Empty request, ServerCallContext context)
    {
        var modules = await manager.GetAllAsync<Module>();
        Modules mods = new Modules();
        mods.Modules_.AddRange(modules);
        return mods;
    }

    public override async Task<Module> GetModule(Id request, ServerCallContext context)
    {
        return await manager.GetByIdAsync<Module>(request.Id_);
    }

    public override async Task<Empty> UpdateModule(Module request, ServerCallContext context)
    {
        await manager.UpdateAsync(request);
        try
        {
            roomEngineClient.UpdateModuleAsync(request);
        }
        catch (Exception e)
        {
            Console.WriteLine("Room Engine Not Conntect");
        }
        return new Empty();
    }

    public override async Task<Empty> RegisterModule(Module request, ServerCallContext context)
    {
        var modules = await manager.GetAllAsync<Module>();

        if (!modules.Any(m => m.DeviceId == request.DeviceId))
        {
            await manager.CreateAsync(request);
        }
        else
        {
            try
            {
                roomEngineClient.UpdateModuleAsync(modules.Where(m => m.DeviceId == request.DeviceId).FirstOrDefault());
            }
            catch (Exception e)
            {
                Console.WriteLine("Room Engine Not Conntected");
            }
        }

        return new Empty();
    }

    public override async Task<InputActions> GetInputActions(Empty request, ServerCallContext context)
    {
        InputActions inputActions = new InputActions();
        inputActions.Actions.AddRange(await manager.GetAllAsync<InputAction>());
        return inputActions;
    }

    public override async Task<InputActions> GetInputActionsForModule(Id request, ServerCallContext context)
    {
        InputActions inputActions = new InputActions();

        var actions = await manager.GetAllAsync<InputAction>();

        inputActions.Actions.AddRange(actions.Where(a => a.Module?.Id == request.Id_));

        return inputActions;
    }

    public override async Task<Empty> UpdateInputAction(InputAction request, ServerCallContext context)
    {
        if (request.Id == 0)
        {
            await manager.CreateAsync(request);
        }
        else
        {
            await manager.UpdateAsync(request);
        }
        return new Empty();
    }

    public override async Task<InputActionContexts> GetInputActionContexts(Empty request, ServerCallContext context)
    {
        InputActionContexts contexts = new InputActionContexts();
        contexts.Contexts.AddRange(await manager.GetAllAsync<InputActionContext>());
        return contexts;
    }

    public override async Task<InputActionContext> GetInputActionContext(Id request, ServerCallContext context)
    {
        return await manager.GetByIdAsync<InputActionContext>(request.Id_);
    }

    public override async Task<Empty> CreateInputActionContext(InputActionContext request, ServerCallContext context)
    {
        await manager.CreateAsync(request);
        return new Empty();
    }

    public override async Task<Empty> UpdateInputActionContext(InputActionContext request, ServerCallContext context)
    {
        await manager.UpdateAsync(request);
        try
        {
            roomEngineClient.UpdateInputActionContextAsync(request);
        }
        catch (Exception e)
        {
            Console.WriteLine("Room Engine Not Conntected");
        }
        return new Empty();
    }

    public override async Task<Empty> SwitchInputActionContext(InputActionContext request, ServerCallContext context)
    {
        try
        {
            await roomEngineClient.SwithcInputActionContextAsync(request);
        }
        catch (Exception e)
        {
            Console.WriteLine("Room Engine Not Connected");
        }
        return new Empty();
    }

    public override async Task<Items> GetItems(Empty request, ServerCallContext context)
    {
        Items items = new Items();
        items.Items_.AddRange(await manager.GetAllAsync<Item>());
        return items;
    }

    public override async Task<Empty> CreateItem(Item request, ServerCallContext context)
    {
        await manager.CreateAsync(request);
        return new Empty();
    }

    public override async Task<Empty> UpdateItem(Item request, ServerCallContext context)
    {
        await manager.UpdateAsync(request);
        return new Empty();
    }

    public override async Task<Item> GetItem(Id request, ServerCallContext context)
    {
        return await manager.GetByIdAsync<Item>(request.Id_);
    }

    public override async Task<Empty> DeleteItem(Item request, ServerCallContext context)
    {
        await manager.DeleteAsync<Item>(request.Id);
        return new Empty();
    }

    public override async Task<Tags> GetTags(Empty request, ServerCallContext context)
    {
        Tags tags = new Tags();
        tags.Tags_.AddRange(await manager.GetAllAsync<Tag>());
        return tags;
    }

    public override async Task<Empty> CreateTag(Tag request, ServerCallContext context)
    {
        await manager.CreateAsync(request);
        return new Empty();
    }

    public override async Task<Empty> DeleteTag(Tag request, ServerCallContext context)
    {
        await manager.DeleteAsync<Tag>(request.Id);
        return new Empty();
    }

    public override async Task<Enemies> GetEnemies(Empty request, ServerCallContext context)
    {
        Enemies enemies = new Enemies();
        enemies.Enemies_.AddRange(await manager.GetAllAsync<Enemy>());
        return enemies;
    }

    public override async Task<Enemy> GetEnemy(Id request, ServerCallContext context)
    {
        return await manager.GetByIdAsync<Enemy>(request.Id_);
    }

    public override async Task<Empty> CreateEnemy(Enemy request, ServerCallContext context)
    {
        await manager.CreateAsync(request);
        return new Empty();
    }

    public override async Task<Empty> UpdateEnemy(Enemy request, ServerCallContext context)
    {
        await manager.UpdateAsync(request);
        return new Empty();
    }

    public override async Task<Empty> DeleteEnemy(Enemy request, ServerCallContext context)
    {
        await manager.DeleteAsync<Enemy>(request.Id);
        return new Empty();
    }

    public override async Task<Dungeons> GetDungeons(Empty request, ServerCallContext context)
    {
        Dungeons dungeons = new Dungeons();
        dungeons.Dungeons_.AddRange(await manager.GetAllAsync<Dungeon>());
        dungeons.Dungeons_.ToList().ForEach(async d =>
        {
            if (d.LootTable.Id != 0)
            {
                d.LootTable = await manager.GetByIdAsync<LootTable>(d.LootTable.Id);
            }
            Console.WriteLine(d.LootTable.Levels.Count);
        });
        return dungeons;
    }

    public override async Task<Dungeon> GetDungeon(Id request, ServerCallContext context)
    {
        Dungeon dungeon = await manager.GetByIdAsync<Dungeon>(request.Id_);
        if (dungeon.LootTable.Id != 0)
        {
            dungeon.LootTable = await manager.GetByIdAsync<LootTable>(dungeon.LootTable.Id);
        }
        return dungeon;
    }

    public override async Task<Empty> CreateDungeon(Dungeon request, ServerCallContext context)
    {
        if (request.LootTable.Id == 0)
        {
            request.LootTable.Id = (await manager.CreateAsync(request.LootTable)).Id;
        }
        await manager.CreateAsync(request);
        return new Empty();
    }

    public override async Task<Empty> UpdateDungeon(Dungeon request, ServerCallContext context)
    {
        if (request.LootTable.Id == 0)
        {
            await manager.CreateAsync(request.LootTable);
        }
        await manager.UpdateAsync(request.LootTable);
        await manager.UpdateAsync(request);
        return new Empty();
    }

    public override async Task<Empty> DeleteDungeon(Dungeon request, ServerCallContext context)
    {
        await manager.DeleteAsync<Dungeon>(request.Id);
        return new Empty();
    }

    public override async Task<Empty> GiveItemsToPlayer(PlayerItemsRequest request, ServerCallContext context)
    {
        Console.WriteLine("Giving Items to Player");
        Player player = await manager.GetByIdAsync<Player>(request.Id.Id_);
        Inventory tempInventory = await manager.GetByIdAsync<Inventory>(player.Inventory.Id);
        Console.WriteLine($"Temp Inventory Id: {tempInventory.Id} Size: {tempInventory.InventoryItems.Count}");
        player.Inventory = tempInventory;
        Console.WriteLine($"Inventory Id: {player.Inventory.Id} Size: {player.Inventory.InventoryItems.Count}");
        if (player != null && player.Inventory != null)
        {
            foreach (var item in request.Items.Items_)
            {
                Console.WriteLine($"Item Id: {item.Id} Name: {item.Name}");
                if (player.Inventory.InventoryItems.Any(ii => ii.Item.Id == item.Id))
                {
                    InventoryItem existingItem = player.Inventory.InventoryItems.FirstOrDefault(ii => ii.Item.Id == item.Id);
                    existingItem.Count++;
                    existingItem.Inventory = player.Inventory;
                } else
                {
                    player.Inventory.InventoryItems.Add(new InventoryItem
                    {
                        Item = item,
                        Count = 1,
                        Inventory = player.Inventory
                        
                    });
                }
            }
            Console.WriteLine("Updaing DB");
            await manager.UpdateAsync(player.Inventory);
            await manager.UpdateAsync(player);
            Console.WriteLine("Done Updating DB");
        } else
        {
            Console.WriteLine("Something is null");
        }
        Console.WriteLine("Returning");
        return new Empty();
    }

    public override async Task<Players> GetPlayers(Empty request, ServerCallContext context)
    {
        Players players = new Players();
        players.Players_.AddRange(await manager.GetAllAsync<Player>());
        return players;
    }

    public override async Task<Player> GetPlayer(Id request, ServerCallContext context)
    {
        return await manager.GetByIdAsync<Player>(request.Id_);
    }

    public override async Task<Empty> CreatePlayer(Player request, ServerCallContext context)
    {
        await manager.CreateAsync(request);
        return new Empty();
    }

    public override async Task<Inventory> GetInventoryForPlayer(Id request, ServerCallContext context)
    {
        var player = await manager.GetByIdAsync<Player>(request.Id_);
        var inventory = await manager.GetByIdAsync<Inventory>(player.Inventory.Id);
        return inventory;
    }
}