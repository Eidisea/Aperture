using System.Threading.Tasks;
using Aperture_CRM.Views.Shared.Base;

namespace Aperture_CRM.Views.Shared.Dialogs
{
    /// <summary>
    /// A small centered confirmation (plan 7): it names the record and the consequence, and its button says
    /// what happens ("Deactivate"). Returns OK when confirmed; the caller then calls the API.
    /// </summary>
    public partial class ConfirmDialog : DialogBase
    {
        public ConfirmDialog() : this("Confirm", "", "Confirm") { }

        public ConfirmDialog(string title, string text, string action, bool destructive = true)
        {
            InitializeComponent();
            lblTitle.Text = title;
            lblSubtitle.Text = "";
            lblSubtitle.Visible = false;
            lblText.Text = text;
            btnSave.Text = action;
            if (destructive) btnSave.Tag = "danger";
        }

        protected override Task<bool> SaveAsync() => Task.FromResult(true);
    }
}
