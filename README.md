# CardCQ.Engine.Abstractions

The contracts for building content packages for the **CardCQ** card game engine.

CardCQ uses a command/query split: **commands** change the game state, **queries** read it. Commands record what happened as **events** and can raise **signals** that other parts of the game react to: **game signals** for general game behavior, and **card signals** that each card instance reacts to. Every concept carries a description that the engine shows to the card game designer in the editor.

Reference this package to build your own commands, queries and handlers against the engine without depending on the engine itself.

## Command-query separation

CardCQ follows the command-query separation (CQS) principle: every method either changes state or returns data, never both.

- **Commands** change state and return nothing (`void` or `Task`). Command handlers, event observers, signal observers and the registration methods on `ICardCQService` are all commands.
- **Queries** return data (`T` or `Task<T>`) and must not change state. Query handlers get no event dispatcher for this reason.

A command doesn't report what it did. When a caller needs to know, it asks with a query afterwards. For example, `RemoveCommandDecorator` returns nothing and does nothing if the decorator isn't there.

## Installation

```shell
dotnet add package CardCQ.Engine.Abstractions
```

Targets **.NET 10**. The interfaces use `static abstract` members, so they need C# 11 or later.

## Concepts

| Interface | Purpose |
|---|---|
| `ICardCommand` | An action that changes the game state. It returns no data. |
| `ICardCommandHandler<TCommand>` | Runs a command. It records events and raises signals through `ICardEventDispatcher`. |
| `ICardQuery<TResult>` | A read-only request that returns a `TResult`. It must not change the game state. |
| `ICardQueryHandler<TQuery, TResult>` | Answers a query. It gets no event dispatcher, because queries don't change state. |
| `ICardEvent` | Base class for events. Events record what happened, and the engine replays them to rebuild a game state. |
| `ICardEventObserver<TEvent>` | Applies a recorded event, for example by updating the package's state. It also runs when events are replayed. |
| `IGameSignal` | A signal that triggers general game behavior once. Signals are not recorded or replayed. |
| `ICardSignal` | A signal that a card reacts to: it runs the game rules' top-level `when` blocks of the signal, once per raise whichever card it names, and then the `when` blocks of its `Card`'s card (the card's `card "Name":` block in the script), for that one copy. A package raises it once for each copy it concerns. Declare the card as a constructor parameter named `Card`, e.g. `ActivatingCard(Card Card)`, so the card's behavior reads it as the signal's `Card` value. |
| `SignalKeyAttribute` | Marks the one `string` parameter of a game signal that its hooks can name, e.g. `TakingAction([SignalKey] string Action, int Player)`: `when TakingAction "Draw Card":` runs only when `Action` is `"Draw Card"`, while `when TakingAction:` runs for every raise (first). Since 0.11.0. |
| `IGameSignalObserver<TSignal>` | Reacts when a specific game signal is raised. |
| `IClientQuery` | Marks a query the players' clients may ask. The game host builds it from the query string: a `string` parameter as it is, any other as JSON (see "Values for clients"). |
| `IPlayerQuery` | A client query asked for the client's own player: the game host sets its `Player`. |
| `IPlayerCommand` | Marks a command a player's client may send, such as a gesture on the table. The game host builds it from a JSON object in the request body, one property per parameter (see "Values for clients"), and sets its `Player` to the client's own player. A spectator can't send it. Since 0.12.0. |
| `IClientSignal` | Marks a game signal the game host passes on to the players' clients, as JSON. |
| `ICardEventDispatcher` | Records events and raises game and card signals inside the engine. You can mock it in unit tests. |
| `ICardCQDispatcher` | Dispatches commands and queries, so a handler can use other commands. |
| `ICardQueryDispatcher` | Dispatches queries only. |
| `IBlockValueType` | Marks a custom type that code blocks can take as a parameter or return from a query, such as a card or a collection. Built-in types (`string`, `int`, `bool`, ...) need no marker. |
| `Card` | A copy of a card in the game: the card's name in the project and the copy's own id (`Instance`). It is how every package refers to a card instance. |
| `CardCollection` | A collection of the game by its name, the base of the kinds of collection (a deck, a hand or a zone). |
| `ICardCQService` | Registers instances of command handlers, query handlers, event observers and signal observers with the engine, and adds or removes decorators. Its `Dispatcher` lets handlers dispatch other commands and queries. |
| `MayBeNoneAttribute` | Marks a query that may answer none with a reference type (see "Values that may be none"). Since 0.13.0. |
| `Optional<T>` | A value that may be none, for a parameter of a generic concept (see "Values that may be none"). Since 0.13.0. |
| `CommandHandlerDecorator<TCommand>` | Base class for wrapping a command handler with extra behavior. Override `BeforeHandleAsync`, `AfterHandleAsync` or `HandleAsync`. |
| `QueryHandlerDecorator<TQuery, TResult>` | Base class for wrapping a query handler. `AfterHandleAsync` can change the result. |
| `ICardCQPackageSetup` | The entry point of a package. The engine calls it to register the package's handlers and observers. |

The designer-facing text comes from static members:

- `Concept` on commands, queries, signals and value types says **what** the concept is.
- `Description` on handlers says **how** it is handled.

### Values that may be none

A script can pass a value that may be none only to a parameter that accepts none; anywhere else the game refuses to start.

- A query may answer none when its result is a nullable value type (`ICardQuery<int?>`, `ICardQuery<Card?>`). The `?` of a
  reference type can't be seen on the query, so mark it: `[MayBeNone] record GetTarget() : ICardQuery<CardCollection?>`.
- A signal's value may be none when its property is nullable, e.g. `record Logging(int? Player)`.
- A parameter accepts none when it is nullable, a value type or a reference type (`int? Owner`, `string? Label`).

### Generic and lazy queries

A query can be generic in what it answers, so it works for every type. Register it with `RegisterGenericQueryHandler`; a
script names it without a type, which is then that of the parameter it is used for. Take a value that may be none as an
`Optional<T>`, and a value to evaluate only when needed as an `ICardQuery<T>`: a script passes any value there, and the
handler dispatches it when it wants the answer.

```csharp
public record OrDefault<T>(Optional<T> Value, ICardQuery<T> Fallback) : ICardQuery<T>
{
    public static string Concept => "The value, or the fallback when there is none.";
}

public class OrDefaultHandler<T>(ICardQueryDispatcher queries) : ICardQueryHandler<OrDefault<T>, T>
{
    public static string Description => "Asks for the fallback only when it is needed.";

    public Task<T> HandleAsync(OrDefault<T> query, CancellationToken ct) =>
        query.Value.HasValue ? Task.FromResult(query.Value.Value!) : queries.DispatchAsync(query.Fallback, ct);
}

// In the package's Setup
service.RegisterGenericQueryHandler(typeof(OrDefault<>), query =>
    Activator.CreateInstance(typeof(OrDefaultHandler<>).MakeGenericType(query.GetGenericArguments()), service.Dispatcher)!);
```

### Values for clients

The game host writes client signals and query answers as JSON (camelCase), and reads the parameters of a client query
and of a player command from it.
A value of an abstract value type, such as `CardCollection`, carries the concept name of its concrete type as `$type`,
which may come anywhere in the object: `{"$type":"Deck","name":"Pile"}`. A client sends back the value it received, so a
query can take a `CardCollection` rather than a name. The concrete types are those of the game's packages and libraries.
A value of a concrete type, such as a `Zone` parameter, needs no `$type`. A parameter that isn't of its type, such as a
plain name, a missing or null value, or an unknown `$type`, is refused (400).

### Events or signals?

| | Events (`ICardEvent`) | Signals (`IGameSignal`, `ICardSignal`) |
|---|---|---|
| Purpose | Record a change to the game state | Let the game react to something as it happens |
| Recorded and replayed | Yes | No |
| Sent with | `DispatchAsync` | `RaiseSignal` |
| Observed by | `ICardEventObserver<TEvent>` | `IGameSignalObserver<TSignal>` and the game rules for game signals; the game rules, then card behavior, for card signals |
| Named in | The past tense: it happened and can't change (`DieRolledEvent`, `CardMoved`) | The present continuous: it is happening and can still be interrupted (`RollingDie`, `MovingCards`) |

### Game state

The game state is built from events. A package keeps its own state, which it creates in `Setup` and passes to its handlers and observers, and its event observers update that state from the recorded events. A saved game is its list of events, and the engine replays them to rebuild the state. Packages extend the game by observing the events of other packages and keeping state of their own, without changing the other packages.

Follow these rules, so a replayed game ends in the same state as the original:

1. **Event observers only update state.** They don't dispatch commands, record events or raise signals. React with a signal observer instead, because signals are not replayed.
2. **Event observers are deterministic.** Make random choices in the command handler and store the result in the event, like the roll in `DieRolledEvent` below.
3. **An event observer only updates its own package's state.** When it needs data from another package, put that data in the event.
4. **Events are permanent.** Saved games contain them, so add a new event instead of changing an existing one.
5. **Create state in `Setup`.** An engine runs one game and calls `Setup` once for it, so state created there belongs to that game; never keep game state in static fields.

## Example

This example is a small package that adds dice to the engine:

- `CreateDie` creates a die with a unique id, then dispatches `RollDie` to give it its first value.
- `RollDie` rolls an existing die.
- `GetDieValue` returns the value a die is currently showing.

Creating a die raises `CreatingDie` and records `DieCreatedEvent`. Every roll, including the first one, raises `RollingDie` and records `DieRolledEvent`. Event observers apply the events to the dice repository, so the state is rebuilt when the events are replayed.

### Shared state

The handlers and observers share the state of the dice. The package creates one `DiceRepository` in `Setup` and passes it to each of them, so the game has one instance.

```csharp
using CardCQ.Engine.Abstractions;

public class DiceRepository
{
    Dictionary<Guid, Die> repository = new();
    public Die GetDie(Guid Id) => repository[Id];
    public void StoreDie(Guid Id, Die die) => repository[Id] = die;
}

public record Die(int Sides, int Value);
```

### Creating a die

```csharp
public record CreateDie(Guid DieId, int Sides) : ICardCommand
{
    public static string Concept => "Create a new die with a given number of sides.";
}

public record CreatingDie(Guid DieId, int Sides) : IGameSignal
{
    public static string Concept => "A die is being created.";
}

public class DieCreatedEvent(Guid dieId, int sides) : ICardEvent
{
    public Guid DieId { get; } = dieId;
    public int Sides { get; } = sides;
}

public class CreateDieHandler(ICardCQDispatcher dispatcher) : ICardCommandHandler<CreateDie>
{
    public static string Description => "Adds the die to the game and rolls it for its first value.";

    public async Task HandleAsync(CreateDie command, ICardEventDispatcher eventDispatcher, CancellationToken ct)
    {
        await eventDispatcher.RaiseSignal(new CreatingDie(command.DieId, command.Sides), ct);
        await eventDispatcher.DispatchAsync(new DieCreatedEvent(command.DieId, command.Sides), ct);
        await dispatcher.DispatchAsync(new RollDie(command.DieId), ct);
    }
}

public class DieCreatedEventObserver(DiceRepository repository) : ICardEventObserver<DieCreatedEvent>
{
    public Task Invoke(DieCreatedEvent cardEvent, CancellationToken ct)
    {
        repository.StoreDie(cardEvent.DieId, new Die(cardEvent.Sides, 1));
        return Task.CompletedTask;
    }
}
```

### Rolling a die

```csharp
public record RollDie(Guid DieId) : ICardCommand
{
    public static string Concept => "Roll an existing die to get a new value.";
}

public record RollingDie(Guid DieId, int Sides, int Result) : IGameSignal
{
    public static string Concept => "A die is being rolled, with this result.";
}

public class DieRolledEvent(Guid dieId, int result) : ICardEvent
{
    public Guid DieId { get; } = dieId;
    public int Result { get; } = result;
}

public class RollDieHandler(DiceRepository repository) : ICardCommandHandler<RollDie>
{
    public static string Description => "Sets the die to a random value between 1 and its number of sides.";

    public async Task HandleAsync(RollDie command, ICardEventDispatcher eventDispatcher, CancellationToken ct)
    {
        var die = repository.GetDie(command.DieId);
        var result = Random.Shared.Next(1, die.Sides + 1);

        await eventDispatcher.RaiseSignal(new RollingDie(command.DieId, die.Sides, result), ct);
        await eventDispatcher.DispatchAsync(new DieRolledEvent(command.DieId, result), ct);
    }
}

public class DieRolledEventObserver(DiceRepository repository) : ICardEventObserver<DieRolledEvent>
{
    public Task Invoke(DieRolledEvent cardEvent, CancellationToken ct)
    {
        var die = repository.GetDie(cardEvent.DieId);
        repository.StoreDie(cardEvent.DieId, die with { Value = cardEvent.Result });
        return Task.CompletedTask;
    }
}
```

### Getting the current value

```csharp
public record GetDieValue(Guid DieId) : ICardQuery<int>
{
    public static string Concept => "The value a die is currently showing.";
}

public class GetDieValueHandler(DiceRepository repository) : ICardQueryHandler<GetDieValue, int>
{
    public static string Description => "Reads the current value of the die.";

    public Task<int> HandleAsync(GetDieValue query, CancellationToken ct)
        => Task.FromResult(repository.GetDie(query.DieId).Value);
}
```

### Reacting to a roll

A signal observer reacts every time a die is rolled, for example to give a bonus on a six.

```csharp
public class SixRolledObserver : IGameSignalObserver<RollingDie>
{
    public Task SignalRaised(RollingDie signal, CancellationToken ct)
    {
        if (signal.Result == 6)
        {
            // React to the six here...
        }

        return Task.CompletedTask;
    }
}
```

### Registering the package

```csharp
using System.Reflection;

public class DicePackage : ICardCQPackageSetup
{
    public static Assembly GetAssembly => typeof(DicePackage).Assembly;

    public Task Setup(ICardCQService service)
    {
        var dice = new DiceRepository();

        service.RegisterCommandHandler(new CreateDieHandler(service.Dispatcher));
        service.RegisterCommandHandler(new RollDieHandler(dice));
        service.RegisterQueryHandler(new GetDieValueHandler(dice));
        service.RegisterEventObserver(new DieCreatedEventObserver(dice));
        service.RegisterEventObserver(new DieRolledEventObserver(dice));
        service.RegisterSignalObserver(new SixRolledObserver());
        return Task.CompletedTask;
    }
}
```

## Testing

Handlers and observers only depend on these abstractions, so you can unit test them without the engine. Mock `ICardEventDispatcher` to check which signals and events a command handler sends, and mock `ICardCQDispatcher` to check which commands it dispatches.

```csharp
var dieId = Guid.NewGuid();
var eventDispatcher = new Mock<ICardEventDispatcher>();

// Creating a die records the creation and dispatches the first roll.
var cqDispatcher = new Mock<ICardCQDispatcher>();
await new CreateDieHandler(cqDispatcher.Object).HandleAsync(new CreateDie(dieId, Sides: 6), eventDispatcher.Object, CancellationToken.None);

eventDispatcher.Verify(d => d.DispatchAsync(
    It.Is<DieCreatedEvent>(e => e.DieId == dieId && e.Sides == 6),
    It.IsAny<CancellationToken>()));
cqDispatcher.Verify(d => d.DispatchAsync(
    It.Is<RollDie>(c => c.DieId == dieId),
    It.IsAny<CancellationToken>()));

// Rolling a die signals and records a result within its number of sides.
var repository = new DiceRepository();
repository.StoreDie(dieId, new Die(Sides: 6, Value: 1));
await new RollDieHandler(repository).HandleAsync(new RollDie(dieId), eventDispatcher.Object, CancellationToken.None);

eventDispatcher.Verify(d => d.RaiseSignal(
    It.Is<RollingDie>(s => s.DieId == dieId && s.Result >= 1 && s.Result <= 6),
    It.IsAny<CancellationToken>()));
eventDispatcher.Verify(d => d.DispatchAsync(
    It.Is<DieRolledEvent>(e => e.DieId == dieId && e.Result >= 1 && e.Result <= 6),
    It.IsAny<CancellationToken>()));

// Applying the recorded event updates the value returned by the query.
await new DieRolledEventObserver(repository).Invoke(new DieRolledEvent(dieId, 4), CancellationToken.None);
var value = await new GetDieValueHandler(repository).HandleAsync(new GetDieValue(dieId), CancellationToken.None);
Assert.Equal(4, value);
```

## Versioning

This package follows [Semantic Versioning](https://semver.org/). A change to an existing interface is a breaking change and bumps the major version.
