namespace CardCQ.Engine.Abstractions
{
    /// <summary>
    /// A collection of the game, by its name, such as a deck, a hand or a zone. A command that takes any kind of collection
    /// takes this; one that takes a kind takes that type, which derives from it.
    /// </summary>
    public abstract record CardCollection(string Name) : IBlockValueType
    {
        public static string Concept => "A collection of cards in the game: a deck, a hand or a zone.";
    }
}
