namespace CardCQ.Engine.Abstractions
{
    /// <summary>
    /// Marks a query that may answer none (null) with a reference type, e.g. <c>ICardQuery&lt;CardCollection?&gt;</c>: the <c>?</c>
    /// can't be seen on the query's type. The engine and the editor then refuse the query where a value is needed. A nullable
    /// value type (<c>ICardQuery&lt;int?&gt;</c>, <c>ICardQuery&lt;Card?&gt;</c>) needs no mark. Since 0.13.0.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, AllowMultiple = false, Inherited = false)]
    public sealed class MayBeNoneAttribute : Attribute
    {
    }
}
