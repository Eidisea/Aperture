namespace Aperture_CRM.Models.Rows
{
    /// <summary>A next status an interaction may move to: what the list shows, what the button says, the value the API takes.</summary>
    public sealed class NextStatus
    {
        public string Label, Action, Value;
        public bool Waitlist;   // a waitlist step (POST /waitlist/{id}/status)
        public override string ToString() => Label;
    }
}
