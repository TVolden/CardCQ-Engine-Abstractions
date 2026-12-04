namespace CardCQ.Engine.Abstractions
{
    /// <summary>
    /// A signal observed by a card rather than by the game: it runs the <c>when</c> blocks of <see cref="Card"/>'s card (its
    /// <c>card "Name":</c> block of the script), for that one copy. A package raises it once for each copy it concerns.
    /// Plain <see cref="IGameSignal"/>s trigger general game behavior once and are not tied to cards.
    /// </summary>
    /// <remarks>
    /// Declare the card as a primary constructor parameter named <c>Card</c>, e.g. <c>record PlayingCard(Card Card)</c>: the
    /// card's behavior reads it as the signal's <c>Card</c> value, and the editor offers it from the constructor.
    /// </remarks>
    public interface ICardSignal
    {
        /// <summary>
        /// Describe the card signal. This is presented for the user in the editor.
        /// </summary>
        static virtual string Concept => string.Empty;

        /// <summary>The copy of a card whose behavior the signal runs.</summary>
        Card Card { get; }
    }
}
