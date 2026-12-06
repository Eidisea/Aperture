using System;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;

namespace Aperture_CRM.Views.Shared.Base
{
    /// <summary>
    /// Every dialog inherits this (UI Guide P4): title, helper subtitle, a fields area, one message
    /// line, Cancel and Save. A dialog fills pnlFields in its designer and implements SaveAsync.
    /// </summary>
    public partial class DialogBase : Form
    {
        public DialogBase()
        {
            InitializeComponent();
        }

        protected bool IsRuntime => !DesignMode && LicenseManager.UsageMode != LicenseUsageMode.Designtime;

        protected override async void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (!IsRuntime) return;
            UiTheme.Apply(this);
            try { await OnLoadDataAsync(); }
            catch (ApiException ex) { Fail(ex.Message); }
        }

        /// <summary>Load the dialog's lists (store lists, current values).</summary>
        protected virtual Task OnLoadDataAsync() => Task.CompletedTask;

        /// <summary>Validate and call the API. Return true to close the dialog.</summary>
        protected virtual Task<bool> SaveAsync() => Task.FromResult(true);

        /// <summary>Shows an error on the message line and keeps the dialog open.</summary>
        protected bool Fail(string message, Control focus = null)
        {
            UiTheme.ShowMessage(lblMessage, message, isError: true);
            focus?.Focus();
            return false;
        }

        protected void Info(string message) => UiTheme.ShowMessage(lblMessage, message, isError: false);

        private async void btnSave_Click(object sender, EventArgs e)
        {
            UiTheme.ShowMessage(lblMessage, "", isError: false);
            btnSave.Enabled = false;
            UseWaitCursor = true;
            try
            {
                if (await SaveAsync())
                {
                    DialogResult = DialogResult.OK;
                    Close();
                }
            }
            catch (ApiException ex) { Fail(ex.Message); }
            finally
            {
                UseWaitCursor = false;
                if (!IsDisposed) btnSave.Enabled = true;
            }
        }
    }
}
