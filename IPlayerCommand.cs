namespace CardCQ.Engine.Abstractions
{
    /// <summary>
    /// Marks a command a player's client may send, e.g. a gesture on the table such as dragging a card. A game host builds it
    /// from what the client sent and always sets <see cref="Player"/> to the client's own player, never to what the client
    /// sent. A spectator can't send it. Commands without the marker are for the game's rules only.
    /// The engine doesn't check the marker; a host decides by it what a client may send. Since 0.12.0.
    /// </summary>
    public interface IPlayerCommand : ICardCommand
    {
        /// <summary>The player sending the command: 1 and up.</summary>
        int Player { get; }
    }
}
