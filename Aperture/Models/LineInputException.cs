namespace Aperture_CRM.Models
{
    /// <summary>A rule one line of a multi-line form breaks (Record sale): the line's index and its field (productId, quantity, amount).</summary>
    public sealed class LineInputException : InputException
    {
        public LineInputException(int line, string field, string message) : base(field, message) => Line = line;

        public int Line { get; }
    }
}
