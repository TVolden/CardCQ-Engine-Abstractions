namespace CardCQ.Engine.Abstractions
{
    /// <summary>
    /// A copy of a card in the game: which card it is (<see cref="Name"/>, the card's stable name in the project) and which copy
    /// (<see cref="Instance"/>). How the card looks is the client's concern, found by its name in the game's card designs.
    /// </summary>
    public readonly record struct Card(string Name, Guid Instance) : IBlockValueType
    {
        public static string Concept => "A copy of a card in the game: the card's name and the copy's own id.";
    }
}
