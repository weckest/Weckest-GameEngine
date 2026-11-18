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

        var remoteSystems = roomEngineClient.GetSystems(
           new Empty()
        );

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
        return new Empty();;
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
            Console.WriteLine($"RoomEvent ID: {request.Id}");
            Console.WriteLine($"Requirements count: {request.Requirements.Count}");

            foreach (var action in request.Requirements)
            {
                Console.WriteLine($"Requirement: ID={action.Id}, Name={action.Name}");
            }

            Console.WriteLine($"Operations count: {request.Operations.Count}");

            foreach (var system in request.Operations)
            {
                Console.WriteLine($"Operation: ID={system.Id}, Name={system.Name}");
            }
            await manager.UpdateAsync(request);
        }


        var response = roomEngineClient.UpdateRoomEvent(
            request
        );

        return new Empty();
    }

    public override async Task<Empty> DeleteRoomEvent(RoomEvent request, ServerCallContext context)
    {
        await manager.DeleteAsync<RoomEvent>(request.Id);
        return roomEngineClient.RemoveRoomEvent(new Name { Name_ = request.Name });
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

        inputActions.Actions.AddRange(actions.Where(a => a.Module.Id == request.Id_));

        return inputActions;
    }

    public override async Task<Empty> UpdateInputAction(InputAction request, ServerCallContext context)
    {
        if(request.Id == 0)
        {
            await manager.CreateAsync(request);
        } else {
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

    public override async Task<Empty> UpdateInputActioContext(InputActionContext request, ServerCallContext context)
    {
        await manager.UpdateAsync(request);
        return new Empty();
    }
}