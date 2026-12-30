namespace CardCQ.Engine.Abstractions
{
    /// <summary>
    /// A value that may be none, for a parameter of a generic concept: <c>T?</c> on an unconstrained type parameter says nothing
    /// for a value type such as <see cref="Card"/> or <see cref="int"/>, while this works for every <typeparamref name="T"/>. A
    /// script passes a plain or an optional <typeparamref name="T"/> to it. Since 0.13.0.
    /// </summary>
    /// <param name="Value">The value, or the default of <typeparamref name="T"/> when there is none.</param>
    /// <param name="HasValue">Whether there is a value.</param>
    public readonly record struct Optional<T>(T? Value, bool HasValue)
    {
        /// <summary>No value; the same as <c>default</c>.</summary>
        public static Optional<T> None => default;

        public static Optional<T> Some(T value) => new(value, true);
    }
}
