namespace CardCQ.Engine.Abstractions
{
    /// <summary>
    /// Marks the parameter of a game signal (<see cref="IGameSignal"/>) that a hook can name, so the hook runs only for the
    /// raises whose value of it is that name: <c>when TakingAction "Draw Card":</c>. A hook that names nothing runs for every
    /// raise. Put it on one <see cref="string"/> parameter of the signal's primary constructor, whose property has the same name,
    /// e.g. <c>record TakingAction([SignalKey] string Action, int Player) : IGameSignal</c>.
    /// </summary>
    [AttributeUsage(AttributeTargets.Parameter, AllowMultiple = false, Inherited = false)]
    public sealed class SignalKeyAttribute : Attribute
    {
    }
}
